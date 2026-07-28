using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SoporteLabController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";
        private readonly string _connectionString2 = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";
        private readonly string _soporteImagesUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "Soportes");

        // DTO para crear soporte
        public class SoporteRequest
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public string Vim { get; set; }
            public string Color { get; set; }
            public string Modelo { get; set; }
            public string TipoSoporte { get; set; }
            public string Origen { get; set; }
            public string Destino { get; set; }
            public DateTime? FechaIngreso { get; set; }
            public DateTime? FechaEntrega { get; set; }
            public int UsuarioCrea { get; set; }
            public int? UsuarioRepara { get; set; }
            public int? UsuarioEntrega { get; set; }
            public string Estado { get; set; }
            public string? Observaciones { get; set; }
        }

        // DTOs para los cambios de estado (PATCH)
        // Renombrados con prefijo "Soporte" para evitar colisión de schemaId en Swagger
        // con otros DTOs de igual nombre en el namespace.
        public class SoporteAsignarMecanicoRequest
        {
            public int UsuarioRepara { get; set; }
        }

        public class SoporteRecepcionRequest
        {
            // Opcional: si viene, confirma/establece el mecánico al momento de recibir
            public int? UsuarioRepara { get; set; }
        }

        public class SoporteEntregaRequest
        {
            public int UsuarioEntrega { get; set; }
        }

        [HttpPost("create-soporte")]
        public async Task<IActionResult> CreateSoporte([FromBody] SoporteRequest request)
        {
            // Validación básica de campos requeridos
            if (request == null || string.IsNullOrWhiteSpace(request.Codigo) ||
                string.IsNullOrWhiteSpace(request.Descripcion) || request.UsuarioCrea <= 0)
            {
                return BadRequest(new { success = false, message = "Datos de soporte incompletos o inválidos." });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si ya existe un soporte con el mismo código
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM soportes WHERE codigo = @codigo", connection);
                    checkCommand.Parameters.AddWithValue("@codigo", request.Codigo);
                    long existingCount = (long)await checkCommand.ExecuteScalarAsync();

                    /*  if (existingCount > 0)
                      {
                          return Conflict(new { success = false, message = $"Ya existe un soporte con el código '{request.Codigo}'." });
                      }*/

                    // Query SQL para insertar nuevo soporte
                    var command = new NpgsqlCommand(
                        @"INSERT INTO soportes(codigo, descripcion, vim, color, modelo, tiposoporte, origen, destino, 
                                             fechaingreso, fechaentrega, usuariocrea, usuariorepara, usuarioentrega, estado)
                          VALUES (@codigo, @descripcion, @vim, @color, @modelo, @tiposoporte, @origen, @destino,
                                  @fechaingreso, @fechaentrega, @usuariocrea, @usuariorepara, @usuarioentrega, @estado)
                          RETURNING id;",
                        connection);

                    // Agregar parámetros
                    command.Parameters.AddWithValue("@codigo", request.Codigo);
                    command.Parameters.AddWithValue("@descripcion", request.Descripcion);
                    command.Parameters.AddWithValue("@vim", request.Vim ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@color", request.Color ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@modelo", request.Modelo ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@tiposoporte", request.TipoSoporte ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@origen", request.Origen ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@destino", request.Destino ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@fechaingreso", request.FechaIngreso ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@fechaentrega", request.FechaEntrega ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@usuariocrea", request.UsuarioCrea);
                    command.Parameters.AddWithValue("@usuariorepara", request.UsuarioRepara ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@usuarioentrega", request.UsuarioEntrega ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@estado", request.Estado ?? "PENDIENTE");

                    // Ejecutar query y obtener ID del nuevo registro
                    var newSoporteId = await command.ExecuteScalarAsync();

                    if (newSoporteId != null)
                    {
                        return CreatedAtAction(nameof(CreateSoporte), new { id = newSoporteId }, new
                        {
                            success = true,
                            message = "Soporte creado exitosamente.",
                            id = Convert.ToInt32(newSoporteId)
                        });
                    }
                    else
                    {
                        return StatusCode(500, new { success = false, message = "Error al crear el soporte: No se pudo obtener el ID." });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al crear soporte: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        [HttpGet("soportes-all")]
        public async Task<IActionResult> GetAllSoportes()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query para obtener soportes con sus imágenes asociadas
                    var command = new NpgsqlCommand(
                        @"SELECT s.id, s.codigo, s.descripcion, s.vim, s.color, s.modelo, s.tiposoporte,
                         s.origen, s.destino, s.fechaingreso, s.fechaentrega, s.usuariocrea,
                         s.usuariorepara, s.usuarioentrega, s.estado,
                         s.fecha_recepcion, s.fecha_calibracion, s.observaciones,
                         ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                  FROM soportes s
                  LEFT JOIN imgsoportes img ON s.id = img.idsoporte
                  GROUP BY s.id, s.codigo, s.descripcion, s.vim, s.color, s.modelo, s.tiposoporte,
                           s.origen, s.destino, s.fechaingreso, s.fechaentrega, s.usuariocrea,
                           s.usuariorepara, s.usuarioentrega, s.estado,
                           s.fecha_recepcion, s.fecha_calibracion, s.observaciones
                  ORDER BY s.fechaingreso DESC;",
                        connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "vim", reader["vim"] },
                        { "color", reader["color"] },
                        { "modelo", reader["modelo"] },
                        { "tiposoporte", reader["tiposoporte"] },
                        { "origen", reader["origen"] },
                        { "destino", reader["destino"] },
                        { "fechaingreso", reader["fechaingreso"] },
                        { "fechaentrega", reader["fechaentrega"] },
                        { "fecha_recepcion", reader["fecha_recepcion"] },
                        { "fecha_calibracion", reader["fecha_calibracion"] },
                        { "usuariocrea", reader["usuariocrea"] },
                        { "usuariorepara", reader["usuariorepara"] },
                        { "usuarioentrega", reader["usuarioentrega"] },
                        { "estado", reader["estado"] },
                        { "observacion", reader["observaciones"] },
                        { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                    };
                            result.Add(row);
                        }
                    }
                }

                // Obtener nombres de usuarios de la base de datos importaciones
                await EnrichWithUserNames(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar soportes: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        private async Task EnrichWithUserNames(List<Dictionary<string, object>> soportes)
        {
            try
            {
                // Extraer todos los IDs de usuarios únicos
                var userIds = new HashSet<int>();

                foreach (var soporte in soportes)
                {
                    if (soporte["usuariocrea"] != DBNull.Value && soporte["usuariocrea"] != null)
                        userIds.Add(Convert.ToInt32(soporte["usuariocrea"]));
                    if (soporte["usuariorepara"] != DBNull.Value && soporte["usuariorepara"] != null)
                        userIds.Add(Convert.ToInt32(soporte["usuariorepara"]));
                    if (soporte["usuarioentrega"] != DBNull.Value && soporte["usuarioentrega"] != null)
                        userIds.Add(Convert.ToInt32(soporte["usuarioentrega"]));
                }

                if (userIds.Count == 0) return;

                // Obtener los nombres de usuarios de la base importaciones
                var userNames = new Dictionary<int, string>();

                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();

                    var command = new NpgsqlCommand(
                        "SELECT id, nombre_usuario FROM usuarios WHERE id = ANY(@userIds)",
                        connection2);
                    command.Parameters.AddWithValue("@userIds", userIds.ToArray());

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            userNames[reader.GetInt32("id")] = reader.GetString("nombre_usuario");
                        }
                    }
                }

                // Enriquecer los datos con los nombres de usuarios
                foreach (var soporte in soportes)
                {
                    if (soporte["usuariocrea"] != DBNull.Value && soporte["usuariocrea"] != null)
                    {
                        int userId = Convert.ToInt32(soporte["usuariocrea"]);
                        if (userNames.ContainsKey(userId))
                        {
                            soporte["usuariocrea_nombre"] = userNames[userId];
                        }
                    }

                    if (soporte["usuariorepara"] != DBNull.Value && soporte["usuariorepara"] != null)
                    {
                        int userId = Convert.ToInt32(soporte["usuariorepara"]);
                        if (userNames.ContainsKey(userId))
                        {
                            soporte["usuariorepara_nombre"] = userNames[userId];
                        }
                    }

                    if (soporte["usuarioentrega"] != DBNull.Value && soporte["usuarioentrega"] != null)
                    {
                        int userId = Convert.ToInt32(soporte["usuarioentrega"]);
                        if (userNames.ContainsKey(userId))
                        {
                            soporte["usuarioentrega_nombre"] = userNames[userId];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener nombres de usuarios: {ex.Message}");
                // Si hay error obteniendo nombres, continuamos sin ellos
            }
        }



        [HttpGet("soporte/{id}")]
        public async Task<IActionResult> GetSoporteById(int id)
        {
            if (id <= 0)
            {
                return BadRequest("ID de soporte inválido.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT s.id, s.codigo, s.descripcion, s.vim, s.color, s.modelo, s.tiposoporte,
                                 s.origen, s.destino, s.fechaingreso, s.fechaentrega, s.usuariocrea,
                                 s.usuariorepara, s.usuarioentrega, s.estado,
                                 s.fecha_recepcion, s.fecha_calibracion, s.observaciones,
                                 ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                          FROM soportes s
                          LEFT JOIN imgsoportes img ON s.id = img.idsoporte
                          WHERE s.id = @id
                          GROUP BY s.id, s.codigo, s.descripcion, s.vim, s.color, s.modelo, s.tiposoporte,
                                   s.origen, s.destino, s.fechaingreso, s.fechaentrega, s.usuariocrea,
                                   s.usuariorepara, s.usuarioentrega, s.estado,
                                   s.fecha_recepcion, s.fecha_calibracion, s.observaciones;",
                        connection);

                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var result = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "vim", reader["vim"] },
                                { "color", reader["color"] },
                                { "modelo", reader["modelo"] },
                                { "tiposoporte", reader["tiposoporte"] },
                                { "origen", reader["origen"] },
                                { "destino", reader["destino"] },
                                { "fechaingreso", reader["fechaingreso"] },
                                { "fechaentrega", reader["fechaentrega"] },
                                { "fecha_recepcion", reader["fecha_recepcion"] },
                                { "fecha_calibracion", reader["fecha_calibracion"] },
                                { "usuariocrea", reader["usuariocrea"] },
                                { "usuariorepara", reader["usuariorepara"] },
                                { "usuarioentrega", reader["usuarioentrega"] },
                                { "estado", reader["estado"] },
                                { "observacion", reader["observaciones"] },
                                { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                            };
                            return Ok(result);
                        }
                        else
                        {
                            return NotFound($"No se encontró el soporte con ID {id}.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener soporte por ID: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        [HttpGet("soporte/usuario/{idUsuarioCrea}")]
        public async Task<IActionResult> GetSoportesByUsuarioCrea(int idUsuarioCrea)
        {
            if (idUsuarioCrea <= 0)
            {
                return BadRequest("ID de usuario creador inválido.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT s.id, s.codigo, s.descripcion, s.vim, s.color, s.modelo, s.tiposoporte,
                        s.origen, s.destino, s.fechaingreso, s.fechaentrega, s.usuariocrea,
                        s.usuariorepara, s.usuarioentrega, s.estado,
                        s.fecha_recepcion, s.fecha_calibracion, s.observaciones,
                        ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                    FROM soportes s
                    LEFT JOIN imgsoportes img ON s.id = img.idsoporte
                    WHERE s.usuariocrea = @idUsuarioCrea
                    GROUP BY s.id, s.codigo, s.descripcion, s.vim, s.color, s.modelo, s.tiposoporte,
                             s.origen, s.destino, s.fechaingreso, s.fechaentrega, s.usuariocrea,
                             s.usuariorepara, s.usuarioentrega, s.estado,
                             s.fecha_recepcion, s.fecha_calibracion, s.observaciones;",
                        connection);

                    command.Parameters.AddWithValue("@idUsuarioCrea", idUsuarioCrea);

                    var soportesList = new List<object>();
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var soporte = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "vim", reader["vim"] },
                        { "color", reader["color"] },
                        { "modelo", reader["modelo"] },
                        { "tiposoporte", reader["tiposoporte"] },
                        { "origen", reader["origen"] },
                        { "destino", reader["destino"] },
                        { "fechaingreso", reader["fechaingreso"] },
                        { "fechaentrega", reader["fechaentrega"] },
                        { "fecha_recepcion", reader["fecha_recepcion"] },
                        { "fecha_calibracion", reader["fecha_calibracion"] },
                        { "usuariocrea", reader["usuariocrea"] },
                        { "usuariorepara", reader["usuariorepara"] },
                        { "usuarioentrega", reader["usuarioentrega"] },
                        { "estado", reader["estado"] },
                        { "observacion", reader["observaciones"] },
                        { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                    };
                            soportesList.Add(soporte);
                        }
                    }

                    if (soportesList.Any())
                    {
                        return Ok(soportesList);
                    }
                    else
                    {
                        return NotFound($"No se encontraron soportes para el usuario con ID {idUsuarioCrea}.");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener soportes por usuario creador: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        [HttpPut("update-soporte/{id}")]
        public async Task<IActionResult> UpdateSoporte(int id, [FromBody] SoporteRequest request)
        {
            if (id <= 0)
            {
                return BadRequest("ID de soporte inválido.");
            }

            if (request == null)
            {
                return BadRequest("Datos de soporte requeridos.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si existe el soporte
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM soportes WHERE id = @id", connection);
                    checkCommand.Parameters.AddWithValue("@id", id);
                    long existingCount = (long)await checkCommand.ExecuteScalarAsync();

                    if (existingCount == 0)
                    {
                        return NotFound($"No se encontró el soporte con ID {id}.");
                    }

                    var command = new NpgsqlCommand(
                        @"UPDATE soportes SET 
                            codigo = @codigo,
                            descripcion = @descripcion,
                            vim = @vim,
                            color = @color,
                            modelo = @modelo,
                            tiposoporte = @tiposoporte,
                            origen = @origen,
                            destino = @destino,
                            fechaingreso = @fechaingreso,
                            fechaentrega = @fechaentrega,
                            usuariocrea = @usuariocrea,
                            usuariorepara = @usuariorepara,
                            usuarioentrega = @usuarioentrega,
                            observaciones = @observaciones,
                            estado = @estado
                          WHERE id = @id;",
                        connection);

                    command.Parameters.AddWithValue("@id", id);
                    command.Parameters.AddWithValue("@codigo", request.Codigo ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@descripcion", request.Descripcion ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@vim", request.Vim ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@color", request.Color ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@modelo", request.Modelo ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@tiposoporte", request.TipoSoporte ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@origen", request.Origen ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@destino", request.Destino ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@fechaingreso", request.FechaIngreso ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@fechaentrega", request.FechaEntrega ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@usuariocrea", request.UsuarioCrea);
                    command.Parameters.AddWithValue("@usuariorepara", request.UsuarioRepara ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@usuarioentrega", request.UsuarioEntrega ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@estado", request.Estado ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@observaciones", request.Observaciones ?? (object)DBNull.Value);

                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        return Ok(new { success = true, message = "Soporte actualizado exitosamente." });
                    }
                    else
                    {
                        return StatusCode(500, new { success = false, message = "No se pudo actualizar el soporte." });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al actualizar soporte: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        // ============================================================
        //  FLUJO DE TALLER: asignación -> recepción -> calibración -> entrega
        // ============================================================

        // 1) Asignar mecánico (PENDIENTE -> EN_PROCESO). Permite reasignar mientras no se haya recibido.
        [HttpPatch("asignar-mecanico/{id}")]
        public async Task<IActionResult> AsignarMecanico(int id, [FromBody] SoporteAsignarMecanicoRequest request)
        {
            if (id <= 0)
                return BadRequest(new { success = false, message = "ID de soporte inválido." });
            if (request == null || request.UsuarioRepara <= 0)
                return BadRequest(new { success = false, message = "Debe indicar un mecánico válido." });

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE soportes
                         SET usuariorepara = @usuario,
                             estado = 'EN_PROCESO'
                       WHERE id = @id
                         AND fecha_recepcion IS NULL;",
                    connection);
                command.Parameters.AddWithValue("@usuario", request.UsuarioRepara);
                command.Parameters.AddWithValue("@id", id);

                int rows = await command.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Mecánico asignado correctamente." });

                return BadRequest(new { success = false, message = "No se pudo asignar: el soporte no existe o ya fue recibido." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al asignar mecánico: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        // 2) Registrar recepción (EN_PROCESO -> REPARANDO). Sella fecha_recepcion.
        //    Si viene UsuarioRepara, confirma/establece el mecánico al momento de recibir.
        [HttpPatch("recepcion/{id}")]
        public async Task<IActionResult> RecepcionSoporte(int id, [FromBody] SoporteRecepcionRequest request)
        {
            if (id <= 0)
                return BadRequest(new { success = false, message = "ID de soporte inválido." });

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                NpgsqlCommand command;

                if (request?.UsuarioRepara != null && request.UsuarioRepara > 0)
                {
                    // Establece el mecánico y registra la recepción
                    command = new NpgsqlCommand(
                        @"UPDATE soportes
                             SET usuariorepara = @usuario,
                                 fecha_recepcion = LOCALTIMESTAMP,
                                 estado = 'REPARANDO'
                           WHERE id = @id
                             AND fecha_recepcion IS NULL;",
                        connection);
                    command.Parameters.AddWithValue("@usuario", request.UsuarioRepara.Value);
                }
                else
                {
                    // Requiere que ya exista un mecánico asignado
                    command = new NpgsqlCommand(
                        @"UPDATE soportes
                             SET fecha_recepcion = LOCALTIMESTAMP,
                                 estado = 'REPARANDO'
                           WHERE id = @id
                             AND fecha_recepcion IS NULL
                             AND usuariorepara IS NOT NULL;",
                        connection);
                }

                command.Parameters.AddWithValue("@id", id);

                int rows = await command.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Recepción registrada correctamente." });

                return BadRequest(new { success = false, message = "No se pudo registrar la recepción: asigne un mecánico primero o el soporte ya fue recibido." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al registrar recepción: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        // 3) Registrar calibración (REPARANDO -> COMPLETADO). Sella fecha_calibracion.
        [HttpPatch("calibracion/{id}")]
        public async Task<IActionResult> CalibrarSoporte(int id)
        {
            if (id <= 0)
                return BadRequest(new { success = false, message = "ID de soporte inválido." });

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE soportes
                         SET fecha_calibracion = LOCALTIMESTAMP,
                             estado = 'COMPLETADO'
                       WHERE id = @id
                         AND fecha_recepcion IS NOT NULL
                         AND fecha_calibracion IS NULL;",
                    connection);
                command.Parameters.AddWithValue("@id", id);

                int rows = await command.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Calibración registrada correctamente." });

                return BadRequest(new { success = false, message = "No se pudo registrar la calibración: el soporte debe estar recibido y no calibrado." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al registrar calibración: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        // 4) Registrar entrega (COMPLETADO -> ENTREGADO). Sella fechaentrega.
        [HttpPatch("entrega/{id}")]
        public async Task<IActionResult> EntregarSoporte(int id, [FromBody] SoporteEntregaRequest request)
        {
            if (id <= 0)
                return BadRequest(new { success = false, message = "ID de soporte inválido." });
            if (request == null || request.UsuarioEntrega <= 0)
                return BadRequest(new { success = false, message = "Debe indicar el usuario que entrega." });

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE soportes
                         SET usuarioentrega = @usuario,
                             fechaentrega = LOCALTIMESTAMP,
                             estado = 'ENTREGADO'
                       WHERE id = @id
                         AND fecha_calibracion IS NOT NULL;",
                    connection);
                command.Parameters.AddWithValue("@usuario", request.UsuarioEntrega);
                command.Parameters.AddWithValue("@id", id);

                int rows = await command.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Entrega registrada correctamente." });

                return BadRequest(new { success = false, message = "No se pudo registrar la entrega: el soporte debe estar calibrado (COMPLETADO)." });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al registrar entrega: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        [HttpDelete("delete-soporte/{id}")]
        public async Task<IActionResult> DeleteSoporte(int id)
        {
            if (id <= 0)
            {
                return BadRequest("ID de soporte inválido.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Primero eliminar las imágenes asociadas
                    var deleteImagesCommand = new NpgsqlCommand("DELETE FROM imgsoportes WHERE idsoporte = @id", connection);
                    deleteImagesCommand.Parameters.AddWithValue("@id", id);
                    await deleteImagesCommand.ExecuteNonQueryAsync();

                    // Luego eliminar el soporte
                    var deleteSoporteCommand = new NpgsqlCommand("DELETE FROM soportes WHERE id = @id", connection);
                    deleteSoporteCommand.Parameters.AddWithValue("@id", id);
                    int rowsAffected = await deleteSoporteCommand.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        return Ok(new { success = true, message = "Soporte eliminado exitosamente." });
                    }
                    else
                    {
                        return NotFound(new { success = false, message = "No se encontró el soporte a eliminar." });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al eliminar soporte: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        [HttpPost("upload-soporte-image/{idSoporte}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadSoporteImage(int idSoporte, [FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
            {
                return BadRequest("No se han proporcionado archivos.");
            }

            // Validación de tipo y tamaño de archivo
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            const long maxFileSizeMb = 5; // 5 MB
            const long maxFileSizeBytes = maxFileSizeMb * 1024 * 1024;

            foreach (var file in files)
            {
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    return BadRequest($"Tipo de archivo no permitido: {file.FileName}. Solo se permiten {string.Join(", ", allowedExtensions)}.");
                }

                if (file.Length > maxFileSizeBytes)
                {
                    return BadRequest($"El archivo {file.FileName} excede el tamaño máximo permitido de {maxFileSizeMb} MB.");
                }
            }

            if (idSoporte <= 0)
            {
                return BadRequest("ID de soporte inválido.");
            }

            var uploadedFileNames = new List<string>();
            var uploadedImageIds = new List<int>();

            try
            {
                // Asegurar que existe la carpeta destino
                if (!Directory.Exists(_soporteImagesUploadPath))
                {
                    Directory.CreateDirectory(_soporteImagesUploadPath);
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    foreach (var file in files)
                    {
                        // Generar nombre único para el archivo
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                        string filePath = Path.Combine(_soporteImagesUploadPath, fileName);

                        // Guardar archivo en el sistema de archivos
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        // Obtener metadatos del archivo
                        string nombreArchivoOriginal = file.FileName;
                        byte[] imagenBytes;
                        using (var memoryStream = new MemoryStream())
                        {
                            await file.CopyToAsync(memoryStream);
                            imagenBytes = memoryStream.ToArray();
                        }

                        // Insertar información de la imagen en la tabla imgsoportes
                        var command = new NpgsqlCommand(
                            @"INSERT INTO imgsoportes(nombre, ruta, imagen, idsoporte)
                              VALUES (@nombre, @ruta, @imagen, @idsoporte)
                              RETURNING id;",
                            connection);

                        command.Parameters.AddWithValue("@nombre", nombreArchivoOriginal);
                        command.Parameters.AddWithValue("@ruta", fileName);
                        command.Parameters.AddWithValue("@imagen", imagenBytes);
                        command.Parameters.AddWithValue("@idsoporte", idSoporte);

                        var newImageId = await command.ExecuteScalarAsync();
                        uploadedFileNames.Add(fileName);
                        if (newImageId != null)
                        {
                            uploadedImageIds.Add(Convert.ToInt32(newImageId));
                        }
                    }

                    return Ok(new
                    {
                        success = true,
                        message = $"Imágenes de soporte subidas exitosamente ({uploadedFileNames.Count} archivos).",
                        imageIds = uploadedImageIds,
                        fileNames = uploadedFileNames
                    });
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al subir imagen para el soporte {idSoporte}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor al subir la imagen: {ex.Message}");
            }
        }

        [HttpGet("soporte-images/{filename}")]
        public IActionResult GetSoporteImage(string filename)
        {
            // Construir ruta completa al archivo de imagen
            var path = Path.Combine(_soporteImagesUploadPath, filename);

            // Verificar si el archivo existe
            if (!System.IO.File.Exists(path))
            {
                return NotFound($"La imagen de soporte '{filename}' no fue encontrada.");
            }

            try
            {
                // Abrir stream del archivo
                var image = System.IO.File.OpenRead(path);

                // Determinar tipo de contenido (MIME type)
                string contentType = DetermineContentType(filename);

                // Retornar archivo como FileStreamResult
                return File(image, contentType);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener la imagen de soporte '{filename}': {ex.Message}");
                return StatusCode(500, $"Error interno del servidor al obtener la imagen de soporte: {ex.Message}");
            }
        }

        private string DetermineContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
        }
    }
}