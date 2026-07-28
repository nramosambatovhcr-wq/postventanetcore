using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuditoriaController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";

        [HttpGet]
        public async Task<IActionResult> GetAllAuditLogs()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM auditoria ORDER BY id_auditoria DESC", connection);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_auditoria", reader["id_auditoria"] },
                                { "tabla_afectada", reader["tabla_afectada"] },
                                { "id_registro", reader["id_registro"] },
                                { "accion", reader["accion"] },
                                { "datos_previos", reader["datos_previos"] },
                                { "datos_nuevos", reader["datos_nuevos"] },
                                { "fecha_accion", reader["fecha_accion"] },
                                { "id_usuario", reader["id_usuario"] }
                            };
                            result.Add(row);
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAuditLogById(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM auditoria WHERE id_auditoria = @id", connection);
                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var audit = new Dictionary<string, object>
                            {
                                { "id_auditoria", reader["id_auditoria"] },
                                { "tabla_afectada", reader["tabla_afectada"] },
                                { "id_registro", reader["id_registro"] },
                                { "accion", reader["accion"] },
                                { "datos_previos", reader["datos_previos"] },
                                { "datos_nuevos", reader["datos_nuevos"] },
                                { "fecha_accion", reader["fecha_accion"] },
                                { "id_usuario", reader["id_usuario"] }
                            };
                            return Ok(audit);
                        }
                        else
                        {
                            return NotFound($"Registro de auditoría con ID {id} no encontrado");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("tabla/{tabla}")]
        public async Task<IActionResult> GetAuditLogsByTable(string tabla)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM auditoria WHERE tabla_afectada = @tabla ORDER BY fecha_accion DESC", connection);
                    command.Parameters.AddWithValue("@tabla", tabla);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_auditoria", reader["id_auditoria"] },
                                { "tabla_afectada", reader["tabla_afectada"] },
                                { "id_registro", reader["id_registro"] },
                                { "accion", reader["accion"] },
                                { "datos_previos", reader["datos_previos"] },
                                { "datos_nuevos", reader["datos_nuevos"] },
                                { "fecha_accion", reader["fecha_accion"] },
                                { "id_usuario", reader["id_usuario"] }
                            };
                            result.Add(row);
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("registro/{idRegistro}")]
        public async Task<IActionResult> GetAuditLogsByRegistro(int idRegistro)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM auditoria WHERE id_registro = @idRegistro ORDER BY fecha_accion DESC", connection);
                    command.Parameters.AddWithValue("@idRegistro", idRegistro);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_auditoria", reader["id_auditoria"] },
                                { "tabla_afectada", reader["tabla_afectada"] },
                                { "id_registro", reader["id_registro"] },
                                { "accion", reader["accion"] },
                                { "datos_previos", reader["datos_previos"] },
                                { "datos_nuevos", reader["datos_nuevos"] },
                                { "fecha_accion", reader["fecha_accion"] },
                                { "id_usuario", reader["id_usuario"] }
                            };
                            result.Add(row);
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("usuario/{idUsuario}")]
        public async Task<IActionResult> GetAuditLogsByUsuario(int idUsuario)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM auditoria WHERE id_usuario = @idUsuario ORDER BY fecha_accion DESC", connection);
                    command.Parameters.AddWithValue("@idUsuario", idUsuario);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_auditoria", reader["id_auditoria"] },
                                { "tabla_afectada", reader["tabla_afectada"] },
                                { "id_registro", reader["id_registro"] },
                                { "accion", reader["accion"] },
                                { "datos_previos", reader["datos_previos"] },
                                { "datos_nuevos", reader["datos_nuevos"] },
                                { "fecha_accion", reader["fecha_accion"] },
                                { "id_usuario", reader["id_usuario"] }
                            };
                            result.Add(row);
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateAuditLog([FromBody] AuditoriaLog auditLog)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string datosPreviosJson = auditLog.DatosPrevios != null ? JsonSerializer.Serialize(auditLog.DatosPrevios) : null;
                    string datosNuevosJson = auditLog.DatosNuevos != null ? JsonSerializer.Serialize(auditLog.DatosNuevos) : null;

                    var sql = @"INSERT INTO auditoria (tabla_afectada, id_registro, accion, datos_previos, datos_nuevos, fecha_accion, id_usuario) 
                               VALUES (@tabla_afectada, @id_registro, @accion, @datos_previos, @datos_nuevos, CURRENT_TIMESTAMP, @id_usuario) 
                               RETURNING id_auditoria";

                    var command = new NpgsqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@tabla_afectada", auditLog.TablaAfectada);
                    command.Parameters.AddWithValue("@id_registro", auditLog.IdRegistro);
                    command.Parameters.AddWithValue("@accion", auditLog.Accion);
                    command.Parameters.AddWithValue("@datos_previos", datosPreviosJson != null ? (object)datosPreviosJson : DBNull.Value);
                    command.Parameters.AddWithValue("@datos_nuevos", datosNuevosJson != null ? (object)datosNuevosJson : DBNull.Value);
                    command.Parameters.AddWithValue("@id_usuario", auditLog.IdUsuario);

                    var auditId = await command.ExecuteScalarAsync();

                    return CreatedAtAction(nameof(GetAuditLogById), new { id = auditId }, auditLog);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear registro de auditoría: {ex.Message}");
            }
        }
    }

    public class AuditoriaLog
    {
        public string TablaAfectada { get; set; }
        public int IdRegistro { get; set; }
        public string Accion { get; set; }
        public object DatosPrevios { get; set; }
        public object DatosNuevos { get; set; }
        public int IdUsuario { get; set; }
    }
}