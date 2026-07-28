using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Npgsql;
using NpgsqlTypes;
using OfficeOpenXml;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DotnetApiPostgres.Api.Controllers
{
    /// <summary>
    /// Gestión de usuarios del módulo de inventario:
    ///  - personas_inventario  : catálogo de personas reales (SOLO base inventario)
    ///  - campana_usuarios     : asignación persona ↔ slot ↔ campaña ↔ agencia (SOLO base inventario)
    ///  - slots de login       : usuarios genéricos (base importaciones, lectura + bloqueo dual)
    /// Requiere en appsettings.json: "PostgresInventario" y "PostgresImportaciones".
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class UsuariosInventarioController : ControllerBase
    {
        private readonly string _connInventario;
        private readonly string _connImportaciones;

        public UsuariosInventarioController(IConfiguration configuration)
        {
            _connInventario = configuration.GetConnectionString("PostgresInventario")
                ?? throw new InvalidOperationException("Falta 'PostgresInventario' en ConnectionStrings");
            _connImportaciones = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta 'PostgresImportaciones' en ConnectionStrings");
        }

        // ═══════════════════════════════════════════════════════════════
        // PERSONAS REALES (solo base inventario)
        // ═══════════════════════════════════════════════════════════════

        [HttpGet("personas")]
        public async Task<IActionResult> GetPersonas([FromQuery] bool? soloActivas = null)
        {
            var personas = new List<object>();
            string sql = @"
                SELECT id, nombre_completo, cedula, telefono, email, especialidad,
                       estado, observaciones, fecha_creacion
                FROM personas_inventario";
            if (soloActivas == true) sql += " WHERE estado = TRUE";
            sql += " ORDER BY nombre_completo";

            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    personas.Add(new
                    {
                        id = reader.GetInt32(reader.GetOrdinal("id")),
                        nombre_completo = reader.GetString(reader.GetOrdinal("nombre_completo")),
                        cedula = reader.IsDBNull(reader.GetOrdinal("cedula")) ? null : reader.GetString(reader.GetOrdinal("cedula")),
                        telefono = reader.IsDBNull(reader.GetOrdinal("telefono")) ? null : reader.GetString(reader.GetOrdinal("telefono")),
                        email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                        especialidad = reader.IsDBNull(reader.GetOrdinal("especialidad")) ? null : reader.GetString(reader.GetOrdinal("especialidad")),
                        estado = reader.GetBoolean(reader.GetOrdinal("estado")),
                        observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                        fecha_creacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion"))
                    });
                }
                return Ok(new { total = personas.Count, personas });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener personas: {ex.Message}");
            }
        }

        [HttpPost("personas")]
        public async Task<IActionResult> CrearPersona([FromBody] PersonaDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.NombreCompleto))
                return BadRequest("El nombre completo es obligatorio.");

            const string sql = @"
                INSERT INTO personas_inventario (nombre_completo, cedula, telefono, email, especialidad, observaciones)
                VALUES (@nombre, @cedula, @telefono, @email, @especialidad, @obs)
                RETURNING id;";
            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("nombre", dto.NombreCompleto.Trim());
                cmd.Parameters.AddWithValue("cedula", (object?)NullIfEmpty(dto.Cedula) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("telefono", (object?)NullIfEmpty(dto.Telefono) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("email", (object?)NullIfEmpty(dto.Email) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("especialidad", (object?)NullIfEmpty(dto.Especialidad) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("obs", (object?)NullIfEmpty(dto.Observaciones) ?? DBNull.Value);
                var id = (int)await cmd.ExecuteScalarAsync();
                return Ok(new { mensaje = "Persona creada", persona_id = id });
            }
            catch (NpgsqlException ex) when (ex.SqlState == "23505")
            {
                return BadRequest("Ya existe una persona con esa cédula.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al crear persona: {ex.Message}");
            }
        }

        [HttpPut("personas/{id}")]
        public async Task<IActionResult> ActualizarPersona(int id, [FromBody] PersonaDto dto)
        {
            const string sql = @"
                UPDATE personas_inventario SET
                    nombre_completo = @nombre,
                    cedula = @cedula,
                    telefono = @telefono,
                    email = @email,
                    especialidad = @especialidad,
                    observaciones = @obs,
                    fecha_actualizacion = NOW()
                WHERE id = @id";
            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", id);
                cmd.Parameters.AddWithValue("nombre", dto.NombreCompleto.Trim());
                cmd.Parameters.AddWithValue("cedula", (object?)NullIfEmpty(dto.Cedula) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("telefono", (object?)NullIfEmpty(dto.Telefono) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("email", (object?)NullIfEmpty(dto.Email) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("especialidad", (object?)NullIfEmpty(dto.Especialidad) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("obs", (object?)NullIfEmpty(dto.Observaciones) ?? DBNull.Value);
                int rows = await cmd.ExecuteNonQueryAsync();
                return rows > 0 ? Ok(new { mensaje = "Persona actualizada" }) : NotFound("Persona no encontrada");
            }
            catch (NpgsqlException ex) when (ex.SqlState == "23505")
            {
                return BadRequest("Ya existe otra persona con esa cédula.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar persona: {ex.Message}");
            }
        }

        /// <summary>Activa/desactiva una persona en el catálogo (no toca importaciones).</summary>
        [HttpPut("personas/{id}/estado")]
        public async Task<IActionResult> CambiarEstadoPersona(int id, [FromQuery] bool activo)
        {
            const string sql = @"
                UPDATE personas_inventario
                SET estado = @activo, fecha_actualizacion = NOW()
                WHERE id = @id";
            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", id);
                cmd.Parameters.AddWithValue("activo", activo);
                int rows = await cmd.ExecuteNonQueryAsync();
                return rows > 0
                    ? Ok(new { mensaje = activo ? "Persona activada" : "Persona desactivada" })
                    : NotFound("Persona no encontrada");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al cambiar estado: {ex.Message}");
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // SLOTS DE LOGIN (usuarios genéricos en base importaciones)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista los usuarios de login de la base importaciones.
        /// prefijo (opcional): filtra por nombre_usuario LIKE 'prefijo%' (ej: userinv).
        /// </summary>
        [HttpGet("slots")]
        public async Task<IActionResult> GetSlots([FromQuery] string? prefijo = "userinv")
        {
            var slots = new List<object>();
            string sql = @"
                SELECT id, nombre_usuario, correo, activo, ultimo_acceso
                FROM usuarios";
            if (!string.IsNullOrWhiteSpace(prefijo))
                sql += " WHERE nombre_usuario ILIKE @prefijo";
            sql += " ORDER BY nombre_usuario";

            try
            {
                await using var conn = new NpgsqlConnection(_connImportaciones);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                if (!string.IsNullOrWhiteSpace(prefijo))
                    cmd.Parameters.AddWithValue("prefijo", prefijo + "%");
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    slots.Add(new
                    {
                        idimport = reader.GetInt32(reader.GetOrdinal("id")),
                        nombre_usuario = reader.GetString(reader.GetOrdinal("nombre_usuario")),
                        correo = reader.IsDBNull(reader.GetOrdinal("correo")) ? null : reader.GetString(reader.GetOrdinal("correo")),
                        activo = reader.GetBoolean(reader.GetOrdinal("activo")),
                        ultimo_acceso = reader.IsDBNull(reader.GetOrdinal("ultimo_acceso"))
                            ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultimo_acceso"))
                    });
                }
                return Ok(new { total = slots.Count, slots });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener slots de login: {ex.Message}");
            }
        }

        /// <summary>
        /// Bloquea/desbloquea el login de un slot en AMBAS bases,
        /// con compensación si falla el segundo paso.
        /// </summary>
        [HttpPut("slots/{idimport}/estado")]
        public async Task<IActionResult> CambiarEstadoSlot(int idimport, [FromQuery] bool activo)
        {
            bool? estadoAnteriorImp = null;
            try
            {
                // 1. Importaciones (fuente de verdad del login)
                await using (var connImp = new NpgsqlConnection(_connImportaciones))
                {
                    await connImp.OpenAsync();
                    await using var read = new NpgsqlCommand(
                        "SELECT activo FROM usuarios WHERE id = @id", connImp);
                    read.Parameters.AddWithValue("id", idimport);
                    var r = await read.ExecuteScalarAsync();
                    if (r == null) return NotFound("El slot no existe en importaciones.");
                    estadoAnteriorImp = (bool)r;

                    await using var upd = new NpgsqlCommand(
                        "UPDATE usuarios SET activo = @activo, intentos_fallidos = 0 WHERE id = @id", connImp);
                    upd.Parameters.AddWithValue("activo", activo);
                    upd.Parameters.AddWithValue("id", idimport);
                    await upd.ExecuteNonQueryAsync();
                }

                // 2. Inventario: reflejar en las asignaciones vigentes de la campaña activa
                await using (var connInv = new NpgsqlConnection(_connInventario))
                {
                    await connInv.OpenAsync();
                    await using var upd = new NpgsqlCommand(@"
                        UPDATE campana_usuarios cu SET estado = @activo
                        FROM campanas_inventario c
                        WHERE cu.campana_id = c.id
                          AND LOWER(c.estado) = 'activa'
                          AND cu.idimport = @idimport
                          AND cu.fecha_baja IS NULL", connInv);
                    upd.Parameters.AddWithValue("activo", activo);
                    upd.Parameters.AddWithValue("idimport", idimport);
                    await upd.ExecuteNonQueryAsync();
                }

                return Ok(new
                {
                    mensaje = activo ? "Login habilitado" : "Login bloqueado",
                    idimport,
                    activo
                });
            }
            catch (Exception ex)
            {
                // Compensación: revertir importaciones si inventario falló
                if (estadoAnteriorImp.HasValue)
                {
                    try
                    {
                        await using var connImp = new NpgsqlConnection(_connImportaciones);
                        await connImp.OpenAsync();
                        await using var rb = new NpgsqlCommand(
                            "UPDATE usuarios SET activo = @a WHERE id = @id", connImp);
                        rb.Parameters.AddWithValue("a", estadoAnteriorImp.Value);
                        rb.Parameters.AddWithValue("id", idimport);
                        await rb.ExecuteNonQueryAsync();
                    }
                    catch { /* loguear: requiere intervención manual */ }
                }
                return StatusCode(500, $"Error al cambiar estado del slot: {ex.Message}");
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // ASIGNACIONES persona ↔ slot ↔ campaña ↔ agencia
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Asignaciones de una campaña+agencia. incluirHistorial=true trae también las dadas de baja.
        /// </summary>
        [HttpGet("asignaciones")]
        public async Task<IActionResult> GetAsignaciones(
            [FromQuery] int campanaId,
            [FromQuery] int agenciaId,
            [FromQuery] bool incluirHistorial = false)
        {
            if (campanaId <= 0 || agenciaId <= 0)
                return BadRequest("campanaId y agenciaId son obligatorios.");

            var lista = new List<object>();
            string sql = @"
                SELECT cu.id, cu.campana_id, cu.agencia_id, cu.idimport, cu.rol,
                       cu.estado, cu.fecha_asignacion, cu.fecha_baja,
                       cu.usuario_asigno, cu.observaciones,
                       p.id AS persona_id, p.nombre_completo, p.cedula
                FROM campana_usuarios cu
                JOIN personas_inventario p ON p.id = cu.persona_id
                WHERE cu.campana_id = @campana AND cu.agencia_id = @agencia";
            if (!incluirHistorial) sql += " AND cu.fecha_baja IS NULL";
            sql += " ORDER BY cu.idimport, cu.fecha_asignacion DESC";

            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("campana", campanaId);
                cmd.Parameters.AddWithValue("agencia", agenciaId);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    lista.Add(new
                    {
                        id = reader.GetInt32(reader.GetOrdinal("id")),
                        campana_id = reader.GetInt32(reader.GetOrdinal("campana_id")),
                        agencia_id = reader.GetInt32(reader.GetOrdinal("agencia_id")),
                        idimport = reader.GetInt32(reader.GetOrdinal("idimport")),
                        rol = reader.IsDBNull(reader.GetOrdinal("rol")) ? null : reader.GetString(reader.GetOrdinal("rol")),
                        estado = reader.GetBoolean(reader.GetOrdinal("estado")),
                        fecha_asignacion = reader.GetDateTime(reader.GetOrdinal("fecha_asignacion")),
                        fecha_baja = reader.IsDBNull(reader.GetOrdinal("fecha_baja"))
                            ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_baja")),
                        usuario_asigno = reader.IsDBNull(reader.GetOrdinal("usuario_asigno")) ? null : reader.GetString(reader.GetOrdinal("usuario_asigno")),
                        observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                        persona_id = reader.GetInt32(reader.GetOrdinal("persona_id")),
                        nombre_completo = reader.GetString(reader.GetOrdinal("nombre_completo")),
                        cedula = reader.IsDBNull(reader.GetOrdinal("cedula")) ? null : reader.GetString(reader.GetOrdinal("cedula"))
                    });
                }
                return Ok(new { campana_id = campanaId, agencia_id = agenciaId, total = lista.Count, asignaciones = lista });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener asignaciones: {ex.Message}");
            }
        }

        /// <summary>
        /// Asigna una persona a un slot en campaña+agencia.
        /// Si el slot ya tenía persona vigente en esa bodega, la da de baja y la reemplaza (auditado).
        /// </summary>
        [HttpPost("asignaciones")]
        public async Task<IActionResult> AsignarACampanaBodega([FromBody] AsignacionDto dto)
        {
            if (dto.CampanaId <= 0 || dto.AgenciaId <= 0 || dto.PersonaId <= 0 || dto.Idimport <= 0)
                return BadRequest("campanaId, agenciaId, personaId e idimport son obligatorios.");

            // Verificación de solo lectura contra importaciones: el slot debe existir y estar activo
            await using (var connImp = new NpgsqlConnection(_connImportaciones))
            {
                await connImp.OpenAsync();
                await using var check = new NpgsqlCommand(
                    "SELECT activo FROM usuarios WHERE id = @idimport", connImp);
                check.Parameters.AddWithValue("idimport", dto.Idimport);
                var activo = await check.ExecuteScalarAsync();
                if (activo == null)
                    return BadRequest($"El slot de login {dto.Idimport} no existe en importaciones.");
                if (!(bool)activo)
                    return BadRequest($"El slot de login {dto.Idimport} está bloqueado en importaciones.");
            }

            await using var conn = new NpgsqlConnection(_connInventario);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();
            try
            {
                // 1. Baja de la asignación vigente de ese slot en esa bodega (si existe)
                string? nombreAnterior = null;
                await using (var baja = new NpgsqlCommand(@"
                    UPDATE campana_usuarios cu SET fecha_baja = NOW(), estado = FALSE
                    FROM personas_inventario p
                    WHERE p.id = cu.persona_id
                      AND cu.campana_id = @campana
                      AND cu.agencia_id = @agencia
                      AND cu.idimport   = @idimport
                      AND cu.fecha_baja IS NULL
                    RETURNING p.nombre_completo", conn, tx))
                {
                    baja.Parameters.AddWithValue("campana", dto.CampanaId);
                    baja.Parameters.AddWithValue("agencia", dto.AgenciaId);
                    baja.Parameters.AddWithValue("idimport", dto.Idimport);
                    nombreAnterior = await baja.ExecuteScalarAsync() as string;
                }

                // 2. Nueva asignación vigente
                int asignacionId;
                await using (var insert = new NpgsqlCommand(@"
                    INSERT INTO campana_usuarios
                        (campana_id, agencia_id, persona_id, idimport, rol, usuario_asigno, observaciones)
                    VALUES (@campana, @agencia, @persona, @idimport, @rol, @asigno, @obs)
                    RETURNING id", conn, tx))
                {
                    insert.Parameters.AddWithValue("campana", dto.CampanaId);
                    insert.Parameters.AddWithValue("agencia", dto.AgenciaId);
                    insert.Parameters.AddWithValue("persona", dto.PersonaId);
                    insert.Parameters.AddWithValue("idimport", dto.Idimport);
                    insert.Parameters.AddWithValue("rol", dto.Rol ?? "digitador");
                    insert.Parameters.AddWithValue("asigno", (object?)NullIfEmpty(dto.UsuarioAsigno) ?? DBNull.Value);
                    insert.Parameters.AddWithValue("obs", (object?)NullIfEmpty(dto.Observaciones) ?? DBNull.Value);
                    asignacionId = (int)await insert.ExecuteScalarAsync();
                }

                await tx.CommitAsync();
                return Ok(new
                {
                    mensaje = nombreAnterior == null
                        ? "Asignación creada"
                        : $"Slot reasignado (antes: {nombreAnterior})",
                    asignacion_id = asignacionId,
                    reemplazo = nombreAnterior != null
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, $"Error al asignar: {ex.Message}");
            }
        }

        /// <summary>Da de baja una asignación vigente (deja el slot libre en esa campaña+bodega).</summary>
        [HttpPut("asignaciones/{id}/baja")]
        public async Task<IActionResult> DarDeBajaAsignacion(int id)
        {
            const string sql = @"
                UPDATE campana_usuarios
                SET fecha_baja = NOW(), estado = FALSE
                WHERE id = @id AND fecha_baja IS NULL";
            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("id", id);
                int rows = await cmd.ExecuteNonQueryAsync();
                return rows > 0
                    ? Ok(new { mensaje = "Asignación dada de baja", asignacion_id = id })
                    : NotFound("La asignación no existe o ya estaba dada de baja.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al dar de baja: {ex.Message}");
            }
        }

        /// <summary>Para la app móvil: identidad de un slot en campaña+bodega.</summary>
        [HttpGet("quien-soy")]
        public async Task<IActionResult> QuienSoy(
            [FromQuery] int idimport, [FromQuery] int campanaId, [FromQuery] int agenciaId)
        {
            const string sql = @"
                SELECT p.id, p.nombre_completo, cu.rol
                FROM campana_usuarios cu
                JOIN personas_inventario p ON p.id = cu.persona_id
                WHERE cu.idimport = @idimport
                  AND cu.campana_id = @campana
                  AND cu.agencia_id = @agencia
                  AND cu.fecha_baja IS NULL
                  AND cu.estado = TRUE
                LIMIT 1";
            try
            {
                await using var conn = new NpgsqlConnection(_connInventario);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("idimport", idimport);
                cmd.Parameters.AddWithValue("campana", campanaId);
                cmd.Parameters.AddWithValue("agencia", agenciaId);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        asignado = true,
                        persona_id = reader.GetInt32(0),
                        nombre_completo = reader.GetString(1),
                        rol = reader.IsDBNull(2) ? null : reader.GetString(2)
                    });
                }
                return Ok(new
                {
                    asignado = false,
                    mensaje = "Este usuario de login no tiene persona asignada en esta bodega/campaña."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error en quien-soy: {ex.Message}");
            }
        }

        private static string? NullIfEmpty(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        public class PersonaDto
        {
            public string NombreCompleto { get; set; }
            public string? Cedula { get; set; }
            public string? Telefono { get; set; }
            public string? Email { get; set; }
            public string? Especialidad { get; set; }
            public string? Observaciones { get; set; }
        }

        public class AsignacionDto
        {
            public int CampanaId { get; set; }
            public int AgenciaId { get; set; }
            public int PersonaId { get; set; }
            public int Idimport { get; set; }
            public string? Rol { get; set; }
            public string? UsuarioAsigno { get; set; }
            public string? Observaciones { get; set; }
        }
    }
}