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
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventarioController : ControllerBase
    {


        private readonly ILogger<InventarioController> _logger;
        private readonly string _connectionString;
        private readonly string _oracleConnectionString;
        private readonly IMemoryCache _cache;   // ← NUEVO
        private readonly DotnetApiPostgres.Api.RealTime.SseConteoHub _sseHub;

        public InventarioController(
            ILogger<InventarioController> logger,
            IConfiguration configuration,
            IMemoryCache cache)                  // ← NUEVO
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache)); // ← NUEVO

            _connectionString = configuration.GetConnectionString("PostgresInventario")
                ?? throw new InvalidOperationException(
                    "Falta 'PostgresInventario' en ConnectionStrings del appsettings.json");

            _oracleConnectionString = configuration.GetConnectionString("OraclePedidos")
                ?? throw new InvalidOperationException(
                    "Falta 'OracleInventario' en ConnectionStrings del appsettings.json");
        }

        private OracleConnection CreateOracleConnection() =>
            new OracleConnection(_oracleConnectionString);

        // Endpoint para obtener todos los equipos con información detallada de agencia y usuario
        [HttpGet("equipos")]
        public async Task<IActionResult> GetEquipos()
        {
            var equipos = new List<object>();

            string sql = @"
                SELECT 
                    ec.codigo_equipo, 
                    ec.tipo_equipo, 
                    ec.marca, 
                    ec.modelo, 
                    ec.numero_serie, 
                    ec.sistema_operativo, 
                    ec.version_app,
                    a.nombre AS nombre_agencia,
                    u.username AS nombre_usuario,
                    ec.fecha_ultima_sincronizacion,
                    ec.estado,
                    ec.observaciones,
                    ec.fecha_asignacion
                FROM 
                    equipos_conteo ec
                LEFT JOIN 
                    agencias a ON ec.agencia_id = a.codigo_agencia
                LEFT JOIN 
                    usuarios u ON ec.usuario_asignado_id = u.id_serial";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                equipos.Add(new
                                {
                                    codigo_equipo = reader["codigo_equipo"],
                                    tipo_equipo = reader["tipo_equipo"],
                                    marca = reader["marca"],
                                    modelo = reader["modelo"],
                                    numero_serie = reader["numero_serie"],
                                    sistema_operativo = reader["sistema_operativo"],
                                    version_app = reader["version_app"],
                                    nombre_agencia = reader["nombre_agencia"],
                                    nombre_usuario = reader["nombre_usuario"],
                                    fecha_ultima_sincronizacion = reader["fecha_ultima_sincronizacion"],
                                    estado = reader["estado"],
                                    observaciones = reader["observaciones"],
                                    fecha_asignacion = reader["fecha_asignacion"]
                                });
                            }
                        }
                    }
                }
                return Ok(equipos);
            }
            catch (Exception ex)
            {
                // Manejo de errores, por ejemplo, loguear la excepción
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        // Endpoint para obtener todos los registros de sincronización
        [HttpGet("sincronizaciones")]
        public async Task<IActionResult> GetSincronizaciones()
        {
            var sincronizaciones = new List<object>();
            string sql = "SELECT * FROM sincronizacion";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                sincronizaciones.Add(new
                                {
                                    id = reader["id_serial"],
                                    equipo_id = reader["equipo_id"],
                                    usuario_id = reader["usuario_id"],
                                    tipo_operacion = reader["tipo_operacion"],
                                    tabla_afectada = reader["tabla_afectada"],
                                    registros_procesados = reader["registros_procesados"],
                                    registros_exitosos = reader["registros_exitosos"],
                                    registros_con_error = reader["registros_con_error"],
                                    estado = reader["estado"],
                                    mensaje_error = reader["mensaje_error"],
                                    fecha_inicio = reader["fecha_inicio_timestamp"],
                                    fecha_fin = reader["fecha_fin_timestamp"]
                                });
                            }
                        }
                    }
                }
                return Ok(sincronizaciones);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        // Endpoint para registrar un nuevo equipo
        [HttpPost("registrar-equipo")]
        public async Task<IActionResult> RegistrarEquipo([FromBody] EquiposConteoDto equipoDto)
        {
            string insertSql = @"
                INSERT INTO equipos_conteo (codigo_equipo, tipo_equipo, marca, modelo, numero_serie, sistema_operativo, version_app, agencia_id, usuario_asignado_id, fecha_ultima_sincronizacion, estado, observaciones, fecha_asignacion)
                VALUES (@codigo_equipo, @tipo_equipo, @marca, @modelo, @numero_serie, @sistema_operativo, @version_app, @agencia_id, @usuario_asignado_id, @fecha_ultima_sincronizacion, @estado, @observaciones, @fecha_asignacion)";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(insertSql, connection))
                    {
                        command.Parameters.AddWithValue("codigo_equipo", equipoDto.CodigoEquipo);
                        command.Parameters.AddWithValue("tipo_equipo", equipoDto.TipoEquipo);
                        command.Parameters.AddWithValue("marca", equipoDto.Marca);
                        command.Parameters.AddWithValue("modelo", equipoDto.Modelo);
                        command.Parameters.AddWithValue("numero_serie", equipoDto.NumeroSerie);
                        command.Parameters.AddWithValue("sistema_operativo", equipoDto.SistemaOperativo);
                        command.Parameters.AddWithValue("version_app", equipoDto.VersionApp);
                        command.Parameters.AddWithValue("agencia_id", equipoDto.AgenciaId);
                        command.Parameters.AddWithValue("usuario_asignado_id", equipoDto.UsuarioAsignadoId);
                        command.Parameters.AddWithValue("fecha_ultima_sincronizacion", equipoDto.FechaUltimaSincronizacion);
                        command.Parameters.AddWithValue("estado", equipoDto.Estado);
                        command.Parameters.AddWithValue("observaciones", equipoDto.Observaciones);
                        command.Parameters.AddWithValue("fecha_asignacion", equipoDto.FechaAsignacion);

                        await command.ExecuteNonQueryAsync();
                    }
                }
                return Ok("Equipo registrado correctamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al registrar equipo: {ex.Message}");
            }
        }

        // Endpoint para registrar un evento de sincronización
        [HttpPost("registrar-sincronizacion")]
        public async Task<IActionResult> RegistrarSincronizacion([FromBody] SincronizacionDto sincronizacionDto)
        {
            string insertSql = @"
                INSERT INTO sincronizacion (equipo_id, usuario_id, tipo_operacion, tabla_afectada, registros_procesados, registros_exitosos, registros_con_error, estado, mensaje_error, fecha_inicio_timestamp, fecha_fin_timestamp)
                VALUES (@equipo_id, @usuario_id, @tipo_operacion, @tabla_afectada, @registros_procesados, @registros_exitosos, @registros_con_error, @estado, @mensaje_error, @fecha_inicio, @fecha_fin)";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(insertSql, connection))
                    {
                        command.Parameters.AddWithValue("equipo_id", sincronizacionDto.EquipoId);
                        command.Parameters.AddWithValue("usuario_id", sincronizacionDto.UsuarioId);
                        command.Parameters.AddWithValue("tipo_operacion", sincronizacionDto.TipoOperacion);
                        command.Parameters.AddWithValue("tabla_afectada", sincronizacionDto.TablaAfectada);
                        command.Parameters.AddWithValue("registros_procesados", sincronizacionDto.RegistrosProcesados);
                        command.Parameters.AddWithValue("registros_exitosos", sincronizacionDto.RegistrosExitosos);
                        command.Parameters.AddWithValue("registros_con_error", sincronizacionDto.RegistrosConError);
                        command.Parameters.AddWithValue("estado", sincronizacionDto.Estado);
                        command.Parameters.AddWithValue("mensaje_error", (object)sincronizacionDto.MensajeError ?? DBNull.Value); // Manejar valores nulos
                        command.Parameters.AddWithValue("fecha_inicio", sincronizacionDto.FechaInicio);
                        command.Parameters.AddWithValue("fecha_fin", sincronizacionDto.FechaFin);

                        await command.ExecuteNonQueryAsync();
                    }
                }
                return Ok("Sincronización registrada correctamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al registrar sincronización: {ex.Message}");
            }
        }

        [HttpGet("agencia")]
        public async Task<IActionResult> GetAgencias()
        {
            var agencias = new List<object>();
            string sql = "SELECT * FROM agencias ORDER BY codigo_agencia";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                agencias.Add(new
                                {
                                    idSerial = reader["id"],
                                    idAgencia = reader["idagencia"],
                                    codigoAgencia = reader["codigo_agencia"],
                                    nombre = reader["nombre"],
                                    direccion = reader["direccion"],
                                    ciudad = reader["ciudad"],
                                    provincia = reader["provincia"],
                                    telefono = reader["telefono"],
                                    email = reader["email"],
                                    gerente = reader["gerente"],
                                    estado = reader["estado"],
                                    fechaCreacion = reader["fecha_creacion"],
                                    fechaActualizacion = reader["fecha_actualizacion"]
                                });
                            }
                        }
                    }
                }
                return Ok(agencias);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        // Endpoint para obtener una agencia por su código
        [HttpGet("agencia/{codigo}")]
        public async Task<IActionResult> GetAgenciaByCodigo(string codigo)
        {
            string sql = "SELECT * FROM agencias WHERE codigo_agencia = @codigo";
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("codigo", codigo);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var agencia = new
                                {
                                    idSerial = reader["id_serial"],
                                    codigoAgencia = reader["codigo_agencia"],
                                    nombre = reader["nombre"],
                                    direccion = reader["direccion"],
                                    ciudad = reader["ciudad"],
                                    provincia = reader["provincia"],
                                    telefono = reader["telefono"],
                                    email = reader["email"],
                                    gerente = reader["gerente"],
                                    estado = reader["estado"],
                                    fechaCreacion = reader["fecha_creacion"],
                                    fechaActualizacion = reader["fecha_actualizacion"]
                                };
                                return Ok(agencia);
                            }
                            return NotFound("Agencia no encontrada");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        // Endpoint para crear una nueva agencia
        [HttpPost("agencia")]
        public async Task<IActionResult> CreateAgencia([FromBody] AgenciaDto agenciaDto)
        {
            string insertSql = @"
                INSERT INTO agencias (codigo_agencia, nombre, direccion, ciudad, provincia, telefono, email, gerente, estado, fecha_creacion, fecha_actualizacion)
                VALUES (@codigo_agencia, @nombre, @direccion, @ciudad, @provincia, @telefono, @email, @gerente, @estado, @fecha_creacion, @fecha_actualizacion)";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(insertSql, connection))
                    {
                        command.Parameters.AddWithValue("codigo_agencia", agenciaDto.CodigoAgencia);
                        command.Parameters.AddWithValue("nombre", agenciaDto.Nombre);
                        command.Parameters.AddWithValue("direccion", (object)agenciaDto.Direccion ?? DBNull.Value);
                        command.Parameters.AddWithValue("ciudad", (object)agenciaDto.Ciudad ?? DBNull.Value);
                        command.Parameters.AddWithValue("provincia", (object)agenciaDto.Provincia ?? DBNull.Value);
                        command.Parameters.AddWithValue("telefono", (object)agenciaDto.Telefono ?? DBNull.Value);
                        command.Parameters.AddWithValue("email", (object)agenciaDto.Email ?? DBNull.Value);
                        command.Parameters.AddWithValue("gerente", (object)agenciaDto.Gerente ?? DBNull.Value);
                        command.Parameters.AddWithValue("estado", agenciaDto.Estado);
                        command.Parameters.AddWithValue("fecha_creacion", DateTime.Now);
                        command.Parameters.AddWithValue("fecha_actualizacion", DateTime.Now);

                        await command.ExecuteNonQueryAsync();
                    }
                }
                return CreatedAtAction(nameof(GetAgenciaByCodigo), new { codigo = agenciaDto.CodigoAgencia }, agenciaDto);
            }
            catch (NpgsqlException ex)
            {
                if (ex.SqlState == "23505") // Código de error para violación de unique constraint
                {
                    return BadRequest("Error: Ya existe una agencia con el mismo código.");
                }
                return StatusCode(500, $"Error al crear la agencia: {ex.Message}");
            }
        }

        // Endpoint para actualizar una agencia por su código
        [HttpPut("agencia/{codigo}")]
        public async Task<IActionResult> UpdateAgencia(string codigo, [FromBody] AgenciaDto agenciaDto)
        {
            string updateSql = @"
                UPDATE agencias SET 
                    nombre = @nombre,
                    direccion = @direccion,
                    ciudad = @ciudad,
                    provincia = @provincia,
                    telefono = @telefono,
                    email = @email,
                    gerente = @gerente,
                    estado = @estado,
                    fecha_actualizacion = @fecha_actualizacion
                WHERE codigo_agencia = @codigo";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(updateSql, connection))
                    {
                        command.Parameters.AddWithValue("codigo", codigo);
                        command.Parameters.AddWithValue("nombre", agenciaDto.Nombre);
                        command.Parameters.AddWithValue("direccion", (object)agenciaDto.Direccion ?? DBNull.Value);
                        command.Parameters.AddWithValue("ciudad", (object)agenciaDto.Ciudad ?? DBNull.Value);
                        command.Parameters.AddWithValue("provincia", (object)agenciaDto.Provincia ?? DBNull.Value);
                        command.Parameters.AddWithValue("telefono", (object)agenciaDto.Telefono ?? DBNull.Value);
                        command.Parameters.AddWithValue("email", (object)agenciaDto.Email ?? DBNull.Value);
                        command.Parameters.AddWithValue("gerente", (object)agenciaDto.Gerente ?? DBNull.Value);
                        command.Parameters.AddWithValue("estado", agenciaDto.Estado);
                        command.Parameters.AddWithValue("fecha_actualizacion", DateTime.Now);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok("Agencia actualizada correctamente");
                        }
                        return NotFound("Agencia no encontrada");
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar la agencia: {ex.Message}");
            }
        }

        // Endpoint para eliminar una agencia por su código
        [HttpDelete("agencia/{codigo}")]
        public async Task<IActionResult> DeleteAgencia(string codigo)
        {
            string deleteSql = "DELETE FROM agencias WHERE codigo_agencia = @codigo";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(deleteSql, connection))
                    {
                        command.Parameters.AddWithValue("codigo", codigo);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok("Agencia eliminada correctamente");
                        }
                        return NotFound("Agencia no encontrada");
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar la agencia: {ex.Message}");
            }
        }

        // Endpoint para obtener todas las campañas de inventario
        [HttpGet("campanas")]
        public async Task<IActionResult> GetCampanas()
        {
            var campanas = new List<object>();
            string sql = "SELECT * FROM campanas_inventario ORDER BY id DESC";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                campanas.Add(new
                                {
                                    id = reader["id"],
                                    nombre = reader["nombre"],
                                    descripcion = reader["descripcion"],
                                    fecha_inicio = reader["fecha_inicio"],
                                    fecha_fin = reader["fecha_fin"],
                                    estado = reader["estado"],
                                    tipo_inventario = reader["tipo_inventario"],
                                    agencias_incluidas = reader["agencias_incluidas"],
                                    categorias_incluidas = reader["categorias_incluidas"],
                                    observaciones = reader["observaciones"],
                                    usuario_creacion = reader["usuario_creacion"],
                                    fecha_creacion = reader["fecha_creacion"],
                                    fecha_actualizacion = reader["fecha_actualizacion"]
                                });
                            }
                        }
                    }
                }
                return Ok(campanas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener las campañas: {ex.Message}");
            }
        }

        // Endpoint para obtener una campaña por su ID
        [HttpGet("campanas/{id}")]
        public async Task<IActionResult> GetCampanaById(int id)
        {
            string sql = "SELECT * FROM campanas_inventario WHERE id = @id";
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("id", id);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var campana = new
                                {
                                    id = reader["id"],
                                    nombre = reader["nombre"],
                                    descripcion = reader["descripcion"],
                                    fecha_inicio = reader["fecha_inicio"],
                                    fecha_fin = reader["fecha_fin"],
                                    estado = reader["estado"],
                                    tipo_inventario = reader["tipo_inventario"],
                                    agencias_incluidas = reader["agencias_incluidas"],
                                    categorias_incluidas = reader["categorias_incluidas"],
                                    observaciones = reader["observaciones"],
                                    usuario_creacion = reader["usuario_creacion"],
                                    fecha_creacion = reader["fecha_creacion"],
                                    fecha_actualizacion = reader["fecha_actualizacion"]
                                };
                                return Ok(campana);
                            }
                            return NotFound("Campaña no encontrada");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener la campaña: {ex.Message}");
            }
        }



        [HttpGet("bodega/{bodegaId}")]
        public async Task<IActionResult> GetByBodega(string bodegaId, [FromQuery] int? campanaId = null)
        {
            // ✅ Resolver campaña: la indicada o la activa
            int? campanaConsulta = campanaId ?? await ObtenerCampanaActivaId();
            if (!campanaConsulta.HasValue)
            {
                return BadRequest(
                    "No hay ninguna campaña activa y no se indicó ?campanaId=. " +
                    "Active una campaña o envíe el parámetro explícitamente.");
            }

            string sql = @"SELECT * FROM inventario_repuestos
                   WHERE bodega_id = @bodegaId AND campana_id = @campanaId
                   ORDER BY articulo";

            try
            {
                var repuestos = new List<object>();

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@bodegaId", bodegaId);
                        command.Parameters.AddWithValue("@campanaId", campanaConsulta.Value);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                repuestos.Add(MapearRepuesto(reader));
                            }
                        }
                    }
                }

                if (repuestos.Count == 0)
                    return NotFound($"No se encontraron repuestos para la bodega: {bodegaId} en la campaña {campanaConsulta}");

                return Ok(new
                {
                    bodega_id = bodegaId,
                    campana_id = campanaConsulta,
                    total_repuestos = repuestos.Count,
                    repuestos = repuestos
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los repuestos: {ex.Message}");
            }
        }


        // Método auxiliar para mapear los datos del reader
        private object MapearRepuesto(NpgsqlDataReader reader)
        {
            return new
            {
               oficina_id = reader.IsDBNull(reader.GetOrdinal("oficina_id"))
                    ? null : reader["oficina_id"],
                oficina = reader.IsDBNull(reader.GetOrdinal("oficina"))
                    ? null : reader["oficina"],
                bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id"))
                    ? null : reader["bodega_id"],
                bodega = reader.IsDBNull(reader.GetOrdinal("bodega"))
                    ? null : reader["bodega"],
                clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id"))
                    ? null : reader["clase_id"],
                clase = reader.IsDBNull(reader.GetOrdinal("clase"))
                    ? null : reader["clase"],
                grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id"))
                    ? null : reader["grupo_id"],
                grupo = reader.IsDBNull(reader.GetOrdinal("grupo"))
                    ? null : reader["grupo"],
                articulo = reader.IsDBNull(reader.GetOrdinal("articulo"))
                    ? null : reader["articulo"],
                nombre = reader.IsDBNull(reader.GetOrdinal("nombre"))
                    ? null : reader["nombre"],
                ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion"))
                    ? null : reader["ubicacion"],
                linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id"))
                    ? null : reader["linea_comp_id"],
                linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia"))
                    ? null : reader["linea_competencia"],
                stock = reader.IsDBNull(reader.GetOrdinal("stock"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("stock")),
                stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                fob = reader.IsDBNull(reader.GetOrdinal("fob"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("fob")),
                costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                costo_total = reader.IsDBNull(reader.GetOrdinal("costo_total"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total")),
                costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo"))
                    ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra"))
                    ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra"))
            };
        }


        [HttpGet("conteos-por-usuario")]
        public async Task<IActionResult> GetConteosPorUsuario([FromQuery] int? agenciaId = null)
        {
            // Construcción dinámica de la cláusula WHERE
            string whereClause = agenciaId.HasValue ? "WHERE ci.agencia_id = @agenciaId" : "";

            string sql = $@"
SELECT 
    ci.usuario_contador,
    ci.agencia_id,
    COUNT(*) as total_items_contados,
    MAX(u.nombre_completo) as nombre_usuario,
    MAX(a.nombre) as nombre_agencia,
    MAX(a.codigo_agencia) as codigo_agencia,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    SUM(ci.cantidad_contada) as cantidad_total_contada
FROM 
    public.conteos_inventario ci
LEFT JOIN 
    public.usuarios u ON ci.usuario_contador::integer = u.idimport
LEFT JOIN 
    public.agencias a ON ci.agencia_id = a.id
{whereClause}
GROUP BY 
    ci.usuario_contador, 
    ci.agencia_id
ORDER BY 
    ci.agencia_id, 
    ci.usuario_contador";

            var conteosUsuarios = new List<object>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 120;

                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var conteo = new
                                {
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                    nombre_usuario = reader.IsDBNull(reader.GetOrdinal("nombre_usuario"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("nombre_usuario")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id"))
                                        ? 0
                                        : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    codigo_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_agencia"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("codigo_agencia")),
                                    total_items_contados = reader.GetInt32(reader.GetOrdinal("total_items_contados")),
                                    cantidad_total_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_total_contada"))
                                        ? 0
                                        : reader.GetInt32(reader.GetOrdinal("cantidad_total_contada")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo"))
                                        ? (DateTime?)null
                                        : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo"))
                                        ? (DateTime?)null
                                        : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo"))
                                };
                                conteosUsuarios.Add(conteo);
                            }
                        }
                    }
                }

                if (conteosUsuarios.Count > 0)
                {
                    return Ok(new
                    {
                        agencia_filtrada = agenciaId,
                        total_usuarios = conteosUsuarios.Count,
                        datos = conteosUsuarios
                    });
                }

                return NotFound(new
                {
                    mensaje = agenciaId.HasValue
                        ? $"No se encontraron conteos para la agencia {agenciaId}"
                        : "No se encontraron conteos registrados"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener los conteos por usuario",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        // ========================================
        // API MEJORADA: Inventario Reservado
        // ========================================

        [HttpGet("inventario-reservado/{oficinaId}")]
        public async Task<IActionResult> GetInventarioReservadoPorOficina1(string oficinaId)
        {
            string sql = @"
SELECT 
    articulo, 
    nombre, 
    grupo, 
    stock_reservado,
    stock_disponible,
    stock,
    costo_promedio,
    costo_uni,
    precio_sin_iva,
    oficina,
    bodega,
    ubicacion,
    clase
FROM 
    public.inventario_repuestos 
WHERE 
    oficina = @oficinaId 
    AND stock_reservado > 0 
ORDER BY 
    stock_reservado DESC, 
    articulo ASC";

            var repuestosReservados = new List<object>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 120;
                        command.Parameters.AddWithValue("@oficinaId", oficinaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var repuesto = new
                                {
                                    articulo = reader.IsDBNull(reader.GetOrdinal("articulo"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("articulo")),
                                    nombre = reader.IsDBNull(reader.GetOrdinal("nombre"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("nombre")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("grupo")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("clase")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado"))
                                        ? 0
                                        : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible"))
                                        ? 0
                                        : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock"))
                                        ? 0
                                        : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("oficina"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("oficina")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("bodega")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    valor_reservado = (reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")))
                                        * (reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_promedio")))
                                };
                                repuestosReservados.Add(repuesto);
                            }
                        }
                    }
                }

                if (repuestosReservados.Count > 0)
                {
                    var totalStockReservado = repuestosReservados.Sum(r => (decimal)((dynamic)r).stock_reservado);
                    var valorTotalReservado = repuestosReservados.Sum(r => (decimal)((dynamic)r).valor_reservado);

                    return Ok(new
                    {
                        oficina_id = oficinaId,
                        total_articulos = repuestosReservados.Count,
                        total_stock_reservado = totalStockReservado,
                        valor_total_reservado = valorTotalReservado,
                        datos = repuestosReservados
                    });
                }

                return NotFound(new
                {
                    mensaje = $"No se encontraron repuestos con stock reservado para la oficina '{oficinaId}'"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener el inventario reservado",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }


        [HttpGet("inventario-reservado1/{oficinaId}")]
        public async Task<IActionResult> GetInventarioReservadoPorOficina(string oficinaId)
        {
            // Consulta SQL con parámetros para prevenir inyección SQL
            string sql = @"
        SELECT 
            articulo, 
            nombre, 
            grupo, 
            stock_reservado,
            stock_disponible,
            costo_promedio
        FROM 
            public.inventario_repuestos 
        WHERE 
            oficina_id = @oficinaId 
            AND stock_reservado > 0 
        ORDER BY 
            articulo ASC";

            var repuestosReservados = new List<object>(); // Usamos una lista de objetos anónimos o una clase DTO/Model

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Añadir el parámetro de la oficina_id
                        command.Parameters.AddWithValue("oficinaId", oficinaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var repuesto = new
                                {
                                    articulo = reader["articulo"],
                                    nombre = reader["nombre"],
                                    grupo = reader["grupo"],
                                    stock_reservado = reader["stock_reservado"],
                                    stock_disponible = reader["stock_disponible"],
                                    costo_promedio = reader["costo_promedio"]
                                };
                                repuestosReservados.Add(repuesto);
                            }

                            if (repuestosReservados.Count > 0)
                            {
                                return Ok(repuestosReservados);
                            }

                            // Si no se encuentra ninguno con stock reservado
                            return NotFound($"No se encontraron repuestos con stock reservado para la oficina '{oficinaId}'");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Loggear la excepción (recomendado) y devolver un error 500
                return StatusCode(500, $"Error al obtener el inventario reservado: {ex.Message}");
            }
        }

        // Endpoint para registrar una nueva campaña
        [HttpPost("campanas")]
        public async Task<IActionResult> CreateCampana([FromBody] CampanaInventarioDto campanaDto)
        {
            string insertSql = @"
                INSERT INTO campanas_inventario (nombre, descripcion, fecha_inicio, fecha_fin, estado, tipo_inventario, agencias_incluidas, categorias_incluidas, observaciones, usuario_creacion, fecha_creacion, fecha_actualizacion)
                VALUES (@nombre, @descripcion, @fecha_inicio, @fecha_fin, @estado, @tipo_inventario, @agencias_incluidas, @categorias_incluidas, @observaciones, @usuario_creacion, @fecha_creacion, @fecha_actualizacion)";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(insertSql, connection))
                    {
                        command.Parameters.AddWithValue("nombre", campanaDto.Nombre);
                        command.Parameters.AddWithValue("descripcion", campanaDto.Descripcion);
                        command.Parameters.AddWithValue("fecha_inicio", campanaDto.FechaInicio);
                        command.Parameters.AddWithValue("fecha_fin", campanaDto.FechaFin);
                        command.Parameters.AddWithValue("estado", campanaDto.Estado);
                        command.Parameters.AddWithValue("tipo_inventario", campanaDto.TipoInventario);
                        command.Parameters.AddWithValue("agencias_incluidas", campanaDto.AgenciasIncluidas);
                        command.Parameters.AddWithValue("categorias_incluidas", campanaDto.CategoriasIncluidas);
                        command.Parameters.AddWithValue("observaciones", (object)campanaDto.Observaciones ?? DBNull.Value);
                        command.Parameters.AddWithValue("usuario_creacion", campanaDto.UsuarioCreacion);
                        command.Parameters.AddWithValue("fecha_creacion", DateTime.Now);
                        command.Parameters.AddWithValue("fecha_actualizacion", DateTime.Now);

                        await command.ExecuteNonQueryAsync();
                    }
                }
                return Ok("Campaña registrada correctamente");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al registrar la campaña: {ex.Message}");
            }
        }

        // Endpoint para actualizar una campaña por su ID
        [HttpPut("campanas/{id}")]
        public async Task<IActionResult> UpdateCampana(int id, [FromBody] CampanaInventarioDto campanaDto)
        {
            string updateSql = @"
                UPDATE campanas_inventario SET 
                    nombre = @nombre,
                    descripcion = @descripcion,
                    fecha_inicio = @fecha_inicio,
                    fecha_fin = @fecha_fin,
                    estado = @estado,
                    tipo_inventario = @tipo_inventario,
                    agencias_incluidas = @agencias_incluidas,
                    categorias_incluidas = @categorias_incluidas,
                    observaciones = @observaciones,
                    usuario_creacion = @usuario_creacion,
                    fecha_actualizacion = @fecha_actualizacion
                WHERE id = @id";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(updateSql, connection))
                    {
                        command.Parameters.AddWithValue("id", id);
                        command.Parameters.AddWithValue("nombre", campanaDto.Nombre);
                        command.Parameters.AddWithValue("descripcion", campanaDto.Descripcion);
                        command.Parameters.AddWithValue("fecha_inicio", campanaDto.FechaInicio);
                        command.Parameters.AddWithValue("fecha_fin", campanaDto.FechaFin);
                        command.Parameters.AddWithValue("estado", campanaDto.Estado);
                        command.Parameters.AddWithValue("tipo_inventario", campanaDto.TipoInventario);
                        command.Parameters.AddWithValue("agencias_incluidas", campanaDto.AgenciasIncluidas);
                        command.Parameters.AddWithValue("categorias_incluidas", campanaDto.CategoriasIncluidas);
                        command.Parameters.AddWithValue("observaciones", (object)campanaDto.Observaciones ?? DBNull.Value);
                        command.Parameters.AddWithValue("usuario_creacion", campanaDto.UsuarioCreacion);
                        command.Parameters.AddWithValue("fecha_actualizacion", DateTime.Now);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok("Campaña actualizada correctamente");
                        }
                        return NotFound("Campaña no encontrada");
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar la campaña: {ex.Message}");
            }
        }

        // Endpoint para eliminar una campaña por su ID
        [HttpDelete("campanas/{id}")]
        public async Task<IActionResult> DeleteCampana(int id)
        {
            string deleteSql = "DELETE FROM campanas_inventario WHERE id = @id";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(deleteSql, connection))
                    {
                        command.Parameters.AddWithValue("id", id);

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok("Campaña eliminada correctamente");
                        }
                        return NotFound("Campaña no encontrada");
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al eliminar la campaña: {ex.Message}");
            }
        }

        // Endpoint para obtener conteos agrupados por artículo y agencia
        [HttpGet("conteosunif1")]
        public async Task<IActionResult> GetConteosUnif1()
        {
            var conteosAgrupados = new Dictionary<string, dynamic>();

            string sql = @"
SELECT 
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    SUM(ci.cantidad_contada) as cantidad_total,
    SUM(ci.valor_total) as valor_total_acumulado,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion || ' (Usuario: ' || COALESCE(ci.usuario_contador, 'N/A') || ', Fecha: ' || TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')', ' | ') as ubicaciones_detalle,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    STRING_AGG(TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI'), ', ' ORDER BY ci.fecha_conteo) as fechas_conteo,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos,
    AVG(ci.latitud) as latitud,
    AVG(ci.longitud) as longitud,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    COUNT(*) as total_registros_conteo
FROM 
    conteos_inventario ci
GROUP BY 
    ci.agencia_id, 
    ci.repuesto_id, 
    ci.codigo_interno_agencia,
    ci.campana_id
ORDER BY 
    ci.agencia_id, ci.repuesto_id desc";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agenciaId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var repuestoId = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));

                                var key = $"{agenciaId}_{repuestoId}_{codigoInterno}";

                                // Obtener los IDs de conteos para buscar las imágenes
                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));

                                conteosAgrupados[key] = new
                                {
                                    agencia_id = agenciaId,
                                    repuesto_id = repuestoId,
                                    codigo_interno_agencia = codigoInterno,
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = reader.GetInt32(reader.GetOrdinal("cantidad_total")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    fechas_conteo = reader.IsDBNull(reader.GetOrdinal("fechas_conteo")) ? null : reader.GetString(reader.GetOrdinal("fechas_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    imagenes = new List<object>()
                                };
                            }
                        }
                    }

                    // Obtener todas las imágenes en una sola consulta
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados.Values
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var connectionImagenes = new NpgsqlConnection(_connectionString))
                            {
                                await connectionImagenes.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connectionImagenes))
                                {
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                            // Buscar el conteo agrupado que contiene este conteo_id
                                            foreach (var conteo in conteosAgrupados.Values)
                                            {
                                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                                if (idsConteos.Contains(conteoId))
                                                {
                                                    conteo.imagenes.Add(new
                                                    {
                                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                        conteo_id = conteoId
                                                    });
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(conteosAgrupados.Values);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos agrupados: {ex.Message}");
            }
        }


        [HttpGet("conteosunif")]
        public async Task<IActionResult> GetConteosUnif()
        {
            var conteosAgrupados = new Dictionary<string, dynamic>();

            string sql = @"
SELECT
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    SUM(ci.cantidad_contada) as cantidad_total,
    SUM(ci.valor_total) as valor_total_acumulado,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion || ' (Usuario: ' || COALESCE(ci.usuario_contador, 'N/A') || ', Fecha: ' || TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')', ' | ') as ubicaciones_detalle,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    STRING_AGG(TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI'), ', ' ORDER BY ci.fecha_conteo) as fechas_conteo,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos,
    AVG(ci.latitud) as latitud,
    AVG(ci.longitud) as longitud,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    COUNT(*) as total_registros_conteo,

    -- Datos del inventario
    COALESCE(ir.STOCK, 0) as stock_sistema,
    COALESCE(ir.STOCK_RESERVADO, 0) as stock_reservado,
    COALESCE(ir.STOCK_DISPONIBLE, 0) as stock_disponible,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE as nombre_articulo,
    ir.UBICACION as ubicacion_sistema,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL as costo_total_sistema,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,

    -- Datos de la agencia que realizó el conteo (ag_conteo)
    ag_conteo.codigo_agencia as codigo_agencia_conteo,
    ag_conteo.nombre as nombre_agencia_conteo,

    -- Datos de la agencia dueña de la bodega del inventario (ag_bodega)
    ag_bodega.codigo_agencia as codigo_agencia_bodega,
    ag_bodega.nombre as nombre_agencia_bodega
FROM
    conteos_inventario ci
LEFT JOIN
    public.inventario_repuestos ir
    ON ci.codigo_interno_agencia = ir.ARTICULO
    -- Opcional, si inventario_repuestos tiene agencia_id, descomentar:
    -- AND ci.agencia_id = ir.agencia_id
INNER JOIN
    public.agencias ag_conteo -- Agencia que realizó el conteo
    ON ci.agencia_id = ag_conteo.id
LEFT JOIN
    public.agencias ag_bodega -- Agencia asociada a la bodega del inventario
    ON ir.BODEGA = ag_bodega.codigo_agencia -- O usar ir.bodega_id si ese campo tiene el código de agencia
GROUP BY
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    -- Columnas de inventario_repuestos
    ir.STOCK,
    ir.STOCK_RESERVADO,
    ir.STOCK_DISPONIBLE,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE,
    ir.UBICACION,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    -- Columnas de ag_conteo (Agencia del Conteo)
    ag_conteo.codigo_agencia,
    ag_conteo.nombre,
    -- Columnas de ag_bodega (Agencia de la Bodega)
    ag_bodega.codigo_agencia,
    ag_bodega.nombre
ORDER BY
    ci.agencia_id, ci.repuesto_id desc;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agenciaId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var repuestoId = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));

                                var key = $"{agenciaId}_{repuestoId}_{codigoInterno}";

                                // Obtener los IDs de conteos para buscar las imágenes
                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));

                                conteosAgrupados[key] = new
                                {
                                    agencia_id = agenciaId,
                                    repuesto_id = repuestoId,
                                    codigo_interno_agencia = codigoInterno,
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = reader.GetInt32(reader.GetOrdinal("cantidad_total")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    fechas_conteo = reader.IsDBNull(reader.GetOrdinal("fechas_conteo")) ? null : reader.GetString(reader.GetOrdinal("fechas_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    // Datos del inventario del sistema
                                    stock_sistema = reader.IsDBNull(reader.GetOrdinal("stock_sistema")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia_stock = reader.GetInt32(reader.GetOrdinal("cantidad_total")) - (reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible"))),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    imagenes = new List<object>()
                                };
                            }
                        }
                    }

                    // Obtener todas las imágenes en una sola consulta
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados.Values
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var connectionImagenes = new NpgsqlConnection(_connectionString))
                            {
                                await connectionImagenes.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connectionImagenes))
                                {
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                            // Buscar el conteo agrupado que contiene este conteo_id
                                            foreach (var conteo in conteosAgrupados.Values)
                                            {
                                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                                if (idsConteos.Contains(conteoId))
                                                {
                                                    conteo.imagenes.Add(new
                                                    {
                                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                        conteo_id = conteoId
                                                    });
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(conteosAgrupados.Values);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos agrupados: {ex.Message}");
            }
        }


        [HttpGet("conteosunif2")]
        public async Task<IActionResult> GetConteosUnif2([FromQuery] int? agenciaId = null)
        {
            var conteosAgrupados = new Dictionary<string, dynamic>();

            // Construcción dinámica de la cláusula WHERE
            string whereClause = agenciaId.HasValue ? "WHERE ci.agencia_id = @agenciaId" : "";

            string sql = $@"
SELECT
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    SUM(ci.cantidad_contada) as cantidad_total,
    SUM(ci.valor_total) as valor_total_acumulado,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion || ' (Usuario: ' || COALESCE(ci.usuario_contador, 'N/A') || ', Fecha: ' || TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')', ' | ') as ubicaciones_detalle,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    STRING_AGG(TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI'), ', ' ORDER BY ci.fecha_conteo) as fechas_conteo,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos,
    AVG(ci.latitud) as latitud,
    AVG(ci.longitud) as longitud,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    COUNT(*) as total_registros_conteo,

    -- Datos del inventario
    COALESCE(ir.STOCK, 0) as stock_sistema,
    COALESCE(ir.STOCK_RESERVADO, 0) as stock_reservado,
    COALESCE(ir.STOCK_DISPONIBLE, 0) as stock_disponible,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE as nombre_articulo,
    ir.UBICACION as ubicacion_sistema,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL as costo_total_sistema,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,

    -- Datos de la agencia que realizó el conteo (ag_conteo)
    ag_conteo.codigo_agencia as codigo_agencia_conteo,
    ag_conteo.nombre as nombre_agencia_conteo,

    -- Datos de la agencia dueña de la bodega del inventario (ag_bodega)
    ag_bodega.codigo_agencia as codigo_agencia_bodega,
    ag_bodega.nombre as nombre_agencia_bodega
FROM
    conteos_inventario ci
LEFT JOIN
    public.inventario_repuestos ir
    ON ci.codigo_interno_agencia = ir.ARTICULO
INNER JOIN
    public.agencias ag_conteo
    ON ci.agencia_id = ag_conteo.id
LEFT JOIN
    public.agencias ag_bodega
    ON ir.BODEGA = ag_bodega.codigo_agencia
{whereClause}
GROUP BY
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    ir.STOCK,
    ir.STOCK_RESERVADO,
    ir.STOCK_DISPONIBLE,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE,
    ir.UBICACION,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    ag_conteo.codigo_agencia,
    ag_conteo.nombre,
    ag_bodega.codigo_agencia,
    ag_bodega.nombre
ORDER BY
    ci.agencia_id, ci.repuesto_id desc;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Agregar parámetro si agenciaId tiene valor
                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var repuestoId = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));

                                var key = $"{agId}_{repuestoId}_{codigoInterno}";

                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));

                                conteosAgrupados[key] = new
                                {
                                    agencia_id = agId,
                                    repuesto_id = repuestoId,
                                    codigo_interno_agencia = codigoInterno,
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = reader.GetInt32(reader.GetOrdinal("cantidad_total")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    fechas_conteo = reader.IsDBNull(reader.GetOrdinal("fechas_conteo")) ? null : reader.GetString(reader.GetOrdinal("fechas_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    // Datos del inventario del sistema
                                    stock_sistema = reader.IsDBNull(reader.GetOrdinal("stock_sistema")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia_stock = reader.GetInt32(reader.GetOrdinal("cantidad_total")) - (reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible"))),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    // Datos de las agencias
                                    codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                    nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                    codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                    nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                    imagenes = new List<object>()
                                };
                            }
                        }
                    }

                    // Obtener imágenes solo si hay conteos
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados.Values
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var connectionImagenes = new NpgsqlConnection(_connectionString))
                            {
                                await connectionImagenes.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connectionImagenes))
                                {
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                            foreach (var conteo in conteosAgrupados.Values)
                                            {
                                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                                if (idsConteos.Contains(conteoId))
                                                {
                                                    conteo.imagenes.Add(new
                                                    {
                                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                        conteo_id = conteoId
                                                    });
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    total_registros = conteosAgrupados.Count,
                    datos = conteosAgrupados.Values
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos agrupados: {ex.Message}");
            }
        }

        [HttpGet("conteosunif4")]
        public async Task<IActionResult> GetConteosUnif4([FromQuery] int? agenciaId = null)
        {
            var conteosAgrupados = new Dictionary<string, dynamic>();

            // Construcción dinámica de la cláusula WHERE
            string whereClause = agenciaId.HasValue ? "WHERE ci.agencia_id = @agenciaId" : "";

            string sql = $@"
WITH conteos_agrupados AS (
    SELECT
        ci.agencia_id,
        ci.repuesto_id,
        ci.codigo_interno_agencia,
        ci.campana_id,
        SUM(ci.cantidad_contada) as cantidad_total,
        SUM(ci.valor_total) as valor_total_acumulado,
        AVG(ci.precio_unitario) as precio_unitario_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
        STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
        STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
        STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
        STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos,
        AVG(ci.latitud) as latitud,
        AVG(ci.longitud) as longitud,
        BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
        STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
        COUNT(*) as total_registros_conteo
    FROM
        conteos_inventario ci
    {whereClause}
    GROUP BY
        ci.agencia_id,
        ci.repuesto_id,
        ci.codigo_interno_agencia,
        ci.campana_id
)
SELECT
    ca.*,
    -- Datos del inventario
    COALESCE(ir.STOCK, 0) as stock_sistema,
    COALESCE(ir.STOCK_RESERVADO, 0) as stock_reservado,
    COALESCE(ir.STOCK_DISPONIBLE, 0) as stock_disponible,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE as nombre_articulo,
    ir.UBICACION as ubicacion_sistema,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL as costo_total_sistema,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    -- Datos de agencias
    ag_conteo.codigo_agencia as codigo_agencia_conteo,
    ag_conteo.nombre as nombre_agencia_conteo,
    ag_bodega.codigo_agencia as codigo_agencia_bodega,
    ag_bodega.nombre as nombre_agencia_bodega
FROM
    conteos_agrupados ca
LEFT JOIN
    public.inventario_repuestos ir
    ON ca.codigo_interno_agencia = ir.ARTICULO
INNER JOIN
    public.agencias ag_conteo
    ON ca.agencia_id = ag_conteo.id
LEFT JOIN
    public.agencias ag_bodega
    ON ir.BODEGA = ag_bodega.codigo_agencia
ORDER BY
    ca.agencia_id, ca.repuesto_id DESC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Agregar parámetro si agenciaId tiene valor
                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var repuestoId = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));

                                var key = $"{agId}_{repuestoId}_{codigoInterno}";

                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));

                                conteosAgrupados[key] = new
                                {
                                    agencia_id = agId,
                                    repuesto_id = repuestoId,
                                    codigo_interno_agencia = codigoInterno,
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = reader.GetInt32(reader.GetOrdinal("cantidad_total")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    // Datos del inventario del sistema
                                    stock_sistema = reader.IsDBNull(reader.GetOrdinal("stock_sistema")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia_stock = reader.GetInt32(reader.GetOrdinal("cantidad_total")) - (reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible"))),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    // Datos de las agencias
                                    codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                    nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                    codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                    nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                    imagenes = new List<object>()
                                };
                            }
                        }
                    }

                    // Obtener imágenes solo si hay conteos
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados.Values
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var connectionImagenes = new NpgsqlConnection(_connectionString))
                            {
                                await connectionImagenes.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connectionImagenes))
                                {
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                            foreach (var conteo in conteosAgrupados.Values)
                                            {
                                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                                if (idsConteos.Contains(conteoId))
                                                {
                                                    conteo.imagenes.Add(new
                                                    {
                                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                        conteo_id = conteoId
                                                    });
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    total_registros = conteosAgrupados.Count,
                    datos = conteosAgrupados.Values
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos agrupados: {ex.Message}");
            }
        }

        [HttpGet("conteosunif5")]
        public async Task<IActionResult> GetConteosUnif5([FromQuery] int? agenciaId = null, [FromQuery] bool incluirImagenes = true)
        {
            var conteosAgrupados = new List<dynamic>();

            // Construcción dinámica de la cláusula WHERE
            string whereClause = agenciaId.HasValue ? "WHERE ci.agencia_id = @agenciaId" : "";

            string sql = $@"
WITH conteos_agrupados AS (
    SELECT
        ci.agencia_id,
        ci.repuesto_id,
        ci.codigo_interno_agencia,
        ci.campana_id,
        SUM(ci.cantidad_contada) as cantidad_total,
        SUM(ci.valor_total) as valor_total_acumulado,
        AVG(ci.precio_unitario) as precio_unitario_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
        STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
        STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
        STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
        STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos,
        AVG(ci.latitud) as latitud,
        AVG(ci.longitud) as longitud,
        BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
        STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
        COUNT(*) as total_registros_conteo
    FROM
        conteos_inventario ci
    {whereClause}
    GROUP BY
        ci.agencia_id,
        ci.repuesto_id,
        ci.codigo_interno_agencia,
        ci.campana_id
)
SELECT
    ca.agencia_id,
    ca.repuesto_id,
    ca.codigo_interno_agencia,
    ca.campana_id,
    ca.cantidad_total,
    ca.valor_total_acumulado,
    ca.precio_unitario_promedio,
    ca.ubicaciones,
    ca.estados,
    ca.unidades,
    ca.usuarios,
    ca.observaciones_consolidadas,
    ca.primera_fecha_conteo,
    ca.ultima_fecha_conteo,
    ca.descripcion,
    ca.ids_conteos,
    ca.latitud,
    ca.longitud,
    ca.requiere_reconteo,
    ca.motivos_reconteo,
    ca.total_registros_conteo,
    -- Datos del inventario
    COALESCE(ir.STOCK, 0) as stock_sistema,
    COALESCE(ir.STOCK_RESERVADO, 0) as stock_reservado,
    COALESCE(ir.STOCK_DISPONIBLE, 0) as stock_disponible,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE as nombre_articulo,
    ir.UBICACION as ubicacion_sistema,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL as costo_total_sistema,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    -- Datos de agencias
    ag_conteo.codigo_agencia as codigo_agencia_conteo,
    ag_conteo.nombre as nombre_agencia_conteo,
    ag_bodega.codigo_agencia as codigo_agencia_bodega,
    ag_bodega.nombre as nombre_agencia_bodega
FROM
    conteos_agrupados ca
LEFT JOIN
    public.inventario_repuestos ir
    ON ca.codigo_interno_agencia = ir.ARTICULO
INNER JOIN
    public.agencias ag_conteo
    ON ca.agencia_id = ag_conteo.id
LEFT JOIN
    public.agencias ag_bodega
    ON ir.BODEGA = ag_bodega.codigo_agencia
ORDER BY
    ca.agencia_id, ca.repuesto_id DESC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Configurar timeout más largo si es necesario
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 120; // 2 minutos de timeout

                        // Agregar parámetro si agenciaId tiene valor
                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));
                                var cantidadTotal = reader.GetInt32(reader.GetOrdinal("cantidad_total"));
                                var stockDisponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible"));

                                conteosAgrupados.Add(new
                                {
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    repuesto_id = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id")),
                                    codigo_interno_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = cantidadTotal,
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    stock_sistema = reader.IsDBNull(reader.GetOrdinal("stock_sistema")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = stockDisponible,
                                    diferencia_stock = cantidadTotal - stockDisponible,
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                    nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                    codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                    nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                    imagenes = new List<object>()
                                });
                            }
                        }
                    }

                    // Obtener imágenes solo si se solicita y hay conteos
                    if (incluirImagenes && conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToList();

                        if (todosLosIds.Count > 0)
                        {
                            // Crear un diccionario para mapeo rápido de conteo_id a imágenes
                            var imagenesPorConteo = new Dictionary<int, List<object>>();

                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var command = new NpgsqlCommand(sqlImagenes, connection))
                            {
                                command.Parameters.AddWithValue("@ids", todosLosIds.ToArray());

                                using (var reader = await command.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                        if (!imagenesPorConteo.ContainsKey(conteoId))
                                        {
                                            imagenesPorConteo[conteoId] = new List<object>();
                                        }

                                        imagenesPorConteo[conteoId].Add(new
                                        {
                                            nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                            ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                            tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                            fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                            conteo_id = conteoId
                                        });
                                    }
                                }
                            }

                            // Asignar imágenes a cada conteo agrupado
                            foreach (var conteo in conteosAgrupados)
                            {
                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                foreach (var conteoId in idsConteos)
                                {
                                    if (imagenesPorConteo.ContainsKey(conteoId))
                                    {
                                        foreach (var imagen in imagenesPorConteo[conteoId])
                                        {
                                            conteo.imagenes.Add(imagen);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    total_registros = conteosAgrupados.Count,
                    incluye_imagenes = incluirImagenes,
                    datos = conteosAgrupados
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos agrupados: {ex.Message}\nStack: {ex.StackTrace}");
            }
        }


        [HttpGet("conteosunif6")]
        public async Task<IActionResult> GetConteosUnif6([FromQuery] int? agenciaId = null)
        {
            var conteosAgrupados = new Dictionary<string, dynamic>();

            // Construcción dinámica de la cláusula WHERE
            string whereClause = agenciaId.HasValue ? "WHERE ci.agencia_id = @agenciaId" : "";

            string sql = $@"
SELECT
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    SUM(ci.cantidad_contada) as cantidad_total,
    SUM(ci.valor_total) as valor_total_acumulado,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) as ids_conteos,
    
    -- NUEVA: Detalles de ubicaciones con fechas y usuarios (orden descendente)
    STRING_AGG(
        ci.ubicacion || ' (Usuario: ' || ci.usuario_contador || ', Fecha: ' || 
        TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')',
        ' | '
        ORDER BY ci.fecha_conteo DESC
    ) as ubicaciones_detalle,
    
    AVG(ci.latitud) as latitud,
    AVG(ci.longitud) as longitud,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    COUNT(*) as total_registros_conteo,

    -- Datos del inventario
    COALESCE(MAX(ir.STOCK), 0) as stock_sistema,
    COALESCE(MAX(ir.STOCK_RESERVADO), 0) as stock_reservado,
    COALESCE(MAX(ir.STOCK_DISPONIBLE), 0) as stock_disponible,
    MAX(ir.OFICINA) as OFICINA,
    MAX(ir.BODEGA) as BODEGA,
    MAX(ir.CLASE) as CLASE,
    MAX(ir.GRUPO) as GRUPO,
    MAX(ir.NOMBRE) as nombre_articulo,
    MAX(ir.UBICACION) as ubicacion_sistema,
    MAX(ir.LINEA_COMPETENCIA) as LINEA_COMPETENCIA,
    MAX(ir.COSTO_UNI) as COSTO_UNI,
    MAX(ir.COSTO_TOTAL) as costo_total_sistema,
    MAX(ir.COSTO_PROMEDIO) as COSTO_PROMEDIO,
    MAX(ir.PRECIO_SIN_IVA) as PRECIO_SIN_IVA,
    MAX(ir.DESCUENTO_MAXIMO) as DESCUENTO_MAXIMO,
    MAX(ir.PRIMERA_FECHA_COMPRA) as PRIMERA_FECHA_COMPRA,
    MAX(ir.ULTIMA_FECHA_COMPRA) as ULTIMA_FECHA_COMPRA,
    MAX(ir.ULTIMA_FECHA_VENTA) as ULTIMA_FECHA_VENTA,
    MAX(ir.CANT_VENDIDA_ULT_MES) as CANT_VENDIDA_ULT_MES,
    MAX(ir.NUMERO_DE_TRANSFERENCIAS) as NUMERO_DE_TRANSFERENCIAS,

    -- Datos de la agencia que realizó el conteo (ag_conteo)
    MAX(ag_conteo.codigo_agencia) as codigo_agencia_conteo,
    MAX(ag_conteo.nombre) as nombre_agencia_conteo,

    -- Datos de la agencia dueña de la bodega del inventario (ag_bodega)
    MAX(ag_bodega.codigo_agencia) as codigo_agencia_bodega,
    MAX(ag_bodega.nombre) as nombre_agencia_bodega
FROM
    conteos_inventario ci
LEFT JOIN
    public.inventario_repuestos ir
    ON ci.codigo_interno_agencia = ir.ARTICULO
INNER JOIN
    public.agencias ag_conteo
    ON ci.agencia_id = ag_conteo.id
LEFT JOIN
    public.agencias ag_bodega
    ON ir.BODEGA = ag_bodega.codigo_agencia
{whereClause}
GROUP BY
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id
ORDER BY
    ci.agencia_id, ci.repuesto_id desc;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 300; // 5 minutos

                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var repuestoId = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));

                                var key = $"{agId}_{repuestoId}_{codigoInterno}";

                                // Obtener los IDs de conteos para buscar las imágenes
                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));

                                conteosAgrupados[key] = new
                                {
                                    agencia_id = agId,
                                    repuesto_id = repuestoId,
                                    codigo_interno_agencia = codigoInterno,
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = reader.GetInt32(reader.GetOrdinal("cantidad_total")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),

                                    // NUEVA PROPIEDAD: Detalles de ubicaciones y fechas
                                    ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),

                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    // Datos del inventario del sistema
                                    stock_sistema = reader.IsDBNull(reader.GetOrdinal("stock_sistema")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia_stock = reader.GetInt32(reader.GetOrdinal("cantidad_total")) - (reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible"))),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                    nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                    codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                    nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                    imagenes = new List<object>()
                                };
                            }
                        }
                    }

                    // Obtener todas las imágenes en una sola consulta
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados.Values
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var connectionImagenes = new NpgsqlConnection(_connectionString))
                            {
                                await connectionImagenes.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connectionImagenes))
                                {
                                    command.CommandTimeout = 120;
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                            // Buscar el conteo agrupado que contiene este conteo_id
                                            foreach (var conteo in conteosAgrupados.Values)
                                            {
                                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                                if (idsConteos.Contains(conteoId))
                                                {
                                                    conteo.imagenes.Add(new
                                                    {
                                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                        conteo_id = conteoId
                                                    });
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    total_registros = conteosAgrupados.Count,
                    datos = conteosAgrupados.Values
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener los conteos agrupados",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }


        [HttpGet("conteosunif7")]
        public async Task<IActionResult> GetConteosUnif7([FromQuery] int? agenciaId = null)
        {
            var conteosAgrupados = new Dictionary<string, dynamic>();

            // Construcción dinámica de la cláusula WHERE
            string whereClause = agenciaId.HasValue ? "WHERE ci.agencia_id = @agenciaId" : "";

            string sql = $@"
SELECT
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    SUM(ci.cantidad_contada) as cantidad_total,
    SUM(ci.valor_total) as valor_total_acumulado,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') as unidades,
    STRING_AGG(DISTINCT u.nombre_completo, ', ') as usuarios_nombres,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) as ids_conteos,
    
    -- Detalles de ubicaciones con fechas y usuarios
    STRING_AGG(
        ci.ubicacion || ' (Usuario: ' || ci.usuario_contador || ', Fecha: ' || 
        TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')',
        ' | '
        ORDER BY ci.fecha_conteo DESC
    ) as ubicaciones_detalle,
    
    AVG(ci.latitud) as latitud,
    AVG(ci.longitud) as longitud,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    COUNT(*) as total_registros_conteo,
    
    -- Datos del inventario - Tomados directamente del JOIN (ya filtrado por bodega)
    ir.STOCK as stock_sistema,
    ir.STOCK_RESERVADO as stock_reservado,
    ir.STOCK_DISPONIBLE as stock_disponible,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE as nombre_articulo,
    ir.UBICACION as ubicacion_sistema,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL as costo_total_sistema,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    
    -- Datos de la agencia que realizó el conteo
    MAX(ag_conteo.codigo_agencia) as codigo_agencia_conteo,
    MAX(ag_conteo.nombre) as nombre_agencia_conteo,
    
    -- Datos de la agencia dueña de la bodega
    ag_bodega.codigo_agencia as codigo_agencia_bodega,
    ag_bodega.nombre as nombre_agencia_bodega
FROM
    conteos_inventario ci
LEFT JOIN
    public.usuarios u ON ci.usuario_contador::integer = u.idimport
INNER JOIN
    public.agencias ag_conteo ON ci.agencia_id = ag_conteo.id
LEFT JOIN
    public.inventario_repuestos ir
    ON TRIM(ci.codigo_interno_agencia) = TRIM(ir.ARTICULO)
    AND TRIM(ir.bodega_id) = TRIM(ag_conteo.codigo_agencia::text)
LEFT JOIN
    public.agencias ag_bodega ON TRIM(ir.bodega_id) = TRIM(ag_bodega.codigo_agencia::text)
{whereClause}
AND ci.usuario_contador <> 'undefined'
GROUP BY
    ci.agencia_id,
    ci.repuesto_id,
    ci.codigo_interno_agencia,
    ci.campana_id,
    -- Agregar todos los campos de inventario al GROUP BY
    ir.STOCK,
    ir.STOCK_RESERVADO,
    ir.STOCK_DISPONIBLE,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE,
    ir.UBICACION,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    ag_bodega.codigo_agencia,
    ag_bodega.nombre
ORDER BY
    ci.agencia_id, ci.repuesto_id DESC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 300; // 5 minutos

                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var repuestoId = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("repuesto_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));

                                var key = $"{agId}_{repuestoId}_{codigoInterno}";

                                // Obtener los IDs de conteos para buscar las imágenes
                                var idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));

                                conteosAgrupados[key] = new
                                {
                                    agencia_id = agId,
                                    repuesto_id = repuestoId,
                                    codigo_interno_agencia = codigoInterno,
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    cantidad_total = reader.GetInt32(reader.GetOrdinal("cantidad_total")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    usuariosnombre = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),

                                    // NUEVA PROPIEDAD: Detalles de ubicaciones y fechas
                                    ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),

                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt32(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos,
                                    numero_conteos = idsConteos.Length,
                                    // Datos del inventario del sistema
                                    stock_sistema = reader.IsDBNull(reader.GetOrdinal("stock_sistema")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia_stock = reader.GetInt32(reader.GetOrdinal("cantidad_total")) - (reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible"))),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                    nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                    codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                    nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                    imagenes = new List<object>()
                                };
                            }
                        }
                    }

                    // Obtener todas las imágenes en una sola consulta
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados.Values
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var connectionImagenes = new NpgsqlConnection(_connectionString))
                            {
                                await connectionImagenes.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connectionImagenes))
                                {
                                    command.CommandTimeout = 120;
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));

                                            // Buscar el conteo agrupado que contiene este conteo_id
                                            foreach (var conteo in conteosAgrupados.Values)
                                            {
                                                var idsConteos = (int[])conteo.ids_conteos_originales;
                                                if (idsConteos.Contains(conteoId))
                                                {
                                                    conteo.imagenes.Add(new
                                                    {
                                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                        conteo_id = conteoId
                                                    });
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    total_registros = conteosAgrupados.Count,
                    datos = conteosAgrupados.Values
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener los conteos agrupados",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        // ✅ SSE: conexión persistente por la que el servidor EMPUJA avisos "refresca"
        //    a los navegadores conectados de una agencia+campaña. El cliente Angular
        //    abre esto con EventSource y, al recibir el evento 'conteo', llama a
        //    conteosunif8 una vez. Reemplaza el polling agresivo por avisos push.
        [HttpGet("conteos-sse")]
        public async Task ConteosSse(
            [FromQuery] int? agenciaId = null,
            [FromQuery] int? campanaId = null,
            CancellationToken cancellationToken = default)
        {
            // Resolver campaña igual que en conteosunif8 (coherencia de claves).
            int? campanaEfectiva = campanaId ?? await ObtenerCampanaActivaId();
            if (!campanaEfectiva.HasValue)
            {
                Response.StatusCode = 400;
                await Response.WriteAsync(
                    "No hay campaña activa y no se indicó ?campanaId=.", cancellationToken);
                return;
            }

            // ── Cabeceras SSE ──
            Response.Headers["Content-Type"] = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["Connection"] = "keep-alive";
            // Desactiva el buffering de IIS/proxies: cada evento debe salir al instante,
            // no acumularse. Sin esto, in-process bajo IIS puede retener la respuesta.
            Response.Headers["X-Accel-Buffering"] = "no";

            // Registrarse en el hub: quedamos apuntados a esta agencia+campaña.
            var (clienteId, reader) = _sseHub.Registrar(agenciaId, campanaEfectiva.Value);

            _logger.LogInformation(
                "SSE conectado: cliente {ClienteId}, agencia {Agencia}, campaña {Campana}. Total: {Total}",
                clienteId, agenciaId, campanaEfectiva.Value, _sseHub.TotalClientes);

            try
            {
                // Evento inicial: confirma al cliente que la conexión está viva.
                await EscribirEventoSse("conectado", "ok", cancellationToken);

                // Ping periódico (cada 20s) para que proxies/IIS no corten por inactividad.
                using var pingTimer = new PeriodicTimer(TimeSpan.FromSeconds(20));
                var pingTask = MandarPings(pingTimer, cancellationToken);

                // Bucle principal: espera avisos del hub y los reenvía al navegador.
                await foreach (var mensaje in reader.ReadAllAsync(cancellationToken))
                {
                    // 'conteo' es el nombre de evento que escucha el EventSource en Angular.
                    await EscribirEventoSse("conteo", mensaje, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Normal: el cliente cerró la pestaña o navegó fuera.
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SSE cliente {ClienteId} terminó con error.", clienteId);
            }
            finally
            {
                _sseHub.Quitar(clienteId);
                _logger.LogInformation(
                    "SSE desconectado: cliente {ClienteId}. Total: {Total}",
                    clienteId, _sseHub.TotalClientes);
            }
        }

        // Escribe un evento SSE con formato estándar y hace flush inmediato.
        private async Task EscribirEventoSse(string evento, string data, CancellationToken ct)
        {
            // Formato SSE:  "event: <nombre>\ndata: <payload>\n\n"
            await Response.WriteAsync($"event: {evento}\n", ct);
            await Response.WriteAsync($"data: {data}\n\n", ct);
            await Response.Body.FlushAsync(ct);   // clave: fuerza el envío ya, sin buffer
        }

        // Manda un evento 'ping' cada 20s para mantener viva la conexión.
        private async Task MandarPings(PeriodicTimer timer, CancellationToken ct)
        {
            try
            {
                while (await timer.WaitForNextTickAsync(ct))
                {
                    await EscribirEventoSse("ping", DateTime.UtcNow.ToString("O"), ct);
                }
            }
            catch (OperationCanceledException) { /* cierre normal */ }
            catch (Exception) { /* si falla el ping, el bucle principal ya cerrará */ }
        }

        [HttpGet("conteosunif8")]
        public async Task<IActionResult> GetConteosUnif8(
            [FromQuery] int? agenciaId = null,
            [FromQuery] int? campanaId = null)
        {
            // Resolver campaña ANTES del cache (un BadRequest no debe cachearse)
            int? campanaEfectiva = campanaId ?? await ObtenerCampanaActivaId();
            if (!campanaEfectiva.HasValue)
            {
                return BadRequest(
                    "No hay ninguna campaña activa y no se indicó ?campanaId=. " +
                    "Active una campaña o envíe el parámetro explícitamente.");
            }

            // Clave por agencia+campaña: N usuarios de la misma agencia comparten 1 ejecución.
            string cacheKey = $"conteosunif8:{(agenciaId?.ToString() ?? "all")}:{campanaEfectiva.Value}";

            try
            {
                var resultado = await _cache.GetOrCreateAsync(cacheKey, async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(2);
                    return await EjecutarConteosUnif8(agenciaId, campanaEfectiva.Value);
                });

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener los conteos agrupados",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }



        // Cuerpo real (sin cache). El wrapper GetConteosUnif8 lo envuelve en IMemoryCache.
        private async Task<object> EjecutarConteosUnif8(int? agenciaId, int campanaId)
        {
            var conteosAgrupados = new List<dynamic>();

            // ✅ FIX 1: whereClause SOLO para ag_bodega, nunca para ci
            var whereConditions = new List<string>();

            if (agenciaId.HasValue)
            {
                whereConditions.Add("ag_bodega.idagencia::integer = @agenciaId");
            }

            // ✅ CAMPAÑA: el inventario base también se filtra por campaña
            whereConditions.Add("ir.campana_id = @campanaId");

            string whereClause = whereConditions.Count > 0
                ? "WHERE " + string.Join(" AND ", whereConditions)
                : "";

            // ✅ FUERA DE INVENTARIO: filtro de agencia para la 2ª rama del UNION
            // (reutiliza el mismo parámetro @agenciaId, que ya se registra si aplica).
            string orphanAgencyFilter = agenciaId.HasValue
                ? "AND ci.agencia_id = @agenciaId"
                : "";

            string sql = $@"
SELECT * FROM (

    -- 1) INVENTARIO DEL SISTEMA (con o sin conteos) -- consulta original
    SELECT
        COALESCE(MAX(ci.agencia_id), ag_bodega.id) as agencia_id,
        MAX(ci.repuesto_id) as repuesto_id,
        COALESCE(TRIM(MAX(ci.codigo_interno_agencia)), TRIM(ir.ARTICULO)) as codigo_interno_agencia,
        MAX(ci.campana_id) as campana_id,

        COALESCE(SUM(ci.cantidad_contada), 0) as cantidad_total,
        COALESCE(SUM(ci.valor_total), 0) as valor_total_acumulado,
        AVG(ci.precio_unitario) as precio_unitario_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
        STRING_AGG(DISTINCT ci.estado_producto, ', ') FILTER (WHERE ci.estado_producto IS NOT NULL) as estados,
        STRING_AGG(DISTINCT ci.unidad, ', ') FILTER (WHERE ci.unidad IS NOT NULL) as unidades,
        STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
        STRING_AGG(DISTINCT ci.usuario_contador, ', ') FILTER (WHERE ci.usuario_contador IS NOT NULL) as usuarios,
        STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) FILTER (WHERE ci.id IS NOT NULL) as ids_conteos,

        STRING_AGG(
            ci.ubicacion || ': ' || COALESCE(ci.cantidad_contada, 0)::text || ' uds' ||
            ' (Usuario: ' || COALESCE(u.nombre_completo, ci.usuario_contador, '-') ||
            ', Fecha: ' || TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')',
            ' | '
            ORDER BY ci.fecha_conteo DESC
        ) FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones_detalle,

        JSON_AGG(
            JSON_BUILD_OBJECT(
                'id',               ci.id,
                'usuario_contador', ci.usuario_contador,
                'ubicacion',        COALESCE(ci.ubicacion, '-'),
                'cantidad',         COALESCE(ci.cantidad_contada, 0),
                'usuario',          COALESCE(u.nombre_completo, ci.usuario_contador, '-'),
                'fecha',            TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI'),
                'estado_producto',  ci.estado_producto,
                'observaciones',    ci.observaciones
            )
            ORDER BY ci.fecha_conteo DESC
        ) FILTER (WHERE ci.id IS NOT NULL)::text as conteos_detalle,

        AVG(ci.latitud) as latitud,
        AVG(ci.longitud) as longitud,
        BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
        STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
        COUNT(ci.id) FILTER (WHERE ci.id IS NOT NULL) as total_registros_conteo,

        COALESCE(ir.STOCK, 0) as stock_sistema,
        COALESCE(ir.STOCK_RESERVADO, 0) as stock_reservado,
        COALESCE(ir.STOCK_DISPONIBLE, 0) as stock_disponible,
        ir.OFICINA,
        ir.BODEGA,
        ir.CLASE,
        ir.GRUPO,
        ir.NOMBRE as nombre_articulo,
        ir.UBICACION as ubicacion_sistema,
        ir.LINEA_COMPETENCIA,
        ir.COSTO_UNI,
        ir.COSTO_TOTAL as costo_total_sistema,
        ir.COSTO_PROMEDIO,
        ir.PRECIO_SIN_IVA,
        ir.DESCUENTO_MAXIMO,
        ir.PRIMERA_FECHA_COMPRA,
        ir.ULTIMA_FECHA_COMPRA,
        ir.ULTIMA_FECHA_VENTA,
        ir.CANT_VENDIDA_ULT_MES,
        ir.NUMERO_DE_TRANSFERENCIAS,
        ir.ARTICULO as articulo_sistema,

        COALESCE(SUM(ci.cantidad_contada), 0) - COALESCE(ir.STOCK_DISPONIBLE, 0) as diferencia_stock,

        CASE
            WHEN ir.ARTICULO IS NULL AND COALESCE(SUM(ci.cantidad_contada), 0) > 0 THEN 'FUERA_INVENTARIO'
            WHEN COALESCE(SUM(ci.cantidad_contada), 0) > COALESCE(ir.STOCK_DISPONIBLE, 0) THEN 'SOBRANTE'
            WHEN COALESCE(SUM(ci.cantidad_contada), 0) < COALESCE(ir.STOCK_DISPONIBLE, 0) THEN 'FALTANTE'
            WHEN COALESCE(SUM(ci.cantidad_contada), 0) = COALESCE(ir.STOCK_DISPONIBLE, 0) THEN 'EXACTO'
            ELSE 'NO_CONTADO'
        END as estado_inventario,

        MAX(ag_conteo.codigo_agencia) as codigo_agencia_conteo,
        MAX(ag_conteo.nombre) as nombre_agencia_conteo,
        ag_bodega.codigo_agencia as codigo_agencia_bodega,
        ag_bodega.nombre as nombre_agencia_bodega,

        BOOL_OR(ci.id IS NOT NULL) as fue_contado
    FROM
        public.inventario_repuestos ir
    INNER JOIN
        public.agencias ag_bodega ON TRIM(ir.bodega_id) = TRIM(ag_bodega.codigo_agencia::text)
    LEFT JOIN
        conteos_inventario ci
        ON TRIM(ci.codigo_interno_agencia) = TRIM(ir.ARTICULO)
        AND ci.agencia_id = ag_bodega.idagencia::integer
        AND ci.usuario_contador <> 'undefined'
        AND (@campanaId::integer IS NULL OR ci.campana_id = @campanaId)
    LEFT JOIN vw_contadores_campana u
        ON  ci.usuario_contador::integer = u.idimport
        AND ci.campana_id = u.campana_id
        AND ci.agencia_id = u.agencia_id
        AND ci.fecha_conteo >= u.fecha_asignacion
        AND (u.fecha_baja IS NULL OR ci.fecha_conteo < u.fecha_baja)
    LEFT JOIN
        public.agencias ag_conteo ON ci.agencia_id = ag_conteo.idagencia::integer
    {whereClause}
    GROUP BY
        ag_bodega.id,
        ir.ARTICULO,
        ir.STOCK, ir.STOCK_RESERVADO, ir.STOCK_DISPONIBLE, ir.OFICINA, ir.BODEGA, ir.CLASE, ir.GRUPO,
        ir.NOMBRE, ir.UBICACION, ir.LINEA_COMPETENCIA, ir.COSTO_UNI, ir.COSTO_TOTAL, ir.COSTO_PROMEDIO,
        ir.PRECIO_SIN_IVA, ir.DESCUENTO_MAXIMO, ir.PRIMERA_FECHA_COMPRA, ir.ULTIMA_FECHA_COMPRA,
        ir.ULTIMA_FECHA_VENTA, ir.CANT_VENDIDA_ULT_MES, ir.NUMERO_DE_TRANSFERENCIAS,
        ag_bodega.codigo_agencia,
        ag_bodega.nombre

    UNION ALL

    -- 2) FUERA DE INVENTARIO: conteos cuyo codigo NO existe en inventario_repuestos
    --    para la campaña. Mismas columnas / orden / tipos que la rama de arriba.
    SELECT
        MAX(ci.agencia_id) as agencia_id,
        MAX(ci.repuesto_id) as repuesto_id,
        TRIM(MAX(ci.codigo_interno_agencia)) as codigo_interno_agencia,
        MAX(ci.campana_id) as campana_id,

        COALESCE(SUM(ci.cantidad_contada), 0) as cantidad_total,
        COALESCE(SUM(ci.valor_total), 0) as valor_total_acumulado,
        AVG(ci.precio_unitario) as precio_unitario_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
        STRING_AGG(DISTINCT ci.estado_producto, ', ') FILTER (WHERE ci.estado_producto IS NOT NULL) as estados,
        STRING_AGG(DISTINCT ci.unidad, ', ') FILTER (WHERE ci.unidad IS NOT NULL) as unidades,
        STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
        STRING_AGG(DISTINCT ci.usuario_contador, ', ') FILTER (WHERE ci.usuario_contador IS NOT NULL) as usuarios,
        STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) FILTER (WHERE ci.id IS NOT NULL) as ids_conteos,

        STRING_AGG(
            ci.ubicacion || ': ' || COALESCE(ci.cantidad_contada, 0)::text || ' uds' ||
            ' (Usuario: ' || COALESCE(u.nombre_completo, ci.usuario_contador, '-') ||
            ', Fecha: ' || TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')',
            ' | '
            ORDER BY ci.fecha_conteo DESC
        ) FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones_detalle,

        JSON_AGG(
            JSON_BUILD_OBJECT(
                'id',               ci.id,
                'usuario_contador', ci.usuario_contador,
                'ubicacion',        COALESCE(ci.ubicacion, '-'),
                'cantidad',         COALESCE(ci.cantidad_contada, 0),
                'usuario',          COALESCE(u.nombre_completo, ci.usuario_contador, '-'),
                'fecha',            TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI'),
                'estado_producto',  ci.estado_producto,
                'observaciones',    ci.observaciones
            )
            ORDER BY ci.fecha_conteo DESC
        ) FILTER (WHERE ci.id IS NOT NULL)::text as conteos_detalle,

        AVG(ci.latitud) as latitud,
        AVG(ci.longitud) as longitud,
        BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
        STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
        COUNT(ci.id) FILTER (WHERE ci.id IS NOT NULL) as total_registros_conteo,

        0::numeric as stock_sistema,
        0::numeric as stock_reservado,
        0::numeric as stock_disponible,
        NULL::text as OFICINA,
        NULL::text as BODEGA,
        NULL::text as CLASE,
        NULL::text as GRUPO,
        NULL::text as nombre_articulo,
        NULL::text as ubicacion_sistema,
        NULL::text as LINEA_COMPETENCIA,
        NULL::numeric as COSTO_UNI,
        NULL::numeric as costo_total_sistema,
        NULL::numeric as COSTO_PROMEDIO,
        NULL::numeric as PRECIO_SIN_IVA,
        NULL::numeric as DESCUENTO_MAXIMO,
        NULL::timestamp as PRIMERA_FECHA_COMPRA,
        NULL::timestamp as ULTIMA_FECHA_COMPRA,
        NULL::timestamp as ULTIMA_FECHA_VENTA,
        NULL::integer as CANT_VENDIDA_ULT_MES,
        NULL::integer as NUMERO_DE_TRANSFERENCIAS,
        NULL::text as articulo_sistema,

        COALESCE(SUM(ci.cantidad_contada), 0) - 0::numeric as diferencia_stock,

        'FUERA_INVENTARIO'::text as estado_inventario,

        MAX(ag.codigo_agencia)::text as codigo_agencia_conteo,
        MAX(ag.nombre) as nombre_agencia_conteo,
        MAX(ag.codigo_agencia)::text as codigo_agencia_bodega,
        MAX(ag.nombre) as nombre_agencia_bodega,

        BOOL_OR(ci.id IS NOT NULL) as fue_contado
    FROM
        conteos_inventario ci
    LEFT JOIN vw_contadores_campana u
        ON  ci.usuario_contador::integer = u.idimport
        AND ci.campana_id = u.campana_id
        AND ci.agencia_id = u.agencia_id
        AND ci.fecha_conteo >= u.fecha_asignacion
        AND (u.fecha_baja IS NULL OR ci.fecha_conteo < u.fecha_baja)
    LEFT JOIN
        public.agencias ag ON ci.agencia_id = ag.idagencia::integer
    WHERE
        ci.campana_id = @campanaId
        AND ci.usuario_contador <> 'undefined'
        {orphanAgencyFilter}
        AND NOT EXISTS (
            SELECT 1
            FROM public.inventario_repuestos ir2
            WHERE TRIM(ir2.ARTICULO) = TRIM(ci.codigo_interno_agencia)
              AND ir2.campana_id = @campanaId
        )
    GROUP BY
        ci.agencia_id,
        TRIM(ci.codigo_interno_agencia)

) resultado
ORDER BY estado_inventario, agencia_id, codigo_interno_agencia;";

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    command.CommandTimeout = 300;

                    // @campanaId siempre tiene valor (resuelto en el wrapper GetConteosUnif8)
                    command.Parameters.AddWithValue("@campanaId", campanaId);

                    if (agenciaId.HasValue)
                        command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var agId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                            var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));
                            var fueContado = reader.IsDBNull(reader.GetOrdinal("fue_contado")) ? false : reader.GetBoolean(reader.GetOrdinal("fue_contado"));

                            int[] idsConteos = null;
                            if (!reader.IsDBNull(reader.GetOrdinal("ids_conteos")))
                            {
                                idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));
                            }

                            // ✅ FIX: deserializar a DTO concreto (POCO).
                            var conteosDetalle = new List<ConteoDetalleUbicacionItemDto>();
                            var ordConteosDetalle = reader.GetOrdinal("conteos_detalle");
                            if (!reader.IsDBNull(ordConteosDetalle))
                            {
                                try
                                {
                                    var jsonDetalle = reader.GetString(ordConteosDetalle);
                                    conteosDetalle = System.Text.Json.JsonSerializer
                                        .Deserialize<List<ConteoDetalleUbicacionItemDto>>(jsonDetalle)
                                        ?? new List<ConteoDetalleUbicacionItemDto>();
                                }
                                catch
                                {
                                    conteosDetalle = new List<ConteoDetalleUbicacionItemDto>();
                                }
                            }

                            var estadoInventario = reader.IsDBNull(reader.GetOrdinal("estado_inventario"))
                                ? "NO_CONTADO"
                                : reader.GetString(reader.GetOrdinal("estado_inventario"));

                            var cantidadContada = reader.GetInt32(reader.GetOrdinal("cantidad_total"));
                            var stockDisponible = reader.GetDecimal(reader.GetOrdinal("stock_disponible"));
                            var diferencia = cantidadContada - stockDisponible;

                            conteosAgrupados.Add(new
                            {
                                agencia_id = agId,
                                repuesto_id = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("repuesto_id")),
                                codigo_interno_agencia = codigoInterno,
                                articulo_sistema = reader.IsDBNull(reader.GetOrdinal("articulo_sistema")) ? null : reader.GetString(reader.GetOrdinal("articulo_sistema")),
                                campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),

                                fue_contado = fueContado,
                                estado_inventario = estadoInventario,

                                es_faltante = estadoInventario == "FALTANTE",
                                es_sobrante = estadoInventario == "SOBRANTE",
                                es_fuera_inventario = estadoInventario == "FUERA_INVENTARIO",
                                es_exacto = estadoInventario == "EXACTO",

                                cantidad_contada = cantidadContada,
                                stock_sistema_disponible = stockDisponible,
                                diferencia_stock = diferencia,
                                diferencia_absoluta = Math.Abs(diferencia),
                                cantidad_faltante = diferencia < 0 ? Math.Abs(diferencia) : 0,
                                cantidad_sobrante = diferencia > 0 ? diferencia : 0,

                                precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),

                                valor_diferencia = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio"))
                                    ? (decimal?)null
                                    : Math.Abs(diferencia) * reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),

                                ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                usuarios_nombres = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),

                                conteos_detalle = conteosDetalle,

                                latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                total_registros_conteo = reader.GetInt64(reader.GetOrdinal("total_registros_conteo")),
                                ids_conteos_originales = idsConteos ?? new int[0],
                                numero_conteos = idsConteos?.Length ?? 0,

                                stock_sistema = reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                stock_reservado = reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                imagenes = new List<object>()
                            });
                        }
                    }
                }

                // ── BLOQUE DE IMÁGENES ───────────────────────────────────────────────
                if (conteosAgrupados.Count > 0)
                {
                    var todosLosIds = conteosAgrupados
                        .Where(c => c.ids_conteos_originales != null && ((int[])c.ids_conteos_originales).Length > 0)
                        .SelectMany(c => (int[])c.ids_conteos_originales)
                        .Distinct()
                        .ToArray();

                    if (todosLosIds.Length > 0)
                    {
                        string sqlImagenes = @"
SELECT 
    id, conteo_id, nombre_archivo, ruta_archivo, tipo_imagen,
    tamano_bytes, formato, resolucion, es_principal, descripcion,
    fecha_subida, usuario_subida, marca_camara, modelo_camara,
    fecha_foto, coordenadas_gps
FROM imagenes_conteo
WHERE conteo_id = ANY(@ids)
ORDER BY conteo_id, es_principal DESC, id ASC";

                        using (var connection2 = new NpgsqlConnection(_connectionString))
                        {
                            await connection2.OpenAsync();
                            using (var command = new NpgsqlCommand(sqlImagenes, connection2))
                            {
                                command.CommandTimeout = 120;
                                command.Parameters.AddWithValue("@ids", todosLosIds);

                                var conteoMap = conteosAgrupados
                                    .SelectMany(agrupado => ((int[])agrupado.ids_conteos_originales)
                                        .Select(id => new { ConteoId = id, Agrupado = agrupado }))
                                    .ToLookup(x => x.ConteoId, x => x.Agrupado);

                                using (var reader = await command.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));
                                        var rutaArchivo = reader.IsDBNull(reader.GetOrdinal("ruta_archivo"))
                                            ? null : reader.GetString(reader.GetOrdinal("ruta_archivo"));

                                        string urlImagen = null;
                                        if (!string.IsNullOrEmpty(rutaArchivo))
                                        {
                                            var rutaNorm = rutaArchivo.Replace('\\', '/');
                                            var idxWwwroot = rutaNorm.LastIndexOf("/wwwroot/", StringComparison.OrdinalIgnoreCase);
                                            urlImagen = idxWwwroot >= 0
                                                ? rutaNorm.Substring(idxWwwroot + "/wwwroot".Length)
                                                : $"/uploads/{conteoId}/{System.IO.Path.GetFileName(rutaNorm)}";
                                        }

                                        foreach (var conteo in conteoMap[conteoId])
                                        {
                                            conteo.imagenes.Add(new
                                            {
                                                id = reader.GetInt32(reader.GetOrdinal("id")),
                                                conteo_id = conteoId,
                                                nombre_archivo = reader.IsDBNull(reader.GetOrdinal("nombre_archivo")) ? null : reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                ruta_archivo = rutaArchivo,
                                                tipo_imagen = reader.IsDBNull(reader.GetOrdinal("tipo_imagen")) ? null : reader.GetString(reader.GetOrdinal("tipo_imagen")),
                                                tamano_bytes = reader.IsDBNull(reader.GetOrdinal("tamano_bytes")) ? (long?)null : reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                formato = reader.IsDBNull(reader.GetOrdinal("formato")) ? null : reader.GetString(reader.GetOrdinal("formato")),
                                                resolucion = reader.IsDBNull(reader.GetOrdinal("resolucion")) ? null : reader.GetString(reader.GetOrdinal("resolucion")),
                                                es_principal = reader.IsDBNull(reader.GetOrdinal("es_principal")) ? false : reader.GetBoolean(reader.GetOrdinal("es_principal")),
                                                descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                                fecha_subida = reader.IsDBNull(reader.GetOrdinal("fecha_subida")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                usuario_subida = reader.IsDBNull(reader.GetOrdinal("usuario_subida")) ? null : reader.GetString(reader.GetOrdinal("usuario_subida")),
                                                marca_camara = reader.IsDBNull(reader.GetOrdinal("marca_camara")) ? null : reader.GetString(reader.GetOrdinal("marca_camara")),
                                                modelo_camara = reader.IsDBNull(reader.GetOrdinal("modelo_camara")) ? null : reader.GetString(reader.GetOrdinal("modelo_camara")),
                                                fecha_foto = reader.IsDBNull(reader.GetOrdinal("fecha_foto")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_foto")),
                                                coordenadas_gps = reader.IsDBNull(reader.GetOrdinal("coordenadas_gps")) ? null : reader.GetString(reader.GetOrdinal("coordenadas_gps")),
                                                url_imagen = urlImagen,
                                                tiene_gps = !reader.IsDBNull(reader.GetOrdinal("coordenadas_gps"))
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                // ── FIN BLOQUE DE IMÁGENES ───────────────────────────────────────────
            }

            // Estadísticas
            var totalRegistros = conteosAgrupados.Count;
            var totalContados = conteosAgrupados.Count(c => c.fue_contado);
            var totalNoContados = totalRegistros - totalContados;
            var totalExactos = conteosAgrupados.Count(c => c.estado_inventario == "EXACTO");
            var totalFaltantes = conteosAgrupados.Count(c => c.estado_inventario == "FALTANTE");
            var totalSobrantes = conteosAgrupados.Count(c => c.estado_inventario == "SOBRANTE");
            var totalFueraInventario = conteosAgrupados.Count(c => c.estado_inventario == "FUERA_INVENTARIO");

            var valorTotalFaltantes = conteosAgrupados
                .Where(c => c.estado_inventario == "FALTANTE" && c.valor_diferencia != null)
                .Sum(c => (decimal)c.valor_diferencia);

            var valorTotalSobrantes = conteosAgrupados
                .Where(c => c.estado_inventario == "SOBRANTE" && c.valor_diferencia != null)
                .Sum(c => (decimal)c.valor_diferencia);

            // Se DEVUELVE el objeto (no Ok()); el wrapper GetConteosUnif8 lo envuelve en Ok().
            return new
            {
                filtros_aplicados = new { agencia_id = agenciaId, campana_id = campanaId },
                total_registros = totalRegistros,
                total_contados = totalContados,
                total_no_contados = totalNoContados,
                porcentaje_contado = totalRegistros > 0
                    ? Math.Round((decimal)totalContados / totalRegistros * 100, 2) : 0,
                estadisticas_inventario = new
                {
                    total_exactos = totalExactos,
                    total_faltantes = totalFaltantes,
                    total_sobrantes = totalSobrantes,
                    total_fuera_inventario = totalFueraInventario,
                    porcentaje_exactos = totalContados > 0 ? Math.Round((decimal)totalExactos / totalContados * 100, 2) : 0,
                    porcentaje_faltantes = totalContados > 0 ? Math.Round((decimal)totalFaltantes / totalContados * 100, 2) : 0,
                    porcentaje_sobrantes = totalContados > 0 ? Math.Round((decimal)totalSobrantes / totalContados * 100, 2) : 0,
                    porcentaje_fuera_inventario = totalContados > 0 ? Math.Round((decimal)totalFueraInventario / totalContados * 100, 2) : 0,
                    valor_total_faltantes = valorTotalFaltantes,
                    valor_total_sobrantes = valorTotalSobrantes,
                    impacto_monetario_total = valorTotalFaltantes + valorTotalSobrantes
                },
                datos = conteosAgrupados
            };
        }

        // ✅ NUEVO: endpoint de respaldo que sirve la imagen directamente por su ID,
        // leyendo la ruta física desde la tabla imagenes_conteo.
        // Úsalo si NO tienes app.UseStaticFiles() habilitado en Program.cs
        // (sin static files, las URLs /uploads/... devuelven 404).
        [HttpGet("imagenconteo/{imagenId:int}")]
        public async Task<IActionResult> GetImagenConteo(int imagenId)
        {
            try
            {
                string ruta = null;
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(
                        "SELECT ruta_archivo FROM imagenes_conteo WHERE id = @id", connection))
                    {
                        command.Parameters.AddWithValue("@id", imagenId);
                        var result = await command.ExecuteScalarAsync();
                        ruta = result as string;
                    }
                }

                if (string.IsNullOrEmpty(ruta) || !System.IO.File.Exists(ruta))
                    return NotFound(new { error = "Imagen no encontrada", imagen_id = imagenId, ruta });

                var ext = System.IO.Path.GetExtension(ruta).ToLowerInvariant();
                var contentType = ext switch
                {
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".webp" => "image/webp",
                    ".bmp" => "image/bmp",
                    _ => "image/jpeg"   // .jpg, .jpeg, .jfif
                };

                var bytes = await System.IO.File.ReadAllBytesAsync(ruta);
                return File(bytes, contentType);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error al servir la imagen", mensaje = ex.Message });
            }
        }

        // ✅ NUEVO: DTO del detalle de cada conteo individual por ubicación.
        // Colocar dentro de la clase del controller (o en el mismo archivo, según tu patrón).
        // Los nombres de propiedad están en snake_case minúscula para que coincidan EXACTO
        // con las claves del JSON_BUILD_OBJECT del SQL y salgan igual en la respuesta,
        // tanto con System.Text.Json como con Newtonsoft.
        public class ConteoDetalleUbicacionItemDto
        {
            public int? id { get; set; }                 // ✅ NUEVO: id del conteo individual
            public string usuario_contador { get; set; } // ✅ NUEVO: id numérico del usuario (string)
            public string ubicacion { get; set; }
            public decimal? cantidad { get; set; }
            public string usuario { get; set; }
            public string fecha { get; set; }
            public string estado_producto { get; set; }
            public string observaciones { get; set; }
        }




        // ✅ NUEVO: DTO del detalle de cada conteo individual por ubicación.
        // Colocar dentro de la clase del controller (o en el mismo archivo, según tu patrón).
        // Los nombres de propiedad están en snake_case minúscula para que coincidan EXACTO
        // con las claves del JSON_BUILD_OBJECT del SQL y salgan igual en la respuesta,
        // tanto con System.Text.Json como con Newtonsoft.


        [HttpGet("conteosunif9")]
        public async Task<IActionResult> GetConteosUnif9(
    [FromQuery] int? agenciaId = null,
    [FromQuery] int? campanaId = null)
        {
            var conteosAgrupados = new List<dynamic>();

            var whereConditions = new List<string>();

            if (agenciaId.HasValue)
            {
                whereConditions.Add("ag_bodega.idagencia::integer = @agenciaId");
            }

            if (campanaId.HasValue)
            {
                whereConditions.Add("ci.campana_id = @campanaId");
            }

            string whereClause = whereConditions.Count > 0
                ? "WHERE " + string.Join(" AND ", whereConditions)
                : "";

            string sql = $@"
SELECT
    COALESCE(MAX(ci.agencia_id), ag_bodega.id) as agencia_id,
    MAX(ci.repuesto_id) as repuesto_id,
    COALESCE(TRIM(MAX(ci.codigo_interno_agencia)), TRIM(ir.ARTICULO)) as codigo_interno_agencia,
    MAX(ci.campana_id) as campana_id,
    
    COALESCE(SUM(ci.cantidad_contada), 0) as cantidad_total,
    COALESCE(SUM(ci.valor_total), 0) as valor_total_acumulado,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') FILTER (WHERE ci.estado_producto IS NOT NULL) as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') FILTER (WHERE ci.unidad IS NOT NULL) as unidades,
    STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') FILTER (WHERE ci.usuario_contador IS NOT NULL) as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_consolidadas,
    MIN(ci.fecha_conteo) as primera_fecha_conteo,
    MAX(ci.fecha_conteo) as ultima_fecha_conteo,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) FILTER (WHERE ci.id IS NOT NULL) as ids_conteos,
    
    STRING_AGG(
        ci.ubicacion || ' (Usuario: ' || ci.usuario_contador || ', Fecha: ' || 
        TO_CHAR(ci.fecha_conteo, 'DD/MM/YYYY HH24:MI') || ')',
        ' | '
        ORDER BY ci.fecha_conteo DESC
    ) FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones_detalle,
    
    AVG(ci.latitud) as latitud,
    AVG(ci.longitud) as longitud,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    COUNT(ci.id) FILTER (WHERE ci.id IS NOT NULL) as total_registros_conteo,
    
    COALESCE(ir.STOCK, 0) as stock_sistema,
    COALESCE(ir.STOCK_RESERVADO, 0) as stock_reservado,
    COALESCE(ir.STOCK_DISPONIBLE, 0) as stock_disponible,
    ir.OFICINA,
    ir.BODEGA,
    ir.CLASE,
    ir.GRUPO,
    ir.NOMBRE as nombre_articulo,
    ir.UBICACION as ubicacion_sistema,
    ir.LINEA_COMPETENCIA,
    ir.COSTO_UNI,
    ir.COSTO_TOTAL as costo_total_sistema,
    ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA,
    ir.DESCUENTO_MAXIMO,
    ir.PRIMERA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA,
    ir.CANT_VENDIDA_ULT_MES,
    ir.NUMERO_DE_TRANSFERENCIAS,
    ir.ARTICULO as articulo_sistema,
    
    COALESCE(SUM(ci.cantidad_contada), 0) - COALESCE(ir.STOCK_DISPONIBLE, 0) as diferencia_stock,
    
    CASE
        WHEN ir.ARTICULO IS NULL AND COALESCE(SUM(ci.cantidad_contada), 0) > 0 THEN 'FUERA_INVENTARIO'
        WHEN COALESCE(SUM(ci.cantidad_contada), 0) > COALESCE(ir.STOCK_DISPONIBLE, 0) THEN 'SOBRANTE'
        WHEN COALESCE(SUM(ci.cantidad_contada), 0) < COALESCE(ir.STOCK_DISPONIBLE, 0) THEN 'FALTANTE'
        WHEN COALESCE(SUM(ci.cantidad_contada), 0) = COALESCE(ir.STOCK_DISPONIBLE, 0) THEN 'EXACTO'
        ELSE 'NO_CONTADO'
    END as estado_inventario,
    
    MAX(ag_conteo.codigo_agencia) as codigo_agencia_conteo,
    MAX(ag_conteo.nombre) as nombre_agencia_conteo,
    ag_bodega.codigo_agencia as codigo_agencia_bodega,
    ag_bodega.nombre as nombre_agencia_bodega,
    
    BOOL_OR(ci.id IS NOT NULL) as fue_contado
FROM
    public.inventario_repuestos ir
INNER JOIN
    public.agencias ag_bodega ON TRIM(ir.bodega_id) = TRIM(ag_bodega.codigo_agencia::text)
LEFT JOIN
    conteos_inventario ci 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(ir.ARTICULO)
    AND ci.agencia_id = ag_bodega.id
LEFT JOIN
    public.usuarios u ON ci.usuario_contador::integer = u.id
LEFT JOIN
    public.agencias ag_conteo ON ci.agencia_id = ag_conteo.id
{whereClause}
AND ci.usuario_contador <> 'undefined'
GROUP BY
    ag_bodega.id,
    ir.ARTICULO,
    ir.STOCK, ir.STOCK_RESERVADO, ir.STOCK_DISPONIBLE, ir.OFICINA, ir.BODEGA, ir.CLASE, ir.GRUPO,
    ir.NOMBRE, ir.UBICACION, ir.LINEA_COMPETENCIA, ir.COSTO_UNI, ir.COSTO_TOTAL, ir.COSTO_PROMEDIO,
    ir.PRECIO_SIN_IVA, ir.DESCUENTO_MAXIMO, ir.PRIMERA_FECHA_COMPRA, ir.ULTIMA_FECHA_COMPRA,
    ir.ULTIMA_FECHA_VENTA, ir.CANT_VENDIDA_ULT_MES, ir.NUMERO_DE_TRANSFERENCIAS,
    ag_bodega.codigo_agencia,
    ag_bodega.nombre
ORDER BY
    estado_inventario, ag_bodega.id, ir.ARTICULO;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 300;

                        if (agenciaId.HasValue)
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);

                        if (campanaId.HasValue)
                            command.Parameters.AddWithValue("@campanaId", campanaId.Value);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var agId = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? 0 : reader.GetInt32(reader.GetOrdinal("agencia_id"));
                                var codigoInterno = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? "" : reader.GetString(reader.GetOrdinal("codigo_interno_agencia"));
                                var fueContado = reader.IsDBNull(reader.GetOrdinal("fue_contado")) ? false : reader.GetBoolean(reader.GetOrdinal("fue_contado"));

                                int[] idsConteos = null;
                                if (!reader.IsDBNull(reader.GetOrdinal("ids_conteos")))
                                {
                                    idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));
                                }

                                var estadoInventario = reader.IsDBNull(reader.GetOrdinal("estado_inventario"))
                                    ? "NO_CONTADO"
                                    : reader.GetString(reader.GetOrdinal("estado_inventario"));

                                var cantidadContada = reader.GetInt32(reader.GetOrdinal("cantidad_total"));
                                var stockDisponible = reader.GetDecimal(reader.GetOrdinal("stock_disponible"));
                                var diferencia = cantidadContada - stockDisponible;

                                conteosAgrupados.Add(new
                                {
                                    agencia_id = agId,
                                    repuesto_id = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("repuesto_id")),
                                    codigo_interno_agencia = codigoInterno,
                                    articulo_sistema = reader.IsDBNull(reader.GetOrdinal("articulo_sistema")) ? null : reader.GetString(reader.GetOrdinal("articulo_sistema")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),

                                    fue_contado = fueContado,
                                    estado_inventario = estadoInventario,

                                    es_faltante = estadoInventario == "FALTANTE",
                                    es_sobrante = estadoInventario == "SOBRANTE",
                                    es_fuera_inventario = estadoInventario == "FUERA_INVENTARIO",
                                    es_exacto = estadoInventario == "EXACTO",

                                    cantidad_contada = cantidadContada,
                                    stock_sistema_disponible = stockDisponible,
                                    diferencia_stock = diferencia,
                                    diferencia_absoluta = Math.Abs(diferencia),
                                    cantidad_faltante = diferencia < 0 ? Math.Abs(diferencia) : 0,
                                    cantidad_sobrante = diferencia > 0 ? diferencia : 0,

                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    valor_total_acumulado = reader.IsDBNull(reader.GetOrdinal("valor_total_acumulado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_acumulado")),

                                    valor_diferencia = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio"))
                                        ? (decimal?)null
                                        : Math.Abs(diferencia) * reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),

                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    usuarios_nombres = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                    observaciones_consolidadas = reader.IsDBNull(reader.GetOrdinal("observaciones_consolidadas")) ? null : reader.GetString(reader.GetOrdinal("observaciones_consolidadas")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    ubicaciones_detalle = reader.IsDBNull(reader.GetOrdinal("ubicaciones_detalle")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_detalle")),
                                    latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                    longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    total_registros_conteo = reader.GetInt64(reader.GetOrdinal("total_registros_conteo")),
                                    ids_conteos_originales = idsConteos ?? new int[0],
                                    numero_conteos = idsConteos?.Length ?? 0,

                                    stock_sistema = reader.GetDecimal(reader.GetOrdinal("stock_sistema")),
                                    stock_reservado = reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    oficina = reader.IsDBNull(reader.GetOrdinal("OFICINA")) ? null : reader.GetString(reader.GetOrdinal("OFICINA")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("BODEGA")) ? null : reader.GetString(reader.GetOrdinal("BODEGA")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("COSTO_UNI")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_UNI")),
                                    costo_total_sistema = reader.IsDBNull(reader.GetOrdinal("costo_total_sistema")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_total_sistema")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("COSTO_PROMEDIO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("COSTO_PROMEDIO")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("PRECIO_SIN_IVA")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("PRECIO_SIN_IVA")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("DESCUENTO_MAXIMO")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("DESCUENTO_MAXIMO")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PRIMERA_FECHA_COMPRA")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("CANT_VENDIDA_ULT_MES")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("NUMERO_DE_TRANSFERENCIAS")),
                                    codigo_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_conteo")),
                                    nombre_agencia_conteo = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_conteo")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_conteo")),
                                    codigo_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("codigo_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia_bodega")),
                                    nombre_agencia_bodega = reader.IsDBNull(reader.GetOrdinal("nombre_agencia_bodega")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia_bodega")),
                                    imagenes = new List<object>()
                                });
                            }
                        }
                    }

                    // ── BLOQUE DE IMÁGENES MEJORADO ──────────────────────────────────────
                    if (conteosAgrupados.Count > 0)
                    {
                        var todosLosIds = conteosAgrupados
                            .Where(c => c.ids_conteos_originales != null && ((int[])c.ids_conteos_originales).Length > 0)
                            .SelectMany(c => (int[])c.ids_conteos_originales)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            // ✅ CAMBIO: Se agregan todos los campos del esquema imagenes_conteo
                            string sqlImagenes = @"
SELECT 
    id,
    conteo_id,
    nombre_archivo,
    ruta_archivo,
    tipo_imagen,
    tamano_bytes,
    formato,
    resolucion,
    es_principal,
    descripcion,
    fecha_subida,
    usuario_subida,
    marca_camara,
    modelo_camara,
    fecha_foto,
    coordenadas_gps
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, es_principal DESC, id ASC";

                            using (var connection2 = new NpgsqlConnection(_connectionString))
                            {
                                await connection2.OpenAsync();
                                using (var command = new NpgsqlCommand(sqlImagenes, connection2))
                                {
                                    command.CommandTimeout = 120;
                                    command.Parameters.AddWithValue("@ids", todosLosIds);

                                    var conteoMap = conteosAgrupados
                                        .SelectMany(agrupado => ((int[])agrupado.ids_conteos_originales)
                                            .Select(id => new { ConteoId = id, Agrupado = agrupado }))
                                        .ToLookup(x => x.ConteoId, x => x.Agrupado);

                                    using (var reader = await command.ExecuteReaderAsync())
                                    {
                                        while (await reader.ReadAsync())
                                        {
                                            var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));
                                            var rutaArchivo = reader.IsDBNull(reader.GetOrdinal("ruta_archivo"))
                                                ? null
                                                : reader.GetString(reader.GetOrdinal("ruta_archivo"));

                                            var itemsAgrupados = conteoMap[conteoId];
                                            foreach (var conteo in itemsAgrupados)
                                            {
                                                // ✅ CAMBIO: Objeto imagen con todos los campos del esquema
                                                conteo.imagenes.Add(new
                                                {
                                                    id = reader.GetInt32(reader.GetOrdinal("id")),
                                                    conteo_id = conteoId,
                                                    nombre_archivo = reader.IsDBNull(reader.GetOrdinal("nombre_archivo")) ? null : reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                    ruta_archivo = rutaArchivo,
                                                    tipo_imagen = reader.IsDBNull(reader.GetOrdinal("tipo_imagen")) ? null : reader.GetString(reader.GetOrdinal("tipo_imagen")),
                                                    tamano_bytes = reader.IsDBNull(reader.GetOrdinal("tamano_bytes")) ? (long?)null : reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                    formato = reader.IsDBNull(reader.GetOrdinal("formato")) ? null : reader.GetString(reader.GetOrdinal("formato")),
                                                    resolucion = reader.IsDBNull(reader.GetOrdinal("resolucion")) ? null : reader.GetString(reader.GetOrdinal("resolucion")),
                                                    es_principal = reader.IsDBNull(reader.GetOrdinal("es_principal")) ? false : reader.GetBoolean(reader.GetOrdinal("es_principal")),
                                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                                    fecha_subida = reader.IsDBNull(reader.GetOrdinal("fecha_subida")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                    usuario_subida = reader.IsDBNull(reader.GetOrdinal("usuario_subida")) ? null : reader.GetString(reader.GetOrdinal("usuario_subida")),
                                                    marca_camara = reader.IsDBNull(reader.GetOrdinal("marca_camara")) ? null : reader.GetString(reader.GetOrdinal("marca_camara")),
                                                    modelo_camara = reader.IsDBNull(reader.GetOrdinal("modelo_camara")) ? null : reader.GetString(reader.GetOrdinal("modelo_camara")),
                                                    fecha_foto = reader.IsDBNull(reader.GetOrdinal("fecha_foto")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_foto")),
                                                    coordenadas_gps = reader.IsDBNull(reader.GetOrdinal("coordenadas_gps")) ? null : reader.GetString(reader.GetOrdinal("coordenadas_gps")),
                                                    // ✅ NUEVO: URL lista para usar directamente en el frontend
                                                    url_imagen = rutaArchivo != null ? $"/api/imagenes/{rutaArchivo}" : null,
                                                    tiene_gps = !reader.IsDBNull(reader.GetOrdinal("coordenadas_gps"))
                                                });
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    // ── FIN BLOQUE DE IMÁGENES ───────────────────────────────────────────
                }

                // Estadísticas
                var totalRegistros = conteosAgrupados.Count;
                var totalContados = conteosAgrupados.Count(c => c.fue_contado);
                var totalNoContados = totalRegistros - totalContados;
                var totalExactos = conteosAgrupados.Count(c => c.estado_inventario == "EXACTO");
                var totalFaltantes = conteosAgrupados.Count(c => c.estado_inventario == "FALTANTE");
                var totalSobrantes = conteosAgrupados.Count(c => c.estado_inventario == "SOBRANTE");
                var totalFueraInventario = conteosAgrupados.Count(c => c.estado_inventario == "FUERA_INVENTARIO");

                var valorTotalFaltantes = conteosAgrupados
                    .Where(c => c.estado_inventario == "FALTANTE" && c.valor_diferencia != null)
                    .Sum(c => (decimal)c.valor_diferencia);

                var valorTotalSobrantes = conteosAgrupados
                    .Where(c => c.estado_inventario == "SOBRANTE" && c.valor_diferencia != null)
                    .Sum(c => (decimal)c.valor_diferencia);

                return Ok(new
                {
                    filtros_aplicados = new
                    {
                        agencia_id = agenciaId,
                        campana_id = campanaId
                    },

                    total_registros = totalRegistros,
                    total_contados = totalContados,
                    total_no_contados = totalNoContados,
                    porcentaje_contado = totalRegistros > 0
                        ? Math.Round((decimal)totalContados / totalRegistros * 100, 2) : 0,

                    estadisticas_inventario = new
                    {
                        total_exactos = totalExactos,
                        total_faltantes = totalFaltantes,
                        total_sobrantes = totalSobrantes,
                        total_fuera_inventario = totalFueraInventario,

                        porcentaje_exactos = totalContados > 0 ? Math.Round((decimal)totalExactos / totalContados * 100, 2) : 0,
                        porcentaje_faltantes = totalContados > 0 ? Math.Round((decimal)totalFaltantes / totalContados * 100, 2) : 0,
                        porcentaje_sobrantes = totalContados > 0 ? Math.Round((decimal)totalSobrantes / totalContados * 100, 2) : 0,
                        porcentaje_fuera_inventario = totalContados > 0 ? Math.Round((decimal)totalFueraInventario / totalContados * 100, 2) : 0,

                        valor_total_faltantes = valorTotalFaltantes,
                        valor_total_sobrantes = valorTotalSobrantes,
                        impacto_monetario_total = valorTotalFaltantes + valorTotalSobrantes
                    },

                    datos = conteosAgrupados
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener los conteos agrupados",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }


        [HttpGet("conteos-inconsistencias")]
        public async Task<IActionResult> GetConteosInconsistencias([FromQuery] int? agenciaId = null)
        {
            var inconsistencias = new List<dynamic>();

            // Construcción dinámica de la cláusula WHERE para filtrar por agencia
            string whereAgencia = agenciaId.HasValue ? "ci.agencia_id = @agenciaId" : "";

            string sql = $@"
WITH conteos_agrupados AS (
    -- Agrupar todos los conteos por artículo
    SELECT 
        ci.agencia_id,
        TRIM(ci.codigo_interno_agencia) as codigo_articulo,
        ci.campana_id,
        SUM(ci.cantidad_contada) as cantidad_contada_total,
        SUM(ci.valor_total) as valor_contado_total,
        AVG(ci.precio_unitario) as precio_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
        STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion_conteo,
        COUNT(ci.id) as veces_contado,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) as ids_conteos
    FROM conteos_inventario ci
    LEFT JOIN public.usuarios u ON ci.usuario_contador::integer = u.id
    WHERE {whereAgencia}
    GROUP BY ci.agencia_id, TRIM(ci.codigo_interno_agencia), ci.campana_id
),
inventario_sistema AS (
    -- Inventario registrado en el sistema
    SELECT 
        ag.id as agencia_id,
        TRIM(ir.ARTICULO) as codigo_articulo,
        ag.codigo_agencia,
        ag.nombre as nombre_agencia,
        ir.NOMBRE as nombre_articulo,
        ir.STOCK,
        ir.STOCK_DISPONIBLE,
        ir.STOCK_RESERVADO,
        ir.UBICACION as ubicacion_sistema,
        ir.CLASE,
        ir.GRUPO,
        ir.LINEA_COMPETENCIA,
        ir.COSTO_UNI,
        ir.COSTO_TOTAL as valor_sistema,
        ir.COSTO_PROMEDIO,
        ir.PRECIO_SIN_IVA,
        ir.ULTIMA_FECHA_COMPRA,
        ir.ULTIMA_FECHA_VENTA,
        ir.CANT_VENDIDA_ULT_MES
    FROM public.inventario_repuestos ir
    INNER JOIN public.agencias ag ON TRIM(ir.bodega_id) = TRIM(ag.codigo_agencia::text)
    WHERE ag.id = {(agenciaId.HasValue ? "@agenciaId" : "5")}
)

SELECT
    -- IDENTIFICACIÓN
    COALESCE(c.agencia_id, i.agencia_id) as agencia_id,
    COALESCE(c.codigo_articulo, i.codigo_articulo) as codigo_articulo,
    i.nombre_agencia,
    i.codigo_agencia,
    i.nombre_articulo,
    c.descripcion_conteo,
    
    -- CLASIFICACIÓN PRINCIPAL
    CASE 
        -- FUERA DE INVENTARIO: Se contó pero NO existe en el sistema
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL 
        THEN 'FUERA DE INVENTARIO'
        
        -- SOBRANTE: (Cantidad_Contada + Stock_Reservado) > Stock_Sistema
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
             AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN 'SOBRANTE'
        
        -- FALTANTE: (Cantidad_Contada + Stock_Reservado) < Stock_Sistema O no se contó
        WHEN i.codigo_articulo IS NOT NULL 
             AND (c.codigo_articulo IS NULL OR (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK)
        THEN 'FALTANTE'
        
        ELSE 'ERROR'
    END as clasificacion,
    
    -- SUBCATEGORÍA DE FALTANTE
    CASE 
        WHEN i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NULL 
        THEN 'NO CONTADO - EXISTE EN SISTEMA'
        
        WHEN i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NOT NULL 
             AND c.cantidad_contada_total < i.STOCK 
        THEN 'CONTADO PARCIAL - FALTA FÍSICAMENTE'
        
        ELSE NULL
    END as detalle_faltante,
    
    -- CANTIDADES
    COALESCE(ROUND(c.cantidad_contada_total::numeric, 2), 0) as cantidad_contada,
    COALESCE(ROUND(i.STOCK::numeric, 2), 0) as cantidad_sistema,
    COALESCE(ROUND(i.STOCK_RESERVADO::numeric, 2), 0) as stock_reservado,
    COALESCE(ROUND(i.STOCK_DISPONIBLE::numeric, 2), 0) as stock_disponible,
    -- DIFERENCIA CORREGIDA: (Cantidad_Contada + Stock_Reservado) - Stock_Sistema
    ROUND(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - COALESCE(i.STOCK, 0))::numeric, 2) as diferencia,
    ABS(ROUND(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - COALESCE(i.STOCK, 0))::numeric, 2)) as diferencia_absoluta,
    
    -- VALORES MONETARIOS
    COALESCE(ROUND(c.valor_contado_total::numeric, 2), 0) as valor_contado,
    COALESCE(ROUND(i.valor_sistema::numeric, 2), 0) as valor_sistema,
    ROUND((COALESCE(c.valor_contado_total, 0) - COALESCE(i.valor_sistema, 0))::numeric, 2) as diferencia_valor,
    ROUND(i.COSTO_PROMEDIO::numeric, 4) as costo_promedio,
    
    -- IMPACTO FINANCIERO
    CASE 
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL 
        THEN ROUND(c.valor_contado_total::numeric, 2)
        
        WHEN (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN ROUND((((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio))::numeric, 2)
        
        WHEN (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK OR c.codigo_articulo IS NULL
        THEN ROUND(((i.STOCK - (COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0))) * i.COSTO_PROMEDIO)::numeric, 2)
        
        ELSE 0
    END as impacto_financiero,
    
    -- PORCENTAJES
    CASE 
        WHEN i.STOCK > 0 THEN 
            ROUND((((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) / i.STOCK * 100)::numeric, 2)
        ELSE NULL 
    END as porcentaje_diferencia,
    
    -- DETALLES DEL CONTEO
    c.veces_contado,
    c.primera_fecha_conteo,
    c.ultima_fecha_conteo,
    c.usuario_contador,
    c.ubicaciones as ubicaciones_conteo,
    c.ids_conteos,
    
    -- DETALLES DEL SISTEMA
    i.ubicacion_sistema,
    i.CLASE,
    i.GRUPO,
    i.LINEA_COMPETENCIA,
    ROUND(i.COSTO_UNI::numeric, 4) as costo_unitario,
    ROUND(i.PRECIO_SIN_IVA::numeric, 4) as precio_sin_iva,
    i.ULTIMA_FECHA_COMPRA,
    i.ULTIMA_FECHA_VENTA,
    COALESCE(ROUND(i.CANT_VENDIDA_ULT_MES::numeric, 2), 0) as cant_vendida_ult_mes,
    
    -- PRIORIDAD DE ACCIÓN
    CASE 
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL THEN 'CRÍTICA - VERIFICAR'
        WHEN (i.STOCK - (COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0))) * i.COSTO_PROMEDIO > 5000 THEN 'ALTA - GRAN PÉRDIDA'
        WHEN ((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * i.COSTO_PROMEDIO > 5000 THEN 'ALTA - GRAN GANANCIA'
        WHEN ABS(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio)) > 1000 THEN 'MEDIA'
        WHEN ABS(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio)) > 0 THEN 'BAJA'
        ELSE 'NINGUNA'
    END as prioridad_accion,
    
    c.campana_id

FROM conteos_agrupados c
FULL OUTER JOIN inventario_sistema i 
    ON c.codigo_articulo = i.codigo_articulo 
    AND c.agencia_id = i.agencia_id

WHERE 
    (c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL)
    OR (i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NULL)
    OR ((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) != i.STOCK)

ORDER BY
    CASE 
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL THEN 1
        WHEN i.codigo_articulo IS NOT NULL 
             AND (c.codigo_articulo IS NULL OR (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK)
        THEN 2
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
             AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN 3
        ELSE 4
    END,
    ABS(COALESCE(c.valor_contado_total, 0) - COALESCE(i.valor_sistema, 0)) DESC NULLS LAST,
    COALESCE(c.codigo_articulo, i.codigo_articulo);";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 300; // 5 minutos

                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                // IDs de conteos
                                int[] idsConteos = null;
                                if (!reader.IsDBNull(reader.GetOrdinal("ids_conteos")))
                                {
                                    idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));
                                }

                                inconsistencias.Add(new
                                {
                                    // IDENTIFICACIÓN
                                    agencia_id = reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    codigo_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion_conteo = reader.IsDBNull(reader.GetOrdinal("descripcion_conteo")) ? null : reader.GetString(reader.GetOrdinal("descripcion_conteo")),

                                    // CLASIFICACIÓN
                                    clasificacion = reader.GetString(reader.GetOrdinal("clasificacion")),
                                    detalle_faltante = reader.IsDBNull(reader.GetOrdinal("detalle_faltante")) ? null : reader.GetString(reader.GetOrdinal("detalle_faltante")),
                                    prioridad_accion = reader.GetString(reader.GetOrdinal("prioridad_accion")),

                                    // CANTIDADES
                                    cantidad_contada = reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    cantidad_sistema = reader.GetDecimal(reader.GetOrdinal("cantidad_sistema")),
                                    stock_reservado = reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia = reader.GetDecimal(reader.GetOrdinal("diferencia")),
                                    diferencia_absoluta = reader.GetDecimal(reader.GetOrdinal("diferencia_absoluta")),

                                    // VALORES MONETARIOS
                                    valor_contado = reader.GetDecimal(reader.GetOrdinal("valor_contado")),
                                    valor_sistema = reader.GetDecimal(reader.GetOrdinal("valor_sistema")),
                                    diferencia_valor = reader.GetDecimal(reader.GetOrdinal("diferencia_valor")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    impacto_financiero = reader.GetDecimal(reader.GetOrdinal("impacto_financiero")),

                                    // PORCENTAJES
                                    porcentaje_diferencia = reader.IsDBNull(reader.GetOrdinal("porcentaje_diferencia")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("porcentaje_diferencia")),

                                    // DETALLES DEL CONTEO
                                    veces_contado = reader.IsDBNull(reader.GetOrdinal("veces_contado")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("veces_contado")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    usuarios_nombres = reader.GetInt32(reader.GetOrdinal("usuario_contador")),
                                    ubicaciones_conteo = reader.IsDBNull(reader.GetOrdinal("ubicaciones_conteo")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_conteo")),
                                    ids_conteos = idsConteos ?? new int[0],

                                    // DETALLES DEL SISTEMA
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("costo_unitario")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_unitario")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),

                                    // CAMPAÑA
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),

                                    // IMÁGENES (se cargarán después)
                                    imagenes = new List<object>()
                                });
                            }
                        }
                    }

                    // Obtener imágenes de los conteos
                    if (inconsistencias.Count > 0)
                    {
                        var todosLosIds = inconsistencias
                            .Where(c => c.ids_conteos != null && ((int[])c.ids_conteos).Length > 0)
                            .SelectMany(c => (int[])c.ids_conteos)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var command = new NpgsqlCommand(sqlImagenes, connection))
                            {
                                command.CommandTimeout = 120;
                                command.Parameters.AddWithValue("@ids", todosLosIds);

                                var conteoMap = inconsistencias
                                    .SelectMany(item => ((int[])item.ids_conteos).Select(id => new { ConteoId = id, Item = item }))
                                    .ToLookup(x => x.ConteoId, x => x.Item);

                                using (var reader = await command.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));
                                        var items = conteoMap[conteoId];

                                        foreach (var item in items)
                                        {
                                            item.imagenes.Add(new
                                            {
                                                nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                conteo_id = conteoId
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                // Calcular estadísticas
                var totalInconsistencias = inconsistencias.Count;
                var totalFueraInventario = inconsistencias.Count(i => i.clasificacion == "FUERA DE INVENTARIO");
                var totalFaltantes = inconsistencias.Count(i => i.clasificacion == "FALTANTE");
                var totalSobrantes = inconsistencias.Count(i => i.clasificacion == "SOBRANTE");

                var impactoTotal = inconsistencias.Sum(i => (decimal)i.impacto_financiero);
                var impactoPerdida = inconsistencias.Where(i => i.clasificacion == "FALTANTE").Sum(i => (decimal)i.impacto_financiero);
                var impactoGanancia = inconsistencias.Where(i => i.clasificacion == "SOBRANTE").Sum(i => (decimal)i.impacto_financiero);

                return Ok(new
                {
                    agencia_filtrada = agenciaId ?? 5,
                    resumen = new
                    {
                        total_inconsistencias = totalInconsistencias,
                        fuera_de_inventario = totalFueraInventario,
                        faltantes = totalFaltantes,
                        sobrantes = totalSobrantes,
                        impacto_financiero_total = Math.Round(impactoTotal, 2),
                        impacto_perdida = Math.Round(impactoPerdida, 2),
                        impacto_ganancia = Math.Round(impactoGanancia, 2),
                        impacto_neto = Math.Round(impactoGanancia - impactoPerdida, 2)
                    },
                    datos = inconsistencias
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener las inconsistencias de inventario",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }


        [HttpGet("conteos-inconsistencias9")]
        public async Task<IActionResult> GetConteosInconsistencias19([FromQuery] int? agenciaId = null)
        {
            var inconsistencias = new List<dynamic>();

            // Construcción dinámica de la cláusula WHERE para filtrar por agencia
            string whereAgencia = agenciaId.HasValue ? "ci.agencia_id = @agenciaId" : "1=1";

            string sql = $@"
WITH conteos_agrupados AS (
    -- Agrupar todos los conteos por artículo
    SELECT 
        ci.agencia_id,
        TRIM(ci.codigo_interno_agencia) as codigo_articulo,
        ci.campana_id,
        STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuario_contador,
        SUM(ci.cantidad_contada) as cantidad_contada_total,
        SUM(ci.valor_total) as valor_contado_total,
        AVG(ci.precio_unitario) as precio_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
        STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion_conteo,
        COUNT(ci.id) as veces_contado,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) as ids_conteos
    FROM conteos_inventario ci
    LEFT JOIN public.usuarios u ON ci.usuario_contador::integer = u.idimport 
    WHERE {whereAgencia}
    AND ci.usuario_contador <> 'undefined'
    GROUP BY ci.agencia_id, TRIM(ci.codigo_interno_agencia), ci.campana_id
),
inventario_sistema AS (
    -- Inventario registrado en el sistema
    SELECT 
        ag.id as agencia_id,
        TRIM(ir.ARTICULO) as codigo_articulo,
        ag.codigo_agencia,
        ag.nombre as nombre_agencia,
        ir.NOMBRE as nombre_articulo,
        ir.STOCK,
        ir.STOCK_DISPONIBLE,
        ir.STOCK_RESERVADO,
        ir.UBICACION as ubicacion_sistema,
        ir.CLASE,
        ir.GRUPO,
        ir.LINEA_COMPETENCIA,
        ir.COSTO_UNI,
        ir.COSTO_TOTAL as valor_sistema,
        ir.COSTO_PROMEDIO,
        ir.PRECIO_SIN_IVA,
        ir.ULTIMA_FECHA_COMPRA,
        ir.ULTIMA_FECHA_VENTA,
        ir.CANT_VENDIDA_ULT_MES
    FROM public.inventario_repuestos ir
    INNER JOIN public.agencias ag ON TRIM(ir.bodega_id) = TRIM(ag.codigo_agencia::text)
    WHERE {(agenciaId.HasValue ? "ag.id = @agenciaId" : "1=1")}
)

SELECT
    -- IDENTIFICACIÓN
    COALESCE(c.agencia_id, i.agencia_id) as agencia_id,
    COALESCE(c.codigo_articulo, i.codigo_articulo) as codigo_articulo,
    i.nombre_agencia,
    i.codigo_agencia,
    i.nombre_articulo,
    c.descripcion_conteo,
    
    -- CLASIFICACIÓN PRINCIPAL
    CASE 
        -- FUERA DE INVENTARIO: Se contó pero NO existe en el sistema
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL 
        THEN 'FUERA DE INVENTARIO'
        
        -- SOBRANTE: (Cantidad_Contada + Stock_Reservado) > Stock_Sistema
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
             AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN 'SOBRANTE'
        
        -- FALTANTE: (Cantidad_Contada + Stock_Reservado) < Stock_Sistema O no se contó
        WHEN i.codigo_articulo IS NOT NULL 
             AND (c.codigo_articulo IS NULL OR (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK)
        THEN 'FALTANTE'
        
        ELSE 'ERROR'
    END as clasificacion,
    
    -- SUBCATEGORÍA DE FALTANTE
    CASE 
        WHEN i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NULL 
        THEN 'NO CONTADO - EXISTE EN SISTEMA'
        
        WHEN i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NOT NULL 
             AND c.cantidad_contada_total < i.STOCK 
        THEN 'CONTADO PARCIAL - FALTA FÍSICAMENTE'
        
        ELSE NULL
    END as detalle_faltante,
    
    -- CANTIDADES
    COALESCE(ROUND(c.cantidad_contada_total::numeric, 2), 0) as cantidad_contada,
    COALESCE(ROUND(i.STOCK::numeric, 2), 0) as cantidad_sistema,
    COALESCE(ROUND(i.STOCK_RESERVADO::numeric, 2), 0) as stock_reservado,
    COALESCE(ROUND(i.STOCK_DISPONIBLE::numeric, 2), 0) as stock_disponible,
    -- DIFERENCIA CORREGIDA: (Cantidad_Contada + Stock_Reservado) - Stock_Sistema
    ROUND(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - COALESCE(i.STOCK, 0))::numeric, 2) as diferencia,
    ABS(ROUND(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - COALESCE(i.STOCK, 0))::numeric, 2)) as diferencia_absoluta,
    
    -- VALORES MONETARIOS
    COALESCE(ROUND(c.valor_contado_total::numeric, 2), 0) as valor_contado,
    COALESCE(ROUND(i.valor_sistema::numeric, 2), 0) as valor_sistema,
    ROUND((COALESCE(c.valor_contado_total, 0) - COALESCE(i.valor_sistema, 0))::numeric, 2) as diferencia_valor,
    ROUND(i.COSTO_PROMEDIO::numeric, 4) as costo_promedio,
    
    -- IMPACTO FINANCIERO (CORREGIDO CON COALESCE)
    COALESCE(
        CASE 
            WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL 
            THEN ROUND(c.valor_contado_total::numeric, 2)
            
            WHEN (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
            THEN ROUND((((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio, 0))::numeric, 2)
            
            WHEN (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK OR c.codigo_articulo IS NULL
            THEN ROUND(((i.STOCK - (COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0))) * COALESCE(i.COSTO_PROMEDIO, 0))::numeric, 2)
            
            ELSE 0
        END
    , 0) as impacto_financiero,
    
    -- PORCENTAJES
    CASE 
        WHEN i.STOCK > 0 THEN 
            ROUND((((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) / i.STOCK * 100)::numeric, 2)
        ELSE NULL 
    END as porcentaje_diferencia,
    
    -- DETALLES DEL CONTEO
    c.veces_contado,
    c.primera_fecha_conteo,
    c.ultima_fecha_conteo,
    c.ubicaciones as ubicaciones_conteo,
    c.ids_conteos,
    c.usuario_contador,
    c.usuarios_nombres,
    
    -- DETALLES DEL SISTEMA
    i.ubicacion_sistema,
    i.CLASE,
    i.GRUPO,
    i.LINEA_COMPETENCIA,
    ROUND(i.COSTO_UNI::numeric, 4) as costo_unitario,
    ROUND(i.PRECIO_SIN_IVA::numeric, 4) as precio_sin_iva,
    i.ULTIMA_FECHA_COMPRA,
    i.ULTIMA_FECHA_VENTA,
    COALESCE(ROUND(i.CANT_VENDIDA_ULT_MES::numeric, 2), 0) as cant_vendida_ult_mes,
    
    -- PRIORIDAD DE ACCIÓN
    CASE 
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL THEN 'CRÍTICA - VERIFICAR'
        WHEN (i.STOCK - (COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0))) * COALESCE(i.COSTO_PROMEDIO, 0) > 5000 THEN 'ALTA - GRAN PÉRDIDA'
        WHEN ((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, 0) > 5000 THEN 'ALTA - GRAN GANANCIA'
        WHEN ABS(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio, 0)) > 1000 THEN 'MEDIA'
        WHEN ABS(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio, 0)) > 0 THEN 'BAJA'
        ELSE 'NINGUNA'
    END as prioridad_accion,
    
    c.campana_id

FROM conteos_agrupados c
FULL OUTER JOIN inventario_sistema i 
    ON c.codigo_articulo = i.codigo_articulo 
    AND c.agencia_id = i.agencia_id

WHERE 
    -- FUERA DE INVENTARIO: contado pero no existe en sistema
    (c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL)
    OR 
    -- FALTANTE: NO contado pero existe en sistema CON STOCK DISPONIBLE > 0
    (i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NULL AND i.STOCK_DISPONIBLE > 0)
    OR 
    -- DIFERENCIA: contado con diferencia en cantidades
    (c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
     AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) != i.STOCK)

ORDER BY
    -- Ordenar primero por ubicación (sistema o conteo)
    COALESCE(i.ubicacion_sistema, c.ubicaciones) NULLS LAST,
    -- Luego por tipo de clasificación
    CASE 
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL THEN 1
        WHEN i.codigo_articulo IS NOT NULL 
             AND (c.codigo_articulo IS NULL OR (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK)
        THEN 2
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
             AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN 3
        ELSE 4
    END,
    -- Por impacto financiero
    ABS(COALESCE(c.valor_contado_total, 0) - COALESCE(i.valor_sistema, 0)) DESC NULLS LAST,
    -- Por código de artículo
    COALESCE(c.codigo_articulo, i.codigo_articulo);";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 300; // 5 minutos

                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                // IDs de conteos
                                int[] idsConteos = null;
                                if (!reader.IsDBNull(reader.GetOrdinal("ids_conteos")))
                                {
                                    idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));
                                }

                                inconsistencias.Add(new
                                {
                                    // IDENTIFICACIÓN
                                    agencia_id = reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    codigo_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion_conteo = reader.IsDBNull(reader.GetOrdinal("descripcion_conteo")) ? null : reader.GetString(reader.GetOrdinal("descripcion_conteo")),

                                    // CLASIFICACIÓN
                                    clasificacion = reader.GetString(reader.GetOrdinal("clasificacion")),
                                    detalle_faltante = reader.IsDBNull(reader.GetOrdinal("detalle_faltante")) ? null : reader.GetString(reader.GetOrdinal("detalle_faltante")),
                                    prioridad_accion = reader.GetString(reader.GetOrdinal("prioridad_accion")),

                                    // CANTIDADES
                                    cantidad_contada = reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    cantidad_sistema = reader.GetDecimal(reader.GetOrdinal("cantidad_sistema")),
                                    stock_reservado = reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia = reader.GetDecimal(reader.GetOrdinal("diferencia")),
                                    diferencia_absoluta = reader.GetDecimal(reader.GetOrdinal("diferencia_absoluta")),

                                    // VALORES MONETARIOS
                                    valor_contado = reader.GetDecimal(reader.GetOrdinal("valor_contado")),
                                    valor_sistema = reader.GetDecimal(reader.GetOrdinal("valor_sistema")),
                                    diferencia_valor = reader.GetDecimal(reader.GetOrdinal("diferencia_valor")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    impacto_financiero = reader.IsDBNull(reader.GetOrdinal("impacto_financiero")) ? 0m : reader.GetDecimal(reader.GetOrdinal("impacto_financiero")),

                                    // PORCENTAJES
                                    porcentaje_diferencia = reader.IsDBNull(reader.GetOrdinal("porcentaje_diferencia")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("porcentaje_diferencia")),

                                    // DETALLES DEL CONTEO
                                    veces_contado = reader.IsDBNull(reader.GetOrdinal("veces_contado")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("veces_contado")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador")) ? null : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                    usuarios_nombres = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                    ubicaciones_conteo = reader.IsDBNull(reader.GetOrdinal("ubicaciones_conteo")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_conteo")),
                                    ids_conteos = idsConteos ?? new int[0],

                                    // DETALLES DEL SISTEMA
                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("costo_unitario")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_unitario")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),

                                    // CAMPAÑA
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),

                                    // IMÁGENES (se cargarán después)
                                    imagenes = new List<object>()
                                });
                            }
                        }
                    }

                    // Obtener imágenes de los conteos
                    if (inconsistencias.Count > 0)
                    {
                        var todosLosIds = inconsistencias
                            .Where(c => c.ids_conteos != null && ((int[])c.ids_conteos).Length > 0)
                            .SelectMany(c => (int[])c.ids_conteos)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var command = new NpgsqlCommand(sqlImagenes, connection))
                            {
                                command.CommandTimeout = 120;
                                command.Parameters.AddWithValue("@ids", todosLosIds);

                                var conteoMap = inconsistencias
                                    .SelectMany(item => ((int[])item.ids_conteos).Select(id => new { ConteoId = id, Item = item }))
                                    .ToLookup(x => x.ConteoId, x => x.Item);

                                using (var reader = await command.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));
                                        var items = conteoMap[conteoId];

                                        foreach (var item in items)
                                        {
                                            item.imagenes.Add(new
                                            {
                                                nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                conteo_id = conteoId
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                // Calcular estadísticas (CORREGIDO)
                var totalInconsistencias = inconsistencias.Count;
                var totalFueraInventario = inconsistencias.Count(i => i.clasificacion == "FUERA DE INVENTARIO");
                var totalFaltantes = inconsistencias.Count(i => i.clasificacion == "FALTANTE");
                var totalSobrantes = inconsistencias.Count(i => i.clasificacion == "SOBRANTE");

                var impactoTotal = inconsistencias.Sum(i => (decimal)i.impacto_financiero);
                var impactoPerdida = inconsistencias.Where(i => i.clasificacion == "FALTANTE").Sum(i => (decimal)i.impacto_financiero);
                var impactoGanancia = inconsistencias.Where(i => i.clasificacion == "SOBRANTE").Sum(i => (decimal)i.impacto_financiero);

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    resumen = new
                    {
                        total_inconsistencias = totalInconsistencias,
                        fuera_de_inventario = totalFueraInventario,
                        faltantes = totalFaltantes,
                        sobrantes = totalSobrantes,
                        impacto_financiero_total = Math.Round(impactoTotal, 2),
                        impacto_perdida = Math.Round(impactoPerdida, 2),
                        impacto_ganancia = Math.Round(impactoGanancia, 2),
                        impacto_neto = Math.Round(impactoGanancia - impactoPerdida, 2)
                    },
                    datos = inconsistencias
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener las inconsistencias de inventario",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }


        [HttpGet("conteos-inconsistencias19")]
        public async Task<IActionResult> GetConteosInconsistencias191([FromQuery] int? agenciaId = null)
        {
            var inconsistencias = new List<dynamic>();
            var reconteosDetalle = new List<dynamic>(); // Lista para los detalles individuales

            // Construcción dinámica de la cláusula WHERE para filtrar por agencia
            string whereAgencia = agenciaId.HasValue ? "ci.agencia_id = @agenciaId" : "1=1";

            string sql = $@"
WITH conteos_agrupados AS (
    -- Agrupar todos los conteos por artículo y sumar TODAS las cantidades contadas (iniciales y de reconteo)
    SELECT 
        ci.agencia_id,
        TRIM(ci.codigo_interno_agencia) as codigo_articulo,
        ci.campana_id,
        STRING_AGG(DISTINCT ci.usuario_contador, ', ') as usuario_contador,
        
        -- *** SOLUCIÓN CLAVE 1: Sumar todas las cantidades contadas sin forzar a cero ***
        SUM(ci.cantidad_contada) as cantidad_contada_total, 
        SUM(ci.valor_total) as valor_contado_total,
        
        AVG(ci.precio_unitario) as precio_promedio,
        STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
        STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
        MIN(ci.fecha_conteo) as primera_fecha_conteo,
        MAX(ci.fecha_conteo) as ultima_fecha_conteo,
        MAX(ci.descripcion) as descripcion_conteo,
        COUNT(ci.id) as veces_contado,
        ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo DESC) as ids_conteos,
        
        -- *** SOLUCIÓN CLAVE 2: Marcar requiere_reconteo_agrupado como TRUE solo si aún no se resuelve ***
        -- Si existe al menos un conteo que AÚN REQUIERE VERIFICACIÓN (requiere_reconteo=TRUE Y motivo_reconteo no está lleno)
        MAX(CASE 
            WHEN ci.requiere_reconteo = TRUE AND (ci.motivo_reconteo IS NULL OR ci.motivo_reconteo = '')
            THEN 1 
            ELSE 0 
        END)::boolean as requiere_reconteo_agrupado 
    FROM conteos_inventario ci
    LEFT JOIN public.usuarios u ON ci.usuario_contador::integer = u.id 
    WHERE {whereAgencia}
        AND ci.usuario_contador <> 'undefined'
    GROUP BY ci.agencia_id, TRIM(ci.codigo_interno_agencia), ci.campana_id
),
inventario_sistema AS (
    -- Inventario registrado en el sistema (Sin cambios)
    SELECT 
        ag.id as agencia_id,
        TRIM(ir.ARTICULO) as codigo_articulo,
        ag.codigo_agencia,
        ag.nombre as nombre_agencia,
        ir.NOMBRE as nombre_articulo,
        ir.STOCK,
        ir.STOCK_DISPONIBLE,
        ir.STOCK_RESERVADO,
        ir.UBICACION as ubicacion_sistema,
        ir.CLASE,
        ir.GRUPO,
        ir.LINEA_COMPETENCIA,
        ir.COSTO_UNI,
        ir.COSTO_TOTAL as valor_sistema,
        ir.COSTO_PROMEDIO,
        ir.PRECIO_SIN_IVA,
        ir.ULTIMA_FECHA_COMPRA,
        ir.ULTIMA_FECHA_VENTA,
        ir.CANT_VENDIDA_ULT_MES
    FROM public.inventario_repuestos ir
    INNER JOIN public.agencias ag ON TRIM(ir.bodega_id) = TRIM(ag.codigo_agencia::text)
    WHERE {(agenciaId.HasValue ? "ag.id = @agenciaId" : "1=1")}
)

SELECT
    -- IDENTIFICACIÓN (Sin cambios)
    COALESCE(c.agencia_id, i.agencia_id) as agencia_id,
    COALESCE(c.codigo_articulo, i.codigo_articulo) as codigo_articulo,
    i.nombre_agencia,
    i.codigo_agencia,
    i.nombre_articulo,
    c.descripcion_conteo,
    
    -- CLASIFICACIÓN PRINCIPAL AJUSTADA
    CASE 
        -- PRIORIDAD 1: Si requiere reconteo y aún no se resuelve
        WHEN c.requiere_reconteo_agrupado = TRUE THEN 'PENDIENTE DE RECONTEO'
        
        -- El resto de las clasificaciones usan la cantidad_contada_total SINCERA
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL THEN 'FUERA DE INVENTARIO'
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
             AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN 'SOBRANTE'
        WHEN i.codigo_articulo IS NOT NULL 
             AND (c.codigo_articulo IS NULL OR (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK)
        THEN 'FALTANTE'
        
        ELSE 'ERROR'
    END as clasificacion,
    
    -- SUBCATEGORÍA DE FALTANTE
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN 'REQUIERE VERIFICACIÓN'
        WHEN i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NULL 
        THEN 'NO CONTADO - EXISTE EN SISTEMA'
        WHEN i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NOT NULL 
             AND c.cantidad_contada_total < i.STOCK 
        THEN 'CONTADO PARCIAL - FALTA FÍSICAMENTE'
        
        ELSE NULL
    END as detalle_faltante,
    
    -- CANTIDADES
    COALESCE(ROUND(c.cantidad_contada_total::numeric, 2), 0) as cantidad_contada,
    COALESCE(ROUND(i.STOCK::numeric, 2), 0) as cantidad_sistema,
    COALESCE(ROUND(i.STOCK_RESERVADO::numeric, 2), 0) as stock_reservado,
    COALESCE(ROUND(i.STOCK_DISPONIBLE::numeric, 2), 0) as stock_disponible,
    
    -- DIFERENCIA: Si requiere reconteo, forzar la diferencia a -STOCK para destacar la necesidad de acción
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN -i.STOCK
        ELSE ROUND(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - COALESCE(i.STOCK, 0))::numeric, 2)
    END as diferencia,
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN ABS(i.STOCK)
        ELSE ABS(ROUND(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - COALESCE(i.STOCK, 0))::numeric, 2))
    END as diferencia_absoluta,
    
    -- VALORES MONETARIOS E IMPACTO FINANCIERO (Lógica ajustada para el caso PENDIENTE DE RECONTEO)
    COALESCE(ROUND(c.valor_contado_total::numeric, 2), 0) as valor_contado,
    COALESCE(ROUND(i.valor_sistema::numeric, 2), 0) as valor_sistema,
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN -COALESCE(i.valor_sistema, 0)
        ELSE ROUND((COALESCE(c.valor_contado_total, 0) - COALESCE(i.valor_sistema, 0))::numeric, 2)
    END as diferencia_valor,
    ROUND(i.COSTO_PROMEDIO::numeric, 4) as costo_promedio,
    
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN COALESCE(ROUND(i.valor_sistema::numeric, 2), 0)
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL 
        THEN ROUND(c.valor_contado_total::numeric, 2)
        WHEN (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) > i.STOCK 
        THEN ROUND((((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio))::numeric, 2)
        WHEN (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) < i.STOCK OR c.codigo_articulo IS NULL
        THEN ROUND(((i.STOCK - (COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0))) * i.COSTO_PROMEDIO)::numeric, 2)
        ELSE 0
    END as impacto_financiero,
    
    -- ... (Resto de campos sin cambios) ...
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN NULL
        WHEN i.STOCK > 0 THEN 
            ROUND((((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) / i.STOCK * 100)::numeric, 2)
        ELSE NULL 
    END as porcentaje_diferencia,
    
    c.veces_contado,
    c.primera_fecha_conteo,
    c.ultima_fecha_conteo,
    c.ubicaciones as ubicaciones_conteo,
    c.ids_conteos,
    c.usuario_contador,
    c.usuarios_nombres,
    c.requiere_reconteo_agrupado,
    
    i.ubicacion_sistema,
    i.CLASE,
    i.GRUPO,
    i.LINEA_COMPETENCIA,
    ROUND(i.COSTO_UNI::numeric, 4) as costo_unitario,
    ROUND(i.PRECIO_SIN_IVA::numeric, 4) as precio_sin_iva,
    i.ULTIMA_FECHA_COMPRA,
    i.ULTIMA_FECHA_VENTA,
    COALESCE(ROUND(i.CANT_VENDIDA_ULT_MES::numeric, 2), 0) as cant_vendida_ult_mes,
    
    CASE 
        WHEN c.requiere_reconteo_agrupado = TRUE THEN 'CRÍTICA - RECONTEO REQUERIDO'
        WHEN c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL THEN 'CRÍTICA - VERIFICAR'
        WHEN (i.STOCK - (COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0))) * i.COSTO_PROMEDIO > 5000 THEN 'ALTA - GRAN PÉRDIDA'
        WHEN ((c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * i.COSTO_PROMEDIO > 5000 THEN 'ALTA - GRAN GANANCIA'
        WHEN ABS(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio)) > 1000 THEN 'MEDIA'
        WHEN ABS(((COALESCE(c.cantidad_contada_total, 0) + COALESCE(i.STOCK_RESERVADO, 0)) - i.STOCK) * COALESCE(i.COSTO_PROMEDIO, c.precio_promedio)) > 0 THEN 'BAJA'
        ELSE 'NINGUNA'
    END as prioridad_accion,
    
    c.campana_id

FROM conteos_agrupados c
FULL OUTER JOIN inventario_sistema i 
    ON c.codigo_articulo = i.codigo_articulo 
    AND c.agencia_id = i.agencia_id

WHERE 
    -- INCLUIR si requiere reconteo pendiente
    c.requiere_reconteo_agrupado = TRUE 
    OR
    (
        -- FUERA DE INVENTARIO
        (c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NULL)
        OR 
        -- FALTANTE (no contado o contado con diferencia)
        (i.codigo_articulo IS NOT NULL AND c.codigo_articulo IS NULL AND i.STOCK_DISPONIBLE > 0)
        OR 
        -- DIFERENCIA (contado con diferencia en cantidades)
        (c.codigo_articulo IS NOT NULL AND i.codigo_articulo IS NOT NULL 
         AND (c.cantidad_contada_total + COALESCE(i.STOCK_RESERVADO, 0)) != i.STOCK)
    )

ORDER BY
    CASE WHEN c.requiere_reconteo_agrupado = TRUE THEN 0 ELSE 1 END,
    COALESCE(c.ubicaciones, i.ubicacion_sistema) NULLS LAST,
    ABS(COALESCE(c.valor_contado_total, 0) - COALESCE(i.valor_sistema, 0)) DESC NULLS LAST,
    COALESCE(c.codigo_articulo, i.codigo_articulo);";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 300;

                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                // ... (Mapeo de Inconsistencias - Se mantiene) ...
                                int[] idsConteos = null;
                                if (!reader.IsDBNull(reader.GetOrdinal("ids_conteos")))
                                {
                                    idsConteos = (int[])reader.GetValue(reader.GetOrdinal("ids_conteos"));
                                }

                                bool requiereReconteo = false;
                                if (!reader.IsDBNull(reader.GetOrdinal("requiere_reconteo_agrupado")))
                                {
                                    requiereReconteo = reader.GetBoolean(reader.GetOrdinal("requiere_reconteo_agrupado"));
                                }

                                inconsistencias.Add(new
                                {
                                    // Mapeo completo de las columnas seleccionadas
                                    agencia_id = reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    codigo_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion_conteo = reader.IsDBNull(reader.GetOrdinal("descripcion_conteo")) ? null : reader.GetString(reader.GetOrdinal("descripcion_conteo")),

                                    clasificacion = reader.GetString(reader.GetOrdinal("clasificacion")),
                                    detalle_faltante = reader.IsDBNull(reader.GetOrdinal("detalle_faltante")) ? null : reader.GetString(reader.GetOrdinal("detalle_faltante")),
                                    prioridad_accion = reader.GetString(reader.GetOrdinal("prioridad_accion")),

                                    cantidad_contada = reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    cantidad_sistema = reader.GetDecimal(reader.GetOrdinal("cantidad_sistema")),
                                    stock_reservado = reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    diferencia = reader.GetDecimal(reader.GetOrdinal("diferencia")),
                                    diferencia_absoluta = reader.GetDecimal(reader.GetOrdinal("diferencia_absoluta")),

                                    valor_contado = reader.GetDecimal(reader.GetOrdinal("valor_contado")),
                                    valor_sistema = reader.GetDecimal(reader.GetOrdinal("valor_sistema")),
                                    diferencia_valor = reader.GetDecimal(reader.GetOrdinal("diferencia_valor")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    impacto_financiero = reader.GetDecimal(reader.GetOrdinal("impacto_financiero")),

                                    porcentaje_diferencia = reader.IsDBNull(reader.GetOrdinal("porcentaje_diferencia")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("porcentaje_diferencia")),

                                    veces_contado = reader.IsDBNull(reader.GetOrdinal("veces_contado")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("veces_contado")),
                                    primera_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("primera_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_conteo")),
                                    ultima_fecha_conteo = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_conteo")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador")) ? null : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                    usuarios_nombres = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                    ubicaciones_conteo = reader.IsDBNull(reader.GetOrdinal("ubicaciones_conteo")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones_conteo")),
                                    ids_conteos = idsConteos ?? new int[0],
                                    requiere_reconteo = requiereReconteo, // Este valor ahora será TRUE si AÚN requiere acción

                                    ubicacion_sistema = reader.IsDBNull(reader.GetOrdinal("ubicacion_sistema")) ? null : reader.GetString(reader.GetOrdinal("ubicacion_sistema")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("CLASE")) ? null : reader.GetString(reader.GetOrdinal("CLASE")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("GRUPO")) ? null : reader.GetString(reader.GetOrdinal("GRUPO")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("LINEA_COMPETENCIA")) ? null : reader.GetString(reader.GetOrdinal("LINEA_COMPETENCIA")),
                                    costo_unitario = reader.IsDBNull(reader.GetOrdinal("costo_unitario")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_unitario")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_COMPRA")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ULTIMA_FECHA_VENTA")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ULTIMA_FECHA_VENTA")),
                                    cant_vendida_ult_mes = reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),

                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),

                                    imagenes = new List<object>()
                                });
                            }
                        }
                    }

                    // --- OBTENER DETALLES DE RECONTEO INDIVIDUAL (Se mantiene la lógica) ---
                    // Solo obtenemos los detalles de los conteos individuales que aún requieren acción.
                    var idsReconteo = inconsistencias
                        .Where(i => i.requiere_reconteo == true)
                        .SelectMany(i => (int[])i.ids_conteos)
                        .Distinct()
                        .ToArray();

                    if (idsReconteo.Length > 0)
                    {
                        // Consulta para obtener los detalles específicos del reconteo de los conteos individuales
                        string sqlReconteos = @"
                    SELECT
                        ci.id,
                        ci.agencia_id,
                        TRIM(ci.codigo_interno_agencia) as codigo_articulo,
                        ci.cantidad_contada,
                        ci.requiere_reconteo,
                        ci.motivo_reconteo,
                        ci.fecha_conteo, 
                        ci.usuario_contador, 
                        ci.cantidad_reconteo,
                        ci.ubicacion,
                        ci.descripcion,
                        ci.unidad
                    FROM
                        conteos_inventario ci
                    WHERE
                        ci.id = ANY(@ids)
                        AND ci.requiere_reconteo = TRUE
                    ORDER BY
                        ci.fecha_conteo DESC";

                        using (var command = new NpgsqlCommand(sqlReconteos, connection))
                        {
                            command.CommandTimeout = 120;
                            command.Parameters.AddWithValue("@ids", idsReconteo);

                            using (var reader = await command.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    reconteosDetalle.Add(new
                                    {
                                        conteo_id_individual = reader.GetInt32(reader.GetOrdinal("id")),
                                        agencia_id = reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                        codigo_articulo = reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                        cantidad_contada_individual = reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                        requiere_reconteo_individual = reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),

                                        // Datos de Reconteo Solicitados
                                        motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                        fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                        usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador")) ? null : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                        cantidad_reconteo_sugerida = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("cantidad_reconteo")),
                                        ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                        descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                        unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad"))
                                    });
                                }
                            }
                        }
                    }
                    // --- FIN: OBTENER DETALLES DE RECONTEO INDIVIDUAL ---


                    // Obtener imágenes de los conteos (Se mantiene la lógica)
                    if (inconsistencias.Count > 0)
                    {
                        var todosLosIds = inconsistencias
                            .Where(c => c.ids_conteos != null && ((int[])c.ids_conteos).Length > 0)
                            .SelectMany(c => (int[])c.ids_conteos)
                            .Distinct()
                            .ToArray();

                        if (todosLosIds.Length > 0)
                        {
                            string sqlImagenes = @"
SELECT 
    nombre_archivo,
    ruta_archivo,
    tamano_bytes,
    fecha_subida,
    conteo_id
FROM 
    imagenes_conteo
WHERE 
    conteo_id = ANY(@ids)
ORDER BY 
    conteo_id, id ASC";

                            using (var command = new NpgsqlCommand(sqlImagenes, connection))
                            {
                                command.CommandTimeout = 120;
                                command.Parameters.AddWithValue("@ids", todosLosIds);

                                var conteoMap = inconsistencias
                                    .SelectMany(item => ((int[])item.ids_conteos).Select(id => new { ConteoId = id, Item = item }))
                                    .ToLookup(x => x.ConteoId, x => x.Item);

                                using (var reader = await command.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));
                                        var items = conteoMap[conteoId];

                                        foreach (var item in items)
                                        {
                                            item.imagenes.Add(new
                                            {
                                                nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                                ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                                tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                                fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                                                conteo_id = conteoId
                                            });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                // ESTADÍSTICAS: (Se mantiene la lógica)
                var totalInconsistencias = inconsistencias.Count;
                var totalRequiereReconteo = inconsistencias.Count(i => i.requiere_reconteo == true);
                var totalFueraInventario = inconsistencias.Count(i => i.clasificacion == "FUERA DE INVENTARIO");
                var totalFaltantes = inconsistencias.Count(i => i.clasificacion == "FALTANTE");
                var totalSobrantes = inconsistencias.Count(i => i.clasificacion == "SOBRANTE");
                var totalPendienteReconteo = inconsistencias.Count(i => i.clasificacion == "PENDIENTE DE RECONTEO");

                var impactoTotal = inconsistencias.Sum(i => (decimal)i.impacto_financiero);
                var impactoPerdida = inconsistencias.Where(i => i.clasificacion == "FALTANTE" || i.clasificacion == "FUERA DE INVENTARIO").Sum(i => (decimal)i.impacto_financiero);
                var impactoGanancia = inconsistencias.Where(i => i.clasificacion == "SOBRANTE").Sum(i => (decimal)i.impacto_financiero);
                var impactoReconteo = inconsistencias.Where(i => i.clasificacion == "PENDIENTE DE RECONTEO").Sum(i => (decimal)i.impacto_financiero);

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    resumen = new
                    {
                        total_inconsistencias = totalInconsistencias,
                        requiere_reconteo = totalRequiereReconteo,
                        fuera_de_inventario = totalFueraInventario,
                        faltantes = totalFaltantes,
                        sobrantes = totalSobrantes,
                        pendiente_reconteo = totalPendienteReconteo,
                        impacto_financiero_total = Math.Round(impactoTotal, 2),
                        impacto_perdida = Math.Round(impactoPerdida, 2),
                        impacto_ganancia = Math.Round(impactoGanancia, 2),
                        impacto_reconteo = Math.Round(impactoReconteo, 2),
                        impacto_neto = Math.Round(impactoGanancia - impactoPerdida, 2)
                    },
                    datos = inconsistencias,
                    detalles_reconteo_individual = reconteosDetalle
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener las inconsistencias de inventario",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        [HttpGet("reconteo-pendientes")]
        public async Task<IActionResult> GetReconteosPendientes([FromQuery] int? agenciaId = null)
        {
            var reconteosPendientes = new List<dynamic>();

            // Construcción dinámica de la cláusula WHERE para filtrar por agencia
            string whereAgencia = agenciaId.HasValue ? "ci.agencia_id = @agenciaId" : "1=1";

            // Consulta SQL optimizada para obtener solo los registros que requieren reconteo y no han sido resueltos
            string sql = $@"
        SELECT
            ci.id,
            ci.agencia_id,
            TRIM(ci.codigo_interno_agencia) as codigo_articulo,
            art.nombre as nombre_articulo,
            ci.cantidad_contada,
            ci.cantidad_reconteo,
            ci.requiere_reconteo,
            ci.motivo_reconteo,
            ci.fecha_conteo, 
            ci.usuario_contador,
            ci.ubicacion,
            ci.descripcion,
            ci.unidad,
            ag.nombre as nombre_agencia,
            ci.campana_id
        FROM
            conteos_inventario ci
        INNER JOIN public.agencias ag ON ci.agencia_id = ag.id
        LEFT JOIN public.inventario_repuestos art ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo) AND TRIM(ag.codigo_agencia) = TRIM(art.bodega_id)
        WHERE
            {whereAgencia}
            AND ci.requiere_reconteo = TRUE
        ORDER BY
            ci.fecha_conteo ASC"; // Los más antiguos primero

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.CommandTimeout = 120;
                        if (agenciaId.HasValue)
                        {
                            command.Parameters.AddWithValue("@agenciaId", agenciaId.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                reconteosPendientes.Add(new
                                {
                                    conteo_id_individual = reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    nombre_agencia = reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    codigo_articulo = reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),

                                    cantidad_contada_inicial = reader.GetDecimal(reader.GetOrdinal("cantidad_contada")), // Cantidad del conteo original que disparó el reconteo
                                    cantidad_reconteo = reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    requiere_reconteo = reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),

                                    motivo_reconteo_actual = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_conteo = reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador")) ? null : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id"))
                                });
                            }
                        }
                    }
                }

                return Ok(new
                {
                    agencia_filtrada = agenciaId,
                    total_pendientes = reconteosPendientes.Count,
                    data = reconteosPendientes
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = "Error al obtener la lista de reconteos pendientes.",
                    mensaje = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        [HttpGet("conteos-inventario11")]
        public async Task<IActionResult> GetConteosInventario([FromQuery] int agenciaId, [FromQuery] bool? requiereReconteo = null)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            string sql = @"
SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    ci.descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de transferencias,
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo,    
    ci.ubicacion,
    ci.unidad,
    ci.observaciones,
    ag.nombre as nombre_agencia,
    ci.campana_id

FROM
    public.inventario_repuestos art
INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
LEFT JOIN conteos_inventario ci 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo) 
    AND ci.agencia_id = ag.id
WHERE
    ag.id = @agenciaId";

            if (requiereReconteo.HasValue)
            {
                sql += " AND ci.requiere_reconteo = @requiereReconteo";
            }

            sql += @"
ORDER BY
    CASE WHEN ci.id IS NULL THEN 1 ELSE 0 END,
    codigo_articulo ASC,
    ci.fecha_conteo ASC,
    ci.fecha_reconteo ASC";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);
                        if (requiereReconteo.HasValue)
                        {
                            command.Parameters.AddWithValue("@requiereReconteo", requiereReconteo.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador")) ? null : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("usuario_reconteo")) ? null : reader.GetString(reader.GetOrdinal("usuario_reconteo")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("costo_promedio"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }


        [HttpGet("conteos-inventarioxx")]
        public async Task<IActionResult> GetConteosInventarioCompletoeexx([FromQuery] int agenciaId)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            string sql = @"
WITH conteos_con_usuarios AS (
    SELECT 
        ci.*,
        CASE 
            WHEN ci.usuario_contador IS NOT NULL 
                     AND ci.usuario_contador <> 'undefined' 
                     AND ci.usuario_contador ~ '^[0-9]+$'
            THEN ci.usuario_contador::integer
            ELSE NULL
        END as usuario_contador_int,
        CASE 
            WHEN ci.usuario_reconteo IS NOT NULL 
                     AND ci.usuario_reconteo <> 'undefined' 
                     AND ci.usuario_reconteo ~ '^[0-9]+$'
            THEN ci.usuario_reconteo::integer
            ELSE NULL
        END as usuario_reconteo_int
    FROM conteos_inventario ci
    WHERE ci.agencia_id = @agenciaId
),
articulos_de_agencia AS (
    SELECT 
        art.*,
        ag.id as agencia_id_interno,
        ag.nombre as nombre_agencia
    FROM public.inventario_repuestos art
    INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
    WHERE ag.idagencia::integer = @agenciaId  -- ✅ FIX: era ag.id
)
SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    COALESCE(ci.descripcion, art.nombre) as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo, 	
    ci.ubicacion as ubicacionconteo,
    ci.unidad as unidad,
    ci.observaciones,
    COALESCE(art.nombre_agencia, 
        (SELECT nombre FROM public.agencias 
         WHERE idagencia::integer = ci.agencia_id)  -- ✅ FIX: era WHERE id = ci.agencia_id
    ) as nombre_agencia, 
    ci.campana_id,
    COALESCE(u_contador.nombre_completo, 
             CASE 
                 WHEN ci.usuario_contador IS NOT NULL AND ci.usuario_contador <> 'undefined' 
                 THEN ci.usuario_contador 
                 ELSE 'Sin asignar' 
             END) as contador,
    COALESCE(u_reconteo.nombre_completo, 
             CASE 
                 WHEN ci.usuario_reconteo IS NOT NULL AND ci.usuario_reconteo <> 'undefined' 
                 THEN ci.usuario_reconteo 
                 ELSE 'Sin asignar' 
             END) as recontador,
    TRUE as tiene_conteo,
    CASE WHEN art.articulo IS NOT NULL THEN TRUE ELSE FALSE END as es_parte_inventario_actual
FROM
    conteos_con_usuarios ci
LEFT JOIN articulos_de_agencia art 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
LEFT JOIN public.usuarios u_contador 
    ON ci.usuario_contador_int = u_contador.idimport 
LEFT JOIN public.usuarios u_reconteo 
    ON ci.usuario_reconteo_int = u_reconteo.idimport

UNION ALL

SELECT
    NULL::integer as id,
    art.agencia_id_interno as agencia_id,
    TRIM(art.articulo) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    art.nombre as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    NULL::numeric as cantidad_contada,
    NULL::character varying as usuario_contador,
    NULL::timestamp as fecha_conteo, 
    NULL::numeric as cantidad_reconteo,
    NULL::character varying as usuario_reconteo,
    NULL::boolean as requiere_reconteo,
    NULL::text as motivo_reconteo,
    NULL::timestamp as fecha_reconteo, 	
    NULL::character varying as ubicacionconteo,
    NULL::character varying as unidad,
    NULL::text as observaciones,
    art.nombre_agencia,
    NULL::integer as campana_id,
    'Sin asignar' as contador,
    'Sin asignar' as recontador,
    FALSE as tiene_conteo,
    TRUE as es_parte_inventario_actual
FROM
    articulos_de_agencia art
WHERE NOT EXISTS (
    SELECT 1 
    FROM conteos_con_usuarios ci 
    WHERE TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
)

ORDER BY
    tiene_conteo DESC,
    codigo_articulo ASC,
    fecha_conteo ASC,
    fecha_reconteo ASC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id")) ? null : reader.GetString(reader.GetOrdinal("bodega_id")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega")) ? null : reader.GetString(reader.GetOrdinal("bodega")),
                                    clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id")) ? null : reader.GetString(reader.GetOrdinal("clase_id")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase")) ? null : reader.GetString(reader.GetOrdinal("clase")),
                                    grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id")) ? null : reader.GetString(reader.GetOrdinal("grupo_id")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo")) ? null : reader.GetString(reader.GetOrdinal("grupo")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id")) ? null : reader.GetString(reader.GetOrdinal("linea_comp_id")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia")) ? null : reader.GetString(reader.GetOrdinal("linea_competencia")),
                                    fob = reader.IsDBNull(reader.GetOrdinal("fob")) ? 0 : reader.GetDecimal(reader.GetOrdinal("fob")),
                                    costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    costo_total = reader.IsDBNull(reader.GetOrdinal("costo_total")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_total")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? 0 : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo")) ? 0 : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("primera_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_compra")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_venta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_venta")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("cant_vendida_ult_mes")) ? 0 : reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("numero_de_transferencias")) ? 0 : reader.GetInt32(reader.GetOrdinal("numero_de_transferencias")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("contador")) ? null : reader.GetString(reader.GetOrdinal("contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("recontador")) ? null : reader.GetString(reader.GetOrdinal("recontador")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    ubicacionconteo = reader.IsDBNull(reader.GetOrdinal("ubicacionconteo")) ? null : reader.GetString(reader.GetOrdinal("ubicacionconteo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    tiene_conteo = reader.GetBoolean(reader.GetOrdinal("tiene_conteo"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }


        [HttpGet("conteos-inventario")]
        public async Task<IActionResult> GetConteosInventarioCompletoee([FromQuery] int agenciaId, [FromQuery] int campanaId) // ✅ AGREGADO campanaId
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }
            if (campanaId <= 0) // ✅ AGREGADO
            {
                return BadRequest("El ID de campaña debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            string sql = @"
WITH conteos_con_usuarios AS (
    SELECT 
        ci.*,
        CASE 
            WHEN ci.usuario_contador IS NOT NULL 
                     AND ci.usuario_contador <> 'undefined' 
                     AND ci.usuario_contador ~ '^[0-9]+$'
            THEN ci.usuario_contador::integer
            ELSE NULL
        END as usuario_contador_int,
        CASE 
            WHEN ci.usuario_reconteo IS NOT NULL 
                     AND ci.usuario_reconteo <> 'undefined' 
                     AND ci.usuario_reconteo ~ '^[0-9]+$'
            THEN ci.usuario_reconteo::integer
            ELSE NULL
        END as usuario_reconteo_int
    FROM conteos_inventario ci
    WHERE ci.agencia_id = @agenciaId
      AND ci.campana_id = @campanaId  -- ✅ AGREGADO
),
articulos_de_agencia AS (
    SELECT 
        art.*,
        ag.id as agencia_id_interno,
        ag.nombre as nombre_agencia
    FROM public.inventario_repuestos art
    INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
    WHERE ag.idagencia::integer = @agenciaId
)
SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    COALESCE(ci.descripcion, art.nombre) as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo, 	
    ci.ubicacion as ubicacionconteo,
    ci.unidad as unidad,
    ci.observaciones,
    COALESCE(art.nombre_agencia, 
        (SELECT nombre FROM public.agencias 
         WHERE idagencia::integer = ci.agencia_id)
    ) as nombre_agencia, 
    ci.campana_id,
    COALESCE(u_contador.nombre_completo, 
             CASE 
                 WHEN ci.usuario_contador IS NOT NULL AND ci.usuario_contador <> 'undefined' 
                 THEN ci.usuario_contador 
                 ELSE 'Sin asignar' 
             END) as contador,
    COALESCE(u_reconteo.nombre_completo, 
             CASE 
                 WHEN ci.usuario_reconteo IS NOT NULL AND ci.usuario_reconteo <> 'undefined' 
                 THEN ci.usuario_reconteo 
                 ELSE 'Sin asignar' 
             END) as recontador,
    TRUE as tiene_conteo,
    CASE WHEN art.articulo IS NOT NULL THEN TRUE ELSE FALSE END as es_parte_inventario_actual
FROM
    conteos_con_usuarios ci
LEFT JOIN articulos_de_agencia art 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
LEFT JOIN public.usuarios u_contador 
    ON ci.usuario_contador_int = u_contador.idimport 
LEFT JOIN public.usuarios u_reconteo 
    ON ci.usuario_reconteo_int = u_reconteo.idimport

UNION ALL

SELECT
    NULL::integer as id,
    art.agencia_id_interno as agencia_id,
    TRIM(art.articulo) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    art.nombre as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    NULL::numeric as cantidad_contada,
    NULL::character varying as usuario_contador,
    NULL::timestamp as fecha_conteo, 
    NULL::numeric as cantidad_reconteo,
    NULL::character varying as usuario_reconteo,
    NULL::boolean as requiere_reconteo,
    NULL::text as motivo_reconteo,
    NULL::timestamp as fecha_reconteo, 	
    NULL::character varying as ubicacionconteo,
    NULL::character varying as unidad,
    NULL::text as observaciones,
    art.nombre_agencia,
    NULL::integer as campana_id,
    'Sin asignar' as contador,
    'Sin asignar' as recontador,
    FALSE as tiene_conteo,
    TRUE as es_parte_inventario_actual
FROM
    articulos_de_agencia art
WHERE NOT EXISTS (
    SELECT 1 
    FROM conteos_con_usuarios ci 
    WHERE TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
)

ORDER BY
    tiene_conteo DESC,
    codigo_articulo ASC,
    fecha_conteo ASC,
    fecha_reconteo ASC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);
                        command.Parameters.AddWithValue("@campanaId", campanaId); // ✅ AGREGADO

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id")) ? null : reader.GetString(reader.GetOrdinal("bodega_id")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega")) ? null : reader.GetString(reader.GetOrdinal("bodega")),
                                    clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id")) ? null : reader.GetString(reader.GetOrdinal("clase_id")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase")) ? null : reader.GetString(reader.GetOrdinal("clase")),
                                    grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id")) ? null : reader.GetString(reader.GetOrdinal("grupo_id")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo")) ? null : reader.GetString(reader.GetOrdinal("grupo")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id")) ? null : reader.GetString(reader.GetOrdinal("linea_comp_id")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia")) ? null : reader.GetString(reader.GetOrdinal("linea_competencia")),
                                    fob = reader.IsDBNull(reader.GetOrdinal("fob")) ? 0 : reader.GetDecimal(reader.GetOrdinal("fob")),
                                    costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    costo_total = reader.IsDBNull(reader.GetOrdinal("costo_total")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_total")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? 0 : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo")) ? 0 : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("primera_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_compra")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_venta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_venta")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("cant_vendida_ult_mes")) ? 0 : reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("numero_de_transferencias")) ? 0 : reader.GetInt32(reader.GetOrdinal("numero_de_transferencias")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("contador")) ? null : reader.GetString(reader.GetOrdinal("contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("recontador")) ? null : reader.GetString(reader.GetOrdinal("recontador")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    ubicacionconteo = reader.IsDBNull(reader.GetOrdinal("ubicacionconteo")) ? null : reader.GetString(reader.GetOrdinal("ubicacionconteo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    tiene_conteo = reader.GetBoolean(reader.GetOrdinal("tiene_conteo"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }

        // Note: Assumes you have the model class above in your project namespace.
        [HttpGet("conteos-inventariocc")]
        public async Task<IActionResult> GetConteosInventario1([FromQuery] int agenciaId, [FromQuery] bool? requiereReconteo = null)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            // Use the defined DTO instead of List<dynamic>
            var conteos = new List<dynamic>();

            // Your SQL remains the same
            string sql = @"
SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    ci.descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion, -- This is art.ubicacion, but you select ci.ubicacion later
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias, -- Renamed from 'art.numero_de transferencias' for clarity and model mapping
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo, 	
    ci.ubicacion as ubicacionconteo, -- Taking this from ci (conteos_inventario)
    ci.unidad,
    ci.observaciones,
    ag.nombre as nombre_agencia,
    ci.campana_id,
  COALESCE(u_contador.nombre_completo, ci.usuario_contador, 'Sin asignar') as contador,
    COALESCE(u_reconteo.nombre_completo, ci.usuario_reconteo, 'Sin asignar') as recontador
FROM
    public.inventario_repuestos art
INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
LEFT JOIN conteos_inventario ci 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo) 
    AND ci.agencia_id = ag.id
 LEFT JOIN public.usuarios u_contador 
    ON ci.usuario_contador::integer = u_contador.idimport 
LEFT JOIN public.usuarios u_reconteo 
    ON ci.usuario_reconteo::integer = u_reconteo.idimport
WHERE
    ag.id = @agenciaId
AND ci.usuario_contador IS NOT NULL
    AND ci.usuario_contador <> 'undefined'";

            // IMPORTANT: Fix a likely typo in your SQL query from 'art.numero_de transferencias' to 'art.numero_de_transferencias'
            // The previous SELECT had: art.numero_de transferencias. Ensure your database column name matches what you select.
            // I will assume art.numero_de_transferencias is the correct column name.

            if (requiereReconteo.HasValue)
            {
                sql += " AND ci.requiere_reconteo = @requiereReconteo";
            }

            sql += @"
ORDER BY
    CASE WHEN ci.id IS NULL THEN 1 ELSE 0 END,
    codigo_articulo ASC,
    ci.fecha_conteo ASC,
    ci.fecha_reconteo ASC";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);
                        if (requiereReconteo.HasValue)
                        {
                            command.Parameters.AddWithValue("@requiereReconteo", requiereReconteo.Value);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            // Use a loop to get all the column ordinals ONCE before the reader loop for better performance
                            // In a real-world application, consider a micro-ORM like Dapper to handle this mapping automatically
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new 
                                {
                                    // Map all fields using the defined DTO
                                    id = reader.IsDBNull("id") ? (int?)null : reader.GetInt32("id"),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull("codigo_articulo") ? null : reader.GetString("codigo_articulo"),
                                    nombre_articulo = reader.IsDBNull("nombre_articulo") ? null : reader.GetString("nombre_articulo"),
                                    descripcion = reader.IsDBNull("descripcion") ? null : reader.GetString("descripcion"),
                                    bodega_id = reader.IsDBNull("bodega_id") ? null : reader.GetString("bodega_id"),
                                    bodega = reader.IsDBNull("bodega") ? null : reader.GetString("bodega"),
                                    clase_id = reader.IsDBNull("clase_id") ? null : reader.GetString("clase_id"),
                                    clase = reader.IsDBNull("clase") ? null : reader.GetString("clase"),
                                    grupo_id = reader.IsDBNull("grupo_id") ? null : reader.GetString("grupo_id"),
                                    grupo = reader.IsDBNull("grupo") ? null : reader.GetString("grupo"),
                                    stock = reader.IsDBNull("stock") ? (decimal?)null : reader.GetDecimal("stock"),
                                    stock_reservado = reader.IsDBNull("stock_reservado") ? (decimal?)null : reader.GetDecimal("stock_reservado"),
                                    stock_disponible = reader.IsDBNull("stock_disponible") ? (decimal?)null : reader.GetDecimal("stock_disponible"),
                                    // Note: You have two 'ubicacion' columns, make sure to map the one you intend (ci.ubicacion)
                                    ubicacion = reader.IsDBNull("ubicacion") ? null : reader.GetString("ubicacion"),
                                    linea_comp_id = reader.IsDBNull("linea_comp_id") ? null : reader.GetString("linea_comp_id"),
                                    linea_competencia = reader.IsDBNull("linea_competencia") ? null : reader.GetString("linea_competencia"),
                                    fob = reader.IsDBNull("fob") ? (decimal?)null : reader.GetDecimal("fob"),
                                    costo_uni = reader.IsDBNull("costo_uni") ? (decimal?)null : reader.GetDecimal("costo_uni"),
                                    costo_total = reader.IsDBNull("costo_total") ? (decimal?)null : reader.GetDecimal("costo_total"),
                                    costo_promedio = reader.IsDBNull("costo_promedio") ? (decimal?)null : reader.GetDecimal("costo_promedio"),
                                    precio_sin_iva = reader.IsDBNull("precio_sin_iva") ? (decimal?)null : reader.GetDecimal("precio_sin_iva"),
                                    descuento_maximo = reader.IsDBNull("descuento_maximo") ? (decimal?)null : reader.GetDecimal("descuento_maximo"),
                                    primera_fecha_compra = reader.IsDBNull("primera_fecha_compra") ? (DateTime?)null : reader.GetDateTime("primera_fecha_compra"),
                                    ultima_fecha_compra = reader.IsDBNull("ultima_fecha_compra") ? (DateTime?)null : reader.GetDateTime("ultima_fecha_compra"),
                                    ultima_fecha_venta = reader.IsDBNull("ultima_fecha_venta") ? (DateTime?)null : reader.GetDateTime("ultima_fecha_venta"),
                                    cant_vendida_ult_mes = reader.IsDBNull("cant_vendida_ult_mes") ? (decimal?)null : reader.GetDecimal("cant_vendida_ult_mes"),
                                    numero_de_transferencias = reader.IsDBNull("numero_de_transferencias") ? (int?)null : reader.GetInt32("numero_de_transferencias"),
                                    cantidad_contada = reader.IsDBNull("cantidad_contada") ? (decimal?)null : reader.GetDecimal("cantidad_contada"),
                                    usuario_contador = reader.IsDBNull("usuario_contador") ? null : reader.GetString("contador"),
                                    fecha_conteo = reader.IsDBNull("fecha_conteo") ? (DateTime?)null : reader.GetDateTime("fecha_conteo"),
                                    cantidad_reconteo = reader.IsDBNull("cantidad_reconteo") ? (decimal?)null : reader.GetDecimal("cantidad_reconteo"),
                                    usuario_reconteo = reader.IsDBNull("usuario_reconteo") ? null : reader.GetString("recontador"),
                                    requiere_reconteo = reader.IsDBNull("requiere_reconteo") ? (bool?)null : reader.GetBoolean("requiere_reconteo"),
                                    motivo_reconteo = reader.IsDBNull("motivo_reconteo") ? null : reader.GetString("motivo_reconteo"),
                                    fecha_reconteo = reader.IsDBNull("fecha_reconteo") ? (DateTime?)null : reader.GetDateTime("fecha_reconteo"),
                                    unidad = reader.IsDBNull("unidad") ? null : reader.GetString("unidad"),
                                    observaciones = reader.IsDBNull("observaciones") ? null : reader.GetString("observaciones"),
                                    ubicacionconteo = reader.IsDBNull("ubicacionconteo") ? null : reader.GetString("ubicacionconteo"),
                                    nombre_agencia = reader.IsDBNull("nombre_agencia") ? null : reader.GetString("nombre_agencia"),
                                    campana_id = reader.IsDBNull("campana_id") ? (int?)null : reader.GetInt32("campana_id")
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }


        [HttpGet("conteos-inventariodd")]
        public async Task<IActionResult> GetConteosInventarioCompletodd([FromQuery] int agenciaId)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            // Query modificada para incluir TODOS los artículos, tengan o no conteos
            string sql = @"
SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    COALESCE(ci.descripcion, art.nombre) as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo, 	
    ci.ubicacion as ubicacionconteo,
    COALESCE(ci.unidad) as unidad,
    ci.observaciones,
    ag.nombre as nombre_agencia,
    ci.campana_id,
    COALESCE(u_contador.nombre_completo, ci.usuario_contador, 'Sin asignar') as contador,
    COALESCE(u_reconteo.nombre_completo, ci.usuario_reconteo, 'Sin asignar') as recontador,
    CASE WHEN ci.id IS NULL THEN false ELSE true END as tiene_conteo
FROM
    public.inventario_repuestos art
INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
LEFT JOIN conteos_inventario ci 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo) 
    AND ci.agencia_id = ag.id
    AND ci.usuario_contador IS NOT NULL
    AND ci.usuario_contador <> 'undefined'
LEFT JOIN public.usuarios u_contador 
    ON ci.usuario_contador::integer = u_contador.idimport 
LEFT JOIN public.usuarios u_reconteo 
    ON ci.usuario_reconteo::integer = u_reconteo.idimport
WHERE
    ag.id = @agenciaId
ORDER BY
    CASE WHEN ci.id IS NULL THEN 1 ELSE 0 END,
    codigo_articulo ASC,
    ci.fecha_conteo ASC,
    ci.fecha_reconteo ASC";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id")) ? null : reader.GetString(reader.GetOrdinal("bodega_id")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega")) ? null : reader.GetString(reader.GetOrdinal("bodega")),
                                    clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id")) ? null : reader.GetString(reader.GetOrdinal("clase_id")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase")) ? null : reader.GetString(reader.GetOrdinal("clase")),
                                    grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id")) ? null : reader.GetString(reader.GetOrdinal("grupo_id")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo")) ? null : reader.GetString(reader.GetOrdinal("grupo")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id")) ? null : reader.GetString(reader.GetOrdinal("linea_comp_id")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia")) ? null : reader.GetString(reader.GetOrdinal("linea_competencia")),
                                    fob = reader.IsDBNull(reader.GetOrdinal("fob")) ? 0 : reader.GetDecimal(reader.GetOrdinal("fob")),
                                    costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    costo_total = reader.IsDBNull(reader.GetOrdinal("costo_total")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_total")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? 0 : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo")) ? 0 : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("primera_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_compra")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_venta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_venta")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("cant_vendida_ult_mes")) ? 0 : reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("numero_de_transferencias")) ? 0 : reader.GetInt32(reader.GetOrdinal("numero_de_transferencias")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("contador")) ? null : reader.GetString(reader.GetOrdinal("contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("recontador")) ? null : reader.GetString(reader.GetOrdinal("recontador")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    ubicacionconteo = reader.IsDBNull(reader.GetOrdinal("ubicacionconteo")) ? null : reader.GetString(reader.GetOrdinal("ubicacionconteo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    tiene_conteo = reader.GetBoolean(reader.GetOrdinal("tiene_conteo"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }

        [HttpGet("conteos-fuera-inventario")]
        public async Task<IActionResult> GetConteosFueraInventario([FromQuery] int agenciaId)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            string sql = @"
SELECT
    DATE(ci.fecha_conteo) as fecha_conteo_dia,
    TO_CHAR(DATE(ci.fecha_conteo), 'DD/MM/YYYY') as fecha_formateada,
    TO_CHAR(DATE(ci.fecha_conteo), 'Day') as dia_semana,
    
    ci.agencia_id,
    MAX(ci.repuesto_id) as repuesto_id,
    ci.codigo_interno_agencia,
    MAX(ci.campana_id) as campana_id,

    COUNT(ci.id) as total_conteos_del_dia,
    COALESCE(SUM(ci.cantidad_contada), 0) as cantidad_total_dia,
    COALESCE(SUM(ci.valor_total), 0) as valor_total_dia,
    AVG(ci.precio_unitario) as precio_unitario_promedio,

    STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') FILTER (WHERE ci.estado_producto IS NOT NULL) as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') FILTER (WHERE ci.unidad IS NOT NULL) as unidades,
    STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') FILTER (WHERE ci.usuario_contador IS NOT NULL) as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_dia,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos_dia,

    STRING_AGG(
        'Hora: ' || TO_CHAR(ci.fecha_conteo, 'HH24:MI') ||
        ' | Usuario: ' || ci.usuario_contador || 
        ' | Ubicación: ' || COALESCE(ci.ubicacion, 'N/A') ||
        ' | Cantidad: ' || ci.cantidad_contada::text,
        ' || '
        ORDER BY ci.fecha_conteo
    ) as detalle_conteos_dia,
    
    AVG(ci.latitud) as latitud_promedio,
    AVG(ci.longitud) as longitud_promedio,

    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    COUNT(ci.id) FILTER (WHERE ci.requiere_reconteo = TRUE) as reconteos_pendientes_dia,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    
    'FUERA_DE_INVENTARIO' as estado_inventario,

    MAX(ag_conteo.codigo_agencia) as codigo_agencia,
    MAX(ag_conteo.nombre) as nombre_agencia,
    
    MIN(ci.fecha_conteo)::time as hora_primer_conteo,
    MAX(ci.fecha_conteo)::time as hora_ultimo_conteo
    
FROM
    conteos_inventario ci
LEFT JOIN
    public.inventario_repuestos ir 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(ir.ARTICULO)
    AND EXISTS (
        SELECT 1 FROM public.agencias ag_temp 
        WHERE TRIM(ir.bodega_id) = TRIM(ag_temp.codigo_agencia::text) 
        AND ag_temp.idagencia::integer = ci.agencia_id  -- ✅ FIX: era ag_temp.id
    )
LEFT JOIN
    public.usuarios u ON ci.usuario_contador::integer = u.idimport
LEFT JOIN
    public.agencias ag_conteo ON ci.agencia_id = ag_conteo.idagencia::integer  -- ✅ FIX: era ag_conteo.id

WHERE 
    ci.agencia_id = @agenciaId
    AND TRIM(ci.usuario_contador) <> 'undefined'
    AND ci.usuario_contador IS NOT NULL
    AND ir.ARTICULO IS NULL

GROUP BY
    DATE(ci.fecha_conteo),
    ci.agencia_id,
    ci.codigo_interno_agencia

ORDER BY
    fecha_conteo_dia DESC,
    ci.codigo_interno_agencia";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    fecha_conteo_dia = reader.IsDBNull(reader.GetOrdinal("fecha_conteo_dia")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo_dia")),
                                    fecha_formateada = reader.IsDBNull(reader.GetOrdinal("fecha_formateada")) ? null : reader.GetString(reader.GetOrdinal("fecha_formateada")),
                                    dia_semana = reader.IsDBNull(reader.GetOrdinal("dia_semana")) ? null : reader.GetString(reader.GetOrdinal("dia_semana")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    repuesto_id = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("repuesto_id")),
                                    codigo_interno_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_interno_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    total_conteos_del_dia = reader.IsDBNull(reader.GetOrdinal("total_conteos_del_dia")) ? 0 : reader.GetInt32(reader.GetOrdinal("total_conteos_del_dia")),
                                    cantidad_total_dia = reader.IsDBNull(reader.GetOrdinal("cantidad_total_dia")) ? 0m : reader.GetDecimal(reader.GetOrdinal("cantidad_total_dia")),
                                    valor_total_dia = reader.IsDBNull(reader.GetOrdinal("valor_total_dia")) ? 0m : reader.GetDecimal(reader.GetOrdinal("valor_total_dia")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios_nombres = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_dia = reader.IsDBNull(reader.GetOrdinal("observaciones_dia")) ? null : reader.GetString(reader.GetOrdinal("observaciones_dia")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    ids_conteos_dia = reader.IsDBNull(reader.GetOrdinal("ids_conteos_dia")) ? null : reader.GetFieldValue<int[]>(reader.GetOrdinal("ids_conteos_dia")),
                                    detalle_conteos_dia = reader.IsDBNull(reader.GetOrdinal("detalle_conteos_dia")) ? null : reader.GetString(reader.GetOrdinal("detalle_conteos_dia")),
                                    latitud_promedio = reader.IsDBNull(reader.GetOrdinal("latitud_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("latitud_promedio")),
                                    longitud_promedio = reader.IsDBNull(reader.GetOrdinal("longitud_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("longitud_promedio")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? false : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    reconteos_pendientes_dia = reader.IsDBNull(reader.GetOrdinal("reconteos_pendientes_dia")) ? 0 : reader.GetInt32(reader.GetOrdinal("reconteos_pendientes_dia")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    estado_inventario = reader.IsDBNull(reader.GetOrdinal("estado_inventario")) ? null : reader.GetString(reader.GetOrdinal("estado_inventario")),
                                    codigo_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    hora_primer_conteo = reader.IsDBNull(reader.GetOrdinal("hora_primer_conteo")) ? (TimeSpan?)null : reader.GetFieldValue<TimeSpan>(reader.GetOrdinal("hora_primer_conteo")),
                                    hora_ultimo_conteo = reader.IsDBNull(reader.GetOrdinal("hora_ultimo_conteo")) ? (TimeSpan?)null : reader.GetFieldValue<TimeSpan>(reader.GetOrdinal("hora_ultimo_conteo"))
                                });
                            }
                        }
                    }
                }

                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos fuera de inventario: {ex.Message}");
            }
        }



        [HttpGet("conteos-inventarioBB")]
        public async Task<IActionResult> GetConteosInventarioCompleto([FromQuery] int agenciaId)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<ConteoInventarioCompletoDTO>();

            string sql = @"
WITH conteos_con_usuarios AS (
    SELECT 
        ci.*,
        CASE 
            WHEN ci.usuario_contador IS NOT NULL 
                     AND ci.usuario_contador <> 'undefined' 
                     AND ci.usuario_contador ~ '^[0-9]+$'
            THEN ci.usuario_contador::integer
            ELSE NULL
        END as usuario_contador_int,
        CASE 
            WHEN ci.usuario_reconteo IS NOT NULL 
                     AND ci.usuario_reconteo <> 'undefined' 
                     AND ci.usuario_reconteo ~ '^[0-9]+$'
            THEN ci.usuario_reconteo::integer
            ELSE NULL
        END as usuario_reconteo_int
    FROM conteos_inventario ci
    WHERE ci.agencia_id = @agenciaId
),
articulos_de_agencia AS (
    SELECT 
        art.*,
        ag.id as agencia_id_interno,
        ag.nombre as nombre_agencia
    FROM public.inventario_repuestos art
    INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
    WHERE ag.id = @agenciaId
)

SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    COALESCE(ci.descripcion, art.nombre) as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    
    COALESCE(art.fob, 0) as fob,
    COALESCE(art.costo_uni, 0) as costo_uni,
    COALESCE(art.costo_total, 0) as costo_total,
    COALESCE(art.costo_promedio, art.costo_uni, art.fob, 0) as costo_promedio,
    
    -- Flag para saber si necesita consultar Oracle
    CASE 
        WHEN COALESCE(art.fob, 0) = 0 
         AND COALESCE(art.costo_uni, 0) = 0 
         AND COALESCE(art.costo_total, 0) = 0 
        THEN TRUE 
        ELSE FALSE 
    END as necesita_enriquecimiento,
    
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo, 	
    ci.ubicacion as ubicacionconteo,
    ci.unidad as unidad,
    ci.observaciones,
    COALESCE(art.nombre_agencia, (SELECT nombre FROM public.agencias WHERE id = ci.agencia_id)) as nombre_agencia, 
    ci.campana_id,
    COALESCE(u_contador.nombre_completo, 
             CASE 
                 WHEN ci.usuario_contador IS NOT NULL AND ci.usuario_contador <> 'undefined' 
                 THEN ci.usuario_contador 
                 ELSE 'Sin asignar' 
             END) as contador,
    COALESCE(u_reconteo.nombre_completo, 
             CASE 
                 WHEN ci.usuario_reconteo IS NOT NULL AND ci.usuario_reconteo <> 'undefined' 
                 THEN ci.usuario_reconteo 
                 ELSE 'Sin asignar' 
             END) as recontador,
    TRUE as tiene_conteo,
    CASE WHEN art.articulo IS NOT NULL THEN TRUE ELSE FALSE END as es_parte_inventario_actual
FROM
    conteos_con_usuarios ci
LEFT JOIN articulos_de_agencia art 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
LEFT JOIN public.usuarios u_contador 
    ON ci.usuario_contador_int = u_contador.idimport 
    AND ci.agencia_id = u_contador.agencia_asignada_id
LEFT JOIN public.usuarios u_reconteo 
    ON ci.usuario_reconteo_int = u_reconteo.idimport
    AND ci.agencia_id = u_reconteo.agencia_asignada_id

UNION ALL

SELECT
    NULL::integer as id,
    art.agencia_id_interno as agencia_id,
    TRIM(art.articulo) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    art.nombre as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    
    COALESCE(art.fob, 0) as fob,
    COALESCE(art.costo_uni, 0) as costo_uni,
    COALESCE(art.costo_total, 0) as costo_total,
    COALESCE(art.costo_promedio, art.costo_uni, art.fob, 0) as costo_promedio,
    
    CASE 
        WHEN COALESCE(art.fob, 0) = 0 
         AND COALESCE(art.costo_uni, 0) = 0 
         AND COALESCE(art.costo_total, 0) = 0 
        THEN TRUE 
        ELSE FALSE 
    END as necesita_enriquecimiento,
    
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    NULL::numeric as cantidad_contada,
    NULL::character varying as usuario_contador,
    NULL::timestamp as fecha_conteo, 
    NULL::numeric as cantidad_reconteo,
    NULL::character varying as usuario_reconteo,
    NULL::boolean as requiere_reconteo,
    NULL::text as motivo_reconteo,
    NULL::timestamp as fecha_reconteo, 	
    NULL::character varying as ubicacionconteo,
    NULL::character varying as unidad,
    NULL::text as observaciones,
    art.nombre_agencia,
    NULL::integer as campana_id,
    'Sin asignar' as contador,
    'Sin asignar' as recontador,
    FALSE as tiene_conteo,
    TRUE as es_parte_inventario_actual
FROM
    articulos_de_agencia art
WHERE NOT EXISTS (
    SELECT 1 
    FROM conteos_con_usuarios ci 
    WHERE TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
)

ORDER BY
    es_parte_inventario_actual DESC, 
    tiene_conteo DESC,
    codigo_articulo ASC,
    fecha_conteo ASC,
    fecha_reconteo ASC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var item = new ConteoInventarioCompletoDTO
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id")) ? null : reader.GetString(reader.GetOrdinal("bodega_id")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega")) ? null : reader.GetString(reader.GetOrdinal("bodega")),
                                    clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id")) ? null : reader.GetString(reader.GetOrdinal("clase_id")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase")) ? null : reader.GetString(reader.GetOrdinal("clase")),
                                    grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id")) ? null : reader.GetString(reader.GetOrdinal("grupo_id")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo")) ? null : reader.GetString(reader.GetOrdinal("grupo")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id")) ? null : reader.GetString(reader.GetOrdinal("linea_comp_id")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia")) ? null : reader.GetString(reader.GetOrdinal("linea_competencia")),
                                    fob = reader.GetDecimal(reader.GetOrdinal("fob")),
                                    costo_uni = reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    costo_total = reader.GetDecimal(reader.GetOrdinal("costo_total")),
                                    costo_promedio = reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    necesita_enriquecimiento = reader.GetBoolean(reader.GetOrdinal("necesita_enriquecimiento")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? 0 : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo")) ? 0 : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("primera_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_compra")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_venta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_venta")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("cant_vendida_ult_mes")) ? 0 : reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("numero_de_transferencias")) ? 0 : reader.GetInt32(reader.GetOrdinal("numero_de_transferencias")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("contador")) ? null : reader.GetString(reader.GetOrdinal("contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("recontador")) ? null : reader.GetString(reader.GetOrdinal("recontador")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    ubicacionconteo = reader.IsDBNull(reader.GetOrdinal("ubicacionconteo")) ? null : reader.GetString(reader.GetOrdinal("ubicacionconteo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    tiene_conteo = reader.GetBoolean(reader.GetOrdinal("tiene_conteo")),
                                    es_parte_inventario_actual = reader.GetBoolean(reader.GetOrdinal("es_parte_inventario_actual"))
                                };

                                conteos.Add(item);
                            }
                        }
                    }
                }

                // Enriquecer datos desde Oracle para artículos que necesitan información de costos
                await EnriquecerDatosDesdeOracle(conteos);

                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }

        // Método auxiliar para enriquecer datos desde Oracle
        private async Task EnriquecerDatosDesdeOracle(List<ConteoInventarioCompletoDTO> conteos)
        {
            var articulosParaEnriquecer = conteos
                .Where(c => c.necesita_enriquecimiento && !string.IsNullOrEmpty(c.codigo_articulo))
                .Select(c => c.codigo_articulo)
                .Distinct()
                .ToList();

            if (!articulosParaEnriquecer.Any()) return;

            var datosOracle = new Dictionary<string, InventarioRepuestosModel>();

            // ✅ Una sola conexión para TODOS los artículos
            await using var connection = new OracleConnection(_oracleConnectionString);
            await connection.OpenAsync();

            foreach (var articulo in articulosParaEnriquecer)
            {
                try
                {
                    var sql = ObtenerConsultaBaseInventario()
                            + " AND ub.artl_articulo = :P_ARTICULO";

                    await using var command = new OracleCommand(sql, connection);
                    command.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));

                    await using var reader = await command.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                        datosOracle[articulo] = MapearInventario(reader);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"Error al obtener datos Oracle para artículo {articulo}: {ex.Message}");
                }
            }
            // ✅ Conexión cerrada aquí — fuera del foreach

            foreach (var conteo in conteos)
            {
                if (!conteo.necesita_enriquecimiento
                    || !datosOracle.TryGetValue(conteo.codigo_articulo, out var datos))
                    continue;

                conteo.fob = datos.Fob ?? 0;
                conteo.costo_uni = datos.CostoUnitario ?? 0;
                conteo.costo_total = datos.CostoTotal ?? 0;
                conteo.costo_promedio = datos.CostoPromedio
                                     ?? datos.CostoUnitario
                                     ?? datos.Fob
                                     ?? 0;
                conteo.necesita_enriquecimiento = false;
            }
        }


        private string ObtenerConsultaBaseInventario()
        {
            return @"
                SELECT ub.secc_oficina OFICINA_ID
                , ofi.nombcort OFICINA
                , ub.secc_codibode BODEGA_ID
                , bo.descripc BODEGA
                , ub.artl_clase CLASE_ID
                , cl.descripc CLASE
                , ub.artl_codigrup GRUPO_ID
                , gr.descripc GRUPO
                , ub.artl_articulo ARTICULO
                , ar.nombre NOMBRE
                , ub.codiperc UBICACION
                , ar.licp_codigo LINEA_COMP_ID
                , lc.descrip LINEA_COMPETENCIA
                , NVL(s.stock, 0) STOCK
                , NVL(s.reservado, 0) STOCK_RESERVADO
                , (NVL(s.stock, 0) - NVL(s.reservado, 0)) STOCK_DISPONIBLE
                , NVL(ar.valorfob, 0) FOB
                , NVL(ub.costo, 0) COSTO_UNI
                , (NVL(s.stock, 0) * NVL(ub.costo, 0)) COSTO_TOTAL
                , NVL(pc.costo_promedio, 0) COSTO_PROMEDIO
                , NVL(pr.precvent, 0) PRECIO_SIN_IVA
                , NVL(pr.porcdesc, 0) DESCUENTO_MAXIMO
                , pcom.fecha PRIMERA_FECHA_COMPRA
                , ucom.fecha ULTIMA_FECHA_COMPRA
                , uven.fecha ULTIMA_FECHA_VENTA
                , NVL(cvum.cantidad, 0) CANT_VENDIDA_ULT_MES
                , NVL(nt.total_transf, 0) NUMERO_DE_TRANSFERENCIAS
                FROM alm_ubicacion ub
                LEFT JOIN alm_articulos ar ON (ub.artl_articulo = ar.articulo
                    AND ub.artl_clase = ar.grar_clase
                    AND ub.artl_codigrup = ar.grar_codigrup
                    AND ub.artl_compania = ar.grar_compania)
                LEFT JOIN alm_clasinve cl ON (cl.clase = ub.artl_clase)
                LEFT JOIN alm_gruparti gr ON (gr.cinv_clase = ub.artl_clase
                    AND gr.codigrup = ub.artl_codigrup)
                LEFT JOIN alm_linecomp lc ON (lc.codigo = ar.licp_codigo)
                LEFT JOIN (
                    SELECT artl_articulo,
                        ROUND(NVL(CASE WHEN sum(existencia) = 0 THEN 0
                                      ELSE sum(existencia * costo) / sum(existencia)
                                      END, 0), 2) costo_promedio
                    FROM alm_ubicacion
                    GROUP BY artl_articulo
                ) pc ON (pc.artl_articulo = ub.artl_articulo)
                LEFT JOIN ven_precdesc pr ON (pr.artl_articulo = ar.articulo
                    AND pr.artl_clase = ar.grar_clase
                    AND pr.artl_codigrup = ar.grar_codigrup
                    AND pr.artl_compania = ar.grar_compania
                    AND pr.lspr_lspr_id = 1)
                LEFT JOIN (
                    SELECT dc.artl_articulo, min(c.fechemis) fecha
                    FROM alm_detamovi dc
                    LEFT JOIN com_compras c ON (c.prov_compania = dc.cmpr_compania
                        AND c.prov_ceduruc = dc.cmpr_ceduruc
                        AND c.serie = dc.cmpr_serie
                        AND c.numero = dc.cmpr_numero
                        AND c.alcance = dc.cmpr_alcance)
                    WHERE dc.entrsali = 'E'
                        AND dc.cmpr_numero IS NOT NULL
                        AND c.egen_estado NOT IN ('AN')
                    GROUP BY dc.artl_articulo
                ) pcom ON (pcom.artl_articulo = ub.artl_articulo)
                LEFT JOIN (
                    SELECT dc.artl_articulo, max(c.fechemis) fecha
                    FROM alm_detamovi dc
                    LEFT JOIN com_compras c ON (c.prov_compania = dc.cmpr_compania
                        AND c.prov_ceduruc = dc.cmpr_ceduruc
                        AND c.serie = dc.cmpr_serie
                        AND c.numero = dc.cmpr_numero
                        AND c.alcance = dc.cmpr_alcance)
                    WHERE dc.entrsali = 'E'
                        AND dc.cmpr_numero IS NOT NULL
                        AND c.egen_estado NOT IN ('AN')
                    GROUP BY dc.artl_articulo
                ) ucom ON (ucom.artl_articulo = ub.artl_articulo)
                LEFT JOIN (
                    SELECT dc.artl_articulo, max(v.fecha) fecha
                    FROM alm_detamovi dc
                    LEFT JOIN ven_ventas v ON (v.ofcn_compania = dc.vnta_compania
                        AND v.ofcn_oficina = dc.vnta_oficina
                        AND v.serie = dc.vnta_serie
                        AND v.numero = dc.vnta_numero
                        AND v.tpcm_tipocomp = dc.vnta_tipocomp)
                    WHERE dc.entrsali = 'S'
                        AND dc.vnta_numero IS NOT NULL
                        AND dc.vnta_serie IS NOT NULL
                        AND v.egen_estado NOT IN ('AN')
                    GROUP BY dc.artl_articulo
                ) uven ON (uven.artl_articulo = ub.artl_articulo)
                LEFT JOIN (
                    SELECT artl_articulo, secc_oficina, secc_codibode,
                        pkgeneral.f_articulo_existencia(artl_compania, artl_clase, artl_codigrup, artl_articulo, SYSDATE, secc_oficina) as stock,
                        pkgventas.f_articulo_reservado(artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode) as reservado
                    FROM alm_ubicacion
                ) s ON (s.artl_articulo = ub.artl_articulo
                    AND s.secc_oficina = ub.secc_oficina
                    AND s.secc_codibode = ub.secc_codibode)
                LEFT JOIN (
                    SELECT dc.artl_articulo, count(*) total_transf
                    FROM alm_detamovi dc
                    LEFT JOIN alm_entrasali es ON (es.ofcn_compania = dc.ensa_compania
                        AND es.ofcn_oficina = dc.ensa_oficina
                        AND es.tpdc_tipodocu = dc.ensa_tipodocu
                        AND es.numero = dc.ensa_numero)
                    WHERE dc.entrsali = 'S'
                        AND dc.ensa_tipodocu = 'TE'
                        AND es.egen_estado NOT IN ('AN')
                    GROUP BY dc.artl_articulo
                ) nt ON (nt.artl_articulo = ub.artl_articulo)
                LEFT JOIN gen_oficina ofi ON (ofi.oficina = ub.secc_oficina)
                LEFT JOIN alm_bodegas bo ON (bo.codibode = ub.secc_codibode)
                LEFT JOIN (
                    SELECT dc.artl_articulo, dc.vnta_oficina, nvl(sum(dc.cantidad), 0) cantidad
                    FROM alm_detamovi dc
                    LEFT JOIN ven_ventas v ON (v.ofcn_compania = dc.vnta_compania
                        AND v.ofcn_oficina = dc.vnta_oficina
                        AND v.serie = dc.vnta_serie
                        AND v.numero = dc.vnta_numero
                        AND v.tpcm_tipocomp = dc.vnta_tipocomp)
                    WHERE dc.entrsali = 'S'
                        AND dc.vnta_numero IS NOT NULL
                        AND dc.vnta_serie IS NOT NULL
                        AND v.egen_estado NOT IN ('AN')
                        AND v.fecha >= add_months(trunc(sysdate), -1)
                        AND v.fecha < trunc(sysdate) + 1
                    GROUP BY dc.artl_articulo, dc.vnta_oficina
                ) cvum ON (cvum.artl_articulo = ub.artl_articulo
                    AND cvum.vnta_oficina = ub.secc_oficina)
                WHERE SUBSTR(ub.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')";
        }

        private InventarioRepuestosModel MapearInventario(OracleDataReader reader)
        {
            return new InventarioRepuestosModel
            {
                OficinaId = reader["OFICINA_ID"]?.ToString() ?? string.Empty,
                Oficina = reader["OFICINA"]?.ToString() ?? string.Empty,
                BodegaId = reader["BODEGA_ID"]?.ToString() ?? string.Empty,
                Bodega = reader["BODEGA"]?.ToString() ?? string.Empty,
                ClaseId = reader["CLASE_ID"]?.ToString() ?? string.Empty,
                Clase = reader["CLASE"]?.ToString() ?? string.Empty,
                GrupoId = reader["GRUPO_ID"]?.ToString() ?? string.Empty,
                Grupo = reader["GRUPO"]?.ToString() ?? string.Empty,
                Articulo = reader["ARTICULO"]?.ToString() ?? string.Empty,
                Nombre = reader["NOMBRE"]?.ToString() ?? string.Empty,
                Ubicacion = reader["UBICACION"]?.ToString() ?? string.Empty,
                LineaCompId = reader["LINEA_COMP_ID"]?.ToString() ?? string.Empty,
                LineaCompetencia = reader["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                Stock = Convert.ToDecimal(reader["STOCK"] ?? 0),
                StockReservado = Convert.ToDecimal(reader["STOCK_RESERVADO"] ?? 0),
                StockDisponible = Convert.ToDecimal(reader["STOCK_DISPONIBLE"] ?? 0),
                Fob = Convert.ToDecimal(reader["FOB"] ?? 0),
                CostoUnitario = Convert.ToDecimal(reader["COSTO_UNI"] ?? 0),
                CostoTotal = Convert.ToDecimal(reader["COSTO_TOTAL"] ?? 0),
                CostoPromedio = Convert.ToDecimal(reader["COSTO_PROMEDIO"] ?? 0),
                PrecioSinIva = Convert.ToDecimal(reader["PRECIO_SIN_IVA"] ?? 0),
                DescuentoMaximo = Convert.ToDecimal(reader["DESCUENTO_MAXIMO"] ?? 0),
                PrimeraFechaCompra = reader["PRIMERA_FECHA_COMPRA"] == DBNull.Value ? null : Convert.ToDateTime(reader["PRIMERA_FECHA_COMPRA"]),
                UltimaFechaCompra = reader["ULTIMA_FECHA_COMPRA"] == DBNull.Value ? null : Convert.ToDateTime(reader["ULTIMA_FECHA_COMPRA"]),
                UltimaFechaVenta = reader["ULTIMA_FECHA_VENTA"] == DBNull.Value ? null : Convert.ToDateTime(reader["ULTIMA_FECHA_VENTA"]),
                VentasUltimoMes = Convert.ToDecimal(reader["CANT_VENDIDA_ULT_MES"] ?? 0),
                NumeroTransferencias = Convert.ToInt32(reader["NUMERO_DE_TRANSFERENCIAS"] ?? 0)
            };
        }


        [HttpGet("conteos-inventarioAA")]
        public async Task<IActionResult> GetConteosInventarioCompletoAA([FromQuery] int agenciaId)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            // Query que trae todo el histórico de conteos y los artículos sin contar, 
            // ordenando al final los que no son parte del inventario actual.
            string sql = @"
WITH conteos_con_usuarios AS (
    SELECT 
        ci.*,
        CASE 
            WHEN ci.usuario_contador IS NOT NULL 
                     AND ci.usuario_contador <> 'undefined' 
                     AND ci.usuario_contador ~ '^[0-9]+$'
            THEN ci.usuario_contador::integer
            ELSE NULL
        END as usuario_contador_int,
        CASE 
            WHEN ci.usuario_reconteo IS NOT NULL 
                     AND ci.usuario_reconteo <> 'undefined' 
                     AND ci.usuario_reconteo ~ '^[0-9]+$'
            THEN ci.usuario_reconteo::integer
            ELSE NULL
        END as usuario_reconteo_int
    FROM conteos_inventario ci

    WHERE ci.agencia_id = @agenciaId

),
articulos_de_agencia AS (
    SELECT 
        art.*,
        ag.id as agencia_id_interno,
        ag.nombre as nombre_agencia
    FROM public.inventario_repuestos art
    INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
    WHERE ag.id = @agenciaId
)
-- 1. Artículos que tienen un registro de conteo (TODO el histórico 'día a día')
SELECT
    ci.id,
    ci.agencia_id,
    COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    COALESCE(ci.descripcion, art.nombre) as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    ci.cantidad_contada,
    ci.usuario_contador,
    ci.fecha_conteo, 
    ci.cantidad_reconteo,
    ci.usuario_reconteo,
    ci.requiere_reconteo,
    ci.motivo_reconteo,
    ci.fecha_reconteo, 	
    ci.ubicacion as ubicacionconteo,
    ci.unidad as unidad,
    ci.observaciones,
    COALESCE(art.nombre_agencia, (SELECT nombre FROM public.agencias WHERE id = ci.agencia_id)) as nombre_agencia, 
    ci.campana_id,
    COALESCE(u_contador.nombre_completo, 
             CASE 
                 WHEN ci.usuario_contador IS NOT NULL AND ci.usuario_contador <> 'undefined' 
                 THEN ci.usuario_contador 
                 ELSE 'Sin asignar' 
             END) as contador,
    COALESCE(u_reconteo.nombre_completo, 
             CASE 
                 WHEN ci.usuario_reconteo IS NOT NULL AND ci.usuario_reconteo <> 'undefined' 
                 THEN ci.usuario_reconteo 
                 ELSE 'Sin asignar' 
             END) as recontador,
    TRUE as tiene_conteo,
    CASE WHEN art.articulo IS NOT NULL THEN TRUE ELSE FALSE END as es_parte_inventario_actual
FROM
    conteos_con_usuarios ci
LEFT JOIN articulos_de_agencia art 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
LEFT JOIN public.usuarios u_contador 
    ON ci.usuario_contador_int = u_contador.idimport 
AND ci.agencia_id = u_contador.agencia_asignada_id
LEFT JOIN public.usuarios u_reconteo 
    ON ci.usuario_reconteo_int = u_reconteo.idimport
    AND ci.agencia_id = u_reconteo.agencia_asignada_id

UNION ALL

-- 2. Artículos sin conteos (que SÍ están en el inventario actual)
SELECT
    NULL::integer as id,
    art.agencia_id_interno as agencia_id,
    TRIM(art.articulo) as codigo_articulo,
    art.nombre as nombre_articulo,	 
    art.nombre as descripcion,
    art.bodega_id,
    art.bodega,
    art.clase_id,
    art.clase,
    art.grupo_id,
    art.grupo,
    art.stock,
    art.stock_reservado,
    art.stock_disponible,
    art.ubicacion,
    art.linea_comp_id,
    art.linea_competencia,
    art.fob,
    art.costo_uni,
    art.costo_total,
    art.costo_promedio,
    art.precio_sin_iva,
    art.descuento_maximo,
    art.primera_fecha_compra,
    art.ultima_fecha_compra,
    art.ultima_fecha_venta,
    art.cant_vendida_ult_mes,
    art.numero_de_transferencias,
    NULL::numeric as cantidad_contada,
    NULL::character varying as usuario_contador,
    NULL::timestamp as fecha_conteo, 
    NULL::numeric as cantidad_reconteo,
    NULL::character varying as usuario_reconteo,
    NULL::boolean as requiere_reconteo,
    NULL::text as motivo_reconteo,
    NULL::timestamp as fecha_reconteo, 	
    NULL::character varying as ubicacionconteo,
    NULL::character varying as unidad,
    NULL::text as observaciones,
    art.nombre_agencia,
    NULL::integer as campana_id,
    'Sin asignar' as contador,
    'Sin asignar' as recontador,
    FALSE as tiene_conteo,
    TRUE as es_parte_inventario_actual
FROM
    articulos_de_agencia art
WHERE NOT EXISTS (
    SELECT 1 
    FROM conteos_con_usuarios ci 
    WHERE TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
)

ORDER BY
    -- Priorizar los que SÍ son parte del inventario (TRUE va primero)
    es_parte_inventario_actual DESC, 
    -- Ordenación secundaria: contados antes que no contados
    tiene_conteo DESC,
    codigo_articulo ASC,
    fecha_conteo ASC,
    fecha_reconteo ASC;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Se asume que _connectionString y NpgsqlConnection son correctos
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id")) ? null : reader.GetString(reader.GetOrdinal("bodega_id")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega")) ? null : reader.GetString(reader.GetOrdinal("bodega")),
                                    clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id")) ? null : reader.GetString(reader.GetOrdinal("clase_id")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase")) ? null : reader.GetString(reader.GetOrdinal("clase")),
                                    grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id")) ? null : reader.GetString(reader.GetOrdinal("grupo_id")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo")) ? null : reader.GetString(reader.GetOrdinal("grupo")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id")) ? null : reader.GetString(reader.GetOrdinal("linea_comp_id")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia")) ? null : reader.GetString(reader.GetOrdinal("linea_competencia")),
                                    fob = reader.IsDBNull(reader.GetOrdinal("fob")) ? 0 : reader.GetDecimal(reader.GetOrdinal("fob")),
                                    costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    costo_total = reader.IsDBNull(reader.GetOrdinal("costo_total")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_total")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? 0 : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo")) ? 0 : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("primera_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_compra")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_venta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_venta")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("cant_vendida_ult_mes")) ? 0 : reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("numero_de_transferencias")) ? 0 : reader.GetInt32(reader.GetOrdinal("numero_de_transferencias")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("contador")) ? null : reader.GetString(reader.GetOrdinal("contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("recontador")) ? null : reader.GetString(reader.GetOrdinal("recontador")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    ubicacionconteo = reader.IsDBNull(reader.GetOrdinal("ubicacionconteo")) ? null : reader.GetString(reader.GetOrdinal("ubicacionconteo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    tiene_conteo = reader.GetBoolean(reader.GetOrdinal("tiene_conteo")),
                                    // *** LECTURA DE LA NUEVA COLUMNA CLAVE ***
                                    es_parte_inventario_actual = reader.GetBoolean(reader.GetOrdinal("es_parte_inventario_actual"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                // Es buena práctica incluir el tipo de excepción para el log o el manejo de errores
                return StatusCode(500, $"Error al obtener los conteos de inventario: {ex.Message}");
            }
        }

        // Usaremos un DTO (Data Transfer Object) para evitar el uso de dynamic,
        // mejorar la legibilidad y tipado, aunque mantendré el uso de dynamic en el
        // código principal por simplicidad al ser solo una respuesta de ejemplo.

        // [Este código C# asume que tienes definido el NpgsqlConnection, el _connectionString, y los namespaces necesarios]

        [HttpGet("conteos-inventario-analisis")] // Nuevo endpoint para el análisis
        public async Task<IActionResult> GetConteosInventarioAnalisis([FromQuery] int agenciaId)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteosAnalizados = new List<dynamic>(); // Se mantiene dynamic para el ejemplo, pero se recomienda un DTO

            // Query que trae todo el histórico de conteos, los artículos sin contar,
            // y añade el cálculo de faltantes/sobrantes y la clasificación.
            string sql = @"
WITH conteos_con_usuarios AS (
    -- Prepara los conteos y parsea los IDs de usuario a INTEGER para JOINs
    SELECT
        ci.*,
        CASE
            WHEN ci.usuario_contador IS NOT NULL
                 AND ci.usuario_contador <> 'undefined'
                 AND ci.usuario_contador ~ '^[0-9]+$'
            THEN ci.usuario_contador::integer
            ELSE NULL
        END as usuario_contador_int,
        CASE
            WHEN ci.usuario_reconteo IS NOT NULL
                 AND ci.usuario_reconteo <> 'undefined'
                 AND ci.usuario_reconteo ~ '^[0-9]+$'
            THEN ci.usuario_reconteo::integer
            ELSE NULL
        END as usuario_reconteo_int
    FROM conteos_inventario ci
    WHERE ci.agencia_id = @agenciaId

),
articulos_de_agencia AS (
    -- Artículos del inventario actual en la agencia
    SELECT
        art.*,
        ag.id as agencia_id_interno,
        ag.nombre as nombre_agencia
    FROM public.inventario_repuestos art
    INNER JOIN public.agencias ag ON TRIM(art.bodega_id) = TRIM(ag.codigo_agencia)
    WHERE ag.id = @agenciaId
),
conteo_unificado AS (
    -- 1. Artículos que tienen un registro de conteo (TODO el histórico 'día a día')
    SELECT
        ci.id,
        ci.agencia_id,
        COALESCE(TRIM(ci.codigo_interno_agencia), TRIM(art.articulo)) as codigo_articulo,
        art.nombre as nombre_articulo,
        COALESCE(ci.descripcion, art.nombre) as descripcion,
        art.stock,
        ci.cantidad_contada,
        ci.cantidad_reconteo,
        ci.fecha_conteo,
        ci.fecha_reconteo,
        ci.requiere_reconteo,
        TRUE as tiene_conteo,
        CASE WHEN art.articulo IS NOT NULL THEN TRUE ELSE FALSE END as es_parte_inventario_actual,
        -- Campos para el análisis
        CASE
            WHEN ci.cantidad_reconteo IS NOT NULL THEN ci.cantidad_reconteo
            ELSE ci.cantidad_contada
        END as cantidad_final_contada,
        art.bodega_id, art.bodega, art.clase_id, art.clase, art.grupo_id, art.grupo,
        art.stock_reservado, art.stock_disponible, art.ubicacion, art.linea_comp_id, art.linea_competencia,
        art.fob, art.costo_uni, art.costo_total, art.costo_promedio, art.precio_sin_iva, art.descuento_maximo,
        art.primera_fecha_compra, art.ultima_fecha_compra, art.ultima_fecha_venta, art.cant_vendida_ult_mes,
        art.numero_de_transferencias, ci.usuario_contador, ci.usuario_reconteo,
        ci.motivo_reconteo, ci.ubicacion as ubicacionconteo, ci.unidad as unidad, ci.observaciones,
        COALESCE(art.nombre_agencia, (SELECT nombre FROM public.agencias WHERE id = ci.agencia_id)) as nombre_agencia,
        ci.campana_id,
        COALESCE(u_contador.nombre_completo,
                 CASE
                     WHEN ci.usuario_contador IS NOT NULL AND ci.usuario_contador <> 'undefined'
                     THEN ci.usuario_contador
                     ELSE 'Sin asignar'
                 END) as contador,
        COALESCE(u_reconteo.nombre_completo,
                 CASE
                     WHEN ci.usuario_reconteo IS NOT NULL AND ci.usuario_reconteo <> 'undefined'
                     THEN ci.usuario_reconteo
                     ELSE 'Sin asignar'
                 END) as recontador
    FROM
        conteos_con_usuarios ci
    LEFT JOIN articulos_de_agencia art
        ON TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
    LEFT JOIN public.usuarios u_contador
        ON ci.usuario_contador_int = u_contador.idimport
        AND ci.agencia_id = u_contador.agencia_asignada_id
    LEFT JOIN public.usuarios u_reconteo
        ON ci.usuario_reconteo_int = u_reconteo.idimport
        AND ci.agencia_id = u_reconteo.agencia_asignada_id

    UNION ALL

    -- 2. Artículos sin conteos (que SÍ están en el inventario actual)
    SELECT
        NULL::integer as id,
        art.agencia_id_interno as agencia_id,
        TRIM(art.articulo) as codigo_articulo,
        art.nombre as nombre_articulo,
        art.nombre as descripcion,
        art.stock,
        NULL::numeric as cantidad_contada,
        NULL::numeric as cantidad_reconteo,
        NULL::timestamp as fecha_conteo,
        NULL::timestamp as fecha_reconteo,
        NULL::boolean as requiere_reconteo,
        FALSE as tiene_conteo,
        TRUE as es_parte_inventario_actual,
        -- Campos para el análisis
        0::numeric as cantidad_final_contada, -- Se considera 0 para el cálculo de diferencia
        art.bodega_id, art.bodega, art.clase_id, art.clase, art.grupo_id, art.grupo,
        art.stock_reservado, art.stock_disponible, art.ubicacion, art.linea_comp_id, art.linea_competencia,
        art.fob, art.costo_uni, art.costo_total, art.costo_promedio, art.precio_sin_iva, art.descuento_maximo,
        art.primera_fecha_compra, art.ultima_fecha_compra, art.ultima_fecha_venta, art.cant_vendida_ult_mes,
        art.numero_de_transferencias,
        NULL::character varying as usuario_contador,
        NULL::character varying as usuario_reconteo,
        NULL::text as motivo_reconteo,
        NULL::character varying as ubicacionconteo,
        NULL::character varying as unidad,
        NULL::text as observaciones,
        art.nombre_agencia,
        NULL::integer as campana_id,
        'Sin asignar' as contador,
        'Sin asignar' as recontador
    FROM
        articulos_de_agencia art
    WHERE NOT EXISTS (
        SELECT 1
        FROM conteos_con_usuarios ci
        WHERE TRIM(ci.codigo_interno_agencia) = TRIM(art.articulo)
    )
)
-- Consulta final con los cálculos de faltantes/sobrantes
SELECT
    *, -- Trae todas las columnas anteriores
    (stock - cantidad_final_contada) as diferencia_stock,
    -- Clasificación del resultado
    CASE
        WHEN NOT es_parte_inventario_actual THEN 'FUERA_DE_INVENTARIO'
        WHEN NOT tiene_conteo THEN 'FALTANTE_NO_CONTADO'
        WHEN stock > cantidad_final_contada THEN 'FALTANTE_CON_DIFERENCIA'
        WHEN stock < cantidad_final_contada THEN 'SOBRANTE_CON_DIFERENCIA'
        ELSE 'INVENTARIO_OK' -- stock = cantidad_final_contada
    END as clasificacion_conteo
FROM
    conteo_unificado
ORDER BY
    -- Priorizar los del inventario actual y luego los que tienen diferencias
    es_parte_inventario_actual DESC,
    CASE
        WHEN clasificacion_conteo = 'FALTANTE_NO_CONTADO' THEN 1
        WHEN clasificacion_conteo = 'FALTANTE_CON_DIFERENCIA' THEN 2
        WHEN clasificacion_conteo = 'SOBRANTE_CON_DIFERENCIA' THEN 3
        WHEN clasificacion_conteo = 'INVENTARIO_OK' THEN 4
        ELSE 5 -- FUERA_DE_INVENTARIO
    END,
    codigo_articulo ASC,
    fecha_conteo ASC,
    fecha_reconteo ASC;
";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                // Se mantiene el mapeo original y se añaden las nuevas columnas
                                conteosAnalizados.Add(new
                                {
                                    id = reader.IsDBNull(reader.GetOrdinal("id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    codigo_articulo = reader.IsDBNull(reader.GetOrdinal("codigo_articulo")) ? null : reader.GetString(reader.GetOrdinal("codigo_articulo")),
                                    nombre_articulo = reader.IsDBNull(reader.GetOrdinal("nombre_articulo")) ? null : reader.GetString(reader.GetOrdinal("nombre_articulo")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    bodega_id = reader.IsDBNull(reader.GetOrdinal("bodega_id")) ? null : reader.GetString(reader.GetOrdinal("bodega_id")),
                                    bodega = reader.IsDBNull(reader.GetOrdinal("bodega")) ? null : reader.GetString(reader.GetOrdinal("bodega")),
                                    clase_id = reader.IsDBNull(reader.GetOrdinal("clase_id")) ? null : reader.GetString(reader.GetOrdinal("clase_id")),
                                    clase = reader.IsDBNull(reader.GetOrdinal("clase")) ? null : reader.GetString(reader.GetOrdinal("clase")),
                                    grupo_id = reader.IsDBNull(reader.GetOrdinal("grupo_id")) ? null : reader.GetString(reader.GetOrdinal("grupo_id")),
                                    grupo = reader.IsDBNull(reader.GetOrdinal("grupo")) ? null : reader.GetString(reader.GetOrdinal("grupo")),
                                    stock = reader.IsDBNull(reader.GetOrdinal("stock")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock")),
                                    stock_reservado = reader.IsDBNull(reader.GetOrdinal("stock_reservado")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_reservado")),
                                    stock_disponible = reader.IsDBNull(reader.GetOrdinal("stock_disponible")) ? 0 : reader.GetDecimal(reader.GetOrdinal("stock_disponible")),
                                    ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                    linea_comp_id = reader.IsDBNull(reader.GetOrdinal("linea_comp_id")) ? null : reader.GetString(reader.GetOrdinal("linea_comp_id")),
                                    linea_competencia = reader.IsDBNull(reader.GetOrdinal("linea_competencia")) ? null : reader.GetString(reader.GetOrdinal("linea_competencia")),
                                    fob = reader.IsDBNull(reader.GetOrdinal("fob")) ? 0 : reader.GetDecimal(reader.GetOrdinal("fob")),
                                    costo_uni = reader.IsDBNull(reader.GetOrdinal("costo_uni")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_uni")),
                                    costo_total = reader.IsDBNull(reader.GetOrdinal("costo_total")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_total")),
                                    costo_promedio = reader.IsDBNull(reader.GetOrdinal("costo_promedio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("costo_promedio")),
                                    precio_sin_iva = reader.IsDBNull(reader.GetOrdinal("precio_sin_iva")) ? 0 : reader.GetDecimal(reader.GetOrdinal("precio_sin_iva")),
                                    descuento_maximo = reader.IsDBNull(reader.GetOrdinal("descuento_maximo")) ? 0 : reader.GetDecimal(reader.GetOrdinal("descuento_maximo")),
                                    primera_fecha_compra = reader.IsDBNull(reader.GetOrdinal("primera_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("primera_fecha_compra")),
                                    ultima_fecha_compra = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_compra")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_compra")),
                                    ultima_fecha_venta = reader.IsDBNull(reader.GetOrdinal("ultima_fecha_venta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("ultima_fecha_venta")),
                                    cant_vendida_ult_mes = reader.IsDBNull(reader.GetOrdinal("cant_vendida_ult_mes")) ? 0 : reader.GetDecimal(reader.GetOrdinal("cant_vendida_ult_mes")),
                                    numero_de_transferencias = reader.IsDBNull(reader.GetOrdinal("numero_de_transferencias")) ? 0 : reader.GetInt32(reader.GetOrdinal("numero_de_transferencias")),
                                    cantidad_contada = reader.IsDBNull(reader.GetOrdinal("cantidad_contada")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_contada")),
                                    usuario_contador = reader.IsDBNull(reader.GetOrdinal("contador")) ? null : reader.GetString(reader.GetOrdinal("contador")),
                                    fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                    cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_reconteo")),
                                    usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("recontador")) ? null : reader.GetString(reader.GetOrdinal("recontador")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                    fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                    unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                    observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    ubicacionconteo = reader.IsDBNull(reader.GetOrdinal("ubicacionconteo")) ? null : reader.GetString(reader.GetOrdinal("ubicacionconteo")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    tiene_conteo = reader.GetBoolean(reader.GetOrdinal("tiene_conteo")),
                                    es_parte_inventario_actual = reader.GetBoolean(reader.GetOrdinal("es_parte_inventario_actual")),

                                    // *** NUEVAS COLUMNAS DE ANÁLISIS ***
                                    cantidad_final_contada = reader.GetDecimal(reader.GetOrdinal("cantidad_final_contada")),
                                    diferencia_stock = reader.GetDecimal(reader.GetOrdinal("diferencia_stock")),
                                    clasificacion_conteo = reader.GetString(reader.GetOrdinal("clasificacion_conteo"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteosAnalizados);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener y analizar los conteos de inventario: {ex.Message}");
            }
        }

        [HttpGet("detalle-fuera")]
        public async Task<IActionResult> GetConteosFueraInventarioDiario(
         [FromQuery] int agenciaId,
         [FromQuery] DateTime? fechaInicio = null,
         [FromQuery] DateTime? fechaFin = null,
         [FromQuery] string codigoArticulo = null,
         [FromQuery] bool? soloConReconteo = null)
        {
            if (agenciaId <= 0)
            {
                return BadRequest("El ID de agencia debe ser mayor a 0");
            }

            var conteos = new List<dynamic>();

            string sql = @"
SELECT
    DATE(ci.fecha_conteo) as fecha_conteo_dia,
    TO_CHAR(DATE(ci.fecha_conteo), 'DD/MM/YYYY') as fecha_formateada,
    TO_CHAR(DATE(ci.fecha_conteo), 'Day') as dia_semana,
    ci.agencia_id,
    MAX(ci.repuesto_id) as repuesto_id,
    ci.codigo_interno_agencia,
    MAX(ci.campana_id) as campana_id,
    COUNT(ci.id) as total_conteos_del_dia,
    COALESCE(SUM(ci.cantidad_contada), 0) as cantidad_total_dia,
    COALESCE(SUM(ci.valor_total), 0) as valor_total_dia,
    AVG(ci.precio_unitario) as precio_unitario_promedio,
    STRING_AGG(DISTINCT ci.ubicacion, ', ') FILTER (WHERE ci.ubicacion IS NOT NULL) as ubicaciones,
    STRING_AGG(DISTINCT ci.estado_producto, ', ') FILTER (WHERE ci.estado_producto IS NOT NULL) as estados,
    STRING_AGG(DISTINCT ci.unidad, ', ') FILTER (WHERE ci.unidad IS NOT NULL) as unidades,
    STRING_AGG(DISTINCT u.nombre_completo, ', ') FILTER (WHERE u.nombre_completo IS NOT NULL) as usuarios_nombres,
    STRING_AGG(DISTINCT ci.usuario_contador, ', ') FILTER (WHERE ci.usuario_contador IS NOT NULL) as usuarios,
    STRING_AGG(ci.observaciones, ' | ') FILTER (WHERE ci.observaciones IS NOT NULL) as observaciones_dia,
    MAX(ci.descripcion) as descripcion,
    ARRAY_AGG(ci.id ORDER BY ci.fecha_conteo) as ids_conteos_dia,
    STRING_AGG(
        'Hora: ' || TO_CHAR(ci.fecha_conteo, 'HH24:MI') ||
        ' | Usuario: ' || ci.usuario_contador || 
        ' | Ubicación: ' || COALESCE(ci.ubicacion, 'N/A') ||
        ' | Cantidad: ' || ci.cantidad_contada::text,
        ' || '
        ORDER BY ci.fecha_conteo
    ) as detalle_conteos_dia,
    AVG(ci.latitud) as latitud_promedio,
    AVG(ci.longitud) as longitud_promedio,
    BOOL_OR(ci.requiere_reconteo) as requiere_reconteo,
    COUNT(ci.id) FILTER (WHERE ci.requiere_reconteo = TRUE) as reconteos_pendientes_dia,
    STRING_AGG(ci.motivo_reconteo, ', ') FILTER (WHERE ci.motivo_reconteo IS NOT NULL) as motivos_reconteo,
    'FUERA_DE_INVENTARIO' as estado_inventario,
    MAX(ag_conteo.codigo_agencia) as codigo_agencia,
    MAX(ag_conteo.nombre) as nombre_agencia,
    MIN(ci.fecha_conteo)::time as hora_primer_conteo,
    MAX(ci.fecha_conteo)::time as hora_ultimo_conteo
FROM
    conteos_inventario ci
LEFT JOIN
    public.inventario_repuestos ir 
    ON TRIM(ci.codigo_interno_agencia) = TRIM(ir.ARTICULO)
    AND EXISTS (
        SELECT 1 FROM public.agencias ag_temp 
        WHERE TRIM(ir.bodega_id) = TRIM(ag_temp.codigo_agencia::text) 
        AND ag_temp.id = ci.agencia_id
    )
LEFT JOIN
    public.usuarios u ON ci.usuario_contador::integer = u.id
LEFT JOIN
    public.agencias ag_conteo ON ci.agencia_id = ag_conteo.id
WHERE 
    ci.agencia_id = @agenciaId
    AND TRIM(ci.usuario_contador) <> 'undefined'
    AND ci.usuario_contador IS NOT NULL
    AND ir.ARTICULO IS NULL";

            if (fechaInicio.HasValue)
            {
                sql += " AND DATE(ci.fecha_conteo) >= @fechaInicio";
            }

            if (fechaFin.HasValue)
            {
                sql += " AND DATE(ci.fecha_conteo) <= @fechaFin";
            }

            if (!string.IsNullOrEmpty(codigoArticulo))
            {
                sql += " AND ci.codigo_interno_agencia = @codigoArticulo";
            }

            if (soloConReconteo.HasValue && soloConReconteo.Value)
            {
                sql += " AND ci.requiere_reconteo = TRUE";
            }

            sql += @"
GROUP BY
    DATE(ci.fecha_conteo),
    ci.agencia_id,
    ci.codigo_interno_agencia
ORDER BY
    fecha_conteo_dia DESC,
    ci.codigo_interno_agencia";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@agenciaId", agenciaId);

                        if (fechaInicio.HasValue)
                        {
                            command.Parameters.AddWithValue("@fechaInicio", fechaInicio.Value.Date);
                        }

                        if (fechaFin.HasValue)
                        {
                            command.Parameters.AddWithValue("@fechaFin", fechaFin.Value.Date);
                        }

                        if (!string.IsNullOrEmpty(codigoArticulo))
                        {
                            command.Parameters.AddWithValue("@codigoArticulo", codigoArticulo);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                conteos.Add(new
                                {
                                    fecha_conteo_dia = reader.IsDBNull(reader.GetOrdinal("fecha_conteo_dia")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo_dia")),
                                    fecha_formateada = reader.IsDBNull(reader.GetOrdinal("fecha_formateada")) ? null : reader.GetString(reader.GetOrdinal("fecha_formateada")),
                                    dia_semana = reader.IsDBNull(reader.GetOrdinal("dia_semana")) ? null : reader.GetString(reader.GetOrdinal("dia_semana")),
                                    agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                    repuesto_id = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("repuesto_id")),
                                    codigo_interno_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_interno_agencia")),
                                    campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                    total_conteos_del_dia = reader.IsDBNull(reader.GetOrdinal("total_conteos_del_dia")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("total_conteos_del_dia")),
                                    cantidad_total_dia = reader.IsDBNull(reader.GetOrdinal("cantidad_total_dia")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("cantidad_total_dia")),
                                    valor_total_dia = reader.IsDBNull(reader.GetOrdinal("valor_total_dia")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total_dia")),
                                    precio_unitario_promedio = reader.IsDBNull(reader.GetOrdinal("precio_unitario_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario_promedio")),
                                    ubicaciones = reader.IsDBNull(reader.GetOrdinal("ubicaciones")) ? null : reader.GetString(reader.GetOrdinal("ubicaciones")),
                                    estados = reader.IsDBNull(reader.GetOrdinal("estados")) ? null : reader.GetString(reader.GetOrdinal("estados")),
                                    unidades = reader.IsDBNull(reader.GetOrdinal("unidades")) ? null : reader.GetString(reader.GetOrdinal("unidades")),
                                    usuarios_nombres = reader.IsDBNull(reader.GetOrdinal("usuarios_nombres")) ? null : reader.GetString(reader.GetOrdinal("usuarios_nombres")),
                                    usuarios = reader.IsDBNull(reader.GetOrdinal("usuarios")) ? null : reader.GetString(reader.GetOrdinal("usuarios")),
                                    observaciones_dia = reader.IsDBNull(reader.GetOrdinal("observaciones_dia")) ? null : reader.GetString(reader.GetOrdinal("observaciones_dia")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    ids_conteos_dia = reader.IsDBNull(reader.GetOrdinal("ids_conteos_dia")) ? null : reader.GetFieldValue<int[]>(reader.GetOrdinal("ids_conteos_dia")),
                                    detalle_conteos_dia = reader.IsDBNull(reader.GetOrdinal("detalle_conteos_dia")) ? null : reader.GetString(reader.GetOrdinal("detalle_conteos_dia")),
                                    latitud_promedio = reader.IsDBNull(reader.GetOrdinal("latitud_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("latitud_promedio")),
                                    longitud_promedio = reader.IsDBNull(reader.GetOrdinal("longitud_promedio")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("longitud_promedio")),
                                    requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                    reconteos_pendientes_dia = reader.IsDBNull(reader.GetOrdinal("reconteos_pendientes_dia")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("reconteos_pendientes_dia")),
                                    motivos_reconteo = reader.IsDBNull(reader.GetOrdinal("motivos_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivos_reconteo")),
                                    estado_inventario = reader.IsDBNull(reader.GetOrdinal("estado_inventario")) ? null : reader.GetString(reader.GetOrdinal("estado_inventario")),
                                    codigo_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_agencia")),
                                    nombre_agencia = reader.IsDBNull(reader.GetOrdinal("nombre_agencia")) ? null : reader.GetString(reader.GetOrdinal("nombre_agencia")),
                                    hora_primer_conteo = reader.IsDBNull(reader.GetOrdinal("hora_primer_conteo")) ? (TimeSpan?)null : reader.GetFieldValue<TimeSpan>(reader.GetOrdinal("hora_primer_conteo")),
                                    hora_ultimo_conteo = reader.IsDBNull(reader.GetOrdinal("hora_ultimo_conteo")) ? (TimeSpan?)null : reader.GetFieldValue<TimeSpan>(reader.GetOrdinal("hora_ultimo_conteo"))
                                });
                            }
                        }
                    }
                }
                return Ok(conteos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos fuera de inventario: {ex.Message}");
            }
        }


        

        // Uso:
        // GET /api/controller/conteos-inventario?agenciaId=5
        // GET /api/controller/conteos-inventario?agenciaId=5&requiereReconteo=true
        // GET /api/controller/conteos-inventario?agenciaId=5&requiereReconteo=false


        [HttpGet("conteos")]
        public async Task<IActionResult> GetConteos()
        {
            var conteos = new Dictionary<int, dynamic>();

            string sql = @"
        SELECT 
            ci.*,
            ic.nombre_archivo,
            ic.ruta_archivo,
            ic.tamano_bytes,
            ic.fecha_subida
        FROM 
            conteos_inventario ci
        LEFT JOIN 
            imagenes_conteo ic ON ci.id = ic.conteo_id
        ORDER BY 
            ci.id DESC, ic.id desc";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var conteoId = reader.GetInt32(reader.GetOrdinal("id"));
                                if (!conteos.ContainsKey(conteoId))
                                {
                                    conteos.Add(conteoId, new
                                    {
                                        id = conteoId,
                                        campana_id = reader.IsDBNull(reader.GetOrdinal("campana_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("campana_id")),
                                        agencia_id = reader.IsDBNull(reader.GetOrdinal("agencia_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("agencia_id")),
                                        repuesto_id = reader.IsDBNull(reader.GetOrdinal("repuesto_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("repuesto_id")),
                                        ubicacion_fisica_id = reader.IsDBNull(reader.GetOrdinal("ubicacion_fisica_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("ubicacion_fisica_id")),
                                        codigo_interno_agencia = reader.IsDBNull(reader.GetOrdinal("codigo_interno_agencia")) ? null : reader.GetString(reader.GetOrdinal("codigo_interno_agencia")),
                                        cantidad_contada = reader.GetInt32(reader.GetOrdinal("cantidad_contada")),
                                        precio_unitario = reader.IsDBNull(reader.GetOrdinal("precio_unitario")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("precio_unitario")),
                                        valor_total = reader.IsDBNull(reader.GetOrdinal("valor_total")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("valor_total")),
                                        estado_producto = reader.IsDBNull(reader.GetOrdinal("estado_producto")) ? null : reader.GetString(reader.GetOrdinal("estado_producto")),
                                        observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                        usuario_contador = reader.IsDBNull(reader.GetOrdinal("usuario_contador")) ? null : reader.GetString(reader.GetOrdinal("usuario_contador")),
                                        fecha_conteo = reader.IsDBNull(reader.GetOrdinal("fecha_conteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_conteo")),
                                        latitud = reader.IsDBNull(reader.GetOrdinal("latitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("latitud")),
                                        longitud = reader.IsDBNull(reader.GetOrdinal("longitud")) ? (double?)null : reader.GetDouble(reader.GetOrdinal("longitud")),
                                        requiere_reconteo = reader.IsDBNull(reader.GetOrdinal("requiere_reconteo")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("requiere_reconteo")),
                                        motivo_reconteo = reader.IsDBNull(reader.GetOrdinal("motivo_reconteo")) ? null : reader.GetString(reader.GetOrdinal("motivo_reconteo")),
                                        fecha_reconteo = reader.IsDBNull(reader.GetOrdinal("fecha_reconteo")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_reconteo")),
                                        usuario_reconteo = reader.IsDBNull(reader.GetOrdinal("usuario_reconteo")) ? null : reader.GetString(reader.GetOrdinal("usuario_reconteo")),
                                        cantidad_reconteo = reader.IsDBNull(reader.GetOrdinal("cantidad_reconteo")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("cantidad_reconteo")),
                                        ubicacion = reader.IsDBNull(reader.GetOrdinal("ubicacion")) ? null : reader.GetString(reader.GetOrdinal("ubicacion")),
                                        descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                        unidad = reader.IsDBNull(reader.GetOrdinal("unidad")) ? null : reader.GetString(reader.GetOrdinal("unidad")),
                                        imagenes = new List<object>()
                                    });
                                }

                                // Agregar la imagen al conteo correspondiente si existe
                                if (!reader.IsDBNull(reader.GetOrdinal("nombre_archivo")))
                                {
                                    conteos[conteoId].imagenes.Add(new
                                    {
                                        nombre_archivo = reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                        ruta_archivo = reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                        tamano_bytes = reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                                        fecha_subida = reader.GetDateTime(reader.GetOrdinal("fecha_subida"))
                                    });
                                }
                            }
                        }
                    }
                }
                return Ok(conteos.Values);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos: {ex.Message}");
            }
        }

        [HttpGet("conteos/total/{oficinaId}")]
        public async Task<IActionResult> GetTotalItems(string oficinaId)
        {
            string sql = @"
        SELECT COUNT(*) as total_items 
        FROM public.inventario_repuestos 
        WHERE oficina_id = @oficinaId";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@oficinaId", oficinaId);

                        var totalItems = await command.ExecuteScalarAsync();

                        return Ok(new
                        {
                            oficina_id = oficinaId,
                            total_items = Convert.ToInt64(totalItems)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener el total de items: {ex.Message}");
            }
        }
        // Necesitas agregar esta referencia

        // ... (otros using)

        [HttpDelete("conteo/{id}")]
        public async Task<IActionResult> DeleteConteo(int id)
        {
            if (id <= 0)
                return BadRequest("El ID del conteo debe ser mayor a 0");

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Eliminar imágenes asociadas primero (FK)
                const string deleteImagenesSql =
                    "DELETE FROM imagenes_conteo WHERE conteo_id = @id";

                using (var cmd = new NpgsqlCommand(deleteImagenesSql, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 2. Eliminar el conteo
                const string deleteConteoSql =
                    "DELETE FROM conteos_inventario WHERE id = @id";

                int rowsAffected;
                using (var cmd = new NpgsqlCommand(deleteConteoSql, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    rowsAffected = await cmd.ExecuteNonQueryAsync();
                }

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync();
                    return NotFound($"No se encontró el conteo con ID {id}");
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    mensaje = "Conteo eliminado correctamente",
                    conteo_id = id
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new
                {
                    error = "Error al eliminar el conteo",
                    mensaje = ex.Message
                });
            }
        }

        [HttpGet("imagen")]
    public IActionResult GetImagen([FromQuery] string rutaRelativa)
    {
        // Ruta base del servidor.
        var imageBasePath = "C:\\Users\\Administrator\\Desktop\\importaciones\\DotnetApiPostgres.Api\\wwwroot\\uploads";

        // Validación de seguridad para la ruta relativa
        if (string.IsNullOrEmpty(rutaRelativa) || rutaRelativa.Contains(".."))
        {
            return BadRequest("Ruta de archivo no válida.");
        }

        var filePath = Path.Combine(imageBasePath, rutaRelativa);

        if (!System.IO.File.Exists(filePath))
        {
            return NotFound();
        }

        // Crea una instancia del proveedor de tipos de contenido
        var provider = new FileExtensionContentTypeProvider();

        // Intenta obtener el MIME type del archivo
        if (!provider.TryGetContentType(filePath, out string contentType))
        {
            // Si no se puede determinar el tipo, usa un tipo genérico
            contentType = "application/octet-stream";
        }

        // Devuelve el archivo físico con el tipo de contenido correcto
        return PhysicalFile(filePath, contentType);
    }


        // Endpoint para registrar un nuevo conteo de inventario con opción de subir imágenes
        // Endpoint para registrar un nuevo conteo de inventario con guardado optimizado de imágenes

        [HttpPost("conteo")]
        public async Task<IActionResult> CreateConteo(
                    [FromForm] ConteoInventarioDto conteoDto,
                    [FromForm] List<IFormFile> imagenes,
                    [FromForm(Name = "clientOpId")] Guid? clientOpId = null)   // ← NUEVO
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // ── Resolver AgenciaId "24" o "024" → id entero real ──
                int? agenciaIdResuelto = null;
                if (!string.IsNullOrEmpty(conteoDto.AgenciaId))
                {
                    var codigoNormalizado = conteoDto.AgenciaId.Trim().PadLeft(3, '0');

                    using var cmdAgencia = new NpgsqlCommand(
                        "SELECT idagencia FROM agencias WHERE idagencia = @idagencia AND estado = true LIMIT 1",
                        connection);
                    cmdAgencia.Parameters.AddWithValue("idagencia", codigoNormalizado);

                    var resultado = await cmdAgencia.ExecuteScalarAsync();
                    if (resultado == null)
                        return BadRequest($"No existe una agencia activa con código '{codigoNormalizado}'.");

                    agenciaIdResuelto = Convert.ToInt32(resultado);
                }

                // ── BLOQUE 1: Solo el conteo con transacción ──
                int conteoId;
                bool conteoYaExistia = false;   // ← NUEVO: true si fue un reintento idempotente

                using (var transaction = await connection.BeginTransactionAsync())
                {
                    try
                    {
                        // ✅ IDEMPOTENCIA: se agrega client_op_id + ON CONFLICT DO NOTHING.
                        // El WHERE del ON CONFLICT debe coincidir con el índice PARCIAL.
                        string insertConteoSql = @"
INSERT INTO conteos_inventario (
    campana_id, agencia_id, repuesto_id, ubicacion_fisica_id,
    codigo_interno_agencia, cantidad_contada, precio_unitario, valor_total,
    estado_producto, observaciones, usuario_contador, fecha_conteo,
    latitud, longitud, requiere_reconteo, ubicacion, descripcion, unidad,
    client_op_id)
VALUES (
    @campana_id, @agencia_id, @repuesto_id, @ubicacion_fisica_id,
    @codigo_interno_agencia, @cantidad_contada, @precio_unitario, @valor_total,
    @estado_producto, @observaciones, @usuario_contador, @fecha_conteo,
    @latitud, @longitud, @requiere_reconteo, @ubicacion, @descripcion, @unidad,
    @client_op_id)
ON CONFLICT (client_op_id) WHERE client_op_id IS NOT NULL DO NOTHING
RETURNING id;";

                        using (var command = new NpgsqlCommand(insertConteoSql, connection, transaction))
                        {
                            command.Parameters.AddWithValue("campana_id", conteoDto.CampanaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("agencia_id", agenciaIdResuelto ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("repuesto_id", conteoDto.RepuestoId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("ubicacion_fisica_id", conteoDto.UbicacionFisicaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("codigo_interno_agencia", (object)conteoDto.CodigoInternoAgencia ?? DBNull.Value);
                            command.Parameters.AddWithValue("estado_producto", (object)conteoDto.EstadoProducto ?? DBNull.Value);
                            command.Parameters.AddWithValue("observaciones", (object)conteoDto.Observaciones ?? DBNull.Value);
                            command.Parameters.AddWithValue("usuario_contador", (object)conteoDto.UsuarioContador ?? DBNull.Value);
                            command.Parameters.AddWithValue("fecha_conteo", DateTime.UtcNow);
                            command.Parameters.AddWithValue("requiere_reconteo", conteoDto.RequiereReconteo ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("ubicacion", (object)conteoDto.Ubicacion ?? DBNull.Value);
                            command.Parameters.AddWithValue("descripcion", (object)conteoDto.Descripcion ?? DBNull.Value);
                            command.Parameters.AddWithValue("unidad", (object)conteoDto.Unidad ?? DBNull.Value);

                            // ── cantidad_contada: máximo 2 decimales ──
                            command.Parameters.Add("cantidad_contada", NpgsqlDbType.Numeric).Value =
                                Math.Round(conteoDto.CantidadContada, 2);

                            command.Parameters.Add("precio_unitario", NpgsqlDbType.Numeric).Value =
                                conteoDto.PrecioUnitario.HasValue
                                    ? (object)Math.Round(decimal.Parse(conteoDto.PrecioUnitario.Value.ToString("F4")), 2)
                                    : DBNull.Value;

                            command.Parameters.Add("valor_total", NpgsqlDbType.Numeric).Value =
                                conteoDto.ValorTotal.HasValue
                                    ? (object)Math.Round(decimal.Parse(conteoDto.ValorTotal.Value.ToString("F4")), 2)
                                    : DBNull.Value;

                            command.Parameters.Add("latitud", NpgsqlDbType.Numeric).Value =
                                conteoDto.Latitud.HasValue
                                    ? (object)Math.Round((decimal)conteoDto.Latitud.Value, 8)
                                    : DBNull.Value;

                            command.Parameters.Add("longitud", NpgsqlDbType.Numeric).Value =
                                conteoDto.Longitud.HasValue
                                    ? (object)Math.Round((decimal)conteoDto.Longitud.Value, 8)
                                    : DBNull.Value;

                            // ✅ NUEVO: id de operación del cliente (uuid) o NULL
                            command.Parameters.Add("client_op_id", NpgsqlDbType.Uuid).Value =
                                clientOpId.HasValue ? (object)clientOpId.Value : DBNull.Value;

                            // ExecuteScalar puede devolver NULL si el ON CONFLICT hizo DO NOTHING
                            var scalarId = await command.ExecuteScalarAsync();

                            if (scalarId != null && scalarId != DBNull.Value)
                            {
                                // Caso normal: se insertó y devolvió el id nuevo
                                conteoId = Convert.ToInt32(scalarId);
                            }
                            else
                            {
                                // DO NOTHING: el conteo con este client_op_id YA existía → reintento.
                                // Recuperamos el id ya guardado (solo posible si vino clientOpId).
                                if (clientOpId.HasValue)
                                {
                                    using var cmdExist = new NpgsqlCommand(
                                        "SELECT id FROM conteos_inventario WHERE client_op_id = @cid LIMIT 1",
                                        connection, transaction);
                                    cmdExist.Parameters.Add("cid", NpgsqlDbType.Uuid).Value = clientOpId.Value;

                                    var existente = await cmdExist.ExecuteScalarAsync();
                                    if (existente == null || existente == DBNull.Value)
                                        throw new Exception("Conflicto de idempotencia sin id recuperable.");

                                    conteoId = Convert.ToInt32(existente);
                                    conteoYaExistia = true;
                                }
                                else
                                {
                                    // Sin clientOpId no debería ocurrir DO NOTHING; si pasa, error real.
                                    throw new Exception("El INSERT del conteo no devolvió id.");
                                }
                            }
                        }

                        await transaction.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(500, $"Error al guardar el conteo: {ex.Message}");
                    }
                }

                // ── BLOQUE 2: Imágenes ──
                // ✅ En un reintento idempotente NO se re-suben (ya se subieron en el
                //    intento original). Limitación menor: si el intento original murió
                //    justo entre el commit del conteo y la subida de imágenes, esas
                //    fotos podrían faltar; el dato crítico (la cantidad) nunca se pierde.
                if (!conteoYaExistia && imagenes != null && imagenes.Count > 0)
                {
                    try
                    {
                        var basePath = Path.Combine(@"C:\inetpub\wwwroot\bodega\api\wwwroot\uploads", conteoId.ToString());
                        Directory.CreateDirectory(basePath);

                        var imageTasks = imagenes.Select(async file =>
                        {
                            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                            var filePath = Path.Combine(basePath, fileName);

                            using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
                            {
                                await file.CopyToAsync(fileStream);
                            }

                            return new
                            {
                                ConteoId = conteoId,
                                NombreArchivo = file.FileName,
                                RutaArchivo = filePath,
                                TamanoBytes = file.Length,
                                FechaSubida = DateTime.UtcNow
                            };
                        }).ToList();

                        var imageData = await Task.WhenAll(imageTasks);

                        using (var batchConnection = new NpgsqlConnection(_connectionString))
                        {
                            await batchConnection.OpenAsync();

                            string insertImageSql = @"
INSERT INTO imagenes_conteo (conteo_id, nombre_archivo, ruta_archivo, tamano_bytes, fecha_subida)
VALUES (@conteo_id, @nombre_archivo, @ruta_archivo, @tamano_bytes, @fecha_subida);";

                            using (var batch = new NpgsqlBatch(batchConnection))
                            {
                                foreach (var img in imageData)
                                {
                                    var cmd = new NpgsqlBatchCommand(insertImageSql);
                                    cmd.Parameters.AddWithValue("conteo_id", img.ConteoId);
                                    cmd.Parameters.AddWithValue("nombre_archivo", img.NombreArchivo);
                                    cmd.Parameters.AddWithValue("ruta_archivo", img.RutaArchivo);
                                    cmd.Parameters.AddWithValue("tamano_bytes", (int)img.TamanoBytes);
                                    cmd.Parameters.AddWithValue("fecha_subida", img.FechaSubida);
                                    batch.BatchCommands.Add(cmd);
                                }

                                await batch.ExecuteNonQueryAsync();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        return StatusCode(500, $"Conteo guardado (id:{conteoId}) pero error en imágenes: {ex.Message}");
                    }
                }

                // ── Invalidar cache de conteosunif8 + avisar por SSE ──
                //    El usuario que guardó ya lo ve al instante por el guardado local (Paso 2);
                //    esto es para que el RESTO de usuarios se entere sin esperar el poll.
                var campanaInval = conteoDto.CampanaId ?? await ObtenerCampanaActivaId();
                if (campanaInval.HasValue)
                {
                    if (agenciaIdResuelto.HasValue)
                        _cache.Remove($"conteosunif8:{agenciaIdResuelto.Value}:{campanaInval.Value}");
                    _cache.Remove($"conteosunif8:all:{campanaInval.Value}");

                    // ── NOTIFY: avisa a los clientes SSE de esa agencia+campaña ──
                    //    (solo si hay agencia resuelta; sin ella no hay a quién dirigir el aviso)
                    if (agenciaIdResuelto.HasValue)
                    {
                        try
                        {
                            var payload = $"agencia:{agenciaIdResuelto.Value}:campana:{campanaInval.Value}";
                            using var cmdNotify = new NpgsqlCommand(
                                "SELECT pg_notify(@canal, @payload)", connection);
                            cmdNotify.Parameters.AddWithValue("canal", "conteo_channel");
                            cmdNotify.Parameters.AddWithValue("payload", payload);
                            await cmdNotify.ExecuteNonQueryAsync();
                        }
                        catch (Exception exNotify)
                        {
                            // El NOTIFY es "best-effort": si falla, el conteo YA está guardado
                            // y el poll de seguridad lo traerá igual. No rompemos la respuesta
                            // por un fallo de aviso.
                            _logger.LogWarning(exNotify,
                                "NOTIFY falló para conteo {ConteoId}, se ignora.", conteoId);
                        }
                    }
                }

                // ✅ Se devuelve yaExistia para que el frontend distinga "guardado nuevo"
                //    de "reintento que confirmó un guardado previo". En ambos casos el
                //    conteo está persistido y el conteoId es válido.
                return Ok(new
                {
                    message = conteoYaExistia
                        ? "Conteo ya estaba guardado (reintento idempotente confirmado)"
                        : "Conteo e imágenes guardados correctamente",
                    conteoId,
                    yaExistia = conteoYaExistia
                });
            }
        }



        // Endpoint para actualizar un conteo
        [HttpPut("conteo2/{id}")]
        public async Task<IActionResult> UpdateConteo2(int id, [FromBody] ConteoInventarioDto conteoDto)
        {
            string updateSql = @"
UPDATE conteos_inventario SET 
    campana_id             = @campana_id,
    agencia_id             = @agencia_id,
    repuesto_id            = @repuesto_id,
    ubicacion_fisica_id    = @ubicacion_fisica_id,
    codigo_interno_agencia = @codigo_interno_agencia,
    cantidad_contada       = @cantidad_contada,
    precio_unitario        = @precio_unitario,
    valor_total            = @valor_total,
    estado_producto        = @estado_producto,
    observaciones          = @observaciones,
    usuario_contador       = @usuario_contador,
    latitud                = @latitud,
    longitud               = @longitud,
    requiere_reconteo      = @requiere_reconteo,
    motivo_reconteo        = @motivo_reconteo,
    usuario_reconteo       = @usuario_reconteo,
    cantidad_reconteo      = @cantidad_reconteo,
    fecha_reconteo         = @fecha_reconteo
WHERE id = @id";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // ── Resolver AgenciaId "24" o "024" → id entero real ──
                    int? agenciaIdResuelto = null;
                    if (!string.IsNullOrEmpty(conteoDto.AgenciaId))
                    {
                        var codigoNormalizado = conteoDto.AgenciaId.Trim().PadLeft(3, '0');

                        using var cmdAgencia = new NpgsqlCommand(
                            "SELECT id FROM agencias WHERE idagencia = @idagencia AND estado = true LIMIT 1",
                            connection);
                        cmdAgencia.Parameters.AddWithValue("idagencia", codigoNormalizado);

                        var resultado = await cmdAgencia.ExecuteScalarAsync();
                        if (resultado == null)
                            return BadRequest($"No existe una agencia activa con código '{codigoNormalizado}'.");

                        agenciaIdResuelto = Convert.ToInt32(resultado);
                    }

                    using (var command = new NpgsqlCommand(updateSql, connection))
                    {
                        command.Parameters.AddWithValue("id", id);
                        command.Parameters.AddWithValue("campana_id", conteoDto.CampanaId ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("agencia_id", agenciaIdResuelto ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("repuesto_id", conteoDto.RepuestoId ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("ubicacion_fisica_id", conteoDto.UbicacionFisicaId ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("codigo_interno_agencia", (object)conteoDto.CodigoInternoAgencia ?? DBNull.Value);
                        command.Parameters.AddWithValue("estado_producto", (object)conteoDto.EstadoProducto ?? DBNull.Value);
                        command.Parameters.AddWithValue("observaciones", (object)conteoDto.Observaciones ?? DBNull.Value);
                        command.Parameters.AddWithValue("usuario_contador", (object)conteoDto.UsuarioContador ?? DBNull.Value);
                        command.Parameters.AddWithValue("requiere_reconteo", conteoDto.RequiereReconteo ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("motivo_reconteo", (object)conteoDto.MotivoReconteo ?? DBNull.Value);
                        command.Parameters.AddWithValue("usuario_reconteo", (object)conteoDto.UsuarioReconteo ?? DBNull.Value);
                        command.Parameters.AddWithValue("cantidad_reconteo", conteoDto.CantidadReconteo ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("fecha_reconteo", DateTime.UtcNow);

                        // ── cantidad_contada: máximo 2 decimales ──
                        command.Parameters.Add("cantidad_contada", NpgsqlDbType.Numeric).Value =
                            Math.Round(conteoDto.CantidadContada, 2);

                        command.Parameters.Add("precio_unitario", NpgsqlDbType.Numeric).Value =
                            conteoDto.PrecioUnitario.HasValue
                                ? (object)Math.Round(decimal.Parse(conteoDto.PrecioUnitario.Value.ToString("F4")), 2)
                                : DBNull.Value;

                        command.Parameters.Add("valor_total", NpgsqlDbType.Numeric).Value =
                            conteoDto.ValorTotal.HasValue
                                ? (object)Math.Round(decimal.Parse(conteoDto.ValorTotal.Value.ToString("F4")), 2)
                                : DBNull.Value;

                        command.Parameters.Add("latitud", NpgsqlDbType.Numeric).Value =
                            conteoDto.Latitud.HasValue
                                ? (object)Math.Round((decimal)conteoDto.Latitud.Value, 8)
                                : DBNull.Value;

                        command.Parameters.Add("longitud", NpgsqlDbType.Numeric).Value =
                            conteoDto.Longitud.HasValue
                                ? (object)Math.Round((decimal)conteoDto.Longitud.Value, 8)
                                : DBNull.Value;

                        int rowsAffected = await command.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                            return Ok("Conteo actualizado correctamente");

                        return NotFound("Conteo no encontrado");
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar el conteo: {ex.Message}");
            }
        }



        [HttpPut("conteo/{id}")]
        public async Task<IActionResult> UpdateConteo(int id, [FromBody] ConteoInventarioDto conteoDto)
        {
            if (id <= 0)
                return BadRequest("El ID del conteo debe ser mayor a 0");

            if (conteoDto.CantidadContada < 0)
                return BadRequest("La cantidad no puede ser negativa");

            if (string.IsNullOrWhiteSpace(conteoDto.UsuarioContador) || conteoDto.UsuarioContador == "undefined")
                return BadRequest("Usuario no válido para editar el conteo");

            string updateSql = @"
UPDATE conteos_inventario SET 
    cantidad_contada       = @cantidad_contada,
    precio_unitario        = @precio_unitario,
    valor_total            = @valor_total,
    estado_producto        = @estado_producto,
    observaciones          = @observaciones,
    ubicacion              = @ubicacion
WHERE id = @id
  AND usuario_contador = @usuario_contador
RETURNING id;";

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new NpgsqlCommand(updateSql, connection))
                    {
                        command.Parameters.AddWithValue("id", id);
                        command.Parameters.AddWithValue("estado_producto", (object)conteoDto.EstadoProducto ?? DBNull.Value);
                        command.Parameters.AddWithValue("observaciones", (object)conteoDto.Observaciones ?? DBNull.Value);
                        command.Parameters.AddWithValue("ubicacion", (object)conteoDto.Ubicacion ?? DBNull.Value);
                        // ✅ Se usa SOLO para validar propiedad en el WHERE
                        command.Parameters.AddWithValue("usuario_contador", conteoDto.UsuarioContador.Trim());

                        // cantidad_contada: máximo 2 decimales (mismo criterio que CreateConteo)
                        command.Parameters.Add("cantidad_contada", NpgsqlDbType.Numeric).Value =
                            Math.Round(conteoDto.CantidadContada, 2);

                        command.Parameters.Add("precio_unitario", NpgsqlDbType.Numeric).Value =
                            conteoDto.PrecioUnitario.HasValue
                                ? (object)Math.Round(decimal.Parse(conteoDto.PrecioUnitario.Value.ToString("F4")), 2)
                                : DBNull.Value;

                        command.Parameters.Add("valor_total", NpgsqlDbType.Numeric).Value =
                            conteoDto.ValorTotal.HasValue
                                ? (object)Math.Round(decimal.Parse(conteoDto.ValorTotal.Value.ToString("F4")), 2)
                                : DBNull.Value;

                        var resultado = await command.ExecuteScalarAsync();

                        if (resultado == null)
                        {
                            // El conteo no existe O pertenece a otro usuario
                            return StatusCode(403, new
                            {
                                mensaje = "No se pudo actualizar: el conteo no existe o no fue realizado por este usuario"
                            });
                        }

                        return Ok(new
                        {
                            id = Convert.ToInt32(resultado),
                            mensaje = "Conteo actualizado correctamente"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al actualizar el conteo: {ex.Message}");
            }
        }


        [HttpGet("campanas/activa")]
        public async Task<IActionResult> GetCampanaActiva()
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    using (var command = new NpgsqlCommand(
                        @"SELECT id, nombre, descripcion, fecha_inicio, fecha_fin, estado, tipo_inventario
                  FROM campanas_inventario
                  WHERE LOWER(estado) = 'activa'
                  ORDER BY id DESC
                  LIMIT 1", connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                return Ok(new
                                {
                                    id = reader.GetInt32(reader.GetOrdinal("id")),
                                    nombre = reader.IsDBNull(reader.GetOrdinal("nombre")) ? null : reader.GetString(reader.GetOrdinal("nombre")),
                                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    fecha_inicio = reader.IsDBNull(reader.GetOrdinal("fecha_inicio")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_inicio")),
                                    fecha_fin = reader.IsDBNull(reader.GetOrdinal("fecha_fin")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_fin")),
                                    estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? null : reader.GetString(reader.GetOrdinal("estado")),
                                    tipo_inventario = reader.IsDBNull(reader.GetOrdinal("tipo_inventario")) ? null : reader.GetString(reader.GetOrdinal("tipo_inventario"))
                                });
                            }
                            return NotFound(new { mensaje = "No hay ninguna campaña con estado 'activa'. Active una con PUT campanas/{id}/activar." });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener la campaña activa: {ex.Message}");
            }
        }


        // ─────────────────────────────────────────────────────────────────────────────
        // B) NUEVO ENDPOINT: activar una campaña (desactiva todas las demás)
        //    Garantiza que solo UNA campaña esté activa a la vez, en una transacción.
        // ─────────────────────────────────────────────────────────────────────────────
        [HttpPut("campanas/{id}/activar")]
        public async Task<IActionResult> ActivarCampana(int id)
        {
            if (id <= 0) return BadRequest("El ID de campaña debe ser mayor a 0");

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1) Verificar que la campaña exista
                using (var check = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM campanas_inventario WHERE id = @id", connection, transaction))
                {
                    check.Parameters.AddWithValue("@id", id);
                    if (Convert.ToInt64(await check.ExecuteScalarAsync()) == 0)
                    {
                        await transaction.RollbackAsync();
                        return NotFound($"No existe la campaña con id {id}");
                    }
                }

                // 2) Desactivar cualquier otra campaña activa
                using (var desactivar = new NpgsqlCommand(
                    @"UPDATE campanas_inventario
              SET estado = 'inactiva', fecha_actualizacion = @ahora
              WHERE LOWER(estado) = 'activa' AND id <> @id", connection, transaction))
                {
                    desactivar.Parameters.AddWithValue("@id", id);
                    desactivar.Parameters.AddWithValue("@ahora", DateTime.Now);
                    await desactivar.ExecuteNonQueryAsync();
                }

                // 3) Activar la solicitada
                using (var activar = new NpgsqlCommand(
                    @"UPDATE campanas_inventario
              SET estado = 'activa', fecha_actualizacion = @ahora
              WHERE id = @id", connection, transaction))
                {
                    activar.Parameters.AddWithValue("@id", id);
                    activar.Parameters.AddWithValue("@ahora", DateTime.Now);
                    await activar.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return Ok(new { mensaje = "Campaña activada correctamente", campana_id = id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"Error al activar la campaña: {ex.Message}");
            }
        }


        // ─────────────────────────────────────────────────────────────────────────────
        // C) NUEVO HELPER: id de la campaña activa (null si no hay ninguna)
        // ─────────────────────────────────────────────────────────────────────────────
        private async Task<int?> ObtenerCampanaActivaId()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var cmd = new NpgsqlCommand(
                @"SELECT id FROM campanas_inventario
          WHERE LOWER(estado) = 'activa'
          ORDER BY id DESC LIMIT 1", connection);
            var result = await cmd.ExecuteScalarAsync();
            return result == null ? (int?)null : Convert.ToInt32(result);
        }



        [HttpPost("reconteo")]
        public async Task<IActionResult> CreateReconteo([FromForm] ReconteoInventarioDto reconteoDto, IFormFileCollection files)
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = await connection.BeginTransactionAsync())
                {
                    try
                    {
                        // SQL MODIFICADO: 
                        // 1. Se excluye 'cantidad_contada' y 'fecha_conteo' 
                        // 2. Se INCLUYE el campo 'usuario_contador' (modificación solicitada)
                        // 3. Se incluyen los campos específicos de reconteo: 'motivo_reconteo', 'usuario_reconteo', 'fecha_reconteo', 'cantidad_reconteo'

                        string insertReconteoSql = @"
                 INSERT INTO public.conteos_inventario (
                     campana_id, agencia_id, repuesto_id, ubicacion_fisica_id, 
                     
                     codigo_interno_agencia, 
                     precio_unitario, valor_total, estado_producto, observaciones, 
                     ubicacion, descripcion, unidad,
                     requiere_reconteo, motivo_reconteo, 
                     usuario_reconteo, fecha_reconteo, cantidad_reconteo,
                     latitud, longitud,
                     usuario_contador  -- <<-- Campo Agregado
                 )
                 VALUES (
                     @campana_id, @agencia_id, @repuesto_id, @ubicacion_fisica_id, 
                     @codigo_interno_agencia, 
                     @precio_unitario, @valor_total, @estado_producto, @observaciones, 
                     @ubicacion, @descripcion, @unidad,
                     @requiere_reconteo, @motivo_reconteo, 
                     @usuario_reconteo, @fecha_reconteo, @cantidad_reconteo,
                     @latitud, @longitud,
                     @usuario_contador  -- <<-- Parámetro Agregado
                 )
                 RETURNING id;";

                        int conteoId;
                        using (var command = new NpgsqlCommand(insertReconteoSql, connection, transaction))
                        {
                            // Mapeo de Parámetros: SÓLO se usan los campos del Reconteo DTO
                            command.Parameters.AddWithValue("campana_id", reconteoDto.CampanaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("agencia_id", reconteoDto.AgenciaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("repuesto_id", reconteoDto.RepuestoId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("ubicacion_fisica_id", reconteoDto.UbicacionFisicaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("codigo_interno_agencia", (object)reconteoDto.CodigoInternoAgencia ?? DBNull.Value);

                            // Campos de Valor/Estado
                            command.Parameters.AddWithValue("precio_unitario", reconteoDto.PrecioUnitario ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("valor_total", reconteoDto.ValorTotal ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("estado_producto", (object)reconteoDto.EstadoProducto ?? DBNull.Value);
                            command.Parameters.AddWithValue("observaciones", (object)reconteoDto.Observaciones ?? DBNull.Value);
                            command.Parameters.AddWithValue("ubicacion", (object)reconteoDto.Ubicacion ?? DBNull.Value);
                            command.Parameters.AddWithValue("descripcion", (object)reconteoDto.Descripcion ?? DBNull.Value);
                            command.Parameters.AddWithValue("unidad", (object)reconteoDto.Unidad ?? DBNull.Value);

                            // CAMPO AGREGADO
                            // NOTA: Se asume que el DTO ahora tiene la propiedad 'UsuarioContador'
                            command.Parameters.AddWithValue("usuario_contador", (object)reconteoDto.UsuarioContador ?? DBNull.Value); // <<-- Parámetro Mapeado

                            // CAMPOS ESPECÍFICOS DE RECONTEO
                            command.Parameters.AddWithValue("requiere_reconteo", true);
                            command.Parameters.AddWithValue("motivo_reconteo", (object)reconteoDto.MotivoReconteo ?? DBNull.Value);
                            command.Parameters.AddWithValue("usuario_reconteo", (object)reconteoDto.UsuarioReconteo ?? DBNull.Value);
                            command.Parameters.AddWithValue("cantidad_reconteo", reconteoDto.CantidadReconteo); // <-- El valor del reconteo
                            command.Parameters.AddWithValue("fecha_reconteo", DateTime.UtcNow); // <-- Momento del reconteo

                            // Metadatos de Geolocalización
                            command.Parameters.AddWithValue("latitud", reconteoDto.Latitud ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("longitud", reconteoDto.Longitud ?? (object)DBNull.Value);

                            conteoId = (int)await command.ExecuteScalarAsync();
                        }

                        // 2. Confirmar la transacción (Guarda el registro de Reconteo)
                        await transaction.CommitAsync();

                        // 3. Guardar imágenes de forma asíncrona (Lógica idéntica al conteo original)
                        if (files != null && files.Count > 0)
                        {
                            var basePath = Path.Combine("wwwroot", "uploads", conteoId.ToString());
                            Directory.CreateDirectory(basePath);

                            var imageTasks = files.Select(async file =>
                            {
                                var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                                var filePath = Path.Combine(basePath, fileName);

                                using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
                                {
                                    await file.CopyToAsync(fileStream);
                                }

                                return new
                                {
                                    ConteoId = conteoId,
                                    NombreArchivo = file.FileName,
                                    RutaArchivo = filePath.Replace("wwwroot\\", "/uploads/").Replace("\\", "/"), // Simplificar ruta para URL
                                    TamanoBytes = file.Length,
                                    FechaSubida = DateTime.UtcNow
                                };
                            }).ToList();

                            var imageData = await Task.WhenAll(imageTasks);

                            // Inserción batch de imágenes en base de datos
                            using (var batchConnection = new NpgsqlConnection(_connectionString))
                            {
                                await batchConnection.OpenAsync();

                                string insertImageSql = @"
                         INSERT INTO imagenes_conteo (conteo_id, nombre_archivo, ruta_archivo, tamano_bytes, fecha_subida)
                         VALUES (@conteo_id, @nombre_archivo, @ruta_archivo, @tamano_bytes, @fecha_subida);";

                                using (var batch = new NpgsqlBatch(batchConnection))
                                {
                                    foreach (var img in imageData)
                                    {
                                        var cmd = new NpgsqlBatchCommand(insertImageSql);
                                        cmd.Parameters.AddWithValue("conteo_id", img.ConteoId);
                                        cmd.Parameters.AddWithValue("nombre_archivo", img.NombreArchivo);
                                        cmd.Parameters.AddWithValue("ruta_archivo", img.RutaArchivo);
                                        cmd.Parameters.AddWithValue("tamano_bytes", img.TamanoBytes);
                                        cmd.Parameters.AddWithValue("fecha_subida", img.FechaSubida);
                                        batch.BatchCommands.Add(cmd);
                                    }
                                    await batch.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        return Ok(new { message = "Reconteo e imágenes guardados correctamente", conteoId });
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        // Loguear la excepción
                        return StatusCode(500, $"Error al guardar el reconteo: {ex.Message}");
                    }
                }
            }
        }



        [HttpPost("sincronizar-inventario-oracle/{codigoAgencia}")]
        public async Task<IActionResult> SincronizarInventarioDesdeOracle(
            string codigoAgencia,
            [FromQuery] int? campanaId = null)
        {
            if (string.IsNullOrWhiteSpace(codigoAgencia))
            {
                return BadRequest("El código de agencia es requerido");
            }

            // ✅ CAMPAÑA: usar la indicada por query param o, por defecto, la ACTIVA.
            int? campanaDestino = campanaId ?? await ObtenerCampanaActivaId();
            if (!campanaDestino.HasValue)
            {
                return BadRequest(
                    "No hay ninguna campaña activa y no se indicó ?campanaId=. " +
                    "Active una campaña con PUT api/Inventario/campanas/{id}/activar " +
                    "o envíe el parámetro campanaId explícitamente.");
            }

            var resultados = new ResultadoSincronizacion();

            try
            {
                // 1. OBTENER INVENTARIO COMPLETO DE ORACLE
                var inventarioOracle = await ObtenerInventarioCompletoDesdeOracle(codigoAgencia);
                resultados.TotalLeidos = inventarioOracle.Count;

                if (inventarioOracle.Count == 0)
                {
                    return Ok(new
                    {
                        Mensaje = "No se encontraron datos en Oracle para la agencia especificada",
                        Agencia = codigoAgencia,
                        CampanaId = campanaDestino,
                        Resumen = resultados
                    });
                }

                // 2. OBTENER MAPEO DE AGENCIA
                int? agenciaId = await ObtenerAgenciaIdDesdeCodigo(codigoAgencia);
                if (!agenciaId.HasValue)
                {
                    return BadRequest($"No se encontró agencia con código {codigoAgencia} en PostgreSQL");
                }

                // 3. SINCRONIZAR EN POSTGRESQL (siempre dentro de la campaña destino)
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    foreach (var item in inventarioOracle)
                    {
                        try
                        {
                            var (insertado, actualizado) = await UpsertInventarioItem(
                                connection, item, agenciaId.Value, codigoAgencia, campanaDestino.Value);

                            if (insertado) resultados.Insertados++;
                            else if (actualizado) resultados.Actualizados++;
                        }
                        catch (Exception ex)
                        {
                            resultados.Errores++;
                            resultados.DetallesErrores.Add($"Artículo {item.ARTICULO}: {ex.Message}");
                        }
                    }
                }

                return Ok(new
                {
                    Mensaje = "Sincronización completada",
                    Agencia = codigoAgencia,
                    AgenciaId = agenciaId,
                    CampanaId = campanaDestino,   // ✅ para auditoría: en qué campaña quedó
                    Resumen = resultados
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error en sincronización: {ex.Message}");
            }
        }

        private async Task<List<InventarioOracleDto>> ObtenerInventarioCompletoDesdeOracle(string codigoAgencia)
        {
            var resultado = new List<InventarioOracleDto>();

            // Columnas disponibles en la vista
            var columnasVista = new HashSet<string>
    {
        "OFICINA_ID", "OFICINA", "BODEGA_ID", "BODEGA", "CLASE_ID", "CLASE",
        "GRUPO_ID", "GRUPO", "ARTICULO", "NOMBRE", "UBICACION", "LINEA_COMP_ID",
        "LINEA_COMPETENCIA", "STOCK", "STOCK_RESERVADO", "STOCK_DISPONIBLE",
        "FOB", "COSTO_UNI", "COSTO_TOTAL", "COSTO_PROMEDIO", "PRECIO_SIN_IVA"
    };

            string sqlOracle = "SELECT * FROM VW_INVENTARIO_REPUESTOS WHERE OFICINA_ID = :P_AGENCIA";

            using (var connection = new OracleConnection(_oracleConnectionString))
            {
                await connection.OpenAsync();
                using (var command = new OracleCommand(sqlOracle, connection))
                {
                    command.Parameters.Add(new OracleParameter("P_AGENCIA", codigoAgencia));
                    command.CommandTimeout = 300;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        // Detectar columnas reales que devuelve la vista
                        var columnasReales = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < reader.FieldCount; i++)
                            columnasReales.Add(reader.GetName(i));

                        bool Existe(string col) => columnasReales.Contains(col);

                        T LeerValor<T>(IDataReader r, string col, T valorDefault)
                        {
                            if (!Existe(col) || r[col] == DBNull.Value) return valorDefault;
                            return (T)Convert.ChangeType(r[col], typeof(T));
                        }

                        DateTime? LeerFecha(IDataReader r, string col)
                        {
                            if (!Existe(col) || r[col] == DBNull.Value) return null;
                            return Convert.ToDateTime(r[col]);
                        }

                        while (await reader.ReadAsync())
                        {
                            resultado.Add(new InventarioOracleDto
                            {
                                // Columnas disponibles en la vista
                                OFICINA_ID = LeerValor<string>(reader, "OFICINA_ID", null),
                                OFICINA = LeerValor<string>(reader, "OFICINA", null),
                                BODEGA_ID = LeerValor<string>(reader, "BODEGA_ID", null),
                                BODEGA = LeerValor<string>(reader, "BODEGA", null),
                                CLASE_ID = LeerValor<string>(reader, "CLASE_ID", null),
                                CLASE = LeerValor<string>(reader, "CLASE", null),
                                GRUPO_ID = LeerValor<string>(reader, "GRUPO_ID", null),
                                GRUPO = LeerValor<string>(reader, "GRUPO", null),
                                ARTICULO = LeerValor<string>(reader, "ARTICULO", null),
                                NOMBRE = LeerValor<string>(reader, "NOMBRE", null),
                                UBICACION = LeerValor<string>(reader, "UBICACION", null),
                                LINEA_COMP_ID = LeerValor<string>(reader, "LINEA_COMP_ID", null),
                                LINEA_COMPETENCIA = LeerValor<string>(reader, "LINEA_COMPETENCIA", null),
                                STOCK = LeerValor<decimal>(reader, "STOCK", 0),
                                STOCK_RESERVADO = LeerValor<decimal>(reader, "STOCK_RESERVADO", 0),
                                STOCK_DISPONIBLE = LeerValor<decimal>(reader, "STOCK_DISPONIBLE", 0),
                                FOB = LeerValor<decimal>(reader, "FOB", 0),
                                COSTO_UNI = LeerValor<decimal>(reader, "COSTO_UNI", 0),
                                COSTO_TOTAL = LeerValor<decimal>(reader, "COSTO_TOTAL", 0),
                                COSTO_PROMEDIO = LeerValor<decimal>(reader, "COSTO_PROMEDIO", 0),
                                PRECIO_SIN_IVA = LeerValor<decimal>(reader, "PRECIO_SIN_IVA", 0),

                                // Columnas que NO trae la vista → null automáticamente
                                DESCUENTO_MAXIMO = LeerValor<decimal>(reader, "DESCUENTO_MAXIMO", 0),
                                CANT_VENDIDA_ULT_MES = LeerValor<decimal>(reader, "CANT_VENDIDA_ULT_MES", 0),
                                NUMERO_DE_TRANSFERENCIAS = LeerValor<int>(reader, "NUMERO_DE_TRANSFERENCIAS", 0),
                                PRIMERA_FECHA_COMPRA = LeerFecha(reader, "PRIMERA_FECHA_COMPRA"),
                                ULTIMA_FECHA_COMPRA = LeerFecha(reader, "ULTIMA_FECHA_COMPRA"),
                                ULTIMA_FECHA_VENTA = LeerFecha(reader, "ULTIMA_FECHA_VENTA"),
                            });
                        }
                    }
                }
            }

            return resultado;
        }

        // Método que replica EXACTAMENTE tu SQL de Oracle
        private async Task<List<InventarioOracleDto>> ObtenerInventarioCompletoDesdeOracle22(string codigoAgencia)
        {
            var resultado = new List<InventarioOracleDto>();

            string sqlOracle = @"WITH promedio_costo AS (
  select
    artl_articulo,
    ROUND(NVL(case when sum(existencia) = 0 then 0
                    else sum(existencia * costo) / sum(existencia)
                    end, 0), 2) costo_promedio
  from alm_ubicacion
  group by artl_articulo
),
primera_fech_compra AS (
    select dc.artl_articulo, min(c.fechemis) fecha from alm_detamovi dc
    left join com_compras c on (c.prov_compania=dc.cmpr_compania and c.prov_ceduruc=dc.cmpr_ceduruc and c.serie=dc.cmpr_serie and c.numero=dc.cmpr_numero and c.alcance=dc.cmpr_alcance)
    where dc.entrsali='E'
    and dc.cmpr_numero is not null
    and c.egen_estado not in ('AN')
    group by dc.artl_articulo
),
ultima_fech_compra AS (
    select dc.artl_articulo, max(c.fechemis) fecha from alm_detamovi dc
    left join com_compras c on (c.prov_compania=dc.cmpr_compania and c.prov_ceduruc=dc.cmpr_ceduruc and c.serie=dc.cmpr_serie and c.numero=dc.cmpr_numero and c.alcance=dc.cmpr_alcance)
    where dc.entrsali='E'
    and dc.cmpr_numero is not null
    and c.egen_estado not in ('AN')
    group by dc.artl_articulo
),
ultima_fech_venta AS (
    select dc.artl_articulo, max(v.fecha) fecha from alm_detamovi dc
    left join ven_ventas v on (v.ofcn_compania=dc.vnta_compania and v.ofcn_oficina=dc.vnta_oficina and v.serie=dc.vnta_serie and v.numero=dc.vnta_numero and v.tpcm_tipocomp=dc.vnta_tipocomp)
    where dc.entrsali='S'
    and dc.vnta_numero is not null
    and dc.vnta_serie is not null
    and v.egen_estado not in ('AN')
    group by dc.artl_articulo
),
stock_prod AS (
  select
    artl_compania,
    artl_clase,
    artl_codigrup,
    artl_articulo,
    secc_oficina,
    secc_codibode,
    pkgeneral.f_articulo_existencia(artl_compania, artl_clase, artl_codigrup, artl_articulo, SYSDATE, secc_oficina) stock,
    pkgventas.f_articulo_reservado(artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode) reservado
  from alm_ubicacion
),
num_transfer as (
    select dc.artl_articulo, count(*) total_transf 
    from alm_detamovi dc
    left join alm_entrasali es on (es.ofcn_compania=dc.ensa_compania and es.ofcn_oficina=dc.ensa_oficina and es.tpdc_tipodocu=dc.ensa_tipodocu and es.numero=dc.ensa_numero)
    where dc.entrsali='S'
    and dc.ensa_tipodocu='TE'
    and es.egen_estado not in ('AN')
    group by dc.artl_articulo
),
cant_ventas_ult_mes as (
select dc.artl_articulo, dc.vnta_oficina, nvl(sum(dc.cantidad),0) cantidad 
    from alm_detamovi dc
    left join ven_ventas v on (v.ofcn_compania=dc.vnta_compania and v.ofcn_oficina=dc.vnta_oficina and v.serie=dc.vnta_serie and v.numero=dc.vnta_numero and v.tpcm_tipocomp=dc.vnta_tipocomp)
    where dc.entrsali='S'
    and dc.vnta_numero is not null
    and dc.vnta_serie is not null
    and v.egen_estado not in ('AN')
    and v.fecha >=add_months(trunc(sysdate),-1)
    and v.fecha < trunc(sysdate) + 1
    group by dc.artl_articulo, dc.vnta_oficina
)
SELECT ub.secc_oficina OFICINA_ID
, ofi.nombcort OFICINA
, ub.secc_codibode BODEGA_ID
, bo.descripc BODEGA
, ub.artl_clase CLASE_ID
, cl.descripc CLASE
, ub.artl_codigrup GRUPO_ID
, gr.descripc GRUPO
, ub.artl_articulo ARTICULO
, ar.nombre NOMBRE
, ub.codiperc UBICACION
, ar.licp_codigo LINEA_COMP_ID
, lc.descrip LINEA_COMPETENCIA
, s.stock STOCK
, s.reservado STOCK_RESERVADO
, (s.stock - s.reservado) STOCK_DISPONIBLE
, ar.valorfob FOB
, ub.costo COSTO_UNI
, (s.stock*ub.costo) COSTO_TOTAL
, pc.costo_promedio COSTO_PROMEDIO
, pr.precvent PRECIO_SIN_IVA
, pr.porcdesc DESCUENTO_MAXIMO
, pcom.fecha PRIMERA_FECHA_COMPRA
, ucom.fecha ULTIMA_FECHA_COMPRA
, uven.fecha ULTIMA_FECHA_VENTA
, nvl(cvum.cantidad,0) CANT_VENDIDA_ULT_MES
, nvl(nt.total_transf,0) NUMERO_DE_TRANSFERENCIAS
FROM alm_ubicacion ub
left join alm_articulos ar on (ub.artl_articulo = ar.articulo and ub.artl_clase = ar.grar_clase and ub.artl_codigrup = ar.grar_codigrup and ub.artl_compania = ar.grar_compania)
left join alm_clasinve cl on (cl.clase = ub.artl_clase)
left join alm_gruparti gr on (gr.cinv_clase=ub.artl_clase and gr.codigrup=ub.artl_codigrup)
left join alm_linecomp lc on (lc.codigo=ar.licp_codigo)
left join promedio_costo pc on (pc.artl_articulo = ub.artl_articulo)
left join ven_precdesc pr on (pr.artl_articulo = ar.articulo and pr.artl_clase = ar.grar_clase and pr.artl_codigrup = ar.grar_codigrup and pr.artl_compania = ar.grar_compania and pr.lspr_lspr_id = 1)
left join primera_fech_compra pcom on (pcom.artl_articulo=ub.artl_articulo)
left join ultima_fech_compra ucom on (ucom.artl_articulo=ub.artl_articulo)
left join ultima_fech_venta uven on (uven.artl_articulo=ub.artl_articulo)
left join stock_prod s on (s.artl_articulo = ub.artl_articulo and s.artl_clase = ub.artl_clase and s.artl_codigrup = ub.artl_codigrup and s.artl_compania = ub.artl_compania and s.secc_oficina = ub.secc_oficina and s.secc_codibode = ub.secc_codibode)
left join num_transfer nt on (nt.artl_articulo=ub.artl_articulo)
left join gen_oficina ofi on (ofi.oficina=ub.secc_oficina)
left join alm_bodegas bo on (bo.codibode=ub.secc_codibode)
left join cant_ventas_ult_mes cvum on (cvum.artl_articulo=ub.artl_articulo and cvum.vnta_oficina=ub.secc_oficina)
WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
  AND ub.secc_oficina = :P_AGENCIA
  AND s.stock > 0
order by ub.artl_articulo, ub.secc_oficina";

            using (var connection = new OracleConnection(_oracleConnectionString))
            {
                await connection.OpenAsync();
                using (var command = new OracleCommand(sqlOracle, connection))
                {
                    command.Parameters.Add(new OracleParameter("P_AGENCIA", codigoAgencia));
                    command.CommandTimeout = 300;

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            resultado.Add(new InventarioOracleDto
                            {
                                OFICINA_ID = reader["OFICINA_ID"] as string,
                                OFICINA = reader["OFICINA"] as string,
                                BODEGA_ID = reader["BODEGA_ID"] as string,
                                BODEGA = reader["BODEGA"] as string,
                                CLASE_ID = reader["CLASE_ID"] as string,
                                CLASE = reader["CLASE"] as string,
                                GRUPO_ID = reader["GRUPO_ID"] as string,
                                GRUPO = reader["GRUPO"] as string,
                                ARTICULO = reader["ARTICULO"] as string,
                                NOMBRE = reader["NOMBRE"] as string,
                                UBICACION = reader["UBICACION"] as string,
                                LINEA_COMP_ID = reader["LINEA_COMP_ID"] as string,
                                LINEA_COMPETENCIA = reader["LINEA_COMPETENCIA"] as string,

                                STOCK = reader["STOCK"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["STOCK"]),
                                STOCK_RESERVADO = reader["STOCK_RESERVADO"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["STOCK_RESERVADO"]),
                                STOCK_DISPONIBLE = reader["STOCK_DISPONIBLE"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["STOCK_DISPONIBLE"]),
                                FOB = reader["FOB"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["FOB"]),
                                COSTO_UNI = reader["COSTO_UNI"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["COSTO_UNI"]),
                                COSTO_TOTAL = reader["COSTO_TOTAL"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["COSTO_TOTAL"]),
                                COSTO_PROMEDIO = reader["COSTO_PROMEDIO"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["COSTO_PROMEDIO"]),
                                PRECIO_SIN_IVA = reader["PRECIO_SIN_IVA"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["PRECIO_SIN_IVA"]),
                                DESCUENTO_MAXIMO = reader["DESCUENTO_MAXIMO"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["DESCUENTO_MAXIMO"]),
                                CANT_VENDIDA_ULT_MES = reader["CANT_VENDIDA_ULT_MES"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["CANT_VENDIDA_ULT_MES"]),
                                NUMERO_DE_TRANSFERENCIAS = reader["NUMERO_DE_TRANSFERENCIAS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["NUMERO_DE_TRANSFERENCIAS"]),

                                PRIMERA_FECHA_COMPRA = reader["PRIMERA_FECHA_COMPRA"] == DBNull.Value ? null : Convert.ToDateTime(reader["PRIMERA_FECHA_COMPRA"]),
                                ULTIMA_FECHA_COMPRA = reader["ULTIMA_FECHA_COMPRA"] == DBNull.Value ? null : Convert.ToDateTime(reader["ULTIMA_FECHA_COMPRA"]),
                                ULTIMA_FECHA_VENTA = reader["ULTIMA_FECHA_VENTA"] == DBNull.Value ? null : Convert.ToDateTime(reader["ULTIMA_FECHA_VENTA"]),
                            });
                        }
                    }
                }
            }

            return resultado;
        }



        // Método auxiliar: Obtener agencia_id desde código de agencia
        private async Task<int?> ObtenerAgenciaIdDesdeCodigo(string codigoAgencia)
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Oracle usa "001", PostgreSQL guarda "B001"
                var codigoPostgres = codigoAgencia.StartsWith("B")
                    ? codigoAgencia
                    : "B" + codigoAgencia;

                var sql = "SELECT id FROM public.agencias WHERE codigo_agencia = @codigo LIMIT 1";
                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigoPostgres);
                    var result = await cmd.ExecuteScalarAsync();
                    return result == null ? null : Convert.ToInt32(result);
                }
            }
        }


        // Método auxiliar: Insertar o actualizar item de inventario

        private async Task<(bool insertado, bool actualizado)> UpsertInventarioItem(
            NpgsqlConnection connection,
            InventarioOracleDto item,
            int agenciaId,
            string codigoAgencia,
            int campanaId)
        {
            string bodegaId = "B" + codigoAgencia;

            // Verificar si existe DENTRO de la campaña destino
            string checkSql = @"SELECT COUNT(*) FROM inventario_repuestos
                        WHERE articulo = @articulo AND bodega_id = @bodegaId AND campana_id = @campanaId";
            bool existe = false;

            using (var checkCmd = new NpgsqlCommand(checkSql, connection))
            {
                checkCmd.Parameters.AddWithValue("@articulo", item.ARTICULO);
                checkCmd.Parameters.AddWithValue("@bodegaId", bodegaId);
                checkCmd.Parameters.AddWithValue("@campanaId", campanaId);
                var count = await checkCmd.ExecuteScalarAsync();
                existe = Convert.ToInt64(count) > 0;
            }

            if (existe)
            {
                // UPDATE (solo la fila de esta campaña)
                string updateSql = @"
    UPDATE inventario_repuestos SET
        oficina_id = @oficinaId,
        oficina = @oficina,
        bodega = @bodega,
        clase_id = @claseId,
        clase = @clase,
        grupo_id = @grupoId,
        grupo = @grupo,
        nombre = @nombre,
        ubicacion = @ubicacion,
        linea_comp_id = @lineaCompId,
        linea_competencia = @lineaCompetencia,
        stock = @stock,
        stock_reservado = @stockReservado,
        stock_disponible = @stockDisponible,
        fob = @fob,
        costo_uni = @costoUni,
        costo_total = @costoTotal,
        costo_promedio = @costoPromedio,
        precio_sin_iva = @precioSinIva,
        descuento_maximo = @descuentoMaximo,
        primera_fecha_compra = @primeraFechaCompra,
        ultima_fecha_compra = @ultimaFechaCompra,
        ultima_fecha_venta = @ultimaFechaVenta,
        cant_vendida_ult_mes = @cantVendidaUltMes,
        numero_de_transferencias = @numeroTransferencias,
        fecha_actualizacion = CURRENT_TIMESTAMP
    WHERE articulo = @articulo AND bodega_id = @bodegaId AND campana_id = @campanaId";

                using (var cmd = new NpgsqlCommand(updateSql, connection))
                {
                    AddInventarioParameters(cmd, item, agenciaId, bodegaId, campanaId);
                    await cmd.ExecuteNonQueryAsync();
                }
                return (false, true);
            }
            else
            {
                // INSERT (fila nueva de esta campaña; las de campañas anteriores no se tocan)
                string insertSql = @"
    INSERT INTO inventario_repuestos (
        oficina_id, oficina, bodega_id, bodega, clase_id, clase, 
        grupo_id, grupo, articulo, nombre, ubicacion, linea_comp_id, 
        linea_competencia, stock, stock_reservado, stock_disponible, 
        fob, costo_uni, costo_total, costo_promedio, precio_sin_iva, 
        descuento_maximo, primera_fecha_compra, ultima_fecha_compra, 
        ultima_fecha_venta, cant_vendida_ult_mes, numero_de_transferencias,
        campana_id,
        fecha_creacion, fecha_actualizacion
    ) VALUES (
        @oficinaId, @oficina, @bodegaId, @bodega, @claseId, @clase,
        @grupoId, @grupo, @articulo, @nombre, @ubicacion, @lineaCompId,
        @lineaCompetencia, @stock, @stockReservado, @stockDisponible,
        @fob, @costoUni, @costoTotal, @costoPromedio, @precioSinIva,
        @descuentoMaximo, @primeraFechaCompra, @ultimaFechaCompra,
        @ultimaFechaVenta, @cantVendidaUltMes, @numeroTransferencias,
        @campanaId,
        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
    )";

                using (var cmd = new NpgsqlCommand(insertSql, connection))
                {
                    AddInventarioParameters(cmd, item, agenciaId, bodegaId, campanaId);
                    await cmd.ExecuteNonQueryAsync();
                }
                return (true, false);
            }
        }


        // Método auxiliar: Agregar parámetros comunes

        private void AddInventarioParameters(NpgsqlCommand cmd, InventarioOracleDto item, int agenciaId, string codigoAgencia, int campanaId)
        {
            cmd.Parameters.AddWithValue("@oficinaId", item.OFICINA_ID ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@oficina", item.OFICINA ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@bodegaId", codigoAgencia);
            cmd.Parameters.AddWithValue("@bodega", item.BODEGA ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@claseId", item.CLASE_ID ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@clase", item.CLASE ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@grupoId", item.GRUPO_ID ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@grupo", item.GRUPO ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@articulo", item.ARTICULO);
            cmd.Parameters.AddWithValue("@nombre", item.NOMBRE ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@ubicacion", item.UBICACION ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@lineaCompId", item.LINEA_COMP_ID ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@lineaCompetencia", item.LINEA_COMPETENCIA ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@stock", item.STOCK);
            cmd.Parameters.AddWithValue("@stockReservado", item.STOCK_RESERVADO);
            cmd.Parameters.AddWithValue("@stockDisponible", item.STOCK_DISPONIBLE);
            cmd.Parameters.AddWithValue("@fob", item.FOB);
            cmd.Parameters.AddWithValue("@costoUni", item.COSTO_UNI);
            cmd.Parameters.AddWithValue("@costoTotal", item.COSTO_TOTAL);
            cmd.Parameters.AddWithValue("@costoPromedio", item.COSTO_PROMEDIO);
            cmd.Parameters.AddWithValue("@precioSinIva", item.PRECIO_SIN_IVA);
            cmd.Parameters.AddWithValue("@descuentoMaximo", item.DESCUENTO_MAXIMO);
            cmd.Parameters.AddWithValue("@primeraFechaCompra", item.PRIMERA_FECHA_COMPRA ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@ultimaFechaCompra", item.ULTIMA_FECHA_COMPRA ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@ultimaFechaVenta", item.ULTIMA_FECHA_VENTA ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@cantVendidaUltMes", item.CANT_VENDIDA_ULT_MES);
            cmd.Parameters.AddWithValue("@numeroTransferencias", item.NUMERO_DE_TRANSFERENCIAS);
            cmd.Parameters.AddWithValue("@campanaId", campanaId);   // ✅ NUEVO
        }


        public class InventarioOracleDto
        {
            public string OFICINA_ID { get; set; }
            public string OFICINA { get; set; }
            public string BODEGA_ID { get; set; }
            public string BODEGA { get; set; }
            public string CLASE_ID { get; set; }
            public string CLASE { get; set; }
            public string GRUPO_ID { get; set; }
            public string GRUPO { get; set; }
            public string ARTICULO { get; set; }
            public string NOMBRE { get; set; }
            public string UBICACION { get; set; }
            public string LINEA_COMP_ID { get; set; }
            public string LINEA_COMPETENCIA { get; set; }
            public decimal STOCK { get; set; }
            public decimal STOCK_RESERVADO { get; set; }
            public decimal STOCK_DISPONIBLE { get; set; }
            public decimal FOB { get; set; }
            public decimal COSTO_UNI { get; set; }
            public decimal COSTO_TOTAL { get; set; }
            public decimal COSTO_PROMEDIO { get; set; }
            public decimal PRECIO_SIN_IVA { get; set; }
            public decimal DESCUENTO_MAXIMO { get; set; }
            public DateTime? PRIMERA_FECHA_COMPRA { get; set; }
            public DateTime? ULTIMA_FECHA_COMPRA { get; set; }
            public DateTime? ULTIMA_FECHA_VENTA { get; set; }
            public decimal CANT_VENDIDA_ULT_MES { get; set; }
            public int NUMERO_DE_TRANSFERENCIAS { get; set; }
        }

        // Clase para resultados de sincronización (reemplaza el tipo anónimo)
        public class ResultadoSincronizacion
        {
            public int TotalLeidos { get; set; }
            public int Insertados { get; set; }
            public int Actualizados { get; set; }
            public int Errores { get; set; }
            public List<string> DetallesErrores { get; set; } = new List<string>();
        }

        [HttpGet("conteos-reconteos")]
        public async Task<IActionResult> GetConteosYReconteos(int campanaId, int? agenciaId = null)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string sql = @"
                SELECT 
                    -- Identificadores principales
                    ci.codigo_interno_agencia,
                    ci.repuesto_id,
                    ci.descripcion,
                    ci.unidad,
                    ci.agencia_id,
                    ci.campana_id,
                    ci.ubicacion_fisica_id,
                    
                    -- DATOS DEL CONTEO INICIAL
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.id END) as id_conteo_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.cantidad_contada END) as cantidad_conteo_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.fecha_conteo END) as fecha_conteo_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.usuario_contador END) as usuario_conteo_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.ubicacion END) as ubicacion_conteo_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.latitud END) as latitud_conteo_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.longitud END) as longitud_conteo_inicial,
                    
                    -- DATOS DEL RECONTEO
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.id END) as id_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.cantidad_reconteo END) as cantidad_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.fecha_reconteo END) as fecha_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.usuario_reconteo END) as usuario_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.usuario_contador END) as usuario_contador_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.ubicacion END) as ubicacion_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.motivo_reconteo END) as motivo_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.latitud END) as latitud_reconteo,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.longitud END) as longitud_reconteo,
                    
                    -- INFORMACIÓN COMPARTIDA
                    MAX(ci.precio_unitario) as precio_unitario,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.valor_total END) as valor_total_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.valor_total END) as valor_total_reconteo,
                    MAX(ci.estado_producto) as estado_producto,
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL 
                        THEN ci.observaciones END) as observaciones_inicial,
                    MAX(CASE WHEN ci.requiere_reconteo = true 
                        THEN ci.observaciones END) as observaciones_reconteo,
                    
                    -- INDICADORES
                    CASE 
                        WHEN MAX(CASE WHEN ci.requiere_reconteo = true THEN 1 ELSE 0 END) = 1 
                        THEN true 
                        ELSE false 
                    END as tiene_reconteo,
                    
                    -- DIFERENCIA
                    MAX(CASE WHEN ci.requiere_reconteo = true THEN ci.cantidad_reconteo END) - 
                    MAX(CASE WHEN ci.requiere_reconteo = false OR ci.requiere_reconteo IS NULL THEN ci.cantidad_contada END) 
                    as diferencia_conteos,
                    
                    -- FECHAS DE AUDITORÍA
                    MIN(ci.fecha_creacion) as fecha_creacion_registro,
                    MAX(ci.fecha_actualizacion) as fecha_ultima_actualizacion

                FROM 
                    public.conteos_inventario ci

                WHERE 
                    ci.campana_id = @campana_id
                    AND (@agencia_id IS NULL OR ci.agencia_id = @agencia_id)

                GROUP BY 
                    ci.codigo_interno_agencia,
                    ci.repuesto_id,
                    ci.descripcion,
                    ci.unidad,
                    ci.agencia_id,
                    ci.campana_id,
                    ci.ubicacion_fisica_id

                ORDER BY 
                    ci.codigo_interno_agencia;";

                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("campana_id", campanaId);
                        command.Parameters.AddWithValue("agencia_id", agenciaId ?? (object)DBNull.Value);

                        var resultados = new List<object>();

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                resultados.Add(new
                                {
                                    // Identificadores
                                    CodigoInternoAgencia = reader.IsDBNull(0) ? null : reader.GetString(0),
                                    RepuestoId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    Unidad = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    AgenciaId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                                    CampanaId = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5),
                                    UbicacionFisicaId = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6),

                                    // Conteo Inicial COMPLETO
                                    ConteoInicial = new
                                    {
                                        Id = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7),
                                        Cantidad = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8),
                                        FechaConteo = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9),
                                        UsuarioContador = reader.IsDBNull(10) ? null : reader.GetString(10),
                                        Ubicacion = reader.IsDBNull(11) ? null : reader.GetString(11),
                                        Latitud = reader.IsDBNull(12) ? (decimal?)null : reader.GetDecimal(12),
                                        Longitud = reader.IsDBNull(13) ? (decimal?)null : reader.GetDecimal(13)
                                    },

                                    // Reconteo COMPLETO
                                    Reconteo = new
                                    {
                                        Id = reader.IsDBNull(14) ? (int?)null : reader.GetInt32(14),
                                        Cantidad = reader.IsDBNull(15) ? (int?)null : reader.GetInt32(15),
                                        FechaReconteo = reader.IsDBNull(16) ? (DateTime?)null : reader.GetDateTime(16),
                                        UsuarioReconteo = reader.IsDBNull(17) ? null : reader.GetString(17),
                                        UsuarioContador = reader.IsDBNull(18) ? null : reader.GetString(18),
                                        Ubicacion = reader.IsDBNull(19) ? null : reader.GetString(19),
                                        Motivo = reader.IsDBNull(20) ? null : reader.GetString(20),
                                        Latitud = reader.IsDBNull(21) ? (decimal?)null : reader.GetDecimal(21),
                                        Longitud = reader.IsDBNull(22) ? (decimal?)null : reader.GetDecimal(22)
                                    },

                                    // Información de Valor y Estado
                                    PrecioUnitario = reader.IsDBNull(23) ? (decimal?)null : reader.GetDecimal(23),
                                    ValorTotalInicial = reader.IsDBNull(24) ? (decimal?)null : reader.GetDecimal(24),
                                    ValorTotalReconteo = reader.IsDBNull(25) ? (decimal?)null : reader.GetDecimal(25),
                                    EstadoProducto = reader.IsDBNull(26) ? null : reader.GetString(26),
                                    ObservacionesInicial = reader.IsDBNull(27) ? null : reader.GetString(27),
                                    ObservacionesReconteo = reader.IsDBNull(28) ? null : reader.GetString(28),

                                    // Indicadores y Métricas
                                    TieneReconteo = reader.GetBoolean(29),
                                    DiferenciaConteos = reader.IsDBNull(30) ? (int?)null : reader.GetInt32(30),

                                    // Auditoría
                                    FechaCreacion = reader.IsDBNull(31) ? (DateTime?)null : reader.GetDateTime(31),
                                    FechaUltimaActualizacion = reader.IsDBNull(32) ? (DateTime?)null : reader.GetDateTime(32)
                                });
                            }
                        }

                        return Ok(new
                        {
                            total = resultados.Count,
                            totalConReconteo = resultados.Count(r => ((dynamic)r).TieneReconteo == true),
                            totalSinReconteo = resultados.Count(r => ((dynamic)r).TieneReconteo == false),
                            datos = resultados
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener los conteos y reconteos: {ex.Message}");
            }
        }

        [HttpPost("reconteo1")]
        public async Task<IActionResult> CreateReconteo1([FromForm] ReconteoInventarioDto reconteoDto, IFormFileCollection files)
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = await connection.BeginTransactionAsync())
                {
                    try
                    {
                        // 1. Insertar el registro de reconteo
                        string insertReconteoSql = @"
                    INSERT INTO public.conteos_inventario (
                        campana_id, agencia_id, repuesto_id, ubicacion_fisica_id, 
                        codigo_interno_agencia, 
                        precio_unitario, valor_total, estado_producto, observaciones, 
                        ubicacion, descripcion, unidad,
                        requiere_reconteo, motivo_reconteo, 
                        usuario_reconteo, fecha_reconteo, cantidad_reconteo,
                        latitud, longitud,
                        usuario_contador
                    )
                    VALUES (
                        @campana_id, @agencia_id, @repuesto_id, @ubicacion_fisica_id, 
                        @codigo_interno_agencia, 
                        @precio_unitario, @valor_total, @estado_producto, @observaciones, 
                        @ubicacion, @descripcion, @unidad,
                        @requiere_reconteo, @motivo_reconteo, 
                        @usuario_reconteo, @fecha_reconteo, @cantidad_reconteo,
                        @latitud, @longitud,
                        @usuario_contador
                    )
                    RETURNING id;";

                        int conteoId;
                        using (var command = new NpgsqlCommand(insertReconteoSql, connection, transaction))
                        {
                            command.Parameters.AddWithValue("campana_id", reconteoDto.CampanaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("agencia_id", reconteoDto.AgenciaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("repuesto_id", reconteoDto.RepuestoId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("ubicacion_fisica_id", reconteoDto.UbicacionFisicaId ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("codigo_interno_agencia", (object)reconteoDto.CodigoInternoAgencia ?? DBNull.Value);
                            command.Parameters.AddWithValue("precio_unitario", reconteoDto.PrecioUnitario ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("valor_total", reconteoDto.ValorTotal ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("estado_producto", (object)reconteoDto.EstadoProducto ?? DBNull.Value);
                            command.Parameters.AddWithValue("observaciones", (object)reconteoDto.Observaciones ?? DBNull.Value);
                            command.Parameters.AddWithValue("ubicacion", (object)reconteoDto.Ubicacion ?? DBNull.Value);
                            command.Parameters.AddWithValue("descripcion", (object)reconteoDto.Descripcion ?? DBNull.Value);
                            command.Parameters.AddWithValue("unidad", (object)reconteoDto.Unidad ?? DBNull.Value);
                            command.Parameters.AddWithValue("usuario_contador", (object)reconteoDto.UsuarioContador ?? DBNull.Value);
                            command.Parameters.AddWithValue("requiere_reconteo", true);
                            command.Parameters.AddWithValue("motivo_reconteo", (object)reconteoDto.MotivoReconteo ?? DBNull.Value);
                            command.Parameters.AddWithValue("usuario_reconteo", (object)reconteoDto.UsuarioReconteo ?? DBNull.Value);
                            command.Parameters.AddWithValue("cantidad_reconteo", reconteoDto.CantidadReconteo);
                            command.Parameters.AddWithValue("fecha_reconteo", DateTime.UtcNow);
                            command.Parameters.AddWithValue("latitud", reconteoDto.Latitud ?? (object)DBNull.Value);
                            command.Parameters.AddWithValue("longitud", reconteoDto.Longitud ?? (object)DBNull.Value);

                            conteoId = (int)await command.ExecuteScalarAsync();
                        }

                        // 2. UPDATE: Marcar todos los registros con el mismo código de artículo
                        string updateRequiereReconteoSql = @"
                    UPDATE public.conteos_inventario 
                    SET requiere_reconteo = true
                    WHERE codigo_interno_agencia = @codigo_interno_agencia
                      AND id != @conteo_id_actual
                      AND campana_id = @campana_id;";

                        int registrosActualizados = 0;
                        if (!string.IsNullOrWhiteSpace(reconteoDto.CodigoInternoAgencia))
                        {
                            using (var updateCommand = new NpgsqlCommand(updateRequiereReconteoSql, connection, transaction))
                            {
                                updateCommand.Parameters.AddWithValue("codigo_interno_agencia", reconteoDto.CodigoInternoAgencia);
                                updateCommand.Parameters.AddWithValue("conteo_id_actual", conteoId);
                                updateCommand.Parameters.AddWithValue("campana_id", reconteoDto.CampanaId ?? (object)DBNull.Value);

                                registrosActualizados = await updateCommand.ExecuteNonQueryAsync();
                            }
                        }

                        // 3. Confirmar la transacción
                        await transaction.CommitAsync();

                        // 4. Guardar imágenes de forma asíncrona
                        if (files != null && files.Count > 0)
                        {
                            var basePath = Path.Combine("wwwroot", "uploads", conteoId.ToString());
                            Directory.CreateDirectory(basePath);

                            var imageTasks = files.Select(async file =>
                            {
                                var fileName = $"{Guid.NewGuid()}_{file.FileName}";
                                var filePath = Path.Combine(basePath, fileName);

                                using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
                                {
                                    await file.CopyToAsync(fileStream);
                                }

                                return new
                                {
                                    ConteoId = conteoId,
                                    NombreArchivo = file.FileName,
                                    RutaArchivo = filePath.Replace("wwwroot\\", "/uploads/").Replace("\\", "/"),
                                    TamanoBytes = file.Length,
                                    FechaSubida = DateTime.UtcNow
                                };
                            }).ToList();

                            var imageData = await Task.WhenAll(imageTasks);

                            // Inserción batch de imágenes
                            using (var batchConnection = new NpgsqlConnection(_connectionString))
                            {
                                await batchConnection.OpenAsync();

                                string insertImageSql = @"
                            INSERT INTO imagenes_conteo (conteo_id, nombre_archivo, ruta_archivo, tamano_bytes, fecha_subida)
                            VALUES (@conteo_id, @nombre_archivo, @ruta_archivo, @tamano_bytes, @fecha_subida);";

                                using (var batch = new NpgsqlBatch(batchConnection))
                                {
                                    foreach (var img in imageData)
                                    {
                                        var cmd = new NpgsqlBatchCommand(insertImageSql);
                                        cmd.Parameters.AddWithValue("conteo_id", img.ConteoId);
                                        cmd.Parameters.AddWithValue("nombre_archivo", img.NombreArchivo);
                                        cmd.Parameters.AddWithValue("ruta_archivo", img.RutaArchivo);
                                        cmd.Parameters.AddWithValue("tamano_bytes", img.TamanoBytes);
                                        cmd.Parameters.AddWithValue("fecha_subida", img.FechaSubida);
                                        batch.BatchCommands.Add(cmd);
                                    }
                                    await batch.ExecuteNonQueryAsync();
                                }
                            }
                        }

                        return Ok(new
                        {
                            message = "Reconteo e imágenes guardados correctamente",
                            conteoId,
                            registrosActualizados
                        });
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        // Loguear la excepción (considera usar un logger como ILogger)
                        return StatusCode(500, $"Error al guardar el reconteo: {ex.Message}");
                    }
                }
            }
        }

        [HttpPost("subir-inventario-transaccional")]
        [RequestSizeLimit(100_000_000)]
        public async Task<IActionResult> SubirInventarioTransaccional(IFormFile file)
        {
            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

            if (file == null || file.Length == 0 || !Path.GetExtension(file.FileName).EndsWith("x", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Debe seleccionar un archivo Excel (.xlsx o .xls) válido.");
            }

            var results = new List<object>();
            int successCount = 0;
            int failedCount = 0;

            try
            {
                using (var stream = new MemoryStream())
                {
                    await file.CopyToAsync(stream);
                    using (var package = new ExcelPackage(stream))
                    {
                        var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                        if (worksheet == null || worksheet.Dimension == null)
                        {
                            return BadRequest("No se encontró una hoja de datos o la hoja está vacía.");
                        }

                        var colMap = new Dictionary<string, int>();

                        // 1. Mapeo de Encabezados
                        for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
                        {
                            var cellValue = worksheet.Cells[1, col].Value?.ToString();
                            if (!string.IsNullOrWhiteSpace(cellValue))
                            {
                                string normalizedHeader = Regex.Replace(cellValue.Trim(), @"\s+", "_").ToUpperInvariant();
                                colMap[normalizedHeader] = col;
                            }
                        }

                        // Verificar columna obligatoria ARTICULO
                        if (!colMap.ContainsKey("ARTICULO"))
                        {
                            return BadRequest("El archivo Excel debe contener la columna 'ARTICULO'.");
                        }

                        using (var connection = new NpgsqlConnection(_connectionString))
                        {
                            await connection.OpenAsync();

                            // Comando SQL corregido (SIN comillas dobles en nombres de columnas)
                            var command = new NpgsqlCommand(
        @"INSERT INTO inventario_repuestos (
    oficina_id, oficina, bodega_id, bodega, clase_id, clase, grupo_id, grupo, articulo, 
    nombre, ubicacion, linea_comp_id, linea_competencia, stock, stock_reservado, 
    stock_disponible, fob, costo_uni, costo_total, costo_promedio, precio_sin_iva, 
    descuento_maximo, primera_fecha_compra, ultima_fecha_compra, ultima_fecha_venta, 
    cant_vendida_ult_mes, numero_de_transferencias
) VALUES (
    @OFICINA_ID, @OFICINA, @BODEGA_ID, @BODEGA, @CLASE_ID, @CLASE, @GRUPO_ID, @GRUPO, @ARTICULO, 
    @NOMBRE, @UBICACION, @LINEA_COMP_ID, @LINEA_COMPETENCIA, @STOCK, @STOCK_RESERVADO, 
    @STOCK_DISPONIBLE, @FOB, @COSTO_UNI, @COSTO_TOTAL, @COSTO_PROMEDIO, @PRECIO_SIN_IVA, 
    @DESCUENTO_MAXIMO, @PRIMERA_FECHA_COMPRA, @ULTIMA_FECHA_COMPRA, @ULTIMA_FECHA_VENTA, 
    @CANT_VENDIDA_ULT_MES, @NUMERO_DE_TRANSFERENCIAS
) ON CONFLICT (articulo) DO UPDATE SET
    stock = EXCLUDED.stock,
    stock_reservado = EXCLUDED.stock_reservado,
    stock_disponible = EXCLUDED.stock_disponible,
    nombre = EXCLUDED.nombre,
    oficina_id = EXCLUDED.oficina_id,
    oficina = EXCLUDED.oficina,
    bodega_id = EXCLUDED.bodega_id,
    bodega = EXCLUDED.bodega,
    ultima_fecha_venta = EXCLUDED.ultima_fecha_venta,
    ultima_fecha_compra = EXCLUDED.ultima_fecha_compra,
    costo_uni = EXCLUDED.costo_uni,
    costo_total = EXCLUDED.costo_total,
    costo_promedio = EXCLUDED.costo_promedio,
    precio_sin_iva = EXCLUDED.precio_sin_iva;", connection);

                            // 2. Iteración Fila por Fila con transacción individual
                            for (int rowNum = 2; rowNum <= worksheet.Dimension.End.Row; rowNum++)
                            {
                                object GetCellValue(string propName) => colMap.TryGetValue(propName.ToUpperInvariant(), out var colIndex) ? worksheet.Cells[rowNum, colIndex].Value : null;
                                string GetCellText(string propName) => colMap.TryGetValue(propName.ToUpperInvariant(), out var colIndex) ? worksheet.Cells[rowNum, colIndex].Text : null;

                                bool rowProcessedSuccessfully = false;
                                string rowErrorMessage = "";
                                string currentArticulo = GetCellText("ARTICULO") ?? "N/A";

                                // Saltar filas con artículo vacío
                                if (string.IsNullOrWhiteSpace(currentArticulo) || currentArticulo == "N/A")
                                {
                                    continue;
                                }

                                NpgsqlTransaction rowTransaction = null;

                                try
                                {
                                    // Transacción individual por fila
                                    rowTransaction = connection.BeginTransaction();
                                    command.Transaction = rowTransaction;

                                    // 3. Mapeo a DTO
                                    var repuesto = new InventarioRepuestoDto
                                    {
                                        OFICINA_ID = GetCellText("OFICINA_ID"),
                                        OFICINA = GetCellText("OFICINA"),
                                        ARTICULO = currentArticulo,
                                        NOMBRE = GetCellText("NOMBRE"),
                                        STOCK = ParseDecimalWithProperFormat(GetCellText("STOCK")),
                                        STOCK_RESERVADO = ParseDecimalWithProperFormat(GetCellText("STOCK_RESERVADO")),
                                        STOCK_DISPONIBLE = ParseDecimalWithProperFormat(GetCellText("STOCK_DISPONIBLE")),
                                        FOB = ParseDecimalWithProperFormat(GetCellText("FOB")),
                                        COSTO_UNI = ParseDecimalWithProperFormat(GetCellText("COSTO_UNI")),
                                        COSTO_TOTAL = ParseDecimalWithProperFormat(GetCellText("COSTO_TOTAL")),
                                        COSTO_PROMEDIO = ParseDecimalWithProperFormat(GetCellText("COSTO_PROMEDIO")),
                                        PRECIO_SIN_IVA = ParseDecimalWithProperFormat(GetCellText("PRECIO_SIN_IVA")),
                                        DESCUENTO_MAXIMO = ParseDecimalWithProperFormat(GetCellText("DESCUENTO_MAXIMO")),
                                        PRIMERA_FECHA_COMPRA = ExcelDateToDateTime(GetCellValue("PRIMERA_FECHA_COMPRA")),
                                        ULTIMA_FECHA_COMPRA = ExcelDateToDateTime(GetCellValue("ULTIMA_FECHA_COMPRA")),
                                        ULTIMA_FECHA_VENTA = ExcelDateToDateTime(GetCellValue("ULTIMA_FECHA_VENTA"), true),
                                        CANT_VENDIDA_ULT_MES = int.TryParse(GetCellText("CANT_VENDIDA_ULT_MES"), out var cantVendida) ? cantVendida : 0,
                                        NUMERO_DE_TRANSFERENCIAS = int.TryParse(GetCellText("NUMERO_DE_TRANSFERENCIAS"), out var numTrans) ? numTrans : 0,
                                        BODEGA_ID = GetCellText("BODEGA_ID"),
                                        BODEGA = GetCellText("BODEGA"),
                                        CLASE_ID = GetCellText("CLASE_ID"),
                                        CLASE = GetCellText("CLASE"),
                                        GRUPO_ID = GetCellText("GRUPO_ID"),
                                        GRUPO = GetCellText("GRUPO"),
                                        UBICACION = GetCellText("UBICACION"),
                                        LINEA_COMP_ID = GetCellText("LINEA_COMP_ID"),
                                        LINEA_COMPETENCIA = GetCellText("LINEA_COMPETENCIA")
                                    };

                                    // 4. Asignación de Parámetros
                                    command.Parameters.Clear();
                                    command.Parameters.AddWithValue("OFICINA_ID", NpgsqlDbType.Varchar, repuesto.OFICINA_ID ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("OFICINA", NpgsqlDbType.Varchar, repuesto.OFICINA ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("BODEGA_ID", NpgsqlDbType.Varchar, repuesto.BODEGA_ID ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("BODEGA", NpgsqlDbType.Varchar, repuesto.BODEGA ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("CLASE_ID", NpgsqlDbType.Varchar, repuesto.CLASE_ID ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("CLASE", NpgsqlDbType.Varchar, repuesto.CLASE ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("GRUPO_ID", NpgsqlDbType.Varchar, repuesto.GRUPO_ID ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("GRUPO", NpgsqlDbType.Varchar, repuesto.GRUPO ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("ARTICULO", NpgsqlDbType.Varchar, repuesto.ARTICULO);
                                    command.Parameters.AddWithValue("NOMBRE", NpgsqlDbType.Varchar, repuesto.NOMBRE ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("UBICACION", NpgsqlDbType.Varchar, repuesto.UBICACION ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("LINEA_COMP_ID", NpgsqlDbType.Varchar, repuesto.LINEA_COMP_ID ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("LINEA_COMPETENCIA", NpgsqlDbType.Varchar, repuesto.LINEA_COMPETENCIA ?? (object)DBNull.Value);
                                    command.Parameters.AddWithValue("STOCK", NpgsqlDbType.Numeric, repuesto.STOCK);
                                    command.Parameters.AddWithValue("STOCK_RESERVADO", NpgsqlDbType.Numeric, repuesto.STOCK_RESERVADO);
                                    command.Parameters.AddWithValue("STOCK_DISPONIBLE", NpgsqlDbType.Numeric, repuesto.STOCK_DISPONIBLE);
                                    command.Parameters.AddWithValue("FOB", NpgsqlDbType.Numeric, repuesto.FOB);
                                    command.Parameters.AddWithValue("COSTO_UNI", NpgsqlDbType.Numeric, repuesto.COSTO_UNI);
                                    command.Parameters.AddWithValue("COSTO_TOTAL", NpgsqlDbType.Numeric, repuesto.COSTO_TOTAL);
                                    command.Parameters.AddWithValue("COSTO_PROMEDIO", NpgsqlDbType.Numeric, repuesto.COSTO_PROMEDIO);
                                    command.Parameters.AddWithValue("PRECIO_SIN_IVA", NpgsqlDbType.Numeric, repuesto.PRECIO_SIN_IVA);
                                    command.Parameters.AddWithValue("DESCUENTO_MAXIMO", NpgsqlDbType.Numeric, repuesto.DESCUENTO_MAXIMO);
                                    command.Parameters.AddWithValue("PRIMERA_FECHA_COMPRA", NpgsqlDbType.Timestamp, repuesto.PRIMERA_FECHA_COMPRA.HasValue ? repuesto.PRIMERA_FECHA_COMPRA.Value : (object)DBNull.Value);
                                    command.Parameters.AddWithValue("ULTIMA_FECHA_COMPRA", NpgsqlDbType.Timestamp, repuesto.ULTIMA_FECHA_COMPRA.HasValue ? repuesto.ULTIMA_FECHA_COMPRA.Value : (object)DBNull.Value);
                                    command.Parameters.AddWithValue("ULTIMA_FECHA_VENTA", NpgsqlDbType.Timestamp, repuesto.ULTIMA_FECHA_VENTA.HasValue ? repuesto.ULTIMA_FECHA_VENTA.Value : (object)DBNull.Value);
                                    command.Parameters.AddWithValue("CANT_VENDIDA_ULT_MES", NpgsqlDbType.Integer, repuesto.CANT_VENDIDA_ULT_MES);
                                    command.Parameters.AddWithValue("NUMERO_DE_TRANSFERENCIAS", NpgsqlDbType.Integer, repuesto.NUMERO_DE_TRANSFERENCIAS);

                                    await command.ExecuteNonQueryAsync();
                                    await rowTransaction.CommitAsync();

                                    successCount++;
                                    rowProcessedSuccessfully = true;
                                }
                                catch (Exception ex)
                                {
                                    if (rowTransaction != null && rowTransaction.Connection != null)
                                    {
                                        await rowTransaction.RollbackAsync();
                                    }

                                    failedCount++;
                                    rowErrorMessage = ex.Message;
                                }

                                // 5. Reporte de Resultados
                                results.Add(new
                                {
                                    row = rowNum,
                                    status = rowProcessedSuccessfully ? "success" : "error",
                                    message = rowProcessedSuccessfully
                                        ? $"Artículo '{currentArticulo}' importado/actualizado correctamente."
                                        : $"Artículo '{currentArticulo}' - Error: {rowErrorMessage}",
                                    articulo = currentArticulo
                                });
                            }
                        }
                    }
                }

                // 6. Respuesta Final
                return Ok(new
                {
                    message = $"Proceso completado. Éxitos: {successCount}, Fallos: {failedCount}.",
                    success = successCount,
                    failed = failedCount,
                    details = results
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error interno del servidor: {ex.Message}", errorDetails = ex.ToString() });
            }
        }

        /// <summary>
        /// Carga imágenes y las asigna a sus conteos agrupados usando un Lookup O(n).
        /// Reutiliza la conexión existente — no abre una nueva.
        /// </summary>
        private async Task CargarImagenesEnConteosAsync(
            NpgsqlConnection connection,
            IEnumerable<dynamic> conteosAgrupados)
        {
            var todosLosIds = conteosAgrupados
                .Where(c => c.ids_conteos_originales != null
                         && ((int[])c.ids_conteos_originales).Length > 0)
                .SelectMany(c => (int[])c.ids_conteos_originales)
                .Distinct()
                .ToArray();

            if (todosLosIds.Length == 0) return;

            var conteoMap = conteosAgrupados
                .SelectMany(agrupado => ((int[])agrupado.ids_conteos_originales)
                    .Select(id => new { ConteoId = id, Agrupado = agrupado }))
                .ToLookup(x => x.ConteoId, x => x.Agrupado);

            const string sqlImagenes = @"
        SELECT 
            id, conteo_id, nombre_archivo, ruta_archivo,
            tipo_imagen, tamano_bytes, formato, resolucion,
            es_principal, descripcion, fecha_subida, usuario_subida,
            marca_camara, modelo_camara, fecha_foto, coordenadas_gps
        FROM imagenes_conteo
        WHERE conteo_id = ANY(@ids)
        ORDER BY conteo_id, es_principal DESC, id ASC";

            using var command = new NpgsqlCommand(sqlImagenes, connection);
            command.CommandTimeout = 120;
            command.Parameters.AddWithValue("@ids", todosLosIds);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var conteoId = reader.GetInt32(reader.GetOrdinal("conteo_id"));
                var rutaArchivo = reader.IsDBNull(reader.GetOrdinal("ruta_archivo"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("ruta_archivo"));

                var imagen = new
                {
                    id = reader.GetInt32(reader.GetOrdinal("id")),
                    conteo_id = conteoId,
                    nombre_archivo = reader.IsDBNull(reader.GetOrdinal("nombre_archivo"))
                        ? null : reader.GetString(reader.GetOrdinal("nombre_archivo")),
                    ruta_archivo = rutaArchivo,
                    tipo_imagen = reader.IsDBNull(reader.GetOrdinal("tipo_imagen"))
                        ? null : reader.GetString(reader.GetOrdinal("tipo_imagen")),
                    tamano_bytes = reader.IsDBNull(reader.GetOrdinal("tamano_bytes"))
                        ? (long?)null : reader.GetInt64(reader.GetOrdinal("tamano_bytes")),
                    formato = reader.IsDBNull(reader.GetOrdinal("formato"))
                        ? null : reader.GetString(reader.GetOrdinal("formato")),
                    resolucion = reader.IsDBNull(reader.GetOrdinal("resolucion"))
                        ? null : reader.GetString(reader.GetOrdinal("resolucion")),
                    es_principal = !reader.IsDBNull(reader.GetOrdinal("es_principal"))
                        && reader.GetBoolean(reader.GetOrdinal("es_principal")),
                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion"))
                        ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                    fecha_subida = reader.IsDBNull(reader.GetOrdinal("fecha_subida"))
                        ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_subida")),
                    usuario_subida = reader.IsDBNull(reader.GetOrdinal("usuario_subida"))
                        ? null : reader.GetString(reader.GetOrdinal("usuario_subida")),
                    marca_camara = reader.IsDBNull(reader.GetOrdinal("marca_camara"))
                        ? null : reader.GetString(reader.GetOrdinal("marca_camara")),
                    modelo_camara = reader.IsDBNull(reader.GetOrdinal("modelo_camara"))
                        ? null : reader.GetString(reader.GetOrdinal("modelo_camara")),
                    fecha_foto = reader.IsDBNull(reader.GetOrdinal("fecha_foto"))
                        ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_foto")),
                    coordenadas_gps = reader.IsDBNull(reader.GetOrdinal("coordenadas_gps"))
                        ? null : reader.GetString(reader.GetOrdinal("coordenadas_gps")),
                    url_imagen = rutaArchivo != null ? $"/api/imagenes/{rutaArchivo}" : null,
                    tiene_gps = !reader.IsDBNull(reader.GetOrdinal("coordenadas_gps"))
                };

                foreach (var conteo in conteoMap[conteoId])
                {
                    conteo.imagenes.Add(imagen);
                }
            }
        }

        // Métodos auxiliares (asegúrate de tenerlos en tu clase)
        private decimal ParseDecimalWithProperFormat(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;

            value = value.Replace(",", "").Replace("$", "").Trim();
            return decimal.TryParse(value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var result) ? result : 0;
        }

        private DateTime? ExcelDateToDateTime(object value, bool allowNull = false)
        {
            if (value == null)
                return allowNull ? null : (DateTime?)null;

            if (value is DateTime dt)
                return dt;

            if (double.TryParse(value.ToString(), out var oaDate))
            {
                try
                {
                    return DateTime.FromOADate(oaDate);
                }
                catch
                {
                    return allowNull ? null : (DateTime?)null;
                }
            }

            if (DateTime.TryParse(value.ToString(), out var parsedDate))
                return parsedDate;

            return allowNull ? null : (DateTime?)null;
        }
    }

    // Models/ReconteoInventarioDto.cs
    public class ReconteoInventarioDto
    {
        // Campos de Identificación del Artículo (necesarios para el nuevo registro)
        public int? CampanaId { get; set; }
        public int? AgenciaId { get; set; }
        public int? RepuestoId { get; set; }
        public int? UbicacionFisicaId { get; set; }
        public string CodigoInternoAgencia { get; set; }

        // Campos de Valor y Estado
        public decimal? PrecioUnitario { get; set; }
        public decimal? ValorTotal { get; set; }
        public string EstadoProducto { get; set; }
        public string Observaciones { get; set; }
        public string Ubicacion { get; set; }
        public string Descripcion { get; set; }
        public string Unidad { get; set; }

        // Campos ESPECÍFICOS DEL RECONTEO

        // El valor contado en el reconteo
        public decimal CantidadReconteo { get; set; } // <--- Nuevo valor a guardar

        // Los metadatos del reconteo
        public string UsuarioReconteo { get; set; }
        public string MotivoReconteo { get; set; } // Necesario para un Reconteo
        public bool? RequiereReconteo { get; set; } // Puede ser false después del reconteo

        public decimal? Latitud { get; set; }
        public decimal? Longitud { get; set; }

        public string UsuarioContador { get; set; }
    }



    public class CampanaInventarioDto
    {
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public string Estado { get; set; }
        public string TipoInventario { get; set; }
        public List<int> AgenciasIncluidas { get; set; }
        public List<int> CategoriasIncluidas { get; set; }
        public string Observaciones { get; set; }
        public string UsuarioCreacion { get; set; }
    }

    // DTO (Data Transfer Object) para la tabla agencias
    public class AgenciaDto
    {
        public string CodigoAgencia { get; set; }
        public string Nombre { get; set; }
        public string Direccion { get; set; }
        public string Ciudad { get; set; }
        public string Provincia { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public string Gerente { get; set; }
        public bool Estado { get; set; }
    }


    // Modelos DTO para los endpoints
    public class EquiposConteoDto
    {
        public string CodigoEquipo { get; set; }
        public string TipoEquipo { get; set; }
        public string Marca { get; set; }
        public string Modelo { get; set; }
        public string NumeroSerie { get; set; }
        public string SistemaOperativo { get; set; }
        public string VersionApp { get; set; }
        public string AgenciaId { get; set; }
        public int UsuarioAsignadoId { get; set; }
        public DateTime FechaUltimaSincronizacion { get; set; }
        public string Estado { get; set; }
        public string Observaciones { get; set; }
        public DateTime FechaAsignacion { get; set; }
    }

    public class SincronizacionDto
    {
        public int EquipoId { get; set; }
        public int UsuarioId { get; set; }
        public string TipoOperacion { get; set; }
        public string TablaAfectada { get; set; }
        public int RegistrosProcesados { get; set; }
        public int RegistrosExitosos { get; set; }
        public int RegistrosConError { get; set; }
        public string Estado { get; set; }
        public string MensajeError { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
    }

    public class ConteoInventarioDto1
    {
        public int? CampanaId { get; set; }
        public int? AgenciaId { get; set; }
        public int? RepuestoId { get; set; }
        public int? UbicacionFisicaId { get; set; }
        public string? CodigoInternoAgencia { get; set; }
        public int CantidadContada { get; set; }
        public decimal? PrecioUnitario { get; set; }
        public decimal? ValorTotal { get; set; }
        public string? EstadoProducto { get; set; }
        public string? Observaciones { get; set; }
        public string? UsuarioContador { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public bool? RequiereReconteo { get; set; }
        public string? MotivoReconteo { get; set; }
        public string? UsuarioReconteo { get; set; }
        public int? CantidadReconteo { get; set; }
        public string? Ubicacion { get; set; }
        public string? Descripcion { get; set; }
        public string? Unidad { get; set; }

    }

    public class ImagenesConteoDto
    {
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string TipoImagen { get; set; }
        public long TamanoBytes { get; set; }
        public string Formato { get; set; }
        public string Resolucion { get; set; }
        public bool EsPrincipal { get; set; }
        public string Descripcion { get; set; }
        public string UsuarioSubida { get; set; }
        public string MarcaCamara { get; set; }
        public string ModeloCamara { get; set; }
        public DateTime? FechaFoto { get; set; }
        public string CoordenadasGps { get; set; }
    }

    public class ConteoInventarioDto
    {
        // ✅ Mismo nombre que envía el cliente, pero ahora string para recibir "024"
        public string? AgenciaId { get; set; }

        public int? CampanaId { get; set; }
        public int? RepuestoId { get; set; }
        public int? UbicacionFisicaId { get; set; }
        public string? CodigoInternoAgencia { get; set; }
        public decimal CantidadContada { get; set; }
        public string? EstadoProducto { get; set; }
        public string? Observaciones { get; set; }
        public string? UsuarioContador { get; set; }
        public bool? RequiereReconteo { get; set; }
        public string? Ubicacion { get; set; }
        public string? Descripcion { get; set; }
        public string? Unidad { get; set; }
        public double? PrecioUnitario { get; set; }
        public double? ValorTotal { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? MotivoReconteo { get; set; }
        public string? UsuarioReconteo { get; set; }
        public int? CantidadReconteo { get; set; }
    }
    public class InventarioRepuestoDto
    {
        public string OFICINA_ID { get; set; }
        public string OFICINA { get; set; }
        public string BODEGA_ID { get; set; }
        public string BODEGA { get; set; }
        public string CLASE_ID { get; set; }
        public string CLASE { get; set; }
        public string GRUPO_ID { get; set; }
        public string GRUPO { get; set; }
        public string ARTICULO { get; set; }
        public string NOMBRE { get; set; }
        public string UBICACION { get; set; }
        public string LINEA_COMP_ID { get; set; }
        public string LINEA_COMPETENCIA { get; set; }
        public decimal STOCK { get; set; }
        public decimal STOCK_RESERVADO { get; set; }
        public decimal STOCK_DISPONIBLE { get; set; }
        public decimal FOB { get; set; }
        public decimal COSTO_UNI { get; set; }
        public decimal COSTO_TOTAL { get; set; }
        public decimal COSTO_PROMEDIO { get; set; }
        public decimal PRECIO_SIN_IVA { get; set; }
        public decimal DESCUENTO_MAXIMO { get; set; }
        public DateTime? PRIMERA_FECHA_COMPRA { get; set; } // DATE
        public DateTime? ULTIMA_FECHA_COMPRA { get; set; } // DATE
        public DateTime? ULTIMA_FECHA_VENTA { get; set; } // TIMESTAMP
        public int CANT_VENDIDA_ULT_MES { get; set; }
        public int NUMERO_DE_TRANSFERENCIAS { get; set; }
    }

    // DTO para representar el resultado de la consulta de inventario completo
    public class ConteoInventarioCompletoDTO
    {
        public int? id { get; set; }
        public int? agencia_id { get; set; }
        public string codigo_articulo { get; set; }
        public string nombre_articulo { get; set; }
        public string descripcion { get; set; }
        public string bodega_id { get; set; }
        public string bodega { get; set; }
        public string clase_id { get; set; }
        public string clase { get; set; }
        public string grupo_id { get; set; }
        public string grupo { get; set; }
        public decimal stock { get; set; }
        public decimal stock_reservado { get; set; }
        public decimal stock_disponible { get; set; }
        public string ubicacion { get; set; }
        public string linea_comp_id { get; set; }
        public string linea_competencia { get; set; }
        public decimal fob { get; set; }
        public decimal costo_uni { get; set; }
        public decimal costo_total { get; set; }
        public decimal costo_promedio { get; set; }
        public bool necesita_enriquecimiento { get; set; }
        public decimal precio_sin_iva { get; set; }
        public decimal descuento_maximo { get; set; }
        public DateTime? primera_fecha_compra { get; set; }
        public DateTime? ultima_fecha_compra { get; set; }
        public DateTime? ultima_fecha_venta { get; set; }
        public decimal cant_vendida_ult_mes { get; set; }
        public int numero_de_transferencias { get; set; }
        public decimal? cantidad_contada { get; set; }
        public string usuario_contador { get; set; }
        public DateTime? fecha_conteo { get; set; }
        public decimal? cantidad_reconteo { get; set; }
        public string usuario_reconteo { get; set; }
        public bool? requiere_reconteo { get; set; }
        public string motivo_reconteo { get; set; }
        public DateTime? fecha_reconteo { get; set; }
        public string unidad { get; set; }
        public string observaciones { get; set; }
        public string ubicacionconteo { get; set; }
        public string nombre_agencia { get; set; }
        public int? campana_id { get; set; }
        public bool tiene_conteo { get; set; }
        public bool es_parte_inventario_actual { get; set; }
        // Propiedades extras que vienen de los joins, pero que en el código son los nombres finales
        public string contador { get; set; }
        public string recontador { get; set; }
    }

    // DTO para recibir datos de Oracle
    public class InventarioOracleDto
    {
        public string OFICINA_ID { get; set; }
        public string OFICINA { get; set; }
        public string BODEGA_ID { get; set; }
        public string BODEGA { get; set; }
        public string CLASE_ID { get; set; }
        public string CLASE { get; set; }
        public string GRUPO_ID { get; set; }
        public string GRUPO { get; set; }
        public string ARTICULO { get; set; }
        public string NOMBRE { get; set; }
        public string UBICACION { get; set; }
        public string LINEA_COMP_ID { get; set; }
        public string LINEA_COMPETENCIA { get; set; }
        public decimal STOCK { get; set; }
        public decimal STOCK_RESERVADO { get; set; }
        public decimal STOCK_DISPONIBLE { get; set; }
        public decimal FOB { get; set; }
        public decimal COSTO_UNI { get; set; }
        public decimal COSTO_TOTAL { get; set; }
        public decimal COSTO_PROMEDIO { get; set; }
        public decimal PRECIO_SIN_IVA { get; set; }
        public decimal DESCUENTO_MAXIMO { get; set; }
        public DateTime? PRIMERA_FECHA_COMPRA { get; set; }
        public DateTime? ULTIMA_FECHA_COMPRA { get; set; }
        public DateTime? ULTIMA_FECHA_VENTA { get; set; }
        public decimal CANT_VENDIDA_ULT_MES { get; set; }
        public int NUMERO_DE_TRANSFERENCIAS { get; set; }
    }

    // Clase para resultados de sincronización (reemplaza el tipo anónimo)
    public class ResultadoSincronizacion
    {
        public int TotalLeidos { get; set; }
        public int Insertados { get; set; }
        public int Actualizados { get; set; }
        public int Errores { get; set; }
        public List<string> DetallesErrores { get; set; } = new List<string>();
    }
}