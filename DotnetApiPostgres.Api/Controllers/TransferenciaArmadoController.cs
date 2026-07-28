using DotnetApiPostgres.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
using System.Data;
using NpgsqlTypes;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/transferencias")]
    [ApiController]
    public class TransferenciaArmadoController : ControllerBase
    {
        private readonly string _conn = "Host=localhost;Username=postgres;Password=Vehi2025;Database=bodegaimportaciones";
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        #region 1. ASIGNAR ARMADOR
        [HttpPost("{numero}/asignar-armador")]
        public async Task<IActionResult> AsignarArmador(string numero, [FromBody] AsignarArmadoRequest req)
        {
            if (req == null || req.Articulo == null || req.Usuario == null || req.Cantidad <= 0)
                return BadRequest("Datos incompletos");

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();
            await using var tx = await con.BeginTransactionAsync();

            try
            {
                // Verificar que no exista una asignación activa previa
                var checkCmd = new NpgsqlCommand(
                        "SELECT id FROM transferencia_armado WHERE numero_transferencia = @n AND articulo = @a AND activo = true",
                        con, tx);

                checkCmd.Parameters.AddWithValue("n", numero);
                checkCmd.Parameters.AddWithValue("a", req.Articulo);


                if (checkCmd != null)
                    return Conflict("Ya existe una asignación activa para este artículo");

                // Insertar
                var cmd = new NpgsqlCommand(
                    @"INSERT INTO transferencia_armado 
                    (numero_transferencia, articulo, usuario_armador, cantidad_asignada, estado_armado, fecha_hora_asignacion)
                    VALUES (@n, @a, @u, @c, 'Pendiente', NOW()) RETURNING id", con, tx);
                cmd.Parameters.AddWithValue("n", numero);
                cmd.Parameters.AddWithValue("a", req.Articulo);
                cmd.Parameters.AddWithValue("u", req.Usuario);
                cmd.Parameters.AddWithValue("c", req.Cantidad);
                var id = await cmd.ExecuteScalarAsync();

                // Actualizar estado general si es la primera asignación
                await ActualizarEstadoGeneralAsync(con, tx, numero, "En Proceso");

                await tx.CommitAsync();
                return Ok(new { id, message = "Armador asignado correctamente" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
        }
        #endregion

        #region 2. CAMBIAR ESTADO ARMADO
        [HttpPatch("{numero}/item/{articulo}/estado-armado")]
        public async Task<IActionResult> CambiarEstadoArmado(string numero, string articulo, [FromBody] EstadoArmadoRequest req)
        {
            if (!new[] { "Pendiente", "Parcial", "Completo" }.Contains(req.Estado))
                return BadRequest("Estado inválido");

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            var cmd = new NpgsqlCommand(
                @"UPDATE transferencia_armado 
                SET estado_armado = @e, 
                    cantidad_armada = @ca,
                    fecha_hora_fin = CASE WHEN @e = 'Completo' THEN NOW() ELSE fecha_hora_fin END
                WHERE numero_transferencia = @n AND articulo = @a AND activo = true", con);
            cmd.Parameters.AddWithValue("e", req.Estado);
            cmd.Parameters.AddWithValue("ca", req.CantidadArmada);
            cmd.Parameters.AddWithValue("n", numero);
            cmd.Parameters.AddWithValue("a", articulo);
            var filas = await cmd.ExecuteNonQueryAsync();

            if (filas == 0) return NotFound("Asignación no encontrada");
            return Ok("Estado armado actualizado");
        }
        #endregion

        #region 3. CAMBIAR ESTADO REVISIÓN
        [HttpPatch("{numero}/item/{articulo}/estado-revision")]
        public async Task<IActionResult> CambiarEstadoRevision(string numero, string articulo, [FromBody] EstadoRevisionRequest req)
        {
            if (!new[] { "Pendiente", "Incompleto", "Revisado" }.Contains(req.Estado))
                return BadRequest("Estado inválido");

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();
            await using var tx = await con.BeginTransactionAsync();

            try
            {
                // Upsert: si existe lo actualiza, si no lo crea
                var cmd = new NpgsqlCommand(
                    @"INSERT INTO transferencia_revision 
                    (numero_transferencia, articulo, usuario_revisor, estado_revision, fecha_hora_inicio, observaciones)
                    VALUES (@n, @a, @u, @e, NOW(), @o)
                    ON CONFLICT (numero_transferencia, articulo, activo)
                    DO UPDATE SET 
                        estado_revision = @e,
                        fecha_hora_fin = CASE WHEN @e = 'Revisado' THEN NOW() ELSE fecha_hora_fin END,
                        observaciones = @o,
                        usuario_revisor = @u", con, tx);
                cmd.Parameters.AddWithValue("n", numero);
                cmd.Parameters.AddWithValue("a", articulo);
                cmd.Parameters.AddWithValue("u", req.Usuario);
                cmd.Parameters.AddWithValue("e", req.Estado);
                cmd.Parameters.AddWithValue("o", req.Observaciones ?? (object)DBNull.Value);
                await cmd.ExecuteNonQueryAsync();

                // Si todos los artículos están revisados → cambiar estado general
                // ✅ CORRECTO
                var pendientesCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM transferencia_revision WHERE numero_transferencia = @n AND estado_revision <> 'Revisado' AND activo = true",
                    con, tx);

                pendientesCmd.Parameters.AddWithValue("n", numero);


                if (Convert.ToInt64(pendientesCmd) == 0)
                    await ActualizarEstadoGeneralAsync(con, tx, numero, "Despachada");

                await tx.CommitAsync();
                return Ok("Estado revisión actualizado");
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
        }
        #endregion

        #region 4. OBTENER DETALLE COMPLETO
        [HttpGet("{numero}/detalle-completo")]
        public async Task<IActionResult> GetDetalleCompleto(string numero)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            var generalCmd = new NpgsqlCommand(
                "SELECT estado_general FROM transferencia_estado_general WHERE numero_transferencia = @n",
                con);
            generalCmd.Parameters.AddWithValue("n", numero);
            var estadoGeneral = await generalCmd.ExecuteScalarAsync() ?? "Pendiente";

            var itemsCmd = new NpgsqlCommand(@"
                SELECT 
                    t1.articulo,
                    t1.nombre AS nombre_articulo,
                    t1.cantidadSolicitada,
                    t1.stock,
                    t1.stockDisponible,
                    arm.usuario_armador,
                    arm.cantidad_asignada,
                    arm.cantidad_armada,
                    arm.estado_armado,
                    arm.fecha_hora_asignacion,
                    arm.fecha_hora_fin,
                    rev.usuario_revisor,
                    rev.estado_revision,
                    rev.fecha_hora_inicio AS rev_inicio,
                    rev.fecha_hora_fin AS rev_fin,
                    rev.observaciones
                FROM (
                    -- datos base de la transferencia
                    SELECT 
                        t.numero,
                        t.articulo,
                        t.nombre,
                        t.cantidadSolicitada,
                        t.stock,
                        t.stockDisponible
                    FROM transferencias_solicitadas_vw t
                    WHERE t.numero = @n
                ) t1
                LEFT JOIN transferencia_armado arm 
                    ON arm.numero_transferencia = t1.numero AND arm.articulo = t1.articulo AND arm.activo = true
                LEFT JOIN transferencia_revision rev 
                    ON rev.numero_transferencia = t1.numero AND rev.articulo = t1.articulo AND rev.activo = true
                ORDER BY t1.articulo", con);
            itemsCmd.Parameters.AddWithValue("n", numero);

            var items = new List<object>();
            using var reader = await itemsCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new
                {
                    articulo = reader["articulo"],
                    nombre = reader["nombre_articulo"],
                    cantidadSolicitada = reader["cantidadSolicitada"],
                    stock = reader["stock"],
                    stockDisponible = reader["stockDisponible"],
                    armado = new
                    {
                        usuario = reader["usuario_armador"] ?? "-",
                        cantidadAsignada = reader["cantidad_asignada"] ?? 0,
                        cantidadArmada = reader["cantidad_armada"] ?? 0,
                        estado = reader["estado_armado"] ?? "Pendiente",
                        fechaAsignacion = reader["fecha_hora_asignacion"] ?? "-",
                        fechaFin = reader["fecha_hora_fin"] ?? "-"
                    },
                    revision = new
                    {
                        usuario = reader["usuario_revisor"] ?? "-",
                        estado = reader["estado_revision"] ?? "Pendiente",
                        fechaInicio = reader["rev_inicio"] ?? "-",
                        fechaFin = reader["rev_fin"] ?? "-",
                        observaciones = reader["observaciones"] ?? "-"
                    }
                });
            }

            return Ok(new
            {
                numero,
                estadoGeneral,
                items
            });
        }
        #endregion

        #region HELPERS
        private static async Task ActualizarEstadoGeneralAsync(NpgsqlConnection con, NpgsqlTransaction tx, string numero, string nuevoEstado)
        {
            var cmd = new NpgsqlCommand(@"
                INSERT INTO transferencia_estado_general 
                (numero_transferencia, estado_general, usuario_ultima_actualizacion, fecha_hora_ultima_actualizacion)
                VALUES (@n, @e, 'sistema', NOW())
                ON CONFLICT (numero_transferencia)
                DO UPDATE SET 
                    estado_general = @e,
                    usuario_ultima_actualizacion = 'sistema',
                    fecha_hora_ultima_actualizacion = NOW()", con, tx);
            cmd.Parameters.AddWithValue("n", numero);
            cmd.Parameters.AddWithValue("e", nuevoEstado);
            await cmd.ExecuteNonQueryAsync();
        }


        #endregion

        [HttpPost("{numero}/finalizar")]
        public async Task<IActionResult> FinalizarTransferencia(string numero)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();
            await using var tx = await con.BeginTransactionAsync();

            try
            {
                /* 1.  ¿QUEDAN ARTÍCULOS SIN PICKEAR?  (estado = 'Pendiente') */
                using var pendCmd = new NpgsqlCommand(
                    @"SELECT COUNT(*)
              FROM transferencia_picking p
              JOIN transferencia_armado a
                   ON a.numero_transferencia = p.numero_transferencia
                  AND a.articulo           = p.articulo
              WHERE p.numero_transferencia = @n
                AND p.estado              = 'Pendiente'
                AND p.activo               = true", con, tx);

                pendCmd.Parameters.AddWithValue("n", numero);
                var pendientes = (long)await pendCmd.ExecuteScalarAsync();

                if (pendientes > 0)
                    return BadRequest("Aún existen artículos pendientes.");

                /* 2.  INSERT / UPDATE  estado general  */
                await ActualizarEstadoGeneralAsync(con, tx, numero, "En Revisión");

                await tx.CommitAsync();
                return Ok(new { message = "Transferencia finalizada y pasada a 'En Revisión'" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("usuarios-rol-bodegaimpor1")]
        public async Task<IActionResult> GetUsuariosPorRolBodegaImpor1()
        {
            const string query = @"
        SELECT id, cedula, nombre_usuario, rol, agencia, cliente, idagencia, activo, intentos_fallidos, fecha_creacion, ultimo_acceso
        FROM public.usuarios
        WHERE rol = @rol";

            try
            {
                var usuarios = new List<UsuarioBodegaImpor1Dto>();

                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                await using var command = new NpgsqlCommand(query, connection);
                command.Parameters.AddWithValue("@rol", "bodegaimpor1");

                await using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    usuarios.Add(new UsuarioBodegaImpor1Dto
                    {
                        Id = reader.GetInt32(0),
                        Cedula = reader.IsDBNull(1) ? null : reader.GetString(1),
                        Nombre = reader.IsDBNull(2) ? null : reader.GetString(2),
                        Rol = reader.GetString(3),
                        Agencia = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Cliente = reader.IsDBNull(5) ? null : reader.GetString(5),
                        IdAgencia = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                        Activo = reader.GetBoolean(7),
                        IntentosFallidos = reader.GetInt32(8),
                        FechaCreacion = reader.GetDateTime(9),
                        UltimoAcceso = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10)
                    });
                }

                return Ok(new
                {
                    success = true,
                    total = usuarios.Count,
                    data = usuarios
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse
                {
                    Success = false,
                    Message = "Error al obtener usuarios con rol bodegaimpor1",
                    ErrorCode = "USR_001"
                });
            }
        }

        [HttpPost("asignar-armadores-transferencia")]
        public async Task<IActionResult> AsignarArmadoresATransferencia([FromBody] AsignarArmadoresTransferenciaDto dto)
        {
            await using var connection = new NpgsqlConnection(_conn);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Insertar armadores
                const string insertArmadorSql = @"
            INSERT INTO transferencia_armador (numero_transferencia, usuario_armador, fecha_hora_asignacion)
            VALUES (@numero, @usuario, NOW())
            ON CONFLICT (numero_transferencia, usuario_armador) DO NOTHING";

                foreach (var usuario in dto.Usuarios)
                {
                    await using var cmd = new NpgsqlCommand(insertArmadorSql, connection, transaction);
                    cmd.Parameters.AddWithValue("@numero", dto.Numero.ToString());
                    cmd.Parameters.AddWithValue("@usuario", usuario);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 2. Actualizar estado general de la transferencia
                const string updateEstadoSql = @"
            INSERT INTO transferencia_estado_general (numero_transferencia, estado_general, usuario_ultima_actualizacion, fecha_hora_ultima_actualizacion)
            VALUES (@numero, @estado, @usuario, NOW())
            ON CONFLICT (numero_transferencia)
            DO UPDATE SET
                estado_general = EXCLUDED.estado_general,
                usuario_ultima_actualizacion = EXCLUDED.usuario_ultima_actualizacion,
                fecha_hora_ultima_actualizacion = EXCLUDED.fecha_hora_ultima_actualizacion";

                await using var updateCmd = new NpgsqlCommand(updateEstadoSql, connection, transaction);
                updateCmd.Parameters.AddWithValue("@numero", dto.Numero.ToString());
                updateCmd.Parameters.AddWithValue("@estado", "En Armado");
                updateCmd.Parameters.AddWithValue("@usuario", dto.UsuarioQueAsigna ?? "Sistema");
                await updateCmd.ExecuteNonQueryAsync();

                await transaction.CommitAsync();

                return Ok(new { message = "Armadores asignados y estado actualizado a 'En Armado'" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("{numero}")]
        public async Task<IActionResult> GetByNumero(string numero)
        {
            const string sql = @"
            SELECT numero_transferencia, estado_general, usuario_ultima_actualizacion, fecha_hora_ultima_actualizacion
            FROM public.transferencia_estado_general
            WHERE numero_transferencia = @numero";

            await using var conn = new NpgsqlConnection(_conn);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@numero", numero);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound($"No se encontró estado para la transferencia {numero}");

            return Ok(new TransferenciaEstadoGeneralDto
            {
                NumeroTransferencia = reader.GetString(0),
                EstadoGeneral = reader.GetString(1),
                UsuarioUltimaActualizacion = reader.IsDBNull(2) ? null : reader.GetString(2),
                FechaHoraUltimaActualizacion = reader.IsDBNull(3) ? null : reader.GetDateTime(3)
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            const string sql = @"
            SELECT numero_transferencia, estado_general, usuario_ultima_actualizacion, fecha_hora_ultima_actualizacion
            FROM public.transferencia_estado_general
            ORDER BY fecha_hora_ultima_actualizacion DESC";

            var lista = new List<TransferenciaEstadoGeneralDto>();

            await using var conn = new NpgsqlConnection(_conn);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lista.Add(new TransferenciaEstadoGeneralDto
                {
                    NumeroTransferencia = reader.GetString(0),
                    EstadoGeneral = reader.GetString(1),
                    UsuarioUltimaActualizacion = reader.IsDBNull(2) ? null : reader.GetString(2),
                    FechaHoraUltimaActualizacion = reader.IsDBNull(3) ? null : reader.GetDateTime(3)
                });
            }

            return Ok(lista);
        }


        #region 5. PICKING endpoints
        [HttpGet("picking/{usuario}")]
        public async Task<IActionResult> GetPickingAssignments(string usuario)
        {
            const string sql = @"
SELECT  ta.numero_transferencia,
        teg.estado_general
FROM    transferencia_armador ta
JOIN    transferencia_estado_general teg
      ON teg.numero_transferencia = ta.numero_transferencia
WHERE   ta.usuario_armador = @u
  AND   ta.activo = true
  AND   teg.estado_general IN ('Pendiente','En Armado','En Revisión') -- ajustá a tu lista
ORDER BY ta.numero_transferencia";

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, con);
            cmd.Parameters.AddWithValue("u", usuario);

            var list = new List<PickingItemDto>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(new PickingItemDto
                {
                    NumeroTransferencia = r.GetString(0),
                    EstadoGeneral = r.GetString(1) // ⬅️ nuevo campo
                });

            return Ok(list);
        }


        [HttpPatch("{numero}/item/{articulo}/picking")]
        public async Task<IActionResult> UpdatePicking(string numero, string articulo,
                                                [FromBody] PickingUpdateDto dto)
        {
            // 0️⃣ VALIDACIÓN
            if (dto == null || dto.CantidadPicked < 0 || dto.CantidadSolicitada <= 0)
                return BadRequest("Datos inválidos");

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();
            await using var tx = await con.BeginTransactionAsync();

            try
            {
                // 1️⃣ ESTADO
                string estado = dto.CantidadPicked >= dto.CantidadSolicitada ? "Completo" : "Parcial";

                // 2️⃣ ¿EXISTE?
                bool existe;
                using (var existCmd = new NpgsqlCommand(
                           "SELECT 1 FROM transferencia_picking WHERE numero_transferencia = @n AND articulo = @a AND activo = true",
                           con, tx))
                {
                    existCmd.Parameters.AddWithValue("n", numero);
                    existCmd.Parameters.AddWithValue("a", articulo);
                    existe = await existCmd.ExecuteScalarAsync() != null;
                }

                // 3️⃣ UPSERT
                string sqlUpsert = existe
                    ? @"UPDATE transferencia_picking
                   SET cantidad_picked = @q,
                       estado          = @e,
                       fecha_hora_fin  = CASE WHEN @e = 'Completo' THEN NOW() ELSE NULL END,
                       usuario         = @usr
                 WHERE numero_transferencia = @n
                   AND articulo            = @a
                   AND activo              = true"
                    : @"INSERT INTO transferencia_picking
                  (numero_transferencia, articulo, cantidad_picked, estado,
                   fecha_hora_inicio, activo, usuario)
                VALUES (@n, @a, @q, @e, NOW(), true, @usr)";

                using (var upsertCmd = new NpgsqlCommand(sqlUpsert, con, tx))
                {
                    upsertCmd.Parameters.AddWithValue("n", numero);
                    upsertCmd.Parameters.AddWithValue("a", articulo);
                    upsertCmd.Parameters.AddWithValue("q", dto.CantidadPicked);
                    upsertCmd.Parameters.AddWithValue("e", estado);
                    upsertCmd.Parameters.AddWithValue("usr", dto.UsuarioPicking);
                    await upsertCmd.ExecuteNonQueryAsync();
                }

                // 4️⃣ LEEMOS LA FILA QUE ACABAMOS DE GUARDAR
                object cantidadLeida = 0;
                string estadoLeido = string.Empty;
                using (var readCmd = new NpgsqlCommand(
                           "SELECT cantidad_picked, estado FROM transferencia_picking " +
                           "WHERE numero_transferencia = @n AND articulo = @a AND activo = true",
                           con, tx))
                {
                    readCmd.Parameters.AddWithValue("n", numero);
                    readCmd.Parameters.AddWithValue("a", articulo);
                    await using var reader = await readCmd.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        cantidadLeida = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                        estadoLeido = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                    }
                }

                // 5️⃣ ¿TRANSFERENCIA COMPLETA?
                long pendientes;
                using (var pendCmd = new NpgsqlCommand(
                           @"SELECT COUNT(*) FROM transferencia_picking p
                     JOIN transferencia_armado a
                          ON a.numero_transferencia = p.numero_transferencia
                         AND a.articulo           = p.articulo
                     WHERE p.numero_transferencia = @n
                       AND p.estado              <> 'Completo'
                       AND p.activo               = true",
                           con, tx))
                {
                    pendCmd.Parameters.AddWithValue("n", numero);
                    pendientes = (long)await pendCmd.ExecuteScalarAsync();
                }
                if (pendientes == 0)
                    await ActualizarEstadoGeneralAsync(con, tx, numero, "Finalizado");

                await tx.CommitAsync();

                // 6️⃣ RESPONDEMOS CON LO QUE REALMENTE ESTÁ EN TABLA
                return Ok(new
                {
                    message = "Picking actualizado",
                    picking = new
                    {
                        CantidadPicked = cantidadLeida,
                        Estado = estadoLeido
                    }
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, new { error = ex.Message, inner = ex.InnerException?.Message });
            }
        }


        #endregion

        [HttpGet("{numero}/picking")]
        public async Task<IActionResult> GetPickingHecho(string numero)
        {
            const string sql = @"
SELECT p.numero_transferencia,
       p.articulo,
       p.cantidad_picked   AS CantidadPicked,
       p.estado
FROM   transferencia_picking p
WHERE  p.numero_transferencia = @n
  AND  p.activo = true";

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            // ➜ lista anónima en lugar de DataTable
            var datos = new List<object>();

            await using (var cmd = new NpgsqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("n", numero);
                await using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        datos.Add(new
                        {
                            numero_transferencia = reader["numero_transferencia"],
                            articulo = reader["articulo"],
                            cantidadpicked = reader["CantidadPicked"], // coincide con tu map
                            estado = reader["estado"]
                        });
                    }
                }
            }

            return Ok(new { datos });
        }



        #region 6. PACKING endpoints
        [HttpGet("packing/{usuario}")]
        public async Task<IActionResult> GetPackingAssignments(string usuario)
        {
            const string sql = @"
SELECT  ta.numero_transferencia,
        teg.estado_general
FROM    transferencia_armador ta
JOIN    transferencia_estado_general teg
      ON teg.numero_transferencia = ta.numero_transferencia
WHERE   ta.usuario_armador = @u
  AND   ta.activo = true
  AND   teg.estado_general IN ('En Revisión') -- ajustá a tu lista
ORDER BY ta.numero_transferencia";

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, con);
            cmd.Parameters.AddWithValue("u", usuario);

            var list = new List<PickingItemDto>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(new PickingItemDto
                {
                    NumeroTransferencia = r.GetString(0),
                    EstadoGeneral = r.GetString(1) // ⬅️ nuevo campo
                });

            return Ok(list);
        }

        [HttpPatch("{numero}/item/{articulo}/packing")]
        public async Task<IActionResult> UpdatePacking(
            string numero,
            string articulo,
            [FromBody] PackingUpdateDto dto)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();
            await using var tx = await con.BeginTransactionAsync();

            try
            {
                /* 1. Validar picking previo ------------------------------------ */
                int cantSolicitada, cantPicked;
                await using (var cmd = new NpgsqlCommand(
                    @"SELECT  cantidad_picked
                FROM transferencia_picking
               WHERE numero_transferencia = @n
                 AND articulo = @a
                 AND activo = true", con, tx))
                {
                    cmd.Parameters.Add("n", NpgsqlDbType.Text).Value = numero;
                    cmd.Parameters.Add("a", NpgsqlDbType.Text).Value = articulo;

                    await using var r = await cmd.ExecuteReaderAsync();
                    if (!await r.ReadAsync())
                        return NotFound("No existe picking previo para este artículo.");

                   // cantSolicitada = r.GetInt32(0);
                    cantPicked = r.GetInt32(0);
                }

                /* 2. Validar rangos ------------------------------------------- */
                if (dto.CantidadPacked is < 0 || dto.CantidadPacked > cantPicked)
                    return BadRequest($"Cantidad empaquetada debe estar entre 0 y {cantPicked}.");

                /* 3. Upsert packing ------------------------------------------- */
                var usuario = User.Identity?.Name ?? "system";

                await using (var cmd = new NpgsqlCommand(
                    @"INSERT INTO transferencia_packing
                (numero_transferencia, articulo,  cantidad_packed, estado,
                 fecha_hora_inicio, fecha_hora_fin, activo, cantidad_solicitada, usuario_revision)
              VALUES (@n,@a,@q,
                      CASE WHEN @q>=@picked THEN 'Completo' ELSE 'Parcial' END,
                      NOW(),
                      CASE WHEN @q>=@picked THEN NOW() ELSE NULL END,
                      true, @cantSol,
                      @usr)
              ON CONFLICT (numero_transferencia, articulo, activo)
              DO UPDATE SET
                cantidad_solicitada = EXCLUDED.cantidad_solicitada,
                cantidad_packed = EXCLUDED.cantidad_packed,
                estado = CASE WHEN EXCLUDED.cantidad_packed >= @picked THEN 'Completo' ELSE 'Parcial' END,
                fecha_hora_fin = CASE WHEN EXCLUDED.cantidad_packed >= @picked THEN NOW() ELSE NULL END,
                usuario_revision = EXCLUDED.usuario_revision", con, tx))
                {
                    cmd.Parameters.Add("n", NpgsqlDbType.Text).Value = numero;
                    cmd.Parameters.Add("a", NpgsqlDbType.Text).Value = articulo;
                    cmd.Parameters.Add("cantSol", NpgsqlDbType.Integer).Value = dto.cantidadSolicitada;
                    cmd.Parameters.Add("q", NpgsqlDbType.Integer).Value = dto.CantidadPacked;
                    cmd.Parameters.Add("picked", NpgsqlDbType.Integer).Value = cantPicked;
                    cmd.Parameters.Add("usr", NpgsqlDbType.Text).Value = usuario;
                    await cmd.ExecuteNonQueryAsync();
                }

              

                await tx.CommitAsync();

                /* 5. Devolver DTO completo ------------------------------------ */
                PackingItemDto dtoSalida;
                await using (var cmd = new NpgsqlCommand(
                    @"SELECT cantidad_solicitada, cantidad_packed, estado, fecha_hora_inicio, fecha_hora_fin, usuario_revision
                FROM transferencia_packing
               WHERE numero_transferencia = @n
                 AND articulo = @a
                 AND activo = true", con))
                {
                    cmd.Parameters.Add("n", NpgsqlDbType.Text).Value = numero;
                    cmd.Parameters.Add("a", NpgsqlDbType.Text).Value = articulo;

                    await using var r = await cmd.ExecuteReaderAsync();
                    await r.ReadAsync();
                    dtoSalida = new PackingItemDto(
                        numero,
                        articulo,
                        r.GetInt32(0), // cantidad_solicitada
                        r.GetInt32(1), // cantidad_packed
                        r.GetString(2), // estado
                        r.GetDateTime(3), // fecha_hora_inicio
                        r.IsDBNull(4) ? null : r.GetDateTime(4), // fecha_hora_fin
                        r.GetString(5) // usuario_revision
                    );
                }

                return Ok(dtoSalida);
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("{numero}/packing")]
        public async Task<IActionResult> GetPackingHecho(string numero)
        {
            const string sql = @"
SELECT p.numero_transferencia,
       p.articulo,
       p.cantidad_packed      AS CantidadPacked,
       p.cantidad_solicitada  AS CantidadSolicitada,
       p.estado,
       p.fecha_hora_inicio    AS FechaHoraInicio,
       p.fecha_hora_fin       AS FechaHoraFin,
       p.usuario_revision     AS UsuarioRevision
FROM   transferencia_packing p
WHERE  p.numero_transferencia = @n
  AND  p.activo = true";

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            var datos = new List<object>();

            await using (var cmd = new NpgsqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("n", numero);
                await using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        datos.Add(new
                        {
                            numero_transferencia = reader["numero_transferencia"],
                            articulo = reader["articulo"],
                            cantidadPacked = reader["CantidadPacked"],
                            cantidadSolicitada = reader["CantidadSolicitada"],
                            estado = reader["estado"],
                            fechaHoraInicio = reader["FechaHoraInicio"],
                            fechaHoraFin = reader["FechaHoraFin"],
                            usuarioRevision = reader["UsuarioRevision"]
                        });
                    }
                }
            }

            return Ok(new { datos });
        }

        #region 7. RECEPCIÓN DE CONTENEDORES – FOTOS
        [HttpPost("recepciones/{id:int}/fotos")]
        public async Task<IActionResult> SubirFoto(int id, [FromForm] FotoUploadDto dto)
        {
            if (dto.File == null || dto.File.Length == 0)
                return BadRequest("Archivo requerido");

            // validar tipo_foto
            var tiposValidos = new[]
            {
        "Frontal (placa)",
        "Posterior (#contenedor)",
        "Seguro (#candado)",
        "Lateral LH",
        "Lateral RH",
        "Inicio descargue",
        "Fin descargue",
        "Compañía transporte (logo)",
        "Licencia/identificación conductor/acompañante"
    };
            if (!tiposValidos.Contains(dto.TipoFoto))
                return BadRequest("Tipo de foto inválido");

            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            // verificar que la recepción exista
            var existe = await new NpgsqlCommand(
                "SELECT 1 FROM recepciones WHERE id = @id", con)
            { Parameters = { new("id", id) } }.ExecuteScalarAsync();
            if (existe == null)
                return NotFound("Recepción no encontrada");

            // guardar archivo (carpeta local /uploads)
            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "contenedores");
            Directory.CreateDirectory(uploads);
            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.File.FileName)}";
            var path = Path.Combine(uploads, fileName);
            await using (var stream = System.IO.File.Create(path))
                await dto.File.CopyToAsync(stream);

            // insertar registro
            await using var cmd = new NpgsqlCommand(
                @"INSERT INTO fotos_recepcion
          (recepcion_id, tipo_foto, nombre_archivo, ruta_archivo, subido_por)
          VALUES (@rid, @tf, @fn, @rp, @up)
          ON CONFLICT (recepcion_id, tipo_foto)
          DO UPDATE SET
              nombre_archivo = EXCLUDED.nombre_archivo,
              ruta_archivo = EXCLUDED.ruta_archivo,
              subido_por = EXCLUDED.subido_por,
              fecha_hora = NOW()
          RETURNING id", con);
            cmd.Parameters.AddWithValue("rid", id);
            cmd.Parameters.AddWithValue("tf", dto.TipoFoto);
            cmd.Parameters.AddWithValue("fn", fileName);
            cmd.Parameters.AddWithValue("rp", path);
            cmd.Parameters.AddWithValue("up", dto.SubidoPor ?? "sistema");

            var fotoId = await cmd.ExecuteScalarAsync();
            return Ok(new { id = fotoId, message = "Foto guardada" });
        }

        [HttpGet("recepciones/{id:int}/fotos")]
        public async Task<IActionResult> ListarFotos(int id)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            var sql = @"SELECT id, tipo_foto, nombre_archivo, fecha_hora, subido_por
                FROM fotos_recepcion
                WHERE recepcion_id = @id
                ORDER BY tipo_foto";
            await using var cmd = new NpgsqlCommand(sql, con);
            cmd.Parameters.AddWithValue("id", id);

            var list = new List<object>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(new
                {
                    id = r.GetInt32(0),
                    tipoFoto = r.GetString(1),
                    nombreArchivo = r.GetString(2),
                    fechaHora = r.GetDateTime(3),
                    subidoPor = r.IsDBNull(4) ? null : r.GetString(4)
                });

            return Ok(list);
        }
        #endregion

        #region 8. RECEPCIÓN DE CONTENEDORES – CRUD
        [HttpPost("recepciones")]
        public async Task<IActionResult> CrearRecepcion([FromBody] RecepcionInsertDto dto)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                @"INSERT INTO recepciones
          (empresa_transporte, conductor_nombre, conductor_ci, acompanante_nombre, acompanante_ci,
           placa_unidad, fecha_arribo, hora_ingreso, hora_salida, observaciones_generales,
           entregue_conforme, recibi_conforme, respaldo_fotografico)
          VALUES (@et,@cn,@cci,@an,@acci,@pu,@fa,@hi,@hs,@og,@ec,@rc,@rf)
          RETURNING id", con);
            cmd.Parameters.AddWithValue("et", dto.EmpresaTransporte ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("cn", dto.ConductorNombre ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("cci", dto.ConductorCI ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("an", dto.AcompananteNombre ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("acci", dto.AcompananteCI ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("pu", dto.PlacaUnidad ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("fa", dto.FechaArribo);
            cmd.Parameters.AddWithValue("hi", dto.HoraIngreso ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("hs", dto.HoraSalida ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("og", dto.ObservacionesGenerales ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("ec", dto.EntregueConforme ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("rc", dto.RecibiConforme ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("rf", dto.RespaldoFotografico);

            var id = await cmd.ExecuteScalarAsync();
            return CreatedAtAction(nameof(GetRecepcion), new { id }, new { id, message = "Recepción creada" });
        }

        [HttpGet("recepciones/{id:int}")]
        public async Task<IActionResult> GetRecepcion(int id)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                "SELECT * FROM recepciones WHERE id = @id", con);
            cmd.Parameters.AddWithValue("id", id);

            await using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return NotFound();

            return Ok(new RecepcionDto
            {
                Id = r.GetInt32(0),
                Codigo = r.GetString(1),
                EmpresaTransporte = r.IsDBNull(2) ? null : r.GetString(2),
                ConductorNombre = r.IsDBNull(3) ? null : r.GetString(3),
                ConductorCI = r.IsDBNull(4) ? null : r.GetString(4),
                AcompananteNombre = r.IsDBNull(5) ? null : r.GetString(5),
                AcompananteCI = r.IsDBNull(6) ? null : r.GetString(6),
                PlacaUnidad = r.IsDBNull(7) ? null : r.GetString(7),
                FechaArribo = r.GetDateTime(8),
                HoraIngreso = r.IsDBNull(9) ? null : r.GetTimeSpan(9),
                HoraSalida = r.IsDBNull(10) ? null : r.GetTimeSpan(10),
                ObservacionesGenerales = r.IsDBNull(11) ? null : r.GetString(11),
                EntregueConforme = r.IsDBNull(12) ? null : r.GetString(12),
                RecibiConforme = r.IsDBNull(13) ? null : r.GetString(13),
                RespaldoFotografico = r.GetBoolean(14),
                CreadoEn = r.GetDateTime(15)
            });
        }

        [HttpGet("recepciones")]
        public async Task<IActionResult> ListarRecepciones()
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            const string sql = @"SELECT id, empresa_transporte, conductor_nombre, placa_unidad, fecha_arribo, creado_en
                         FROM recepciones
                         ORDER BY creado_en DESC";
            await using var cmd = new NpgsqlCommand(sql, con);

            var list = new List<object>();
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                list.Add(new
                {
                    id = r.GetInt32(0),
                    empresaTransporte = r.IsDBNull(1) ? null : r.GetString(1),
                    conductorNombre = r.IsDBNull(2) ? null : r.GetString(2),
                    placaUnidad = r.IsDBNull(3) ? null : r.GetString(3),
                    fechaArribo = r.GetDateTime(4),
                    creadoEn = r.GetDateTime(5)
                });

            return Ok(list);
        }
        #endregion
        #region 9 INSPECCIÓN CONTENEDOR
        [HttpPost("recepciones/{id:int}/inspeccion-contenedor")]
        public async Task<IActionResult> GuardarInspeccionContenedor(int id, [FromBody] List<InspeccionItemDto> items)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();
            await using var tx = await con.BeginTransactionAsync();
            try
            {
                foreach (var item in items)
                {
                    var cmd = new NpgsqlCommand(
                        @"INSERT INTO inspeccion_contenedor
                  (recepcion_id, elemento, estado, observacion)
                  VALUES (@rid, @el, @est, @obs)
                  ON CONFLICT (recepcion_id, elemento)
                  DO UPDATE SET
                      estado = EXCLUDED.estado,
                      observacion = EXCLUDED.observacion", con, tx);
                    cmd.Parameters.AddWithValue("rid", id);
                    cmd.Parameters.AddWithValue("el", item.Elemento);
                    cmd.Parameters.AddWithValue("est", item.Estado);
                    cmd.Parameters.AddWithValue("obs", item.Observacion ?? (object)DBNull.Value);
                    await cmd.ExecuteNonQueryAsync();
                }
                await tx.CommitAsync();
                return Ok(new { message = "Inspección de contenedor guardada" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, ex.Message);
            }
        }
        #endregion

        #region 10 INSPECCIÓN SELLOS
        [HttpPost("recepciones/{id:int}/inspeccion-sellos")]
        public async Task<IActionResult> GuardarInspeccionSellos(int id, [FromBody] InspeccionSelloDto dto)
        {
            await using var con = new NpgsqlConnection(_conn);
            await using var cmd = new NpgsqlCommand(
                @"INSERT INTO inspeccion_sellos
          (recepcion_id, sello_numero, mecanismos_cerraduras, tirar_sello, torcer_girar_sello)
          VALUES (@rid, @num, @mec, @tir, @tor)
          ON CONFLICT (recepcion_id)
          DO UPDATE SET
              sello_numero = EXCLUDED.sello_numero,
              mecanismos_cerraduras = EXCLUDED.mecanismos_cerraduras,
              tirar_sello = EXCLUDED.tirar_sello,
              torcer_girar_sello = EXCLUDED.torcer_girar_sello", con);
            cmd.Parameters.AddWithValue("rid", id);
            cmd.Parameters.AddWithValue("num", dto.Numero);
            cmd.Parameters.AddWithValue("mec", dto.Mecanismos);
            cmd.Parameters.AddWithValue("tir", dto.Tirar);
            cmd.Parameters.AddWithValue("tor", dto.Torcer);
            await con.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
            return Ok(new { message = "Inspección de sellos guardada" });
        }
        #endregion

        #region 11 RESPONSABLES
        [HttpPatch("recepciones/{id:int}/responsables")]
        public async Task<IActionResult> GuardarResponsables(int id, [FromBody] ResponsablesDto dto)
        {
            await using var con = new NpgsqlConnection(_conn);
            await using var cmd = new NpgsqlCommand(
                @"UPDATE recepciones
          SET entregue_conforme = @ec,
              recibi_conforme = @rc
          WHERE id = @id", con);
            cmd.Parameters.AddWithValue("ec", dto.EntregueConforme ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("rc", dto.RecibiConforme ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("id", id);
            await con.OpenAsync();
            var filas = await cmd.ExecuteNonQueryAsync();
            return filas == 0 ? NotFound() : Ok(new { message = "Responsables actualizados" });
        }
        #endregion


        [HttpGet("recepciones/{id:int}/completo")]
        public async Task<IActionResult> GetRecepcionCompleta(int id)
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            /* 1. Datos básicos de la recepción */
            const string sqlRecepcion = @"
        SELECT id,
               codigo,
               empresa_transporte,
               conductor_nombre,
               conductor_ci,
               acompanante_ci,
               placa_unidad,
               fecha_arribo,
               hora_ingreso,
               hora_salida,
               observaciones_generales,
               recibi_conforme,
               respaldo_fotografico,
               creado_en
        FROM recepciones
        WHERE id = @id";

            await using var cmdR = new NpgsqlCommand(sqlRecepcion, con);
            cmdR.Parameters.AddWithValue("id", id);

            await using var reader = await cmdR.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound("Recepción no encontrada");

            var recepcion = new
            {
                id = reader.GetInt32("id"),
                codigo = reader.GetString("codigo"),
                empresa_transporte = reader.GetString("empresa_transporte"),
                conductor_nombre = reader.GetString("conductor_nombre"),
                conductor_ci = reader.GetString("conductor_ci"),
                acompanante_ci = reader.GetString("acompanante_ci"),
                placa_unidad = reader.GetString("placa_unidad"),
                fecha_arribo = reader.GetFieldValue<DateTime>("fecha_arribo"),
                hora_ingreso = reader.IsDBNull("hora_ingreso") ? (TimeSpan?)null : reader.GetFieldValue<TimeSpan>("hora_ingreso"),
                hora_salida = reader.IsDBNull("hora_salida") ? (TimeSpan?)null : reader.GetFieldValue<TimeSpan>("hora_salida"),
                observaciones_generales = reader.IsDBNull("observaciones_generales") ? null : reader.GetString("observaciones_generales"),
                recibi_conforme = reader.IsDBNull("recibi_conforme") ? null : reader.GetString("recibi_conforme"),
                respaldo_fotografico = reader.GetBoolean("respaldo_fotografico"),
                creado_en = reader.GetDateTime("creado_en")
            };
            await reader.CloseAsync();

            /* 2. Fotos */
            const string sqlFotos = @"
        SELECT id, tipo_foto, nombre_archivo, ruta_archivo, fecha_hora, subido_por
        FROM fotos_recepcion
        WHERE recepcion_id = @id
        ORDER BY fecha_hora DESC";
            await using var cmdF = new NpgsqlCommand(sqlFotos, con);
            cmdF.Parameters.AddWithValue("id", id);
            await using var readerF = await cmdF.ExecuteReaderAsync();
            var fotos = new List<object>();
            while (await readerF.ReadAsync())
                fotos.Add(new
                {
                    id = readerF.GetInt32("id"),
                    tipo_foto = readerF.GetString("tipo_foto"),
                    nombre_archivo = readerF.GetString("nombre_archivo"),
                    ruta_archivo = readerF.GetString("ruta_archivo"),
                    fecha_hora = readerF.GetDateTime("fecha_hora"),
                    subido_por = readerF.GetString("subido_por")
                });
            await readerF.CloseAsync();

            /* 3. Sellos */
            const string sqlSellos = @"
        SELECT id, sello_numero, mecanismos_cerraduras, tirar_sello, torcer_girar_sello
        FROM inspeccion_sellos
        WHERE recepcion_id = @id";
            await using var cmdS = new NpgsqlCommand(sqlSellos, con);
            cmdS.Parameters.AddWithValue("id", id);
            await using var readerS = await cmdS.ExecuteReaderAsync();
            var sellos = new List<object>();
            while (await readerS.ReadAsync())
                sellos.Add(new
                {
                    id = readerS.GetInt32("id"),
                    sello_numero = readerS.GetString("sello_numero"),
                    mecanismos_cerraduras = readerS.GetString("mecanismos_cerraduras"),
                    tirar_sello = readerS.GetString("tirar_sello"),
                    torcer_girar_sello = readerS.GetString("torcer_girar_sello")
                });
            await readerS.CloseAsync();

            /* 4. Inspección contenedor */
            const string sqlCont = @"
        SELECT id, elemento, estado, observacion
        FROM inspeccion_contenedor
        WHERE recepcion_id = @id";
            await using var cmdC = new NpgsqlCommand(sqlCont, con);
            cmdC.Parameters.AddWithValue("id", id);
            await using var readerC = await cmdC.ExecuteReaderAsync();
            var contenedor = new List<object>();
            while (await readerC.ReadAsync())
                contenedor.Add(new
                {
                    id = readerC.GetInt32("id"),
                    elemento = readerC.GetString("elemento"),
                    estado = readerC.GetString("estado"),
                    observacion = readerC.IsDBNull("observacion") ? null : readerC.GetString("observacion")
                });
            await readerC.CloseAsync();

            /* 5. Respuesta única */
            return Ok(new
            {
                recepcion,
                fotos,
                sellos,
                inspeccionContenedor = contenedor
            });
        }

        [HttpGet("recepciones/todo")]
        public async Task<IActionResult> GetTodo()
        {
            await using var con = new NpgsqlConnection(_conn);
            await con.OpenAsync();

            /* 1. Todas las recepciones */
            const string sqlRecepciones = @"
        SELECT id, codigo, empresa_transporte, conductor_nombre, conductor_ci,
               acompanante_ci, placa_unidad, fecha_arribo, hora_ingreso,
               hora_salida, observaciones_generales, recibi_conforme,
               respaldo_fotografico, creado_en
        FROM recepciones
        ORDER BY creado_en DESC";

            await using var cmdR = new NpgsqlCommand(sqlRecepciones, con);
            await using var readerR = await cmdR.ExecuteReaderAsync();

            var recepciones = new List<object>();
            while (await readerR.ReadAsync())
            {
                recepciones.Add(new
                {
                    id = readerR.GetInt32("id"),
                    codigo = readerR.GetString("codigo"),
                    empresatransporte = readerR.GetString("empresa_transporte"),
                    conductornombre = readerR.GetString("conductor_nombre"),
                    conductorci = readerR.GetString("conductor_ci"),
                    acompananteci = readerR.IsDBNull("acompanante_ci") ? null : readerR.GetString("acompanante_ci"),
                    placaunidad = readerR.GetString("placa_unidad"),
                    fechaarribo = readerR.GetFieldValue<DateTime>("fecha_arribo"),
                    horaingreso = readerR.IsDBNull("hora_ingreso") ? (TimeSpan?)null : readerR.GetFieldValue<TimeSpan>("hora_ingreso"),
                    horasalida = readerR.IsDBNull("hora_salida") ? (TimeSpan?)null : readerR.GetFieldValue<TimeSpan>("hora_salida"),
                    observacionesgenerales = readerR.IsDBNull("observaciones_generales") ? null : readerR.GetString("observaciones_generales"),
                    recibiconforme = readerR.IsDBNull("recibi_conforme") ? null : readerR.GetString("recibi_conforme"),
                    respaldofotografico = readerR.GetBoolean("respaldo_fotografico"),
                    creadoen = readerR.GetDateTime("creado_en")
                });
            }
            await readerR.CloseAsync();

            /* 2. Todas las fotos */
            const string sqlFotos = @"
        SELECT id, recepcion_id, tipo_foto, nombre_archivo,
               ruta_archivo, fecha_hora, subido_por
        FROM fotos_recepcion
        ORDER BY recepcion_id, fecha_hora DESC";
            await using var cmdF = new NpgsqlCommand(sqlFotos, con);
            await using var readerF = await cmdF.ExecuteReaderAsync();
            var fotos = new List<object>();
            while (await readerF.ReadAsync())
            {
                fotos.Add(new
                {
                    id = readerF.GetInt32("id"),
                    recepcion_id = readerF.GetInt32("recepcion_id"),
                    tipo_foto = readerF.GetString("tipo_foto"),
                    nombre_archivo = readerF.GetString("nombre_archivo"),
                    ruta_archivo = readerF.GetString("ruta_archivo"),
                    fecha_hora = readerF.GetDateTime("fecha_hora"),
                    subido_por = readerF.GetString("subido_por")
                });
            }
            await readerF.CloseAsync();

            /* 3. Todos los sellos */
            const string sqlSellos = @"
        SELECT id, recepcion_id, sello_numero, mecanismos_cerraduras,
               tirar_sello, torcer_girar_sello
        FROM inspeccion_sellos
        ORDER BY recepcion_id, sello_numero";
            await using var cmdS = new NpgsqlCommand(sqlSellos, con);
            await using var readerS = await cmdS.ExecuteReaderAsync();
            var sellos = new List<object>();
            while (await readerS.ReadAsync())
            {
                sellos.Add(new
                {
                    id = readerS.GetInt32("id"),
                    recepcion_id = readerS.GetInt32("recepcion_id"),
                    sello_numero = readerS.GetString("sello_numero"),
                    mecanismos_cerraduras = readerS.GetString("mecanismos_cerraduras"),
                    tirar_sello = readerS.GetString("tirar_sello"),
                    torcer_girar_sello = readerS.GetString("torcer_girar_sello")
                });
            }
            await readerS.CloseAsync();

            /* 4. Inspección contenedor */
            const string sqlCont = @"
        SELECT id, recepcion_id, elemento, estado, observacion
        FROM inspeccion_contenedor
        ORDER BY recepcion_id, elemento";
            await using var cmdC = new NpgsqlCommand(sqlCont, con);
            await using var readerC = await cmdC.ExecuteReaderAsync();
            var contenedor = new List<object>();
            while (await readerC.ReadAsync())
            {
                contenedor.Add(new
                {
                    id = readerC.GetInt32("id"),
                    recepcion_id = readerC.GetInt32("recepcion_id"),
                    elemento = readerC.GetString("elemento"),
                    estado = readerC.GetString("estado"),
                    observacion = readerC.IsDBNull("observacion") ? null : readerC.GetString("observacion")
                });
            }
            await readerC.CloseAsync();

            /* 5. Respuesta final */
            return Ok(new
            {
                recepciones,
                fotos,
                sellos,
                inspeccionContenedor = contenedor
            });
        }

        [HttpGet("uploads/{fileName}")]
        public IActionResult VerImagen(string fileName)
        {
            var path = Path.Combine("contenedores", fileName);
            if (!System.IO.File.Exists(path)) return NotFound();
            var stream = System.IO.File.OpenRead(path);
            var ext = Path.GetExtension(fileName).ToLower();
            var mime = ext switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
            return File(stream, mime);
        }

        /* DTOs ---------------------------------------------------------- */
        public record PackingUpdateDto(int CantidadPacked, int cantidadSolicitada);

        public record PackingItemDto(
            string NumeroTransferencia,
            string Articulo,
            int CantidadSolicitada,
            int CantidadPacked,
            string Estado,
            DateTime FechaHoraInicio,
            DateTime? FechaHoraFin,
            string UsuarioRevision);

        #endregion

    }

    public class InspeccionItemDto
    {
        public string Elemento { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observacion { get; set; }
    }

    public class InspeccionSelloDto
    {
        public string Numero { get; set; } = string.Empty;
        public string Mecanismos { get; set; } = string.Empty;
        public string Tirar { get; set; } = string.Empty;
        public string Torcer { get; set; } = string.Empty;
    }

    public class ResponsablesDto
    {
        public string? EntregueConforme { get; set; }
        public string? RecibiConforme { get; set; }
    }


    public class PickingUpdateDto
    {
        [JsonPropertyName("cantidadPicked")]
        public int CantidadPicked { get; set; }

        [JsonPropertyName("cantidadSolicitada")]
        public int CantidadSolicitada { get; set; }

        [JsonPropertyName("usuarioPicking")]
        public string UsuarioPicking { get; set; } = string.Empty;
    }

    public class PickingItemDto
    {
        public string NumeroTransferencia { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public int CantidadSolicitada { get; set; }
        public int CantidadArmada { get; set; }
        public int CantidadPicked { get; set; }
        public string EstadoPicking { get; set; } = "Pendiente";

        public string EstadoGeneral { get; set; } = string.Empty;
    }

   

    public class PackingItemDto
    {
        public string NumeroTransferencia { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public int CantidadSolicitada { get; set; }
        public int CantidadArmada { get; set; }
        public int CantidadPicked { get; set; }
        public int CantidadPacked { get; set; }
        public string EstadoPacking { get; set; } = "Pendiente";
    }

    public class PackingUpdateDto
    {
        public int CantidadPacked { get; set; }
    }

    #region DTOs
    public class AsignarArmadoRequest
    {
        public string Articulo { get; set; }
        public string Usuario { get; set; }
        public int Cantidad { get; set; }
    }

    public class EstadoArmadoRequest
    {
        public string Estado { get; set; }
        public int CantidadArmada { get; set; }
    }

    public class EstadoRevisionRequest
    {
        public string Estado { get; set; }
        public string Usuario { get; set; }
        public string Observaciones { get; set; }
    }

    public class UsuarioBodegaImpor1Dto
    {
        public int Id { get; set; }
        public string? Cedula { get; set; }
        public string? Nombre { get; set; }
        public string Rol { get; set; } = string.Empty;
        public string? Agencia { get; set; }
        public string? Cliente { get; set; }
        public int? IdAgencia { get; set; }
        public bool Activo { get; set; }
        public int IntentosFallidos { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? UltimoAcceso { get; set; }
    }
    public class AsignarArmadoresTransferenciaDto
    {
        public int Numero { get; set; }
        public List<string> Usuarios { get; set; } = new();
        public string UsuarioQueAsigna { get; set; } = string.Empty;
    }
    #endregion

    public class TransferenciaEstadoGeneralDto
    {
        public string NumeroTransferencia { get; set; } = string.Empty;
        public string EstadoGeneral { get; set; } = string.Empty;
        public string? UsuarioUltimaActualizacion { get; set; }
        public DateTime? FechaHoraUltimaActualizacion { get; set; }
    }

    public class UpsertEstadoGeneralDto
    {
        public string NumeroTransferencia { get; set; } = string.Empty;
        public string EstadoGeneral { get; set; } = string.Empty;
        public string UsuarioUltimaActualizacion { get; set; } = string.Empty;
    }

    #region DTOs Recepción Contenedor
    public class FotoUploadDto
    {
        public IFormFile File { get; set; } = null!;
        public string TipoFoto { get; set; } = string.Empty;
        public string? SubidoPor { get; set; }
    }

    public class RecepcionInsertDto
    {
        public string? EmpresaTransporte { get; set; }
        public string? ConductorNombre { get; set; }
        public string? ConductorCI { get; set; }
        public string? AcompananteNombre { get; set; }
        public string? AcompananteCI { get; set; }
        public string? PlacaUnidad { get; set; }
        public DateTime FechaArribo { get; set; }
        public TimeSpan? HoraIngreso { get; set; }
        public TimeSpan? HoraSalida { get; set; }
        public string? ObservacionesGenerales { get; set; }
        public string? EntregueConforme { get; set; }
        public string? RecibiConforme { get; set; }
        public bool RespaldoFotografico { get; set; }
    }

    public class RecepcionDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string? EmpresaTransporte { get; set; }
        public string? ConductorNombre { get; set; }
        public string? ConductorCI { get; set; }
        public string? AcompananteNombre { get; set; }
        public string? AcompananteCI { get; set; }
        public string? PlacaUnidad { get; set; }
        public DateTime FechaArribo { get; set; }
        public TimeSpan? HoraIngreso { get; set; }
        public TimeSpan? HoraSalida { get; set; }
        public string? ObservacionesGenerales { get; set; }
        public string? EntregueConforme { get; set; }
        public string? RecibiConforme { get; set; }
        public bool RespaldoFotografico { get; set; }
        public DateTime CreadoEn { get; set; }
    }
    #endregion
}