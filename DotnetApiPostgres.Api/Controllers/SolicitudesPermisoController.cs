using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

// Modelo para recibir datos en POST para la tabla 'solicitudes_permiso_pedido'
public class SolicitudPermisoModel
{
    [Required(ErrorMessage = "El código del artículo es obligatorio")]
    [StringLength(50, ErrorMessage = "El código no puede exceder 50 caracteres")]
    public string CodigoArticulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción del artículo es obligatoria")]
    [StringLength(200, ErrorMessage = "La descripción no puede exceder 200 caracteres")]
    public string DescripcionArticulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El ID del usuario solicitante es obligatorio")]
    public int IdUsuarioSolicitante { get; set; }

    [StringLength(100, ErrorMessage = "El nombre de usuario no puede exceder 100 caracteres")]
    public string NombreUsuarioSolicitante { get; set; } = string.Empty;

    [Required(ErrorMessage = "El motivo de la solicitud es obligatorio")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres")]
    public string Motivo { get; set; } = string.Empty;
}

// Modelo para actualizar el estado de la solicitud (aprobar/rechazar)
public class ActualizarEstadoSolicitudModel
{
    [Required(ErrorMessage = "El ID del usuario aprobador es obligatorio")]
    public int IdUsuarioAprobador { get; set; }

    [StringLength(500, ErrorMessage = "Las observaciones no pueden exceder 500 caracteres")]
    public string Observaciones { get; set; } = string.Empty;
}

// DTO para la respuesta completa de solicitudes
public class SolicitudPermisoResponseDto
{
    public int Id { get; set; }
    public string CodigoArticulo { get; set; }
    public string DescripcionArticulo { get; set; }
    public int IdUsuarioSolicitante { get; set; }
    public string NombreUsuarioSolicitante { get; set; }
    public string Motivo { get; set; }
    public string Estado { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    public int? IdUsuarioAprobador { get; set; }
    public string Observaciones { get; set; }
}

[Route("api/[controller]")]
[ApiController]
public class SolicitudesPermisoController : ControllerBase
{
    // String de conexión a la base de datos PostgreSQL
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";

    // GET: Obtener todas las solicitudes de permiso
    [HttpGet]
    public async Task<IActionResult> GetAllSolicitudes()
    {
        List<SolicitudPermisoResponseDto> result = new List<SolicitudPermisoResponseDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT 
                        id,
                        codigo_articulo,
                        descripcion_articulo,
                        id_usuario_solicitante,
                        nombre_usuario_solicitante,
                        motivo,
                        estado,
                        fecha_solicitud,
                        fecha_respuesta,
                        id_usuario_aprobador,
                        observaciones
                    FROM solicitudes_permiso_pedido
                    ORDER BY fecha_solicitud DESC", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new SolicitudPermisoResponseDto
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("id")),
                            CodigoArticulo = reader.GetString(reader.GetOrdinal("codigo_articulo")),
                            DescripcionArticulo = reader.GetString(reader.GetOrdinal("descripcion_articulo")),
                            IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("id_usuario_solicitante")),
                            NombreUsuarioSolicitante = reader.IsDBNull(reader.GetOrdinal("nombre_usuario_solicitante"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("nombre_usuario_solicitante")),
                            Motivo = reader.GetString(reader.GetOrdinal("motivo")),
                            Estado = reader.GetString(reader.GetOrdinal("estado")),
                            FechaSolicitud = reader.GetDateTime(reader.GetOrdinal("fecha_solicitud")),
                            FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecha_respuesta"))
                                ? null
                                : reader.GetDateTime(reader.GetOrdinal("fecha_respuesta")),
                            IdUsuarioAprobador = reader.IsDBNull(reader.GetOrdinal("id_usuario_aprobador"))
                                ? null
                                : reader.GetInt32(reader.GetOrdinal("id_usuario_aprobador")),
                            Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("observaciones"))
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener las solicitudes: {ex.Message}");
        }
    }

    // GET: Obtener solicitudes por usuario
    [HttpGet("usuario/{idUsuario}")]
    public async Task<IActionResult> GetSolicitudesByUsuario(int idUsuario)
    {
        List<SolicitudPermisoResponseDto> result = new List<SolicitudPermisoResponseDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT 
                        id,
                        codigo_articulo,
                        descripcion_articulo,
                        id_usuario_solicitante,
                        nombre_usuario_solicitante,
                        motivo,
                        estado,
                        fecha_solicitud,
                        fecha_respuesta,
                        id_usuario_aprobador,
                        observaciones
                    FROM solicitudes_permiso_pedido
                    WHERE id_usuario_solicitante = @idUsuario
                    ORDER BY fecha_solicitud DESC", connection);

                command.Parameters.AddWithValue("@idUsuario", idUsuario);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new SolicitudPermisoResponseDto
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("id")),
                            CodigoArticulo = reader.GetString(reader.GetOrdinal("codigo_articulo")),
                            DescripcionArticulo = reader.GetString(reader.GetOrdinal("descripcion_articulo")),
                            IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("id_usuario_solicitante")),
                            NombreUsuarioSolicitante = reader.IsDBNull(reader.GetOrdinal("nombre_usuario_solicitante"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("nombre_usuario_solicitante")),
                            Motivo = reader.GetString(reader.GetOrdinal("motivo")),
                            Estado = reader.GetString(reader.GetOrdinal("estado")),
                            FechaSolicitud = reader.GetDateTime(reader.GetOrdinal("fecha_solicitud")),
                            FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecha_respuesta"))
                                ? null
                                : reader.GetDateTime(reader.GetOrdinal("fecha_respuesta")),
                            IdUsuarioAprobador = reader.IsDBNull(reader.GetOrdinal("id_usuario_aprobador"))
                                ? null
                                : reader.GetInt32(reader.GetOrdinal("id_usuario_aprobador")),
                            Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("observaciones"))
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener las solicitudes del usuario: {ex.Message}");
        }
    }

    // GET: Obtener solicitudes pendientes
    [HttpGet("pendientes")]
    public async Task<IActionResult> GetSolicitudesPendientes()
    {
        List<SolicitudPermisoResponseDto> result = new List<SolicitudPermisoResponseDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT 
                        id,
                        codigo_articulo,
                        descripcion_articulo,
                        id_usuario_solicitante,
                        nombre_usuario_solicitante,
                        motivo,
                        estado,
                        fecha_solicitud,
                        fecha_respuesta,
                        id_usuario_aprobador,
                        observaciones
                    FROM solicitudes_permiso_pedido
                    WHERE estado = 'pendiente'
                    ORDER BY fecha_solicitud ASC", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new SolicitudPermisoResponseDto
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("id")),
                            CodigoArticulo = reader.GetString(reader.GetOrdinal("codigo_articulo")),
                            DescripcionArticulo = reader.GetString(reader.GetOrdinal("descripcion_articulo")),
                            IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("id_usuario_solicitante")),
                            NombreUsuarioSolicitante = reader.IsDBNull(reader.GetOrdinal("nombre_usuario_solicitante"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("nombre_usuario_solicitante")),
                            Motivo = reader.GetString(reader.GetOrdinal("motivo")),
                            Estado = reader.GetString(reader.GetOrdinal("estado")),
                            FechaSolicitud = reader.GetDateTime(reader.GetOrdinal("fecha_solicitud")),
                            FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecha_respuesta"))
                                ? null
                                : reader.GetDateTime(reader.GetOrdinal("fecha_respuesta")),
                            IdUsuarioAprobador = reader.IsDBNull(reader.GetOrdinal("id_usuario_aprobador"))
                                ? null
                                : reader.GetInt32(reader.GetOrdinal("id_usuario_aprobador")),
                            Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("observaciones"))
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener las solicitudes pendientes: {ex.Message}");
        }
    }

    // GET: Obtener una solicitud por ID
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT 
                        id,
                        codigo_articulo,
                        descripcion_articulo,
                        id_usuario_solicitante,
                        nombre_usuario_solicitante,
                        motivo,
                        estado,
                        fecha_solicitud,
                        fecha_respuesta,
                        id_usuario_aprobador,
                        observaciones
                    FROM solicitudes_permiso_pedido
                    WHERE id = @id", connection);

                command.Parameters.AddWithValue("@id", id);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        var result = new SolicitudPermisoResponseDto
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("id")),
                            CodigoArticulo = reader.GetString(reader.GetOrdinal("codigo_articulo")),
                            DescripcionArticulo = reader.GetString(reader.GetOrdinal("descripcion_articulo")),
                            IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("id_usuario_solicitante")),
                            NombreUsuarioSolicitante = reader.IsDBNull(reader.GetOrdinal("nombre_usuario_solicitante"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("nombre_usuario_solicitante")),
                            Motivo = reader.GetString(reader.GetOrdinal("motivo")),
                            Estado = reader.GetString(reader.GetOrdinal("estado")),
                            FechaSolicitud = reader.GetDateTime(reader.GetOrdinal("fecha_solicitud")),
                            FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecha_respuesta"))
                                ? null
                                : reader.GetDateTime(reader.GetOrdinal("fecha_respuesta")),
                            IdUsuarioAprobador = reader.IsDBNull(reader.GetOrdinal("id_usuario_aprobador"))
                                ? null
                                : reader.GetInt32(reader.GetOrdinal("id_usuario_aprobador")),
                            Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("observaciones"))
                        };
                        return Ok(result);
                    }
                    else
                    {
                        return NotFound($"No se encontró la solicitud con ID: {id}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener la solicitud: {ex.Message}");
        }
    }

    // GET: Verificar estado de bloqueo de un artículo
    [HttpGet("articulo/{codigoArticulo}/estado")]
    public async Task<IActionResult> GetEstadoBloqueoArticulo(string codigoArticulo)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Buscar solicitud pendiente
                var commandPendiente = new NpgsqlCommand(@"
                    SELECT COUNT(*) 
                    FROM solicitudes_permiso_pedido 
                    WHERE codigo_articulo = @codigoArticulo 
                    AND estado = 'pendiente'", connection);
                commandPendiente.Parameters.AddWithValue("@codigoArticulo", codigoArticulo);
                var solicitudPendiente = Convert.ToInt64(await commandPendiente.ExecuteScalarAsync()) > 0;

                // Buscar solicitud aprobada (válida por 30 días)
                var commandAprobada = new NpgsqlCommand(@"
                    SELECT COUNT(*) 
                    FROM solicitudes_permiso_pedido 
                    WHERE codigo_articulo = @codigoArticulo 
                    AND estado = 'aprobada'
                    AND fecha_respuesta >= CURRENT_TIMESTAMP - INTERVAL '30 days'", connection);
                commandAprobada.Parameters.AddWithValue("@codigoArticulo", codigoArticulo);
                var solicitudAprobada = Convert.ToInt64(await commandAprobada.ExecuteScalarAsync()) > 0;

                return Ok(new
                {
                    codigoArticulo = codigoArticulo,
                    solicitudPendiente = solicitudPendiente,
                    solicitudAprobada = solicitudAprobada,
                    bloqueado = !solicitudAprobada // Está bloqueado si no hay aprobación válida
                });
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al verificar el estado del artículo: {ex.Message}");
        }
    }

    // POST: Crear una nueva solicitud de permiso
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SolicitudPermisoModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Verificar si ya existe una solicitud pendiente para este artículo y usuario
                var checkCommand = new NpgsqlCommand(@"
                    SELECT COUNT(*) 
                    FROM solicitudes_permiso_pedido 
                    WHERE codigo_articulo = @codigoArticulo 
                    AND id_usuario_solicitante = @idUsuarioSolicitante 
                    AND estado = 'pendiente'", connection);

                checkCommand.Parameters.AddWithValue("@codigoArticulo", model.CodigoArticulo);
                checkCommand.Parameters.AddWithValue("@idUsuarioSolicitante", model.IdUsuarioSolicitante);

                var existePendiente = Convert.ToInt64(await checkCommand.ExecuteScalarAsync()) > 0;

                if (existePendiente)
                {
                    return BadRequest(new
                    {
                        message = "Ya existe una solicitud pendiente para este artículo. Por favor espere la respuesta."
                    });
                }

                // Insertar la nueva solicitud
                var command = new NpgsqlCommand(@"
                    INSERT INTO solicitudes_permiso_pedido 
                    (codigo_articulo, descripcion_articulo, id_usuario_solicitante, 
                     nombre_usuario_solicitante, motivo, estado, fecha_solicitud) 
                    VALUES 
                    (@codigoArticulo, @descripcionArticulo, @idUsuarioSolicitante, 
                     @nombreUsuarioSolicitante, @motivo, 'pendiente', CURRENT_TIMESTAMP) 
                    RETURNING id", connection);

                command.Parameters.AddWithValue("@codigoArticulo", model.CodigoArticulo);
                command.Parameters.AddWithValue("@descripcionArticulo", model.DescripcionArticulo);
                command.Parameters.AddWithValue("@idUsuarioSolicitante", model.IdUsuarioSolicitante);
                command.Parameters.AddWithValue("@nombreUsuarioSolicitante",
                    string.IsNullOrEmpty(model.NombreUsuarioSolicitante) ? DBNull.Value : model.NombreUsuarioSolicitante);
                command.Parameters.AddWithValue("@motivo", model.Motivo);

                var newId = await command.ExecuteScalarAsync();

                return Ok(new
                {
                    success = true,
                    message = "Solicitud de permiso creada exitosamente",
                    id = newId,
                    data = new
                    {
                        id = newId,
                        codigoArticulo = model.CodigoArticulo,
                        descripcionArticulo = model.DescripcionArticulo,
                        idUsuarioSolicitante = model.IdUsuarioSolicitante,
                        nombreUsuarioSolicitante = model.NombreUsuarioSolicitante,
                        motivo = model.Motivo,
                        estado = "pendiente",
                        fechaSolicitud = DateTime.Now
                    }
                });
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al crear la solicitud: {ex.Message}");
        }
    }

    // PUT: Aprobar una solicitud
    [HttpPut("{id}/aprobar")]
    public async Task<IActionResult> AprobarSolicitud(int id, [FromBody] ActualizarEstadoSolicitudModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Verificar si la solicitud existe y está pendiente
                var checkCommand = new NpgsqlCommand(@"
                    SELECT estado 
                    FROM solicitudes_permiso_pedido 
                    WHERE id = @id", connection);
                checkCommand.Parameters.AddWithValue("@id", id);

                var estado = await checkCommand.ExecuteScalarAsync() as string;

                if (estado == null)
                {
                    return NotFound($"No se encontró la solicitud con ID: {id}");
                }

                if (estado != "pendiente")
                {
                    return BadRequest(new
                    {
                        message = $"Esta solicitud ya ha sido procesada. Estado actual: {estado}"
                    });
                }

                // Aprobar la solicitud
                var command = new NpgsqlCommand(@"
                    UPDATE solicitudes_permiso_pedido 
                    SET estado = 'aprobada',
                        fecha_respuesta = CURRENT_TIMESTAMP,
                        id_usuario_aprobador = @idUsuarioAprobador,
                        observaciones = @observaciones
                    WHERE id = @id", connection);

                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@idUsuarioAprobador", model.IdUsuarioAprobador);
                command.Parameters.AddWithValue("@observaciones",
                    string.IsNullOrEmpty(model.Observaciones) ? DBNull.Value : model.Observaciones);

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Solicitud aprobada exitosamente",
                        id = id,
                        data = new
                        {
                            id = id,
                            estado = "aprobada",
                            fechaRespuesta = DateTime.Now,
                            idUsuarioAprobador = model.IdUsuarioAprobador,
                            observaciones = model.Observaciones
                        }
                    });
                }
                else
                {
                    return BadRequest("No se pudo aprobar la solicitud");
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al aprobar la solicitud: {ex.Message}");
        }
    }

    // PUT: Rechazar una solicitud
    [HttpPut("{id}/rechazar")]
    public async Task<IActionResult> RechazarSolicitud(int id, [FromBody] ActualizarEstadoSolicitudModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (string.IsNullOrWhiteSpace(model.Observaciones))
        {
            return BadRequest(new
            {
                message = "Debe proporcionar una razón para el rechazo en el campo 'observaciones'"
            });
        }

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Verificar si la solicitud existe y está pendiente
                var checkCommand = new NpgsqlCommand(@"
                    SELECT estado 
                    FROM solicitudes_permiso_pedido 
                    WHERE id = @id", connection);
                checkCommand.Parameters.AddWithValue("@id", id);

                var estado = await checkCommand.ExecuteScalarAsync() as string;

                if (estado == null)
                {
                    return NotFound($"No se encontró la solicitud con ID: {id}");
                }

                if (estado != "pendiente")
                {
                    return BadRequest(new
                    {
                        message = $"Esta solicitud ya ha sido procesada. Estado actual: {estado}"
                    });
                }

                // Rechazar la solicitud
                var command = new NpgsqlCommand(@"
                    UPDATE solicitudes_permiso_pedido 
                    SET estado = 'rechazada',
                        fecha_respuesta = CURRENT_TIMESTAMP,
                        id_usuario_aprobador = @idUsuarioAprobador,
                        observaciones = @observaciones
                    WHERE id = @id", connection);

                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@idUsuarioAprobador", model.IdUsuarioAprobador);
                command.Parameters.AddWithValue("@observaciones", model.Observaciones);

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Solicitud rechazada exitosamente",
                        id = id,
                        data = new
                        {
                            id = id,
                            estado = "rechazada",
                            fechaRespuesta = DateTime.Now,
                            idUsuarioAprobador = model.IdUsuarioAprobador,
                            observaciones = model.Observaciones
                        }
                    });
                }
                else
                {
                    return BadRequest("No se pudo rechazar la solicitud");
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al rechazar la solicitud: {ex.Message}");
        }
    }

    // DELETE: Eliminar una solicitud (solo para administradores)
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Verificar si la solicitud existe
                var checkCommand = new NpgsqlCommand(@"
                    SELECT COUNT(*) 
                    FROM solicitudes_permiso_pedido 
                    WHERE id = @id", connection);
                checkCommand.Parameters.AddWithValue("@id", id);
                var exists = Convert.ToInt64(await checkCommand.ExecuteScalarAsync()) > 0;

                if (!exists)
                {
                    return NotFound($"No se encontró la solicitud con ID: {id}");
                }

                // Eliminar la solicitud
                var command = new NpgsqlCommand(@"
                    DELETE FROM solicitudes_permiso_pedido 
                    WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Solicitud eliminada exitosamente",
                        id = id
                    });
                }
                else
                {
                    return BadRequest("No se pudo eliminar la solicitud");
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al eliminar la solicitud: {ex.Message}");
        }
    }

    // GET: Obtener estadísticas de solicitudes
    [HttpGet("estadisticas")]
    public async Task<IActionResult> GetEstadisticas()
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT 
                        COUNT(*) as total,
                        COUNT(CASE WHEN estado = 'pendiente' THEN 1 END) as pendientes,
                        COUNT(CASE WHEN estado = 'aprobada' THEN 1 END) as aprobadas,
                        COUNT(CASE WHEN estado = 'rechazada' THEN 1 END) as rechazadas,
                        COUNT(CASE WHEN fecha_solicitud >= CURRENT_DATE THEN 1 END) as hoy,
                        COUNT(CASE WHEN fecha_solicitud >= CURRENT_DATE - INTERVAL '7 days' THEN 1 END) as ultimos_7_dias,
                        COUNT(CASE WHEN fecha_solicitud >= CURRENT_DATE - INTERVAL '30 days' THEN 1 END) as ultimos_30_dias
                    FROM solicitudes_permiso_pedido", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        var result = new
                        {
                            total = reader.GetInt64(0),
                            pendientes = reader.GetInt64(1),
                            aprobadas = reader.GetInt64(2),
                            rechazadas = reader.GetInt64(3),
                            hoy = reader.GetInt64(4),
                            ultimos7Dias = reader.GetInt64(5),
                            ultimos30Dias = reader.GetInt64(6)
                        };
                        return Ok(result);
                    }
                }
            }
            return Ok(new { total = 0, pendientes = 0, aprobadas = 0, rechazadas = 0 });
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener las estadísticas: {ex.Message}");
        }
    }
}