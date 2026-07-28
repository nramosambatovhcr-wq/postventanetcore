using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;

// Añadir estas referencias al inicio del archivo
using System.Data;
using OfficeOpenXml;
using System.Text.Json;
using System.ComponentModel;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using OfficeOpenXml.Drawing;
using static DotnetApiPostgres.Api.Controllers.PedidosWebController;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Serialization;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PedidosWebController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";
        private readonly string _connectionString2 = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";
        private readonly string _uploadPath = "Pedidos/Images";

        [HttpGet("user={id}")]
        public async Task<IActionResult> GetAllPedidosId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'PENDIENTE' and p.tipo= 'pedido' and u.username=@username
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido desc", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("users={id}")]
        public async Task<IActionResult> GetAllSugeridosId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'PENDIENTE' and p.tipo= 'sugerido' and u.username=@username
                        GROUP BY p.id_sugerido, u.nombre, u.apellido
                        ORDER BY p.id_sugerido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_sugerido", reader["id_sugerido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("sugerido")]
        public async Task<IActionResult> GetAllSugeridos()
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'PENDIENTE' and p.tipo= 'sugerido'
                        GROUP BY p.id_sugerido, u.nombre, u.apellido
                        ORDER BY p.id_sugerido", connection);


                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_sugerido", reader["id_sugerido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("revisado")]
        public async Task<IActionResult> GetAllSugeridosrev()
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'REVISADO' and p.tipo= 'sugerido'
                        GROUP BY p.id_sugerido, u.nombre, u.apellido
                        ORDER BY p.id_sugerido", connection);


                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_sugerido", reader["id_sugerido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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



        [HttpGet("revuser={id}")]
        public async Task<IActionResult> GetAllPedidosrevId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'REVISADO' and p.tipo= 'pedido' and u.username=@username
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("asiguser={id}")]
        public async Task<IActionResult> GetAllPedidosasigId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ASIGNADO' and p.tipo= 'pedido' and u.username=@username
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("proceuser={id}")]
        public async Task<IActionResult> GetAllPedidosproceId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'PROCESO' and p.tipo= 'pedido' and u.username=@username
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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


        /// <returns>Un objeto PedidoDetail con toda la información anidada.</returns>
        [HttpGet("{pedidoId}/details")]
        public async Task<IActionResult> GetPedidoDetails(int pedidoId)
        {
            PedidoDetail pedidoDetail = null;

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // 1. Obtener los detalles principales del Pedido
                    var pedidoSql = @"
                SELECT
                    p.*,
                    u.nombre AS nombre_usuario_creacion,
                    u.apellido AS apellido_usuario_creacion
                FROM pedidos p
                LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                WHERE p.id_pedido = @pedidoId;";

                    using (var command = new NpgsqlCommand(pedidoSql, connection))
                    {
                        command.Parameters.AddWithValue("@pedidoId", pedidoId);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                pedidoDetail = new PedidoDetail
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("id_pedido")),
                                    Codigo = reader.IsDBNull(reader.GetOrdinal("codigo")) ? null : reader.GetString(reader.GetOrdinal("codigo")),
                                    Descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? null : reader.GetString(reader.GetOrdinal("descripcion")),
                                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fecha_modificacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                                    IdUsuarioCreacion = reader.GetInt32(reader.GetOrdinal("id_usuario_creacion")),
                                    IdUsuarioModificacion = reader.IsDBNull(reader.GetOrdinal("id_usuario_modificacion")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id_usuario_modificacion")),
                                    Cantidad = reader.GetInt32(reader.GetOrdinal("cantidad")),
                                    Modelo = reader.IsDBNull(reader.GetOrdinal("modelo")) ? null : reader.GetString(reader.GetOrdinal("modelo")),
                                    Cliente = reader.IsDBNull(reader.GetOrdinal("cliente")) ? null : reader.GetString(reader.GetOrdinal("cliente")),
                                    Ot = reader.IsDBNull(reader.GetOrdinal("ot")) ? null : reader.GetString(reader.GetOrdinal("ot")),
                                    Estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? null : reader.GetString(reader.GetOrdinal("estado")),
                                    Tipo = reader.IsDBNull(reader.GetOrdinal("tipo")) ? null : reader.GetString(reader.GetOrdinal("tipo")),
                                    NombreUsuarioCreacion = reader.IsDBNull(reader.GetOrdinal("nombre_usuario_creacion")) ? null : reader.GetString(reader.GetOrdinal("nombre_usuario_creacion")),
                                    ApellidoUsuarioCreacion = reader.IsDBNull(reader.GetOrdinal("apellido_usuario_creacion")) ? null : reader.GetString(reader.GetOrdinal("apellido_usuario_creacion"))
                                };
                            }
                        }
                    }

                    if (pedidoDetail == null)
                    {
                        return NotFound($"Pedido con ID {pedidoId} no encontrado.");
                    }

                    // 2. Obtener las imágenes asociadas al Pedido
                    var pedidoImagesSql = @"
                SELECT
                    id_imagen,
                    nombre_archivo,
                    ruta_archivo,
                    tipo_archivo,
                    tamaño_kb,
                    fecha_carga
                FROM imagenes
                WHERE id_pedido = @pedidoId
                ORDER BY fecha_carga ASC;";

                    using (var command = new NpgsqlCommand(pedidoImagesSql, connection))
                    {
                        command.Parameters.AddWithValue("@pedidoId", pedidoId);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidoDetail.PedidoImages.Add(new PedidoImage
                                {
                                    IdImagen = reader.GetInt32(reader.GetOrdinal("id_imagen")),
                                    NombreArchivo = reader.IsDBNull(reader.GetOrdinal("nombre_archivo")) ? null : reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                    RutaArchivo = reader.IsDBNull(reader.GetOrdinal("ruta_archivo")) ? null : reader.GetString(reader.GetOrdinal("ruta_archivo")),
                                    TipoArchivo = reader.IsDBNull(reader.GetOrdinal("tipo_archivo")) ? null : reader.GetString(reader.GetOrdinal("tipo_archivo")),
                                    TamanoKb = reader.GetInt32(reader.GetOrdinal("tamaño_kb")),
                                    FechaCarga = reader.GetDateTime(reader.GetOrdinal("fecha_carga"))
                                });
                            }
                        }
                    }

                    // 3. Obtener comentarios e imágenes en una sola consulta usando JOIN
                    var commentsWithImagesSql = @"
                SELECT
                    po.id_observacion,
                    po.id_pedido,
                    po.mensaje,
                    po.fecha_creacion,
                    po.usuario,
                    poi.id_imagen,
                    poi.ruta_imagen,
                    poi.nombre_archivo,
                    poi.tipo_archivo,
                    poi.tamaño_kb,
                    poi.fecha_subida
                FROM pedidos_observaciones po
                LEFT JOIN pedidos_observaciones_imagenes poi ON po.id_observacion = poi.id_observacion
                WHERE po.id_pedido = @pedidoId
                ORDER BY po.fecha_creacion ASC, poi.fecha_subida ASC;";

                    var commentsDict = new Dictionary<int, CommentDetail>();

                    using (var command = new NpgsqlCommand(commentsWithImagesSql, connection))
                    {
                        command.Parameters.AddWithValue("@pedidoId", pedidoId);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var commentId = reader.GetInt32(reader.GetOrdinal("id_observacion"));

                                // Si es la primera vez que vemos este comentario, crearlo
                                if (!commentsDict.ContainsKey(commentId))
                                {
                                    commentsDict[commentId] = new CommentDetail
                                    {
                                        IdObservacion = commentId,
                                        IdPedido = reader.GetInt32(reader.GetOrdinal("id_pedido")),
                                        Mensaje = reader.IsDBNull(reader.GetOrdinal("mensaje")) ? null : reader.GetString(reader.GetOrdinal("mensaje")),
                                        FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                        Usuario = reader.IsDBNull(reader.GetOrdinal("usuario")) ? null : reader.GetString(reader.GetOrdinal("usuario"))
                                    };
                                }

                                // Si hay una imagen asociada, agregarla
                                if (!reader.IsDBNull(reader.GetOrdinal("id_imagen")))
                                {
                                    commentsDict[commentId].CommentImages.Add(new CommentImage
                                    {
                                        IdImagen = reader.GetInt32(reader.GetOrdinal("id_imagen")),
                                        IdObservacion = commentId,
                                        RutaImagen = reader.IsDBNull(reader.GetOrdinal("ruta_imagen")) ? null : reader.GetString(reader.GetOrdinal("ruta_imagen")),
                                        NombreArchivo = reader.IsDBNull(reader.GetOrdinal("nombre_archivo")) ? null : reader.GetString(reader.GetOrdinal("nombre_archivo")),
                                        TipoArchivo = reader.IsDBNull(reader.GetOrdinal("tipo_archivo")) ? null : reader.GetString(reader.GetOrdinal("tipo_archivo")),
                                        TamanoKb = reader.GetInt32(reader.GetOrdinal("tamaño_kb")),
                                        FechaSubida = reader.GetDateTime(reader.GetOrdinal("fecha_subida"))
                                    });
                                }
                            }
                        }
                    }

                    // Agregar todos los comentarios al pedido ordenados por fecha de creación
                    pedidoDetail.Comentarios.AddRange(commentsDict.Values.OrderBy(c => c.FechaCreacion));
                }

                return Ok(pedidoDetail);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener los detalles del pedido: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor al obtener los detalles del pedido: {ex.Message}");
            }
        }

        [HttpGet("pederror={id}")]
        public async Task<IActionResult> GetAllPedidosErrId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ERRONEO' and p.tipo= 'pedido' and u.username=@username
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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


        [HttpGet("sugrevuser={id}")]
        public async Task<IActionResult> GetAllSugeridosrevId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'REVISADO' and p.tipo= 'sugerido' and u.username=@username
                        GROUP BY p.id_sugerido, u.nombre, u.apellido
                        ORDER BY p.id_sugerido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_sugerido", reader["id_sugerido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("sugerror={id}")]
        public async Task<IActionResult> GetAllSugeridoErrId(int id)
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            using (var connection = new NpgsqlConnection(_connectionString2))
            {
                connection.Open();

                // Paso 5.2: Crear comando para buscar al usuario por username
                string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    // Paso 5.3: Agregar parámetros al comando
                    command.Parameters.AddWithValue("@username", id);

                    // Paso 5.4: Ejecutar la consulta y leer los resultados
                    using (var reader = command.ExecuteReader())
                    {
                        // Paso 5.5: Verificar si se encontró el usuario
                        if (reader.Read())
                        {
                            // Paso 5.6: Obtener datos del usuario
                            username = reader.GetString(0);

                        }
                    }
                }
            }
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ERRONEO' and p.tipo= 'sugerido' and u.username=@username
                        GROUP BY p.id_sugerido, u.nombre, u.apellido
                        ORDER BY p.id_sugerido", connection);

                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_sugerido", reader["id_sugerido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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



        [HttpGet("error")]
        public async Task<IActionResult> GetAllSugeridoserror()
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ERRONEO' and p.tipo= 'pedido'
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido", connection);


                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("errorsug")]
        public async Task<IActionResult> GetAllSugerror()
        {
            string username = "";
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ERRONEO' and p.tipo= 'sugerido'
                        GROUP BY p.id_sugerido, u.nombre, u.apellido
                        ORDER BY p.id_sugerido", connection);


                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_sugerido", reader["id_sugerido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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
        public async Task<IActionResult> GetPedidoById(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(@"
                        SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario
                        FROM pedidos p
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.id_pedido = @id", connection);
                    command.Parameters.AddWithValue("@id", id);

                    Dictionary<string, object> pedido = null;
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            pedido = new Dictionary<string, object>
                            {
                                { "id_pedido", reader["id_pedido"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "cantidad", reader["cantidad"] },
                                { "modelo", reader["modelo"] },
                                { "cliente", reader["cliente"] },
                                { "ot", reader["ot"] },
                                { "estado", reader["estado"] },
                                { "tipo", reader["tipo"] },
                                { "observaciones", reader["observaciones"] },
                                { "fecha_creacion", reader["fecha_creacion"] },
                                { "fecha_modificacion", reader["fecha_modificacion"] },
                                { "id_usuario_creacion", reader["id_usuario_creacion"] },
                                { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                                { "nombre_usuario", reader["nombre_usuario"] },
                                { "apellido_usuario", reader["apellido_usuario"] }
                            };
                        }
                        else
                        {
                            return NotFound($"Pedido con ID {id} no encontrado");
                        }
                    }

                    // Get related images
                    var imagesCommand = new NpgsqlCommand("SELECT * FROM imagenes WHERE id_pedido = @id", connection);
                    imagesCommand.Parameters.AddWithValue("@id", id);

                    var images = new List<Dictionary<string, object>>();
                    using (var imagesReader = await imagesCommand.ExecuteReaderAsync())
                    {
                        while (await imagesReader.ReadAsync())
                        {
                            var image = new Dictionary<string, object>
                            {
                                { "id_imagen", imagesReader["id_imagen"] },
                                { "id_pedido", imagesReader["id_pedido"] },
                                { "nombre_archivo", imagesReader["nombre_archivo"] },
                                { "ruta_archivo", imagesReader["ruta_archivo"] },
                                { "tipo_archivo", imagesReader["tipo_archivo"] },
                                { "tamaño_kb", imagesReader["tamaño_kb"] },
                                { "fecha_carga", imagesReader["fecha_carga"] }
                            };
                            images.Add(image);
                        }
                    }

                    var response = new
                    {
                        Pedido = pedido,
                        Imagenes = images
                    };

                    return Ok(response);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreatePedido([FromBody] PedidoRequest pedido)
        {
            string username = "";
            Int32 idusuario = -1; // Inicializamos con un valor por defecto

            try
            {
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    connection2.Open();

                    // Paso 5.2: Crear comando para buscar al usuario por username
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        // Paso 5.3: Agregar parámetros al comando
                        command.Parameters.AddWithValue("@username", pedido.IdUsuarioCreacion);

                        // Paso 5.4: Ejecutar la consulta y leer los resultados
                        using (var reader = command.ExecuteReader())
                        {
                            // Paso 5.5: Verificar si se encontró el usuario
                            if (reader.Read())
                            {
                                // Paso 5.6: Obtener datos del usuario
                                username = reader.GetString(0);
                            }
                            else
                            {
                                // Si no se encuentra el usuario, devolvemos un error
                                return BadRequest($"No se encontró el usuario con ID: {pedido.IdUsuarioCreacion}");
                            }
                        }
                    }
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    connection.Open();

                    // Paso 5.2: Crear comando para buscar al usuario por username
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Paso 5.3: Agregar parámetros al comando
                        command.Parameters.AddWithValue("@username", username);

                        // Paso 5.4: Ejecutar la consulta y leer los resultados
                        using (var reader = command.ExecuteReader())
                        {
                            // Paso 5.5: Verificar si se encontró el usuario
                            if (reader.Read())
                            {
                                // Paso 5.6: Obtener datos del usuario
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                // Si no se encuentra el usuario, devolvemos un error
                                return BadRequest($"No se encontró el ID para el usuario: {username}");
                            }
                        }
                    }
                }

                // Verificamos que idusuario tenga un valor válido antes de continuar
                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener un ID de usuario válido");
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var insertSql = @"
                INSERT INTO pedidos (
                    codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                    id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                ) VALUES (
                    @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                    @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
                ) RETURNING id_pedido;
            ";

                    using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                    {
                        insertCommand.Parameters.AddWithValue("@codigo", pedido.Codigo);
                        insertCommand.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                        insertCommand.Parameters.AddWithValue("@observaciones",
                            string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                        insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                        insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario); // Al crear es el mismo
                        insertCommand.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                        insertCommand.Parameters.AddWithValue("@modelo",
                            string.IsNullOrEmpty(pedido.Modelo) ? DBNull.Value : (object)pedido.Modelo);
                        insertCommand.Parameters.AddWithValue("@cliente",
                            string.IsNullOrEmpty(pedido.Cliente) ? DBNull.Value : (object)pedido.Cliente);
                        insertCommand.Parameters.AddWithValue("@ot",
                            string.IsNullOrEmpty(pedido.Ot) ? DBNull.Value : (object)pedido.Ot);
                        insertCommand.Parameters.AddWithValue("@tipo", "pedido");

                        var pedidoId = await insertCommand.ExecuteScalarAsync();
                        int id = Convert.ToInt32(pedidoId);

                        // Procesar imágenes base64 si se proporcionan
                        /*   if (pedido.ImagenesBase64 != null && pedido.ImagenesBase64.Count > 0)
                           {
                               for (int i = 0; i < pedido.ImagenesBase64.Count; i++)
                               {
                                 // await SaveBase64ImageToPedido(pedido.ImagenesBase64[i], id, connection);
                               }
                           }*/

                        return CreatedAtAction(nameof(GetPedidoById), new { id }, new
                        {
                            id_pedido = id,
                            message = "Pedido creado exitosamente"
                        });
                        // return Ok ();
                    }
                }
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                return Conflict("Ya existe un pedido con ese código.");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear pedido: {ex.Message}");
            }
        }

        [HttpPost("suge")]
        public async Task<IActionResult> CreateSugerido([FromBody] PedidoRequest pedido)
        {
            // Validar entrada
            if (pedido == null)
            {
                return BadRequest("El pedido no puede ser nulo.");
            }

            if (string.IsNullOrEmpty(pedido.Codigo) || string.IsNullOrEmpty(pedido.Descripcion))
            {
                return BadRequest("Código y descripción son campos obligatorios.");
            }

            string username = "";
            Int32 idusuario = -1; // Inicializamos con un valor por defecto

            try
            {
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    connection2.Open();

                    // Paso 5.2: Crear comando para buscar al usuario por username
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        // Paso 5.3: Agregar parámetros al comando
                        command.Parameters.AddWithValue("@username", pedido.IdUsuarioCreacion);

                        // Paso 5.4: Ejecutar la consulta y leer los resultados
                        using (var reader = command.ExecuteReader())
                        {
                            // Paso 5.5: Verificar si se encontró el usuario
                            if (reader.Read())
                            {
                                // Paso 5.6: Obtener datos del usuario
                                username = reader.GetString(0);
                            }
                            else
                            {
                                // Si no se encuentra el usuario, devolvemos un error
                                return BadRequest($"No se encontró el usuario con ID: {pedido.IdUsuarioCreacion}");
                            }
                        }
                    }
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    connection.Open();

                    // Paso 5.2: Crear comando para buscar al usuario por username
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Paso 5.3: Agregar parámetros al comando
                        command.Parameters.AddWithValue("@username", username);

                        // Paso 5.4: Ejecutar la consulta y leer los resultados
                        using (var reader = command.ExecuteReader())
                        {
                            // Paso 5.5: Verificar si se encontró el usuario
                            if (reader.Read())
                            {
                                // Paso 5.6: Obtener datos del usuario
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                // Si no se encuentra el usuario, devolvemos un error
                                return BadRequest($"No se encontró el ID para el usuario: {username}");
                            }
                        }
                    }
                }

                // Verificamos que idusuario tenga un valor válido antes de continuar
                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener un ID de usuario válido");
                }

                bool codigoExiste = false;
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM sugeridos WHERE codigo = @codigo AND EXTRACT(MONTH FROM fecha_creacion) = EXTRACT(MONTH FROM CURRENT_DATE) AND EXTRACT(YEAR FROM fecha_creacion) = EXTRACT(YEAR FROM CURRENT_DATE)",
    connection);
                    checkCmd.Parameters.AddWithValue("@codigo", pedido.Codigo);

                    int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                    codigoExiste = count > 0;
                }

                if (codigoExiste)
                {
                    var message = "Sugerido ya existe";
                    return BadRequest(new { Error = $"Error al crear sugerido: {message}", message = message });
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var insertSql = @"
        INSERT INTO sugeridos (
            codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
            id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
        ) VALUES (
            @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
            @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
        ) RETURNING id_sugerido;
    ";

                    using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                    {
                        insertCommand.Parameters.AddWithValue("@codigo", pedido.Codigo);
                        insertCommand.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                        insertCommand.Parameters.AddWithValue("@observaciones",
                            string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                        insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                        insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario); // Al crear es el mismo
                        insertCommand.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                        insertCommand.Parameters.AddWithValue("@modelo", pedido.Modelo);
                        insertCommand.Parameters.AddWithValue("@cliente", pedido.Cliente);
                        insertCommand.Parameters.AddWithValue("@ot", pedido.Ot);
                        insertCommand.Parameters.AddWithValue("@tipo", "sugerido");

                        var sugeridoId = await insertCommand.ExecuteScalarAsync();
                        int id = Convert.ToInt32(sugeridoId);



                        return CreatedAtAction(nameof(GetPedidoById), new { id }, new
                        {
                            id_sugerido = id,
                            message = "Sugerido creado exitosamente"
                        });
                    }
                }
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                return Conflict("Ya existe un sugerido con ese código.");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear sugerido: {ex.Message}");
            }
        }


        [HttpPut("{id}")]
        public async Task<IActionResult> UpdatePedido(int id, [FromBody] Pedido1 pedido)
        {
            try
            {
                // First update the pedido
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var sql = @"UPDATE sugeridos 
                       SET codigo = @codigo, 
                           descripcion = @descripcion, 
                           observaciones = @observaciones, 
                           cantidad = @cantidad,
                           modelo = @modelo, 
                           cliente = @cliente, 
                           ot = @ot, 
                           estado = @estado,
                           fecha_modificacion = CURRENT_TIMESTAMP
                       WHERE id_sugerido = @id";
                    var command = new NpgsqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    command.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                    command.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                    command.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                    command.Parameters.AddWithValue("@modelo", pedido.Modelo);
                    command.Parameters.AddWithValue("@cliente", pedido.Cliente);
                    command.Parameters.AddWithValue("@ot", pedido.Ot);
                    command.Parameters.AddWithValue("@estado", pedido.Estado);
                    // command.Parameters.AddWithValue("@id_usuario_modificacion", pedido.IdUsuarioModificacion);
                    command.Parameters.AddWithValue("@id", id);
                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected == 0)
                    {
                        return NotFound($"Pedido con ID {id} no encontrado");
                    }
                }

                // Then get the updated pedido with a new connection
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var sql = "SELECT * FROM sugeridos WHERE id_sugerido = @id";
                    var command = new NpgsqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var updatedPedido = new Pedido1
                            {
                                id_pedido = reader.GetInt32(reader.GetOrdinal("id_sugerido")),
                                Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                                Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                                Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                                Cantidad = reader.GetInt32(reader.GetOrdinal("cantidad")),
                                Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                                Cliente = reader.GetString(reader.GetOrdinal("cliente")),
                                Ot = reader.GetString(reader.GetOrdinal("ot")),
                                Estado = reader.GetString(reader.GetOrdinal("estado")),
                                // Add other properties as needed
                            };

                            return Ok(updatedPedido);
                        }
                        else
                        {
                            return NotFound($"Sugerido con ID {id} no encontrado");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar sugerido: {ex.Message}");
            }
        }

        [HttpGet("taller")]
        public async Task<IActionResult> GetAllPedidostaller(string agencia)
        {

            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'PENDIENTE' and p.tipo= 'pedido' and u.tipo='bodega' and u.agencia=@agencia
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido desc", connection);

                    command.Parameters.AddWithValue("@agencia", agencia);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("tallerpro")]
        public async Task<IActionResult> GetAllPedidostallerPro(string agencia)
        {

            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'PROCESO' and p.tipo= 'pedido' and u.tipo='bodega' and u.agencia=@agencia
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido desc", connection);

                    command.Parameters.AddWithValue("@agencia", agencia);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("tallerasig")]
        public async Task<IActionResult> GetAllPedidostallerAsig(string agencia)
        {

            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ASIGNADO' and p.tipo= 'pedido' and u.tipo='bodega' and u.agencia=@agencia
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido desc", connection);

                    command.Parameters.AddWithValue("@agencia", agencia);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("tallerfin")]
        public async Task<IActionResult> GetAllPedidostallerRev(string agencia)
        {

            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'REVISADO' and p.tipo= 'pedido' and u.tipo='bodega' and u.agencia=@agencia
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido desc", connection);

                    command.Parameters.AddWithValue("@agencia", agencia);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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

        [HttpGet("tallererror")]
        public async Task<IActionResult> GetAllPedidostallerError(string agencia)
        {

            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Modified query to join with the images table
                    // Assuming there's a table called 'pedido_imagenes' related to pedidos
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM pedidos p
                        LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        WHERE p.estado = 'ERRONEO' and p.tipo= 'pedido' and u.tipo='bodega' and u.agencia=@agencia
                        GROUP BY p.id_pedido, u.nombre, u.apellido
                        ORDER BY p.id_pedido desc", connection);

                    command.Parameters.AddWithValue("@agencia", agencia);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "observaciones", reader["observaciones"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                        { "nombre", reader["nombre_usuario"] },
                        { "apellido", reader["apellido_usuario"] },
                        { "imagenes", reader["imagenes"] }  // This will contain an array of image URLs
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


        [HttpPost("images/upload")]
        public async Task<int> SaveBase64ImageToPedido(string base64Image, int pedidoId, NpgsqlConnection connection)
        {
            // Crear carpeta si no existe
            if (!Directory.Exists(_uploadPath))
                Directory.CreateDirectory(_uploadPath);

            // Quitar encabezado si existe (data:image/png;base64,...)
            string base64Data = base64Image;
            string contentType = "image/jpeg"; // valor por defecto

            if (base64Image.Contains(","))
            {
                var parts = base64Image.Split(',');
                base64Data = parts[1];

                var header = parts[0]; // e.g. data:image/png;base64
                if (header.Contains("image/png")) contentType = "image/png";
                else if (header.Contains("image/jpeg")) contentType = "image/jpeg";
                else if (header.Contains("image/jpg")) contentType = "image/jpg";
                else if (header.Contains("image/webp")) contentType = "image/webp";
            }

            byte[] imageBytes = Convert.FromBase64String(base64Data);

            string fileExtension = contentType switch
            {
                "image/png" => ".png",
                "image/jpeg" => ".jpeg",
                "image/jpg" => ".jpg",
                "image/webp" => ".webp",
                _ => ".jpg"
            };

            string fileName = Guid.NewGuid().ToString() + fileExtension;
            string filePath = Path.Combine(_uploadPath, fileName);


            await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);
            long fileSizeKb = imageBytes.Length / 1024;

            var sql = @"
        INSERT INTO imagenes (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
        VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP) 
        RETURNING id_imagen;
    ";

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id_pedido", pedidoId);
            command.Parameters.AddWithValue("@nombre_archivo", fileName);
            command.Parameters.AddWithValue("@ruta_archivo", filePath);
            command.Parameters.AddWithValue("@tipo_archivo", contentType);
            command.Parameters.AddWithValue("@tamaño_kb", fileSizeKb);

            var imageId = await command.ExecuteScalarAsync();
            return Convert.ToInt32(imageId);
        }


        /*
                [HttpPost("upload-excel")]
                public async Task<IActionResult> UploadExcel(IFormFile excelFile)
                {
                    if (excelFile == null || excelFile.Length <= 0)
                    {
                        return BadRequest("No se ha proporcionado ningún archivo");
                    }

                    if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                    {
                        return BadRequest("Solo se permiten archivos Excel (.xlsx)");
                    }

                    var resultado = new ResultadoCarga();

                    try
                    {
                        // Aquí iría la implementación completa del procesamiento del Excel
                        // Similar a lo que tienes en Pedidos1Controller pero adaptado a tu estructura de datos

                        // Por brevedad, se devuelve un mock result
                        return Ok(new { message = "Funcionalidad de Excel por implementar" });
                    }
                    catch (Exception ex)
                    {
                        return BadRequest($"Error al procesar el archivo Excel: {ex.Message}");
                    }
                }



                [HttpGet("images/{id}")]
                public async Task<IActionResult> GetImageById(int id)
                {
                    try
                    {
                        using (var connection = new NpgsqlConnection(_connectionString))
                        {
                            await connection.OpenAsync();

                            var command = new NpgsqlCommand("SELECT * FROM imagenes WHERE id_imagen = @id", connection);
                            command.Parameters.AddWithValue("@id", id);

                            using (var reader = await command.ExecuteReaderAsync())
                            {
                                if (await reader.ReadAsync())
                                {
                                    var imagen = new Dictionary<string, object>
                                    {
                                        { "id_imagen", reader["id_imagen"] },
                                        { "id_pedido", reader["id_pedido"] },
                                        { "nombre_archivo", reader["nombre_archivo"] },
                                        { "ruta_archivo", reader["ruta_archivo"] },
                                        { "tipo_archivo", reader["tipo_archivo"] },
                                        { "tamaño_kb", reader["tamaño_kb"] },
                                        { "fecha_carga", reader["fecha_carga"] }
                                    };
                                    return Ok(imagen);
                                }
                                else
                                {
                                    return NotFound($"Imagen con ID {id} no encontrada");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        return BadRequest($"Error: {ex.Message}");
                    }
                }

                [HttpGet("images/pedido/{pedidoId}")]
                public async Task<IActionResult> GetImagesByPedidoId(int pedidoId)
                {
                    List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

                    try
                    {
                        using (var connection = new NpgsqlConnection(_connectionString))
                        {
                            await connection.OpenAsync();

                            var command = new NpgsqlCommand("SELECT * FROM imagenes WHERE id_pedido = @pedidoId ORDER BY id_imagen", connection);
                            command.Parameters.AddWithValue("@pedidoId", pedidoId);

                            using (var reader = await command.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    var row = new Dictionary<string, object>
                                    {
                                        { "id_imagen", reader["id_imagen"] },
                                        { "id_pedido", reader["id_pedido"] },
                                        { "nombre_archivo", reader["nombre_archivo"] },
                                        { "ruta_archivo", reader["ruta_archivo"] },
                                        { "tipo_archivo", reader["tipo_archivo"] },
                                        { "tamaño_kb", reader["tamaño_kb"] },
                                        { "fecha_carga", reader["fecha_carga"] }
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
        */
        [HttpPost("images/subir/{pedidoId}")]
        public async Task<IActionResult> UploadImages(List<IFormFile> files, int pedidoId)
        {
            try
            {
                if (files == null || !files.Any() || files.All(f => f.Length == 0))
                    return BadRequest("No se han proporcionado archivos");

                // Ensure upload directory exists
                if (!Directory.Exists(_uploadPath))
                    Directory.CreateDirectory(_uploadPath);

                var uploadedFiles = new List<string>();

                // Process each file
                foreach (var file in files)
                {
                    // Generate unique file name
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_uploadPath, fileName);

                    // Save file to disk
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    // Get MIME type
                    var contentType = file.ContentType;
                    long fileSizeKb = file.Length / 1024;

                    // Save metadata to DB
                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();
                        var sql = @"INSERT INTO imagenes (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                    VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP)";
                        using (var command = new NpgsqlCommand(sql, connection))
                        {
                            command.Parameters.AddWithValue("id_pedido", pedidoId);
                            command.Parameters.AddWithValue("nombre_archivo", fileName);
                            command.Parameters.AddWithValue("ruta_archivo", filePath);
                            command.Parameters.AddWithValue("tipo_archivo", contentType);
                            command.Parameters.AddWithValue("tamaño_kb", fileSizeKb);
                            await command.ExecuteNonQueryAsync();
                        }
                    }

                    uploadedFiles.Add(fileName);
                }

                return Ok(new { message = $"Archivos subidos correctamente ({uploadedFiles.Count})", fileNames = uploadedFiles });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        [HttpPost("images/suge/{pedidoId}")]
        public async Task<IActionResult> UploadImagessuge(List<IFormFile> files, int pedidoId)
        {
            try
            {
                if (files == null || !files.Any() || files.All(f => f.Length == 0))
                    return BadRequest("No se han proporcionado archivos");

                // Ensure upload directory exists
                if (!Directory.Exists(_uploadPath))
                    Directory.CreateDirectory(_uploadPath);

                var uploadedFiles = new List<string>();

                // Process each file
                foreach (var file in files)
                {
                    // Generate unique file name
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_uploadPath, fileName);

                    // Save file to disk
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    // Get MIME type
                    var contentType = file.ContentType;
                    long fileSizeKb = file.Length / 1024;

                    // Save metadata to DB
                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();
                        var sql = @"INSERT INTO imagensuge (id_sugerido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                    VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP)";
                        using (var command = new NpgsqlCommand(sql, connection))
                        {
                            command.Parameters.AddWithValue("id_pedido", pedidoId);
                            command.Parameters.AddWithValue("nombre_archivo", fileName);
                            command.Parameters.AddWithValue("ruta_archivo", filePath);
                            command.Parameters.AddWithValue("tipo_archivo", contentType);
                            command.Parameters.AddWithValue("tamaño_kb", fileSizeKb);
                            await command.ExecuteNonQueryAsync();
                        }
                    }

                    uploadedFiles.Add(fileName);
                }

                return Ok(new { message = $"Archivos subidos correctamente ({uploadedFiles.Count})", fileNames = uploadedFiles });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }



        [HttpPost]
        [Route("upload-excel")]
        public async Task<IActionResult> UploadExcel(IFormFile excelFile, [FromForm] int idUsuario)
        {
            if (excelFile == null || excelFile.Length <= 0)
            {
                return BadRequest("No se ha proporcionado ningún archivo");
            }

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");
            }

            // Resultados del procesamiento
            var processingDetails = new List<object>();
            int successCount = 0;
            int failedCount = 0;

            string username = "";
            Int32 idusuario = -1;

            try
            {
                // Configurar la licencia de EPPlus
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                // Obtener el nombre de usuario desde la tabla de usuarios en importaciones
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        command.Parameters.AddWithValue("@username", idUsuario);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                username = reader.GetString(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontró el usuario con ID: {idUsuario}");
                            }
                        }
                    }
                }

                // Obtener el ID de usuario en la base de datos de pedidos
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontraron datos completos para el usuario con ID: {idUsuario}");

                            }
                        }
                    }
                }

                // Verificar que hemos obtenido un ID de usuario válido
                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener o crear un ID de usuario válido");
                }

                // Procesar el archivo Excel
                using (var package = new ExcelPackage(excelFile.OpenReadStream()))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                    // Validar que el archivo tenga contenido
                    if (worksheet == null || worksheet.Dimension == null)
                    {
                        return BadRequest("El archivo Excel está vacío o tiene un formato incorrecto");
                    }

                    int rowCount = worksheet.Dimension.Rows;

                    if (rowCount <= 1) // Solo encabezados o vacío
                    {
                        return BadRequest("El archivo Excel no contiene datos para importar");
                    }

                    // Verificar encabezados (fila 1)
                    if (!ValidateHeaders(worksheet))
                    {
                        return BadRequest("El archivo no contiene las columnas requeridas: Codigo, Descripcion, Cantidad");
                    }

                    // Obtener índices de columnas
                    int idxCodigo = GetColumnIndex(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex(worksheet, "Cantidad");
                    int idxModelo = GetColumnIndex(worksheet, "Modelo");
                    int idxCliente = GetColumnIndex(worksheet, "Cliente");
                    int idxOT = GetColumnIndex(worksheet, "OT");
                    int idxObservaciones = GetColumnIndex(worksheet, "Observaciones");
                    int idxTipo = GetColumnIndex(worksheet, "Tipo");

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();

                        // Comenzar una transacción para asegurar la consistencia
                        using (var transaction = connection.BeginTransaction())
                        {
                            try
                            {
                                // Procesar cada fila comenzando desde la fila 2 (la primera fila es encabezado)
                                for (int row = 2; row <= rowCount; row++)
                                {
                                    try
                                    {
                                        // Extraer valores de celdas, asegurándose de que no sean nulos
                                        string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                        string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                        string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";

                                        // Verificar si la fila está vacía (ninguna de las celdas obligatorias tiene contenido)
                                        if (string.IsNullOrWhiteSpace(codigo) && string.IsNullOrWhiteSpace(descripcion) &&
                                            (string.IsNullOrWhiteSpace(cantidadStr) || cantidadStr == "0"))
                                        {
                                            // Saltamos las filas vacías sin contarlas como error
                                            continue;
                                        }

                                        // Validar campos obligatorios
                                        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion))
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Falta código o descripción"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Convertir cantidad a entero
                                        if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0)
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Cantidad debe ser un número positivo"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Obtener campos opcionales
                                        string modelo = idxModelo > 0 ? worksheet.Cells[row, idxModelo].Value?.ToString().Trim() ?? "" : "";
                                        string cliente = idxCliente > 0 ? worksheet.Cells[row, idxCliente].Value?.ToString().Trim() ?? "" : "";
                                        string ot = idxOT > 0 ? worksheet.Cells[row, idxOT].Value?.ToString().Trim() ?? "" : "";
                                        string observaciones = idxObservaciones > 0 ? worksheet.Cells[row, idxObservaciones].Value?.ToString().Trim() ?? "" : "";
                                        string tipo = idxTipo > 0 ? worksheet.Cells[row, idxTipo].Value?.ToString().Trim().ToUpper() ?? "pedido" : "pedido";

                                        // Verificar si el código ya existe
                                        bool codigoExiste = false;
                                        using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM pedidos WHERE codigo = @codigo", connection))
                                        {
                                            checkCmd.Parameters.AddWithValue("@codigo", codigo);
                                            checkCmd.Transaction = transaction;
                                            int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                                            codigoExiste = count > 0;
                                        }

                                        if (codigoExiste)
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Código duplicado"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Insertar en base de datos
                                        var insertSql = @"
                                            INSERT INTO pedidos (
                                                codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                                                id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                                            ) VALUES (
                                                @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                                                @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
                                            ) RETURNING id_pedido;";

                                        using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                                        {
                                            insertCommand.Transaction = transaction;
                                            insertCommand.Parameters.AddWithValue("@codigo", codigo);
                                            insertCommand.Parameters.AddWithValue("@descripcion", descripcion);
                                            insertCommand.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(observaciones) ? DBNull.Value : (object)observaciones);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario);
                                            insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                            insertCommand.Parameters.AddWithValue("@modelo", string.IsNullOrEmpty(modelo) ? DBNull.Value : (object)modelo);
                                            insertCommand.Parameters.AddWithValue("@cliente", string.IsNullOrEmpty(cliente) ? DBNull.Value : (object)cliente);
                                            insertCommand.Parameters.AddWithValue("@ot", string.IsNullOrEmpty(ot) ? DBNull.Value : (object)ot);
                                            insertCommand.Parameters.AddWithValue("@tipo", "pedido");

                                            var pedidoId = await insertCommand.ExecuteScalarAsync();

                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "success",
                                                id = Convert.ToInt32(pedidoId)
                                            });
                                            successCount++;
                                        }
                                    }
                                    catch (PostgresException ex) when (ex.SqlState == "23505")
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            status = "error",
                                            message = "Código duplicado"
                                        });
                                        failedCount++;
                                    }
                                    catch (Exception ex)
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            status = "error",
                                            message = ex.Message
                                        });
                                        failedCount++;
                                    }
                                }

                                // Si llegamos aquí sin excepciones, confirmamos la transacción
                                transaction.Commit();
                            }
                            catch (Exception)
                            {
                                // Si hay algún error en el procesamiento, revertimos la transacción
                                transaction.Rollback();
                                throw;
                            }
                        }
                    }
                }

                var resultado = new
                {
                    success = successCount,
                    failed = failedCount,
                    total = successCount + failedCount,
                    details = processingDetails
                };

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al procesar el archivo Excel: {ex.Message}");
            }
        }

        [HttpPost]
        [Route("upload-excel1")]
        public async Task<IActionResult> UploadExcel1(IFormFile excelFile, [FromForm] int idUsuario)
        {
            if (excelFile == null || excelFile.Length <= 0)
                return BadRequest("No se ha proporcionado ningún archivo");

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");

            var processingDetails = new List<object>();
            int successCount = 0;
            int failedCount = 0;
            string username = "";
            int idusuarioBD = -1;

            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                // 1. Obtener Username (Base de datos 2)
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @id";
                    using var cmd = new NpgsqlCommand(sql, connection2);
                    cmd.Parameters.AddWithValue("@id", idUsuario);
                    username = (string)await cmd.ExecuteScalarAsync();
                    if (string.IsNullOrEmpty(username)) return BadRequest("Usuario no encontrado.");
                }

                // 2. Obtener ID real del usuario (Base de datos Pedidos)
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using var cmd = new NpgsqlCommand(sql, connection);
                    cmd.Parameters.AddWithValue("@username", username);
                    var result = await cmd.ExecuteScalarAsync();
                    if (result == null) return BadRequest("Datos de usuario incompletos en pedidos.");
                    idusuarioBD = Convert.ToInt32(result);
                }

                // 3. Procesar Excel
                using (var package = new ExcelPackage(excelFile.OpenReadStream()))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                    if (worksheet == null || worksheet.Dimension == null)
                        return BadRequest("Excel vacío.");

                    int rowCount = worksheet.Dimension.Rows;
                    int idxCodigo = GetColumnIndex(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex(worksheet, "Cantidad");
                    int idxImagen = GetColumnIndex(worksheet, "Imagen");
                    // ... otros índices ...

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();

                        for (int row = 2; row <= rowCount; row++)
                        {
                            // Iniciar transacción por cada pedido (estilo Liquidación para seguridad)
                            using var transaction = await connection.BeginTransactionAsync();
                            try
                            {
                                string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                if (string.IsNullOrEmpty(codigo)) continue;

                                // INSERT PEDIDO
                                var insertSql = @"INSERT INTO pedidos (codigo, descripcion, cantidad, id_usuario_creacion, estado, fecha_creacion) 
                                        VALUES (@c, @d, @cant, @user, 'PENDIENTE', NOW()) RETURNING id_pedido";

                                int pedidoId;
                                using (var cmd = new NpgsqlCommand(insertSql, connection, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@c", codigo);
                                    cmd.Parameters.AddWithValue("@d", descripcion);
                                    cmd.Parameters.AddWithValue("@cant", Convert.ToInt32(worksheet.Cells[row, idxCantidad].Value ?? 0));
                                    cmd.Parameters.AddWithValue("@user", idusuarioBD);
                                    pedidoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                                }

                                // NUEVA LÓGICA DE IMAGEN (MEJORADA)
                                if (idxImagen > 0)
                                {
                                    // Buscamos la imagen en el dibujo del Excel
                                    var picture = worksheet.Drawings.FirstOrDefault(d =>
                                        d is ExcelPicture pic &&
                                        pic.From.Row == row - 1 && pic.From.Column == idxImagen - 1) as ExcelPicture;

                                    if (picture != null)
                                    {
                                        // 1. Guardar físico usando la nueva función asíncrona
                                        var (fileName, rutaBD) = await GuardarImagenFisicaAsync(picture.Image.ImageBytes, $"{codigo}.jpg");

                                        // 2. Guardar en tabla imagenes
                                        string sqlImg = @"INSERT INTO imagenes (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                                                 VALUES (@id, @nom, @ruta, @tipo, @size, NOW())";

                                        using (var cmdImg = new NpgsqlCommand(sqlImg, connection, transaction))
                                        {
                                            cmdImg.Parameters.AddWithValue("@id", pedidoId);
                                            cmdImg.Parameters.AddWithValue("@nom", fileName);
                                            cmdImg.Parameters.AddWithValue("@ruta", rutaBD);
                                            cmdImg.Parameters.AddWithValue("@tipo", "image/jpeg");
                                            cmdImg.Parameters.AddWithValue("@size", picture.Image.ImageBytes.Length / 1024);
                                            await cmdImg.ExecuteNonQueryAsync();
                                        }
                                    }
                                }

                                await transaction.CommitAsync();
                                successCount++;
                                processingDetails.Add(new { row, codigo, status = "success", id = pedidoId });
                            }
                            catch (Exception ex)
                            {
                                await transaction.RollbackAsync();
                                failedCount++;
                                processingDetails.Add(new { row, status = "error", message = ex.Message });
                            }
                        }
                    }
                }

                return Ok(new { success = successCount, failed = failedCount, details = processingDetails });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error crítico: {ex.Message}");
            }
        }

        private async Task<(string fileName, string rutaBD)> GuardarImagenFisicaAsync(byte[] imageBytes, string originalFileName)
        {
            // Ruta directa en la raíz del proyecto: /pedidos/images
            string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "pedidos", "images");

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            // Generar nombre único con GUID para evitar que archivos con el mismo nombre choquen
            string extension = Path.GetExtension(originalFileName) ?? ".jpg";
            string uniqueName = $"{Guid.NewGuid()}{extension}";
            string fullPath = Path.Combine(folderPath, uniqueName);

            // Guardado asíncrono de los bytes extraídos del Excel
            await System.IO.File.WriteAllBytesAsync(fullPath, imageBytes);

            return (uniqueName, uniqueName);
        }

        [HttpPost]
        [Route("upload-excel12")]
        public async Task<IActionResult> UploadExcel12(IFormFile excelFile, [FromForm] int idUsuario)
        {
            if (excelFile == null || excelFile.Length <= 0)
            {
                return BadRequest("No se ha proporcionado ningún archivo");
            }

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");
            }

            // Resultados del procesamiento
            var processingDetails = new List<object>();
            int successCount = 0;
            int failedCount = 0;

            string username = "";
            Int32 idusuario = -1;

            try
            {
                // Configurar la licencia de EPPlus
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                // Obtener el nombre de usuario desde la tabla de usuarios en importaciones
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        command.Parameters.AddWithValue("@username", idUsuario);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                username = reader.GetString(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontró el usuario con ID: {idUsuario}");
                            }
                        }
                    }
                }

                // Obtener el ID de usuario en la base de datos de pedidos
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontraron datos completos para el usuario con ID: {idUsuario}");
                            }
                        }
                    }
                }

                // Verificar que hemos obtenido un ID de usuario válido
                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener o crear un ID de usuario válido");
                }

                // Procesar el archivo Excel
                using (var package = new ExcelPackage(excelFile.OpenReadStream()))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                    // Validar que el archivo tenga contenido
                    if (worksheet == null || worksheet.Dimension == null)
                    {
                        return BadRequest("El archivo Excel está vacío o tiene un formato incorrecto");
                    }

                    int rowCount = worksheet.Dimension.Rows;

                    if (rowCount <= 1) // Solo encabezados o vacío
                    {
                        return BadRequest("El archivo Excel no contiene datos para importar");
                    }

                    // Verificar encabezados (fila 1)
                    if (!ValidateHeaders(worksheet))
                    {
                        return BadRequest("El archivo no contiene las columnas requeridas: Codigo, Descripcion, Cantidad");
                    }

                    // Obtener índices de columnas
                    int idxCodigo = GetColumnIndex(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex(worksheet, "Cantidad");
                    int idxModelo = GetColumnIndex(worksheet, "Modelo");
                    int idxCliente = GetColumnIndex(worksheet, "Cliente");
                    int idxOT = GetColumnIndex(worksheet, "OT");
                    int idxObservaciones = GetColumnIndex(worksheet, "Observaciones");
                    int idxTipo = GetColumnIndex(worksheet, "Tipo");
                    int idxImagen = GetColumnIndex(worksheet, "Imagen"); // Nueva columna para imagen

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();

                        // Comenzar una transacción para asegurar la consistencia
                        using (var transaction = connection.BeginTransaction())
                        {
                            try
                            {
                                // Procesar cada fila comenzando desde la fila 2 (la primera fila es encabezado)
                                for (int row = 2; row <= rowCount; row++)
                                {
                                    try
                                    {
                                        // Extraer valores de celdas, asegurándose de que no sean nulos
                                        string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                        string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                        string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";

                                        // Verificar si la fila está vacía (ninguna de las celdas obligatorias tiene contenido)
                                        if (string.IsNullOrWhiteSpace(codigo) && string.IsNullOrWhiteSpace(descripcion) &&
                                            (string.IsNullOrWhiteSpace(cantidadStr) || cantidadStr == "0"))
                                        {
                                            // Saltamos las filas vacías sin contarlas como error
                                            continue;
                                        }

                                        // Validar campos obligatorios
                                        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion))
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Falta código o descripción"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Convertir cantidad a entero
                                        if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0)
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Cantidad debe ser un número positivo"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Obtener campos opcionales
                                        string modelo = idxModelo > 0 ? worksheet.Cells[row, idxModelo].Value?.ToString().Trim() ?? "" : "";
                                        string cliente = idxCliente > 0 ? worksheet.Cells[row, idxCliente].Value?.ToString().Trim() ?? "" : "";
                                        string ot = idxOT > 0 ? worksheet.Cells[row, idxOT].Value?.ToString().Trim() ?? "" : "";
                                        string observaciones = idxObservaciones > 0 ? worksheet.Cells[row, idxObservaciones].Value?.ToString().Trim() ?? "" : "";
                                        string tipo = idxTipo > 0 ? worksheet.Cells[row, idxTipo].Value?.ToString().Trim().ToLower() ?? "pedido" : "pedido";

                                        // Verificar si el código ya existe
                                        /* bool codigoExiste = false;
                                         using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM pedidos WHERE codigo = @codigo", connection))
                                         {
                                             checkCmd.Parameters.AddWithValue("@codigo", codigo);
                                             checkCmd.Transaction = transaction;
                                             int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                                             codigoExiste = count > 0;
                                         }

                                         if (codigoExiste)
                                         {
                                             processingDetails.Add(new
                                             {
                                                 row,
                                                 codigo,
                                                 descripcion,
                                                 status = "error",
                                                 message = "Código duplicado"
                                             });
                                             failedCount++;
                                             continue;
                                         }*/

                                        // Insertar en base de datos
                                        var insertSql = @"
                                    INSERT INTO pedidos (
                                        codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                                        id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                                    ) VALUES (
                                        @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                                        @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
                                    ) RETURNING id_pedido;";

                                        int pedidoId;
                                        using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                                        {
                                            insertCommand.Transaction = transaction;
                                            insertCommand.Parameters.AddWithValue("@codigo", codigo);
                                            insertCommand.Parameters.AddWithValue("@descripcion", descripcion);
                                            insertCommand.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(observaciones) ? DBNull.Value : (object)observaciones);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario);
                                            insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                            insertCommand.Parameters.AddWithValue("@modelo", string.IsNullOrEmpty(modelo) ? DBNull.Value : (object)modelo);
                                            insertCommand.Parameters.AddWithValue("@cliente", string.IsNullOrEmpty(cliente) ? DBNull.Value : (object)cliente);
                                            insertCommand.Parameters.AddWithValue("@ot", string.IsNullOrEmpty(ot) ? DBNull.Value : (object)ot);
                                            insertCommand.Parameters.AddWithValue("@tipo", "pedido");

                                            pedidoId = Convert.ToInt32(await insertCommand.ExecuteScalarAsync());
                                        }

                                        // Procesar imagen si existe
                                        if (idxImagen > 0)
                                        {
                                            var imagenCell = worksheet.Cells[row, idxImagen];
                                            await ProcessImageFromExcel(worksheet, row, idxImagen, pedidoId, connection, transaction);
                                        }

                                        processingDetails.Add(new
                                        {
                                            row,
                                            codigo,
                                            descripcion,
                                            status = "success",
                                            id = pedidoId
                                        });
                                        successCount++;
                                    }
                                    catch (PostgresException ex) when (ex.SqlState == "23505")
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            status = "error",
                                            message = "Código duplicado"
                                        });
                                        failedCount++;
                                    }
                                    catch (Exception ex)
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            status = "error",
                                            message = ex.Message
                                        });
                                        failedCount++;
                                    }
                                }

                                // Si llegamos aquí sin excepciones, confirmamos la transacción
                                transaction.Commit();
                            }
                            catch (Exception)
                            {
                                // Si hay algún error en el procesamiento, revertimos la transacción
                                transaction.Rollback();
                                throw;
                            }
                        }
                    }
                }

                var resultado = new
                {
                    success = successCount,
                    failed = failedCount,
                    total = successCount + failedCount,
                    details = processingDetails
                };

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al procesar el archivo Excel: {ex.Message}");
            }
        }

        // Método para procesar imágenes desde Excel
        private async Task ProcessImageFromExcel(ExcelWorksheet worksheet, int row, int imageColumn, int pedidoId, NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            try
            {
                // Buscar imágenes en la celda específica
                var drawings = worksheet.Drawings.Where(d =>
                    d.From.Row >= row - 1 && d.From.Row <= row &&
                    d.From.Column >= imageColumn - 1 && d.From.Column <= imageColumn).ToList();

                foreach (var drawing in drawings)
                {
                    if (drawing is ExcelPicture picture)
                    {
                        // Extraer datos de la imagen
                        byte[] imageBytes = picture.Image.ImageBytes;
                        string mimeType = GetMimeTypeFromBytes(imageBytes);
                        string extension = GetExtensionFromMimeType(mimeType);

                        // Generar nombre único para la imagen (consistente con el endpoint)
                        string fileName = Guid.NewGuid().ToString() + extension;

                        // Calcular tamaño en KB
                        long fileSizeKb = imageBytes.Length / 1024;

                        // Guardar imagen en el sistema de archivos
                        string filePath = await SaveImageToFileSystem(imageBytes, fileName);

                        if (filePath != null) // Solo insertar si se guardó correctamente
                        {
                            // Insertar registro en la tabla imagenes (usando los mismos nombres de columna)
                            var insertImageSql = @"
                        INSERT INTO imagenes (
                            id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga
                        ) VALUES (
                            @id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP
                        )";

                            using (var imageCommand = new NpgsqlCommand(insertImageSql, connection))
                            {
                                imageCommand.Transaction = transaction;
                                imageCommand.Parameters.AddWithValue("id_pedido", pedidoId);
                                imageCommand.Parameters.AddWithValue("nombre_archivo", fileName);
                                imageCommand.Parameters.AddWithValue("ruta_archivo", filePath);
                                imageCommand.Parameters.AddWithValue("tipo_archivo", mimeType);
                                imageCommand.Parameters.AddWithValue("tamaño_kb", fileSizeKb);

                                await imageCommand.ExecuteNonQueryAsync();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error but don't fail the entire process
                Console.WriteLine($"Error processing image for pedido {pedidoId}: {ex.Message}");
            }
        }




        // Método para determinar el tipo MIME desde bytes de imagen
        private string GetMimeTypeFromBytes(byte[] bytes)
        {
            if (bytes.Length >= 8)
            {
                // PNG
                if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                    return "image/png";

                // JPEG
                if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                    return "image/jpeg";

                // GIF
                if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46)
                    return "image/gif";

                // BMP
                if (bytes[0] == 0x42 && bytes[1] == 0x4D)
                    return "image/bmp";

                // WEBP
                if (bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
                    bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
                    return "image/webp";
            }

            return "image/unknown";
        }

        // Método para obtener extensión desde tipo MIME
        private string GetExtensionFromMimeType(string mimeType)
        {
            return mimeType switch
            {
                "image/png" => ".png",
                "image/jpeg" => ".jpg",
                "image/gif" => ".gif",
                "image/bmp" => ".bmp",
                "image/webp" => ".webp",
                _ => ".img"
            };
        }

        // Método para guardar imagen en el sistema de archivos (usando la ruta específica)
        private async Task<string> SaveImageToFileSystem(byte[] imageBytes, string fileName)
        {
            try
            {
                // Usar la ruta específica para pedidos
                string uploadPath = "Pedidos/Images";

                // Crear directorio si no existe
                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                // Ruta completa del archivo
                string filePath = Path.Combine(uploadPath, fileName);

                // Guardar archivo usando FileStream (consistente con el endpoint)
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await stream.WriteAsync(imageBytes, 0, imageBytes.Length);
                }

                // Retornar la ruta completa (consistente con el endpoint)
                return filePath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving image to file system: {ex.Message}");
                return null;
            }
        }

        // Método para obtener el índice de columna (ya existente, pero lo incluyo para completitud)
        /*  private int GetColumnIndex(ExcelWorksheet worksheet, string columnName)
          {
              if (worksheet.Dimension == null) return -1;

              for (int col = 1; col <= worksheet.Dimension.Columns; col++)
              {
                  var cellValue = worksheet.Cells[1, col].Value?.ToString();
                  if (string.Equals(cellValue, columnName, StringComparison.OrdinalIgnoreCase))
                  {
                      return col;
                  }
              }
              return -1;
          }

          // Método para validar encabezados (ya existente)
          private bool ValidateHeaders(ExcelWorksheet worksheet)
          {
              var requiredColumns = new[] { "Codigo", "Descripcion", "Cantidad" };

              if (worksheet.Dimension == null) return false;

              var headerRow = 1;
              var headers = new List<string>();

              for (int col = 1; col <= worksheet.Dimension.Columns; col++)
              {
                  var cellValue = worksheet.Cells[headerRow, col].Value?.ToString();
                  if (!string.IsNullOrEmpty(cellValue))
                  {
                      headers.Add(cellValue);
                  }
              }

              return requiredColumns.All(required =>
                  headers.Any(header => string.Equals(header, required, StringComparison.OrdinalIgnoreCase)));
          }*/

        [HttpPost]
        [Route("suge-excel")]
        public async Task<IActionResult> UploadExcelSu(IFormFile excelFile, [FromForm] int idUsuario)
        {
            if (excelFile == null || excelFile.Length <= 0)
            {
                return BadRequest("No se ha proporcionado ningún archivo");
            }

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");
            }

            // Resultados del procesamiento
            var processingDetails = new List<object>();
            int successCount = 0;
            int failedCount = 0;

            string username = "";
            Int32 idusuario = -1;

            try
            {
                // Configurar la licencia de EPPlus
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                // Obtener el nombre de usuario desde la tabla de usuarios en importaciones
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        command.Parameters.AddWithValue("@username", idUsuario);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                username = reader.GetString(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontró el usuario con ID: {idUsuario}");
                            }
                        }
                    }
                }

                // Obtener el ID de usuario en la base de datos de pedidos
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontraron datos completos para el usuario con ID: {idUsuario}");

                            }
                        }
                    }
                }

                // Verificar que hemos obtenido un ID de usuario válido
                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener ID de usuario válido");
                }

                // Procesar el archivo Excel
                using (var package = new ExcelPackage(excelFile.OpenReadStream()))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                    // Validar que el archivo tenga contenido
                    if (worksheet == null || worksheet.Dimension == null)
                    {
                        return BadRequest("El archivo Excel está vacío o tiene un formato incorrecto");
                    }

                    int rowCount = worksheet.Dimension.Rows;

                    if (rowCount <= 1) // Solo encabezados o vacío
                    {
                        return BadRequest("El archivo Excel no contiene datos para importar");
                    }

                    // Verificar encabezados (fila 1)
                    if (!ValidateHeaders(worksheet))
                    {
                        return BadRequest("El archivo no contiene las columnas requeridas: Codigo, Descripcion, Cantidad");
                    }

                    // Obtener índices de columnas
                    int idxCodigo = GetColumnIndex(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex(worksheet, "Cantidad");
                    int idxModelo = GetColumnIndex(worksheet, "Modelo");
                    int idxCliente = GetColumnIndex(worksheet, "Cliente");
                    int idxOT = GetColumnIndex(worksheet, "OT");
                    int idxObservaciones = GetColumnIndex(worksheet, "Observaciones");
                    int idxTipo = GetColumnIndex(worksheet, "Tipo");

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();

                        // Comenzar una transacción para asegurar la consistencia
                        using (var transaction = connection.BeginTransaction())
                        {
                            try
                            {
                                // Procesar cada fila comenzando desde la fila 2 (la primera fila es encabezado)
                                for (int row = 2; row <= rowCount; row++)
                                {
                                    try
                                    {
                                        // Extraer valores de celdas, asegurándose de que no sean nulos
                                        string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                        string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                        string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";

                                        // Verificar si la fila está vacía (ninguna de las celdas obligatorias tiene contenido)
                                        if (string.IsNullOrWhiteSpace(codigo) && string.IsNullOrWhiteSpace(descripcion) &&
                                            (string.IsNullOrWhiteSpace(cantidadStr) || cantidadStr == "0"))
                                        {
                                            // Saltamos las filas vacías sin contarlas como error
                                            continue;
                                        }

                                        // Validar campos obligatorios
                                        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion))
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Falta código o descripción"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Convertir cantidad a entero
                                        if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0)
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Cantidad debe ser un número positivo"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Obtener campos opcionales
                                        string modelo = idxModelo > 0 ? worksheet.Cells[row, idxModelo].Value?.ToString().Trim() ?? "" : "";
                                        string cliente = idxCliente > 0 ? worksheet.Cells[row, idxCliente].Value?.ToString().Trim() ?? "" : "";
                                        string ot = idxOT > 0 ? worksheet.Cells[row, idxOT].Value?.ToString().Trim() ?? "" : "";
                                        string observaciones = idxObservaciones > 0 ? worksheet.Cells[row, idxObservaciones].Value?.ToString().Trim() ?? "" : "";
                                        string tipo = idxTipo > 0 ? worksheet.Cells[row, idxTipo].Value?.ToString().Trim().ToLower() ?? "sugerido" : "sugerido";

                                        // Verificar si el código ya existe
                                        bool codigoExiste = false;
                                        using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM sugeridos WHERE codigo = @codigo", connection))
                                        {
                                            checkCmd.Parameters.AddWithValue("@codigo", codigo);
                                            checkCmd.Transaction = transaction;
                                            int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                                            codigoExiste = count > 0;
                                        }

                                        if (codigoExiste)
                                        {
                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "error",
                                                message = "Código duplicado"
                                            });
                                            failedCount++;
                                            continue;
                                        }

                                        // Insertar en base de datos
                                        var insertSql = @"
                                            INSERT INTO sugeridos (
                                                codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                                                id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                                            ) VALUES (
                                                @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                                                @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
                                            ) RETURNING id_sugerido;";

                                        using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                                        {
                                            insertCommand.Transaction = transaction;
                                            insertCommand.Parameters.AddWithValue("@codigo", codigo);
                                            insertCommand.Parameters.AddWithValue("@descripcion", descripcion);
                                            insertCommand.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(observaciones) ? DBNull.Value : (object)observaciones);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario);
                                            insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                            insertCommand.Parameters.AddWithValue("@modelo", string.IsNullOrEmpty(modelo) ? DBNull.Value : (object)modelo);
                                            insertCommand.Parameters.AddWithValue("@cliente", string.IsNullOrEmpty(cliente) ? DBNull.Value : (object)cliente);
                                            insertCommand.Parameters.AddWithValue("@ot", string.IsNullOrEmpty(ot) ? DBNull.Value : (object)ot);
                                            insertCommand.Parameters.AddWithValue("@tipo", "sugerido");

                                            var pedidoId = await insertCommand.ExecuteScalarAsync();

                                            processingDetails.Add(new
                                            {
                                                row,
                                                codigo,
                                                descripcion,
                                                status = "success",
                                                id = Convert.ToInt32(pedidoId)
                                            });
                                            successCount++;
                                        }
                                    }
                                    catch (PostgresException ex) when (ex.SqlState == "23505")
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            status = "error",
                                            message = "Código duplicado"
                                        });
                                        failedCount++;
                                    }
                                    catch (Exception ex)
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            status = "error",
                                            message = ex.Message
                                        });
                                        failedCount++;
                                    }
                                }

                                // Si llegamos aquí sin excepciones, confirmamos la transacción
                                transaction.Commit();
                            }
                            catch (Exception)
                            {
                                // Si hay algún error en el procesamiento, revertimos la transacción
                                transaction.Rollback();
                                throw;
                            }
                        }
                    }
                }

                var resultado = new
                {
                    success = successCount,
                    failed = failedCount,
                    total = successCount + failedCount,
                    details = processingDetails
                };

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al procesar el archivo Excel: {ex.Message}");
            }
        }


        [HttpPost]
        [Route("suge-excel1")]
        public async Task<IActionResult> UploadExcelSu1(IFormFile excelFile, [FromForm] int idUsuario)
        {
            if (excelFile == null || excelFile.Length <= 0)
            {
                return BadRequest(new { error = "No se ha proporcionado ningún archivo" });
            }

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { error = "Solo se permiten archivos Excel (.xlsx)" });
            }

            // Resultados del procesamiento
            var processingDetails = new List<object>();
            int successCount = 0;
            int failedCount = 0;

            string username = "";
            Int32 idusuario = -1;

            try
            {
                // Configurar la licencia de EPPlus
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                // Obtener el nombre de usuario desde la tabla de usuarios en importaciones
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        command.Parameters.AddWithValue("@username", idUsuario);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                username = reader.GetString(0);
                            }
                            else
                            {
                                return BadRequest(new { error = $"No se encontró el usuario con ID: {idUsuario}" });
                            }
                        }
                    }
                }

                // Obtener el ID de usuario en la base de datos de pedidos
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (reader.Read())
                            {
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                return BadRequest(new { error = $"No se encontraron datos completos para el usuario con ID: {idUsuario}" });
                            }
                        }
                    }
                }

                // Verificar que hemos obtenido un ID de usuario válido
                if (idusuario <= 0)
                {
                    return BadRequest(new { error = "No se pudo obtener ID de usuario válido" });
                }

                // Procesar el archivo Excel
                using (var package = new ExcelPackage(excelFile.OpenReadStream()))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                    // Validar que el archivo tenga contenido
                    if (worksheet == null || worksheet.Dimension == null)
                    {
                        return BadRequest(new { error = "El archivo Excel está vacío o tiene un formato incorrecto" });
                    }

                    int rowCount = worksheet.Dimension.Rows;

                    if (rowCount <= 1) // Solo encabezados o vacío
                    {
                        return BadRequest(new { error = "El archivo Excel no contiene datos para importar" });
                    }

                    // Verificar encabezados (fila 1)
                    if (!ValidateHeaders(worksheet))
                    {
                        return BadRequest(new { error = "El archivo no contiene las columnas requeridas: Codigo, Descripcion, Cantidad" });
                    }

                    // Obtener índices de columnas
                    int idxCodigo = GetColumnIndex(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex(worksheet, "Cantidad");
                    int idxModelo = GetColumnIndex(worksheet, "Modelo");
                    int idxCliente = GetColumnIndex(worksheet, "Cliente");
                    int idxOT = GetColumnIndex(worksheet, "OT");
                    int idxObservaciones = GetColumnIndex(worksheet, "Observaciones");
                    int idxTipo = GetColumnIndex(worksheet, "Tipo");
                    int idxImagen = GetColumnIndex(worksheet, "Imagen");

                    // Validar que las columnas requeridas existan
                    if (idxCodigo <= 0 || idxDescripcion <= 0 || idxCantidad <= 0)
                    {
                        return BadRequest(new { error = "No se pudieron encontrar las columnas requeridas en el archivo Excel" });
                    }

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();

                        // Procesar cada fila comenzando desde la fila 2 (la primera fila es encabezado)
                        for (int row = 2; row <= rowCount; row++)
                        {
                            // Crear una transacción individual para cada fila
                            using (var transaction = connection.BeginTransaction())
                            {
                                try
                                {
                                    // Extraer valores de celdas, asegurándose de que no sean nulos
                                    string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                    string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                    string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";

                                    // Verificar si la fila está vacía
                                    if (string.IsNullOrWhiteSpace(codigo) && string.IsNullOrWhiteSpace(descripcion) &&
                                        (string.IsNullOrWhiteSpace(cantidadStr) || cantidadStr == "0"))
                                    {
                                        continue;
                                    }

                                    // Validar campos obligatorios
                                    if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion))
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            codigo,
                                            descripcion,
                                            status = "error",
                                            message = "Falta código o descripción"
                                        });
                                        failedCount++;
                                        continue;
                                    }

                                    // Convertir cantidad a entero
                                    if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0)
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            codigo,
                                            descripcion,
                                            status = "error",
                                            message = "Cantidad debe ser un número positivo"
                                        });
                                        failedCount++;
                                        continue;
                                    }

                                    // Obtener campos opcionales
                                    string modelo = idxModelo > 0 ? worksheet.Cells[row, idxModelo].Value?.ToString().Trim() ?? "" : "";
                                    string cliente = idxCliente > 0 ? worksheet.Cells[row, idxCliente].Value?.ToString().Trim() ?? "" : "";
                                    string ot = idxOT > 0 ? worksheet.Cells[row, idxOT].Value?.ToString().Trim() ?? "" : "";
                                    string observaciones = idxObservaciones > 0 ? worksheet.Cells[row, idxObservaciones].Value?.ToString().Trim() ?? "" : "";
                                    string tipo = idxTipo > 0 ? worksheet.Cells[row, idxTipo].Value?.ToString().Trim().ToLower() ?? "sugerido" : "sugerido";

                                    // Verificar si el código ya existe
                                    bool codigoExiste = false;
                                    using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM sugeridos WHERE codigo = @codigo", connection))
                                    {
                                        checkCmd.Parameters.AddWithValue("@codigo", codigo);
                                        checkCmd.Transaction = transaction;
                                        int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                                        codigoExiste = count > 0;
                                    }

                                    if (codigoExiste)
                                    {
                                        processingDetails.Add(new
                                        {
                                            row,
                                            codigo,
                                            descripcion,
                                            status = "error",
                                            message = "Código duplicado"
                                        });
                                        failedCount++;
                                        continue;
                                    }

                                    // Insertar en base de datos
                                    var insertSql = @"
                                        INSERT INTO sugeridos (
                                            codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                                            id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                                        ) VALUES (
                                            @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                                            @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
                                        ) RETURNING id_sugerido;";

                                    int sugeridoId;
                                    using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                                    {
                                        insertCommand.Transaction = transaction;
                                        insertCommand.Parameters.AddWithValue("@codigo", codigo);
                                        insertCommand.Parameters.AddWithValue("@descripcion", descripcion);
                                        insertCommand.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(observaciones) ? DBNull.Value : (object)observaciones);
                                        insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                                        insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario);
                                        insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                        insertCommand.Parameters.AddWithValue("@modelo", string.IsNullOrEmpty(modelo) ? DBNull.Value : (object)modelo);
                                        insertCommand.Parameters.AddWithValue("@cliente", string.IsNullOrEmpty(cliente) ? DBNull.Value : (object)cliente);
                                        insertCommand.Parameters.AddWithValue("@ot", string.IsNullOrEmpty(ot) ? DBNull.Value : (object)ot);
                                        insertCommand.Parameters.AddWithValue("@tipo", tipo);

                                        sugeridoId = Convert.ToInt32(await insertCommand.ExecuteScalarAsync());
                                    }

                                    // Procesar imagen si existe
                                    if (idxImagen > 0)
                                    {
                                        await ProcessImageFromExcelSu(worksheet, row, idxImagen, sugeridoId, connection, transaction);
                                    }

                                    // Si llegamos aquí, todo fue exitoso para esta fila
                                    transaction.Commit();

                                    processingDetails.Add(new
                                    {
                                        row,
                                        codigo,
                                        descripcion,
                                        status = "success",
                                        id = sugeridoId
                                    });
                                    successCount++;
                                }
                                catch (PostgresException ex) when (ex.SqlState == "23505")
                                {
                                    transaction.Rollback();
                                    processingDetails.Add(new
                                    {
                                        row,
                                        status = "error",
                                        message = "Código duplicado en base de datos"
                                    });
                                    failedCount++;
                                }
                                catch (Exception ex)
                                {
                                    transaction.Rollback();
                                    processingDetails.Add(new
                                    {
                                        row,
                                        status = "error",
                                        message = $"Error en fila {row}: {ex.Message}"
                                    });
                                    failedCount++;
                                }
                            }
                        }
                    }
                }

                var resultado = new
                {
                    success = successCount,
                    failed = failedCount,
                    total = successCount + failedCount,
                    details = processingDetails,
                    message = $"Procesamiento completado: {successCount} exitosos, {failedCount} fallidos"
                };

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    error = "Error al procesar el archivo Excel",
                    details = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }

        // Métodos auxiliares que necesitas implementar si no existen
        private bool ValidateHeaders(ExcelWorksheet worksheet)
        {
            try
            {
                var headers = new List<string>();
                for (int col = 1; col <= worksheet.Dimension.Columns; col++)
                {
                    var headerValue = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(headerValue))
                    {
                        headers.Add(headerValue);
                    }
                }

                // Verificar que existan las columnas requeridas
                return headers.Any(h => h.Equals("Codigo", StringComparison.OrdinalIgnoreCase)) &&
                       headers.Any(h => h.Equals("Descripcion", StringComparison.OrdinalIgnoreCase)) &&
                       headers.Any(h => h.Equals("Cantidad", StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        private int GetColumnIndex(ExcelWorksheet worksheet, string columnName)
        {
            try
            {
                for (int col = 1; col <= worksheet.Dimension.Columns; col++)
                {
                    var headerValue = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(headerValue) &&
                        headerValue.Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        return col;
                    }
                }
                return -1;
            }
            catch
            {
                return -1;
            }
        }

        private async Task ProcessImageFromExcelSu(ExcelWorksheet worksheet, int row, int imageColumn, int pedidoId, NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            try
            {
                // Buscar imágenes en la celda específica
                var drawings = worksheet.Drawings.Where(d =>
                    d.From.Row >= row - 1 && d.From.Row <= row &&
                    d.From.Column >= imageColumn - 1 && d.From.Column <= imageColumn).ToList();

                foreach (var drawing in drawings)
                {
                    if (drawing is ExcelPicture picture)
                    {
                        // Extraer datos de la imagen
                        byte[] imageBytes = picture.Image.ImageBytes;
                        string mimeType = GetMimeTypeFromBytes(imageBytes);
                        string extension = GetExtensionFromMimeType(mimeType);

                        // Generar nombre único para la imagen (consistente con el endpoint)
                        string fileName = Guid.NewGuid().ToString() + extension;

                        // Calcular tamaño en KB
                        long fileSizeKb = imageBytes.Length / 1024;

                        // Guardar imagen en el sistema de archivos
                        string filePath = await SaveImageToFileSystem(imageBytes, fileName);

                        if (filePath != null) // Solo insertar si se guardó correctamente
                        {
                            // Insertar registro en la tabla imagenes (usando los mismos nombres de columna)
                            var insertImageSql = @"
                        INSERT INTO imagensuge (
                            id_sugerido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga
                        ) VALUES (
                            @id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP
                        )";

                            using (var imageCommand = new NpgsqlCommand(insertImageSql, connection))
                            {
                                imageCommand.Transaction = transaction;
                                imageCommand.Parameters.AddWithValue("id_pedido", pedidoId);
                                imageCommand.Parameters.AddWithValue("nombre_archivo", fileName);
                                imageCommand.Parameters.AddWithValue("ruta_archivo", filePath);
                                imageCommand.Parameters.AddWithValue("tipo_archivo", mimeType);
                                imageCommand.Parameters.AddWithValue("tamaño_kb", fileSizeKb);

                                await imageCommand.ExecuteNonQueryAsync();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error but don't fail the entire process
                Console.WriteLine($"Error processing image for pedido {pedidoId}: {ex.Message}");
            }
        }



        // Método para verificar que las columnas requeridas estén presentes

        private bool ValidateHeaders1(ExcelWorksheet worksheet)
        {
            if (worksheet.Dimension == null)
                return false;

            int columnCount = worksheet.Dimension.Columns;
            bool hasCodigoColumn = false;
            bool hasDescripcionColumn = false;
            bool hasCantidadColumn = false;

            // Verificar cada columna
            for (int col = 1; col <= columnCount; col++)
            {
                string headerValue = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                if (string.IsNullOrEmpty(headerValue))
                    continue;

                // Ignorar las mayúsculas/minúsculas en la comparación
                switch (headerValue.ToUpper())
                {
                    case "CODIGO":
                        hasCodigoColumn = true;
                        break;
                    case "DESCRIPCION":
                        hasDescripcionColumn = true;
                        break;
                    case "CANTIDAD":
                        hasCantidadColumn = true;
                        break;
                }
            }

            // Todas las columnas requeridas deben estar presentes
            return hasCodigoColumn && hasDescripcionColumn && hasCantidadColumn;
        }

        // Método para obtener el índice de columna por nombre
        private int GetColumnIndex1(ExcelWorksheet worksheet, string columnName)
        {
            if (worksheet.Dimension == null)
                return -1;

            int columnCount = worksheet.Dimension.Columns;

            for (int col = 1; col <= columnCount; col++)
            {
                string headerValue = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                if (string.IsNullOrEmpty(headerValue))
                    continue;

                // Ignorar las mayúsculas/minúsculas en la comparación
                if (headerValue.Equals(columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return col;
                }
            }

            return -1; // Columna no encontrada
        }

        [HttpGet("agencia/user={idusimport}")]
        public async Task<IActionResult> GetAgenciaByIdusimport(int idusimport)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Consulta SQL con JOIN para obtener agencia del usuario y todos los tipos del proveedor
                    string sql = @"
                SELECT 
                    u.agencia,
                    p.tipo
                FROM usuarios u
                LEFT JOIN proveedores_oil p ON u.agencia = p.nombre_proveedor
                WHERE u.idusimport = @idusimport";

                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        // Agregar parámetro para prevenir inyección SQL
                        command.Parameters.AddWithValue("@idusimport", idusimport);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            string agencia = null;
                            var tipos = new List<string>();
                            bool userFound = false;

                            while (await reader.ReadAsync())
                            {
                                userFound = true;

                                // Obtener agencia (solo en la primera iteración)
                                if (agencia == null)
                                {
                                    agencia = reader.IsDBNull("agencia") ? null : reader.GetString("agencia");
                                }

                                // Obtener tipo y agregarlo a la lista si no es nulo y no está duplicado
                                if (!reader.IsDBNull("tipo"))
                                {
                                    string tipo = reader.GetString("tipo");
                                    if (!tipos.Contains(tipo))
                                    {
                                        tipos.Add(tipo);
                                    }
                                }
                            }

                            if (userFound)
                            {
                                if (agencia != null)
                                {
                                    return Ok(new
                                    {
                                        success = true,
                                        idusimport = idusimport,
                                        agencia = agencia,
                                        tipos = tipos.ToArray(), // Devolver como array
                                        totalTipos = tipos.Count,
                                        message = tipos.Count > 0
                                            ? $"Agencia encontrada con {tipos.Count} tipo(s) de proveedor"
                                            : "Agencia encontrada pero no se encontró información de tipos de proveedor"
                                    });
                                }
                                else
                                {
                                    return Ok(new
                                    {
                                        success = true,
                                        idusimport = idusimport,
                                        agencia = (string)null,
                                        tipos = new string[0], // Array vacío
                                        totalTipos = 0,
                                        message = "Usuario encontrado pero no tiene agencia asignada"
                                    });
                                }
                            }
                            else
                            {
                                return NotFound(new
                                {
                                    success = false,
                                    idusimport = idusimport,
                                    agencia = (string)null,
                                    tipos = new string[0], // Array vacío
                                    totalTipos = 0,
                                    message = "Usuario no encontrado con el idusimport proporcionado"
                                });
                            }
                        }
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error getting agencia and tipos by idusimport: {ex.Message}");
                return StatusCode(500, new
                {
                    success = false,
                    idusimport = idusimport,
                    agencia = (string)null,
                    tipos = new string[0],
                    totalTipos = 0,
                    message = $"Error de base de datos: {ex.Message}"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting agencia and tipos by idusimport: {ex.Message}");
                return StatusCode(500, new
                {
                    success = false,
                    idusimport = idusimport,
                    agencia = (string)null,
                    tipos = new string[0],
                    totalTipos = 0,
                    message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpPost("proveedor-oil")]
        public async Task<IActionResult> SaveProveedorOil([FromBody] ProveedorOil proveedorOil)
        {
            if (proveedorOil == null)
            {
                return BadRequest("ProveedorOil data is null.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO proveedores_oil (nombre_proveedor, contacto_principal, telefono, email, direccion, fecha_creacion, estado, tipo )
                        VALUES (@NombreProveedor, @ContactoPrincipal, @Telefono, @Email, @Direccion, @FechaCreacion, @Estado, @Tipo)
                        RETURNING id_proveedor;"; // Assuming 'id_proveedor' is your primary key and you want to return it

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("NombreProveedor", proveedorOil.NombreProveedor);
                        cmd.Parameters.AddWithValue("ContactoPrincipal", proveedorOil.ContactoPrincipal ?? (object)DBNull.Value); // Handle nullable fields
                        cmd.Parameters.AddWithValue("Telefono", proveedorOil.Telefono ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("Email", proveedorOil.Email ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("Direccion", proveedorOil.Direccion ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("FechaCreacion", DateTime.UtcNow); // Or DateTime.Now depending on your requirement
                        cmd.Parameters.AddWithValue("Estado", "activo");
                        cmd.Parameters.AddWithValue("Tipo", proveedorOil.Tipo ?? (object)DBNull.Value);

                        var newId = (int)await cmd.ExecuteScalarAsync();

                        return CreatedAtAction(nameof(SaveProveedorOil), new { id = newId }, proveedorOil);
                    }
                }
            }
            catch (PostgresException ex)
            {
                // Log the exception details for debugging
                Console.WriteLine($"Database error: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("proveedores-oil")]
        public async Task<IActionResult> GetAllProveedoresOil()
        {
            List<ProveedorOil1> proveedores = new List<ProveedorOil1>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = "SELECT id_proveedor, nombre_proveedor, contacto_principal, telefono, email, direccion, fecha_creacion, estado FROM proveedores_oil where tipo='lubricantes' ORDER BY nombre_proveedor";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                proveedores.Add(new ProveedorOil1
                                {
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("id_proveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")),
                                    ContactoPrincipal = reader.IsDBNull(reader.GetOrdinal("contacto_principal")) ? null : reader.GetString(reader.GetOrdinal("contacto_principal")),
                                    Telefono = reader.IsDBNull(reader.GetOrdinal("telefono")) ? null : reader.GetString(reader.GetOrdinal("telefono")),
                                    Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                                    Direccion = reader.IsDBNull(reader.GetOrdinal("direccion")) ? null : reader.GetString(reader.GetOrdinal("direccion")),
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    Estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? null : reader.GetString(reader.GetOrdinal("estado"))
                                });
                            }
                        }
                    }
                }
                return Ok(proveedores);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("proveedores-filter")]
        public async Task<IActionResult> GetAllProveedoresFilter()
        {
            List<ProveedorOil1> proveedores = new List<ProveedorOil1>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = "SELECT id_proveedor, nombre_proveedor, contacto_principal, telefono, email, direccion, fecha_creacion, estado FROM proveedores_oil where tipo='filtros' ORDER BY nombre_proveedor";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                proveedores.Add(new ProveedorOil1
                                {
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("id_proveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")),
                                    ContactoPrincipal = reader.IsDBNull(reader.GetOrdinal("contacto_principal")) ? null : reader.GetString(reader.GetOrdinal("contacto_principal")),
                                    Telefono = reader.IsDBNull(reader.GetOrdinal("telefono")) ? null : reader.GetString(reader.GetOrdinal("telefono")),
                                    Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                                    Direccion = reader.IsDBNull(reader.GetOrdinal("direccion")) ? null : reader.GetString(reader.GetOrdinal("direccion")),
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    Estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? null : reader.GetString(reader.GetOrdinal("estado"))
                                });
                            }
                        }
                    }
                }
                return Ok(proveedores);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("proveedores-insumos")]
        public async Task<IActionResult> GetAllProveedoresInsum()
        {
            List<ProveedorOil1> proveedores = new List<ProveedorOil1>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = "SELECT id_proveedor, nombre_proveedor, contacto_principal, telefono, email, direccion, fecha_creacion, estado FROM proveedores_oil where tipo='insumos' ORDER BY nombre_proveedor";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                proveedores.Add(new ProveedorOil1
                                {
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("id_proveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")),
                                    ContactoPrincipal = reader.IsDBNull(reader.GetOrdinal("contacto_principal")) ? null : reader.GetString(reader.GetOrdinal("contacto_principal")),
                                    Telefono = reader.IsDBNull(reader.GetOrdinal("telefono")) ? null : reader.GetString(reader.GetOrdinal("telefono")),
                                    Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                                    Direccion = reader.IsDBNull(reader.GetOrdinal("direccion")) ? null : reader.GetString(reader.GetOrdinal("direccion")),
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    Estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? null : reader.GetString(reader.GetOrdinal("estado"))
                                });
                            }
                        }
                    }
                }
                return Ok(proveedores);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("proveedores-vidrios")]
        public async Task<IActionResult> GetAllProveedoresVidrios()
        {
            List<ProveedorOil1> proveedores = new List<ProveedorOil1>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = "SELECT id_proveedor, nombre_proveedor, contacto_principal, telefono, email, direccion, fecha_creacion, estado FROM proveedores_oil where tipo='vidrios' ORDER BY nombre_proveedor";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                proveedores.Add(new ProveedorOil1
                                {
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("id_proveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")),
                                    ContactoPrincipal = reader.IsDBNull(reader.GetOrdinal("contacto_principal")) ? null : reader.GetString(reader.GetOrdinal("contacto_principal")),
                                    Telefono = reader.IsDBNull(reader.GetOrdinal("telefono")) ? null : reader.GetString(reader.GetOrdinal("telefono")),
                                    Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                                    Direccion = reader.IsDBNull(reader.GetOrdinal("direccion")) ? null : reader.GetString(reader.GetOrdinal("direccion")),
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    Estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? null : reader.GetString(reader.GetOrdinal("estado"))
                                });
                            }
                        }
                    }
                }
                return Ok(proveedores);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving proveedores oil: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // Define the ProveedorOil class here if it's not in a separate Models folder
        public class ProveedorOil1
        {
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public string ContactoPrincipal { get; set; }
            public string Telefono { get; set; }
            public string Email { get; set; }
            public string Direccion { get; set; }
            public DateTime FechaCreacion { get; set; }
            public string Estado { get; set; }
        }

        [HttpPost("vidrio")]
        public async Task<IActionResult> SaveVidrio([FromBody] Vidrio vidrio)
        {
            // 1. Validación de entrada del objeto (Body)
            if (vidrio == null)
            {
                return BadRequest("Vidrio data is null.");
            }

            // 2. Validación básica de campos requeridos
            // Basado en el esquema, 'codigo_vidrio', 'descripcion', 'id_proveedor', 'dimensiones' y 'grosor_mm' son importantes.
            if (string.IsNullOrWhiteSpace(vidrio.CodigoVidrio) || string.IsNullOrWhiteSpace(vidrio.Descripcion) || vidrio.IdProveedor <= 0 || string.IsNullOrWhiteSpace(vidrio.Dimensiones) || vidrio.GrosorMM <= 0)
            {
                return BadRequest("Código, Descripción, IdProveedor, Dimensiones, y Grosor ( > 0) son requeridos y deben ser válidos.");
            }

            try
            {
                // 3. Conexión a la base de datos (Asegúrate de que _connectionString esté definido en tu clase)
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // 4. Comando SQL para INSERT
                    string sql = @"
                INSERT INTO vidrios (
                    codigo_vidrio, 
                    descripcion, 
                    id_proveedor, 
                    dimensiones, 
                    grosor_mm, 
                    tipo_vidrio, 
                    estado, 
                    fecha_creacion, 
                    fecha_modificacion
                )
                VALUES (
                    @CodigoVidrio, 
                    @Descripcion, 
                    @IdProveedor, 
                    @Dimensiones, 
                    @GrosorMM, 
                    @TipoVidrio, 
                    @Estado, 
                    @FechaCreacion, 
                    @FechaModificacion
                )
                RETURNING id;"; // Retorna el ID generado

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        // 5. Parámetros
                        cmd.Parameters.AddWithValue("CodigoVidrio", vidrio.CodigoVidrio);
                        cmd.Parameters.AddWithValue("Descripcion", vidrio.Descripcion);
                        cmd.Parameters.AddWithValue("IdProveedor", vidrio.IdProveedor);
                        cmd.Parameters.AddWithValue("Dimensiones", vidrio.Dimensiones);
                        // Usamos AddWithValue con manejo de DBNull si el grosor es 0 o nulo, aunque la validación lo previene
                        cmd.Parameters.AddWithValue("GrosorMM", vidrio.GrosorMM > 0 ? (object)vidrio.GrosorMM : DBNull.Value);

                        // Manejo de campos opcionales/nulos
                        cmd.Parameters.AddWithValue("TipoVidrio", vidrio.TipoVidrio ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("Estado", vidrio.Estado ?? "activo"); // Valor por defecto

                        // Fechas
                        cmd.Parameters.AddWithValue("FechaCreacion", DateTime.UtcNow);
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow);

                        // 6. Ejecutar y obtener el ID
                        var newId = (int)await cmd.ExecuteScalarAsync();

                        // 7. Respuesta exitosa (201 Created)
                        return CreatedAtAction(nameof(SaveVidrio), new { id = newId }, vidrio);
                    }
                }
            }
            // 8. Manejo de excepciones
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error saving vidrio: {ex.Message}");
                if (ex.SqlState == "23503") // Violación de llave foránea (IdProveedor no existe)
                {
                    return BadRequest("Invalid Proveedor ID. The specified supplier does not exist.");
                }
                return StatusCode(500, $"Internal server error while saving vidrio: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving vidrio: {ex.Message}");
                return StatusCode(500, $"Internal server error while saving vidrio: {ex.Message}");
            }
        }

        public class Vidrio
        {
            public string CodigoVidrio { get; set; }

            public string Descripcion { get; set; }

            public int IdProveedor { get; set; }
            public string Dimensiones { get; set; }

            public decimal GrosorMM { get; set; } // Usar decimal o float para precisión en medidas

            public string TipoVidrio { get; set; }

            public string Estado { get; set; }

        }

        [HttpPost("oil")]
        public async Task<IActionResult> SaveOil([FromBody] Oil oil)
        {
            if (oil == null)
            {
                return BadRequest("Oil data is null.");
            }

            // Basic validation: Ensure required fields are not empty/invalid
            // Based on the image, 'codigo', 'descripcion', 'idproveedor' are essential.
            if (string.IsNullOrWhiteSpace(oil.Codigo) || string.IsNullOrWhiteSpace(oil.Descripcion) || oil.IdProveedor <= 0)
            {
                return BadRequest("Código, Descripción, and IdProveedor are required and must be valid.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO oil (codigo, descripcion, idproveedor, fecha_creacion, fecha_modificacion, estado, presentacion)
                        VALUES (@Codigo, @Descripcion, @IdProveedor, @FechaCreacion, @FechaModificacion, @Estado, @Presentacion)
                        RETURNING id;"; // Changed to 'id' as per your table schema

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("Codigo", oil.Codigo);
                        cmd.Parameters.AddWithValue("Descripcion", oil.Descripcion);
                        cmd.Parameters.AddWithValue("IdProveedor", oil.IdProveedor);
                        cmd.Parameters.AddWithValue("FechaCreacion", DateTime.UtcNow); // Set creation date
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow); // Set modification date on creation
                        cmd.Parameters.AddWithValue("Estado", oil.Estado ?? "activo"); // Default to 'activo' if not provided
                        cmd.Parameters.AddWithValue("Presentacion", oil.Presentacion ?? (object)DBNull.Value); // Handle nullable

                        var newId = (int)await cmd.ExecuteScalarAsync();

                        return CreatedAtAction(nameof(SaveOil), new { id = newId }, oil);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error saving oil: {ex.Message}");
                if (ex.SqlState == "23503") // Foreign key violation
                {
                    return BadRequest("Invalid Proveedor ID. The specified supplier does not exist.");
                }
                return StatusCode(500, $"Internal server error while saving oil: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving oil: {ex.Message}");
                return StatusCode(500, $"Internal server error while saving oil: {ex.Message}");
            }
        }

        // Define the Oil class here or in a separate Models folder
        // Ensure this matches the new table schema
        public class Oil
        {
            // public int Id { get; set; } // 'id' is auto-generated, so not needed for INSERT
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int IdProveedor { get; set; }
            // FechaCreacion and FechaModificacion will be set by the API
            public string Estado { get; set; }
            public string Presentacion { get; set; }
        }

        [HttpPost("filter")]
        public async Task<IActionResult> SaveFilter([FromBody] Filter filter)
        {
            if (filter == null)
            {
                return BadRequest("Oil data is null.");
            }

            // Basic validation: Ensure required fields are not empty/invalid
            // Based on the image, 'codigo', 'descripcion', 'idproveedor' are essential.
            if (string.IsNullOrWhiteSpace(filter.Codigo) || string.IsNullOrWhiteSpace(filter.Descripcion) || filter.IdProveedor <= 0)
            {
                return BadRequest("Código, Descripción, and IdProveedor are required and must be valid.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO filter (codigo, descripcion, idproveedor, fecha_creacion, fecha_modificacion, estado, presentacion)
                        VALUES (@Codigo, @Descripcion, @IdProveedor, @FechaCreacion, @FechaModificacion, @Estado, @Presentacion)
                        RETURNING id;"; // Changed to 'id' as per your table schema

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("Codigo", filter.Codigo);
                        cmd.Parameters.AddWithValue("Descripcion", filter.Descripcion);
                        cmd.Parameters.AddWithValue("IdProveedor", filter.IdProveedor);
                        cmd.Parameters.AddWithValue("FechaCreacion", DateTime.UtcNow); // Set creation date
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow); // Set modification date on creation
                        cmd.Parameters.AddWithValue("Estado", filter.Estado ?? "activo"); // Default to 'activo' if not provided
                        cmd.Parameters.AddWithValue("Presentacion", filter.Presentacion ?? (object)DBNull.Value); // Handle nullable

                        var newId = (int)await cmd.ExecuteScalarAsync();

                        return CreatedAtAction(nameof(SaveOil), new { id = newId }, filter);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error saving filter: {ex.Message}");
                if (ex.SqlState == "23503") // Foreign key violation
                {
                    return BadRequest("Invalid Proveedor ID. The specified supplier does not exist.");
                }
                return StatusCode(500, $"Internal server error while saving filter: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving filter: {ex.Message}");
                return StatusCode(500, $"Internal server error while saving filter: {ex.Message}");
            }
        }

        // Define the Oil class here or in a separate Models folder
        // Ensure this matches the new table schema
        public class Filter
        {
            // public int Id { get; set; } // 'id' is auto-generated, so not needed for INSERT
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int IdProveedor { get; set; }
            // FechaCreacion and FechaModificacion will be set by the API
            public string Estado { get; set; }
            public string Presentacion { get; set; }
        }


        [HttpPost("insumo")]
        public async Task<IActionResult> SaveInsumo([FromBody] Insumo insumo)
        {
            if (insumo == null)
            {
                return BadRequest("Oil data is null.");
            }

            // Basic validation: Ensure required fields are not empty/invalid
            // Based on the image, 'codigo', 'descripcion', 'idproveedor' are essential.
            if (string.IsNullOrWhiteSpace(insumo.Codigo) || string.IsNullOrWhiteSpace(insumo.Descripcion) || insumo.IdProveedor <= 0)
            {
                return BadRequest("Código, Descripción, and IdProveedor are required and must be valid.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO insumos (codigo, descripcion, idproveedor, fecha_creacion, fecha_modificacion, estado, presentacion)
                        VALUES (@Codigo, @Descripcion, @IdProveedor, @FechaCreacion, @FechaModificacion, @Estado, @Presentacion)
                        RETURNING id;"; // Changed to 'id' as per your table schema

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("Codigo", insumo.Codigo);
                        cmd.Parameters.AddWithValue("Descripcion", insumo.Descripcion);
                        cmd.Parameters.AddWithValue("IdProveedor", insumo.IdProveedor);
                        cmd.Parameters.AddWithValue("FechaCreacion", DateTime.UtcNow); // Set creation date
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow); // Set modification date on creation
                        cmd.Parameters.AddWithValue("Estado", insumo.Estado ?? "activo"); // Default to 'activo' if not provided
                        cmd.Parameters.AddWithValue("Presentacion", insumo.Presentacion ?? (object)DBNull.Value); // Handle nullable

                        var newId = (int)await cmd.ExecuteScalarAsync();

                        return CreatedAtAction(nameof(SaveOil), new { id = newId }, insumo);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error saving insumo: {ex.Message}");
                if (ex.SqlState == "23503") // Foreign key violation
                {
                    return BadRequest("Invalid Proveedor ID. The specified supplier does not exist.");
                }
                return StatusCode(500, $"Internal server error while saving insumo: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving insumo: {ex.Message}");
                return StatusCode(500, $"Internal server error while saving insumo: {ex.Message}");
            }
        }

        // Define the Oil class here or in a separate Models folder
        // Ensure this matches the new table schema
        public class Insumo
        {
            // public int Id { get; set; } // 'id' is auto-generated, so not needed for INSERT
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int IdProveedor { get; set; }
            // FechaCreacion and FechaModificacion will be set by the API
            public string Estado { get; set; }
            public string Presentacion { get; set; }
        }

        [HttpGet("all-vidrios")]
        public async Task<IActionResult> GetAllVidrios()
        {
            var vidrios = new List<VidrioDto>();

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
SELECT
    v.id,
    v.codigo_vidrio,
    v.descripcion,
    v.id_proveedor,
    p.nombre_proveedor,
    COALESCE(v.dimensiones, '') AS dimensiones,
    COALESCE(v.grosor_mm, 0) AS grosor_mm,
    COALESCE(v.tipo_vidrio, '') AS tipo_vidrio,
    COALESCE(v.fecha_creacion, '1970-01-01') AS fecha_creacion,
    COALESCE(v.fecha_modificacion, '1970-01-01') AS fecha_modificacion,
    COALESCE(v.estado, '') AS estado
FROM vidrios v
JOIN proveedores_oil p ON v.id_proveedor = p.id_proveedor
ORDER BY v.id ASC;";

                using var cmd = new NpgsqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    vidrios.Add(new VidrioDto
                    {
                        Id = reader.GetInt32("id"),
                        CodigoVidrio = reader.GetString("codigo_vidrio"),
                        Descripcion = reader.GetString("descripcion"),
                        IdProveedor = reader.GetInt32("id_proveedor"),
                        NombreProveedor = reader.GetString("nombre_proveedor"),
                        Dimensiones = reader.GetString("dimensiones"),
                        GrosorMM = reader.GetDecimal("grosor_mm"),
                        TipoVidrio = reader.GetString("tipo_vidrio"),
                        FechaCreacion = reader.GetDateTime("fecha_creacion"),
                        FechaModificacion = reader.GetDateTime("fecha_modificacion"),
                        Estado = reader.GetString("estado")
                    });
                }

                return Ok(vidrios);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"DB error: {ex.Message}");
                return StatusCode(500, "Internal server error");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return StatusCode(500, "Internal server error");
            }
        }
        public class VidrioDto
        {
            public int Id { get; set; }
            public string CodigoVidrio { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; } = string.Empty;
            public string Dimensiones { get; set; } = string.Empty;
            public decimal GrosorMM { get; set; }
            public string TipoVidrio { get; set; } = string.Empty;
            public DateTime FechaCreacion { get; set; }
            public DateTime FechaModificacion { get; set; }
            public string Estado { get; set; } = string.Empty;
        }



        [HttpGet("all-oils")] // This endpoint will return all oil data
        public async Task<IActionResult> GetAllOils()
        {
            List<Oil2> oils = new List<Oil2>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    // SQL query to join 'oil' with 'proveedores_oil' to get the supplier name
                    string sql = @"
                        SELECT
                            o.id,
                            o.codigo,
                            o.descripcion,
                            o.idproveedor,
                            p.nombre_proveedor, -- Joined from proveedores_oil
                            o.fecha_creacion,
                            o.fecha_modificacion,
                            o.estado,
                            o.presentacion
                        FROM oil o
                        JOIN proveedores_oil p ON o.idproveedor = p.id_proveedor
                        ORDER BY o.id ASC;";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                oils.Add(new Oil2
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                                    Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                                    Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("idproveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")), // Map the joined supplier name
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    FechaModificacion = reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                                    Presentacion = reader.IsDBNull(reader.GetOrdinal("presentacion")) ? null : reader.GetString(reader.GetOrdinal("presentacion"))
                                });
                            }
                        }
                    }
                }
                return Ok(oils);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oils: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oils: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        public class Oil2
        {
            public int Id { get; set; }
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; } // To hold the joined supplier name
            public DateTime FechaCreacion { get; set; }
            public DateTime FechaModificacion { get; set; }
            public string Estado { get; set; }
            public string Presentacion { get; set; }
        }


        [HttpGet("all-filters")] // This endpoint will return all oil data
        public async Task<IActionResult> GetAllFilters()
        {
            List<Filter2> filters = new List<Filter2>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    // SQL query to join 'oil' with 'proveedores_oil' to get the supplier name
                    string sql = @"
                        SELECT
                            o.id,
                            o.codigo,
                            o.descripcion,
                            o.idproveedor,
                            p.nombre_proveedor, -- Joined from proveedores_oil
                            o.fecha_creacion,
                            o.fecha_modificacion,
                            o.estado,
                            o.presentacion
                        FROM filter o
                        JOIN proveedores_oil p ON o.idproveedor = p.id_proveedor
                        ORDER BY o.id ASC;";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                filters.Add(new Filter2
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                                    Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                                    Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("idproveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")), // Map the joined supplier name
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    FechaModificacion = reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                                    Presentacion = reader.IsDBNull(reader.GetOrdinal("presentacion")) ? null : reader.GetString(reader.GetOrdinal("presentacion"))
                                });
                            }
                        }
                    }
                }
                return Ok(filters);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving filters: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving filters: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        public class Filter2
        {
            public int Id { get; set; }
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; } // To hold the joined supplier name
            public DateTime FechaCreacion { get; set; }
            public DateTime FechaModificacion { get; set; }
            public string Estado { get; set; }
            public string Presentacion { get; set; }
        }

        [HttpGet("all-insumos")] // This endpoint will return all oil data
        public async Task<IActionResult> GetAllInsumos()
        {
            List<Insumos2> insumos = new List<Insumos2>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString)) // Assuming 'pedidosvhcr' is the correct database
                {
                    await connection.OpenAsync();

                    // SQL query to join 'oil' with 'proveedores_oil' to get the supplier name
                    string sql = @"
                        SELECT
                            o.id,
                            o.codigo,
                            o.descripcion,
                            o.idproveedor,
                            p.nombre_proveedor, -- Joined from proveedores_oil
                            o.fecha_creacion,
                            o.fecha_modificacion,
                            o.estado,
                            o.presentacion
                        FROM insumos o
                        JOIN proveedores_oil p ON o.idproveedor = p.id_proveedor
                        ORDER BY o.id ASC;";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                insumos.Add(new Insumos2
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                                    Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                                    Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("idproveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("nombre_proveedor")), // Map the joined supplier name
                                    FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                    FechaModificacion = reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                                    Presentacion = reader.IsDBNull(reader.GetOrdinal("presentacion")) ? null : reader.GetString(reader.GetOrdinal("presentacion"))
                                });
                            }
                        }
                    }
                }
                return Ok(insumos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        public class Insumos2
        {
            public int Id { get; set; }
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; } // To hold the joined supplier name
            public DateTime FechaCreacion { get; set; }
            public DateTime FechaModificacion { get; set; }
            public string Estado { get; set; }
            public string Presentacion { get; set; }
        }

        [HttpPost("vidrio-pedido-request")] // Endpoint actualizado
        public async Task<IActionResult> CreateVidrioPedidoRequest([FromBody] VidrioPedidoRequest request)
        {
            // Validación: Cambiado IdOil a IdVidrio
            if (request == null || request.IdVidrio <= 0 || request.Cantidad <= 0)
            {
                return BadRequest("Invalid vidrio pedido request data. Vidrio ID and quantity are required and must be positive.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL: Referencia a la nueva tabla 'pedidos_vidrios' y columna 'idvidrio'
                    string sql = @"
                INSERT INTO pedidos_vidrios (idvidrio, cantidad, fecha, fecha_modificacion, estado, idusuario)
                VALUES (@IdVidrio, @Cantidad, @Fecha, @FechaModificacion, @Estado, @IdUsuario)
                RETURNING id;";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdVidrio", request.IdVidrio); // Parámetro actualizado
                        cmd.Parameters.AddWithValue("Cantidad", request.Cantidad);
                        cmd.Parameters.AddWithValue("Fecha", DateTime.UtcNow);
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow);
                        cmd.Parameters.AddWithValue("Estado", "PENDIENTE"); // Estado por defecto
                        cmd.Parameters.AddWithValue("IdUsuario", request.IdUsuario);

                        var newRequestId = (int)await cmd.ExecuteScalarAsync();
                        return CreatedAtAction(nameof(CreateVidrioPedidoRequest), new { id = newRequestId }, request);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error creating vidrio pedido request: {ex.Message}");
                if (ex.SqlState == "23503") // Violación de llave foránea (IdVidrio no encontrado)
                {
                    return BadRequest("Invalid Vidrio ID. The specified vidrio does not exist.");
                }
                return StatusCode(500, $"Internal server error while creating vidrio pedido request: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating vidrio pedido request: {ex.Message}");
                return StatusCode(500, $"Internal server error while creating vidrio pedido request: {ex.Message}");
            }
        }


        [HttpPut("vidrio-pedido-request/{id}")] // Endpoint actualizado
        public async Task<IActionResult> UpdateVidrioPedidoStatus(int id, [FromBody] UpdateVidrioPedidoStatusRequest request)
        {
            if (id <= 0)
            {
                return BadRequest("Invalid pedido ID. ID must be positive.");
            }

            if (request == null || string.IsNullOrWhiteSpace(request.Estado))
            {
                return BadRequest("Invalid request data. Estado is required.");
            }

            // Validar estados permitidos (ajusta según tu lógica de negocio)
            var estadosPermitidos = new[] { "PENDIENTE", "ASIGNADO", "PROCESO", "ENVIADO", "CANCELADO" };
            if (!estadosPermitidos.Contains(request.Estado.ToUpper()))
            {
                return BadRequest($"Invalid estado. Allowed values: {string.Join(", ", estadosPermitidos)}");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si el pedido existe (Referencia a 'pedidos_vidrios')
                    string checkSql = "SELECT COUNT(*) FROM pedidos_vidrios WHERE id = @Id";
                    using (var checkCmd = new NpgsqlCommand(checkSql, connection))
                    {
                        checkCmd.Parameters.AddWithValue("Id", id);
                        var exists = (long)await checkCmd.ExecuteScalarAsync() > 0;

                        if (!exists)
                        {
                            return NotFound($"Vidrio pedido with ID {id} not found.");
                        }
                    }

                    // Actualizar el estado (Referencia a 'pedidos_vidrios')
                    string updateSql = @"
                        UPDATE pedidos_vidrios
                        SET estado = @Estado, fecha_modificacion = @FechaModificacion
                        WHERE id = @Id";

                    using (var updateCmd = new NpgsqlCommand(updateSql, connection))
                    {
                        updateCmd.Parameters.AddWithValue("Id", id);
                        updateCmd.Parameters.AddWithValue("Estado", request.Estado.ToUpper());
                        updateCmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow);

                        var rowsAffected = await updateCmd.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok(new
                            {
                                message = "Vidrio pedido status updated successfully",
                                id = id,
                                newStatus = request.Estado.ToUpper(),
                                updatedAt = DateTime.UtcNow
                            });
                        }
                        else
                        {
                            return StatusCode(500, "Failed to update vidrio pedido status.");
                        }
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error updating vidrio pedido status: {ex.Message}");
                return StatusCode(500, $"Database error while updating vidrio pedido status: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating vidrio pedido status: {ex.Message}");
                return StatusCode(500, $"Internal server error while updating vidrio pedido status: {ex.Message}");
            }
        }

        public class VidrioPedidoRequest
        {
            public int IdVidrio { get; set; } // Corresponds to 'idvidrio' in the DB (was IdOil)
            public int Cantidad { get; set; }
            public int IdUsuario { get; set; }
        }


        public class UpdateVidrioPedidoStatusRequest
        {
            public string Estado { get; set; }
        }

        [HttpPost("oil-pedido-request")]
        public async Task<IActionResult> CreateOilPedidoRequest([FromBody] OilPedidoRequest request)
        {
            if (request == null || request.IdOil <= 0 || request.Cantidad <= 0)
            {
                return BadRequest("Invalid oil pedido request data. Oil ID and quantity are required and must be positive.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO pedidos_oil (idoil, cantidad, fecha, fecha_modificacion, estado, idusuario)
                        VALUES (@IdOil, @Cantidad, @Fecha, @FechaModificacion, @Estado, @IdUsuario)
                        RETURNING id;"; // Changed to 'id' as per your table schema

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdOil", request.IdOil);
                        cmd.Parameters.AddWithValue("Cantidad", request.Cantidad);
                        cmd.Parameters.AddWithValue("Fecha", DateTime.UtcNow); // Set creation date
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow); // Set modification date on creation
                        cmd.Parameters.AddWithValue("Estado", "PENDIENTE"); // Default status for a new request
                        cmd.Parameters.AddWithValue("IdUsuario", request.IdUsuario);

                        var newRequestId = (int)await cmd.ExecuteScalarAsync();
                        return CreatedAtAction(nameof(CreateOilPedidoRequest), new { id = newRequestId }, request);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error creating oil pedido request: {ex.Message}");
                if (ex.SqlState == "23503") // Foreign key violation (e.g., idoil not found)
                {
                    return BadRequest("Invalid Oil ID. The specified oil does not exist.");
                }
                return StatusCode(500, $"Internal server error while creating oil pedido request: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating oil pedido request: {ex.Message}");
                return StatusCode(500, $"Internal server error while creating oil pedido request: {ex.Message}");
            }
        }

        // Define the OilPedidoRequest class here or in a separate Models folder
        // Ensure this matches the new table schema and client payload

        [HttpPut("oil-pedido-request/{id}")]
        public async Task<IActionResult> UpdateOilPedidoStatus(int id, [FromBody] UpdateOilPedidoStatusRequest request)
        {
            if (id <= 0)
            {
                return BadRequest("Invalid pedido ID. ID must be positive.");
            }

            if (request == null || string.IsNullOrWhiteSpace(request.Estado))
            {
                return BadRequest("Invalid request data. Estado is required.");
            }

            // Validar estados permitidos (ajusta según tu lógica de negocio)
            var estadosPermitidos = new[] { "PENDIENTE", "ASIGNADO", "PROCESO", "ENVIADO", "CANCELADO" };
            if (!estadosPermitidos.Contains(request.Estado.ToUpper()))
            {
                return BadRequest($"Invalid estado. Allowed values: {string.Join(", ", estadosPermitidos)}");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si el pedido existe
                    string checkSql = "SELECT COUNT(*) FROM pedidos_oil WHERE id = @Id";
                    using (var checkCmd = new NpgsqlCommand(checkSql, connection))
                    {
                        checkCmd.Parameters.AddWithValue("Id", id);
                        var exists = (long)await checkCmd.ExecuteScalarAsync() > 0;

                        if (!exists)
                        {
                            return NotFound($"Oil pedido with ID {id} not found.");
                        }
                    }

                    // Actualizar el estado
                    string updateSql = @"
                UPDATE pedidos_oil 
                SET estado = @Estado, fecha_modificacion = @FechaModificacion
                WHERE id = @Id";

                    using (var updateCmd = new NpgsqlCommand(updateSql, connection))
                    {
                        updateCmd.Parameters.AddWithValue("Id", id);
                        updateCmd.Parameters.AddWithValue("Estado", request.Estado.ToUpper());
                        updateCmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow);

                        var rowsAffected = await updateCmd.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok(new
                            {
                                message = "Oil pedido status updated successfully",
                                id = id,
                                newStatus = request.Estado.ToUpper(),
                                updatedAt = DateTime.UtcNow
                            });
                        }
                        else
                        {
                            return StatusCode(500, "Failed to update oil pedido status.");
                        }
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error updating oil pedido status: {ex.Message}");
                return StatusCode(500, $"Database error while updating oil pedido status: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating oil pedido status: {ex.Message}");
                return StatusCode(500, $"Internal server error while updating oil pedido status: {ex.Message}");
            }
        }

        // Clase para el request del update
        public class UpdateOilPedidoStatusRequest
        {
            public string Estado { get; set; }
        }
        public class OilPedidoRequest
        {
            public int IdOil { get; set; } // Corresponds to 'idoil' in the DB
            public int Cantidad { get; set; }
            public int IdUsuario { get; set; }
            // Corresponds to 'cantidad' in the DB
            // No need for Codigo, Descripcion, Presentacion, IdProveedor here, as
            // the client (oilusped.component.ts) will send IdOil directly.
            // The API will set Fecha, FechaModificacion, Estado.
        }

        [HttpPost("filter-pedido-request")]
        public async Task<IActionResult> CreateFilterPedidoRequest([FromBody] FilterPedidoRequest request)
        {
            if (request == null || request.IdFilter <= 0 || request.Cantidad <= 0)
            {
                return BadRequest("Invalid oil pedido request data. Oil ID and quantity are required and must be positive.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO pedidos_filter (idfilter, cantidad, fecha, fecha_modificacion, estado, idusuario)
                        VALUES (@IdFilter, @Cantidad, @Fecha, @FechaModificacion, @Estado, @IdUsuario)
                        RETURNING id;"; // Changed to 'id' as per your table schema

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdFilter", request.IdFilter);
                        cmd.Parameters.AddWithValue("Cantidad", request.Cantidad);
                        cmd.Parameters.AddWithValue("Fecha", DateTime.UtcNow); // Set creation date
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow); // Set modification date on creation
                        cmd.Parameters.AddWithValue("Estado", "PENDIENTE"); // Default status for a new request
                        cmd.Parameters.AddWithValue("IdUsuario", request.IdUsuario);

                        var newRequestId = (int)await cmd.ExecuteScalarAsync();
                        return CreatedAtAction(nameof(CreateOilPedidoRequest), new { id = newRequestId }, request);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error creating filter pedido request: {ex.Message}");
                if (ex.SqlState == "23503") // Foreign key violation (e.g., idoil not found)
                {
                    return BadRequest("Invalid Oil ID. The specified filter does not exist.");
                }
                return StatusCode(500, $"Internal server error while creating filter pedido request: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating filter pedido request: {ex.Message}");
                return StatusCode(500, $"Internal server error while creating filter pedido request: {ex.Message}");
            }
        }

        // Define the OilPedidoRequest class here or in a separate Models folder
        // Ensure this matches the new table schema and client payload
        public class FilterPedidoRequest
        {
            public int IdFilter { get; set; } // Corresponds to 'idoil' in the DB
            public int Cantidad { get; set; }
            public int IdUsuario { get; set; }
            // Corresponds to 'cantidad' in the DB
            // No need for Codigo, Descripcion, Presentacion, IdProveedor here, as
            // the client (oilusped.component.ts) will send IdOil directly.
            // The API will set Fecha, FechaModificacion, Estado.
        }

        [HttpPut("filter-pedido-request/{id}")]
        public async Task<IActionResult> UpdateFuilterPedidoStatus(int id, [FromBody] UpdateFilterPedidoStatusRequest request)
        {
            if (id <= 0)
            {
                return BadRequest("Invalid pedido ID. ID must be positive.");
            }

            if (request == null || string.IsNullOrWhiteSpace(request.Estado))
            {
                return BadRequest("Invalid request data. Estado is required.");
            }

            // Validar estados permitidos (ajusta según tu lógica de negocio)
            var estadosPermitidos = new[] { "PENDIENTE", "ASIGNADO", "PROCESO", "ENVIADO", "CANCELADO" };
            if (!estadosPermitidos.Contains(request.Estado.ToUpper()))
            {
                return BadRequest($"Invalid estado. Allowed values: {string.Join(", ", estadosPermitidos)}");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si el pedido existe
                    string checkSql = "SELECT COUNT(*) FROM pedidos_filter WHERE id = @Id";
                    using (var checkCmd = new NpgsqlCommand(checkSql, connection))
                    {
                        checkCmd.Parameters.AddWithValue("Id", id);
                        var exists = (long)await checkCmd.ExecuteScalarAsync() > 0;

                        if (!exists)
                        {
                            return NotFound($"Filter pedido with ID {id} not found.");
                        }
                    }

                    // Actualizar el estado
                    string updateSql = @"
                UPDATE pedidos_filter 
                SET estado = @Estado, fecha_modificacion = @FechaModificacion
                WHERE id = @Id";

                    using (var updateCmd = new NpgsqlCommand(updateSql, connection))
                    {
                        updateCmd.Parameters.AddWithValue("Id", id);
                        updateCmd.Parameters.AddWithValue("Estado", request.Estado.ToUpper());
                        updateCmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow);

                        var rowsAffected = await updateCmd.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok(new
                            {
                                message = "Filter pedido status updated successfully",
                                id = id,
                                newStatus = request.Estado.ToUpper(),
                                updatedAt = DateTime.UtcNow
                            });
                        }
                        else
                        {
                            return StatusCode(500, "Failed to update filter pedido status.");
                        }
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error updating filter pedido status: {ex.Message}");
                return StatusCode(500, $"Database error while updating filter pedido status: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating filter pedido status: {ex.Message}");
                return StatusCode(500, $"Internal server error while updating filter pedido status: {ex.Message}");
            }
        }

        // Clase para el request del update
        public class UpdateFilterPedidoStatusRequest
        {
            public string Estado { get; set; }
        }

        [HttpPost("insumo-pedido-request")]
        public async Task<IActionResult> CreateInsumoPedidoRequest([FromBody] InsumoPedidoRequest request)
        {
            if (request == null || request.IdInsumo <= 0 || request.Cantidad <= 0)
            {
                return BadRequest("Invalid oil pedido request data. Oil ID and quantity are required and must be positive.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string sql = @"
                        INSERT INTO pedidos_insumos (idinsumo, cantidad, fecha, fecha_modificacion, estado, idusuario)
                        VALUES (@IdInsumo, @Cantidad, @Fecha, @FechaModificacion, @Estado, @IdUsuario)
                        RETURNING id;"; // Changed to 'id' as per your table schema

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdInsumo", request.IdInsumo);
                        cmd.Parameters.AddWithValue("Cantidad", request.Cantidad);
                        cmd.Parameters.AddWithValue("Fecha", DateTime.UtcNow); // Set creation date
                        cmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow); // Set modification date on creation
                        cmd.Parameters.AddWithValue("Estado", "PENDIENTE"); // Default status for a new request
                        cmd.Parameters.AddWithValue("IdUsuario", request.IdUsuario);

                        var newRequestId = (int)await cmd.ExecuteScalarAsync();
                        return CreatedAtAction(nameof(CreateOilPedidoRequest), new { id = newRequestId }, request);
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error creating insumo pedido request: {ex.Message}");
                if (ex.SqlState == "23503") // Foreign key violation (e.g., idoil not found)
                {
                    return BadRequest("Invalid Oil ID. The specified insumos does not exist.");
                }
                return StatusCode(500, $"Internal server error while creating insumos pedido request: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating insumos pedido request: {ex.Message}");
                return StatusCode(500, $"Internal server error while creating insumos pedido request: {ex.Message}");
            }
        }

        // Define the OilPedidoRequest class here or in a separate Models folder
        // Ensure this matches the new table schema and client payload
        public class InsumoPedidoRequest
        {
            public int IdInsumo { get; set; } // Corresponds to 'idoil' in the DB
            public int Cantidad { get; set; }
            public int IdUsuario { get; set; }
            // Corresponds to 'cantidad' in the DB
            // No need for Codigo, Descripcion, Presentacion, IdProveedor here, as
            // the client (oilusped.component.ts) will send IdOil directly.
            // The API will set Fecha, FechaModificacion, Estado.
        }

        [HttpPut("insumo-pedido-request/{id}")]
        public async Task<IActionResult> UpdateInsumoPedidoStatus(int id, [FromBody] UpdateInsumoPedidoStatusRequest request)
        {
            if (id <= 0)
            {
                return BadRequest("Invalid pedido ID. ID must be positive.");
            }

            if (request == null || string.IsNullOrWhiteSpace(request.Estado))
            {
                return BadRequest("Invalid request data. Estado is required.");
            }

            // Validar estados permitidos (ajusta según tu lógica de negocio)
            var estadosPermitidos = new[] { "PENDIENTE", "ASIGNADO", "PROCESO", "ENVIADO", "CANCELADO" };
            if (!estadosPermitidos.Contains(request.Estado.ToUpper()))
            {
                return BadRequest($"Invalid estado. Allowed values: {string.Join(", ", estadosPermitidos)}");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si el pedido existe
                    string checkSql = "SELECT COUNT(*) FROM pedidos_insumos WHERE id = @Id";
                    using (var checkCmd = new NpgsqlCommand(checkSql, connection))
                    {
                        checkCmd.Parameters.AddWithValue("Id", id);
                        var exists = (long)await checkCmd.ExecuteScalarAsync() > 0;

                        if (!exists)
                        {
                            return NotFound($"Insumos pedido with ID {id} not found.");
                        }
                    }

                    // Actualizar el estado
                    string updateSql = @"
                UPDATE pedidos_insumos 
                SET estado = @Estado, fecha_modificacion = @FechaModificacion
                WHERE id = @Id";

                    using (var updateCmd = new NpgsqlCommand(updateSql, connection))
                    {
                        updateCmd.Parameters.AddWithValue("Id", id);
                        updateCmd.Parameters.AddWithValue("Estado", request.Estado.ToUpper());
                        updateCmd.Parameters.AddWithValue("FechaModificacion", DateTime.UtcNow);

                        var rowsAffected = await updateCmd.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            return Ok(new
                            {
                                message = "Insumos pedido status updated successfully",
                                id = id,
                                newStatus = request.Estado.ToUpper(),
                                updatedAt = DateTime.UtcNow
                            });
                        }
                        else
                        {
                            return StatusCode(500, "Failed to update insumos pedido status.");
                        }
                    }
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error updating insumos pedido status: {ex.Message}");
                return StatusCode(500, $"Database error while updating insumos pedido status: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating insumos pedido status: {ex.Message}");
                return StatusCode(500, $"Internal server error while updating insumos pedido status: {ex.Message}");
            }
        }

        // Clase para el request del update
        public class UpdateInsumoPedidoStatusRequest
        {
            public string Estado { get; set; }
        }

        /*       
       [HttpGet("pedidos-vidrios-by-user/{idUsuario}")] // Endpoint actualizado
           public async Task<IActionResult> GetPedidosVidriosByUserId(int idUsuario)
           {
               List<PedidoVidrioDetail> pedidos = new List<PedidoVidrioDetail>(); // Lista actualizada

               if (idUsuario <= 0)
               {
                   return BadRequest("User ID must be a positive value.");
               }

               try
               {
                   using (var connection = new NpgsqlConnection(_connectionString))
                   {
                       await connection.OpenAsync();

                       // Consulta SQL adaptada a las tablas 'pedidos_vidrios' y 'vidrios'
                       string sql = @"
                       SELECT
                           pv.id AS IdPedido,
                           pv.idvidrio AS IdVidrio,                -- Columna actualizada
                           pv.cantidad AS CantidadSolicitada,
                           pv.fecha AS FechaPedido,
                           pv.fecha_modificacion AS FechaModificacionPedido,
                           pv.estado AS EstadoPedido,
                           v.codigo_vidrio AS CodigoVidrio,        -- Columna actualizada
                           v.descripcion AS DescripcionVidrio,     -- Alias actualizado
                           v.dimensiones AS DimensionesVidrio,     -- Columna Presentacion renombrada
                           v.grosor_mm AS GrosorVidrio,            -- Columna nueva añadida
                           v.tipo_vidrio AS TipoVidrio,            -- Columna nueva añadida
                           v.id_proveedor AS IdProveedor,          -- Columna actualizada
                           pr.nombre AS NombreProveedor,           -- Asumo JOIN con 'proveedores' y columna 'nombre'
                           pv.idusuario AS IdUsuarioSolicitante 
                       FROM pedidos_vidrios pv                      -- Tabla actualizada
                       JOIN vidrios v ON pv.idvidrio = v.id        -- Tabla e ID actualizados
                       JOIN proveedores pr ON v.id_proveedor = pr.id -- Asumo 'proveedores'
                       WHERE pv.idusuario = @IdUsuario
                       ORDER BY pv.id ASC;";

                       using (var cmd = new NpgsqlCommand(sql, connection))
                       {
                           cmd.Parameters.AddWithValue("IdUsuario", idUsuario);

                           using (var reader = await cmd.ExecuteReaderAsync())
                           {
                               while (await reader.ReadAsync())
                               {
                                   // Mapeo de datos con los nuevos nombres de columna
                                   pedidos.Add(new PedidoVidrioDetail // Modelo actualizado
                                   {
                                       IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                       IdVidrio = reader.GetInt32(reader.GetOrdinal("IdVidrio")),
                                       CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                       FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                       FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                       EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),

                                       // Datos del Vidrio (Item)
                                       CodigoVidrio = reader.GetString(reader.GetOrdinal("CodigoVidrio")),
                                       DescripcionVidrio = reader.GetString(reader.GetOrdinal("DescripcionVidrio")),
                                       DimensionesVidrio = reader.IsDBNull(reader.GetOrdinal("DimensionesVidrio")) ? null : reader.GetString(reader.GetOrdinal("DimensionesVidrio")),
                                       GrosorVidrio = reader.IsDBNull(reader.GetOrdinal("GrosorVidrio")) ? 0 : reader.GetDecimal(reader.GetOrdinal("GrosorVidrio")),
                                       TipoVidrio = reader.IsDBNull(reader.GetOrdinal("TipoVidrio")) ? null : reader.GetString(reader.GetOrdinal("TipoVidrio")),

                                       // Datos del Proveedor/Usuario
                                       IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                       NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                       IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante"))
                                   });
                               }
                           }
                       }
                   }
                   return Ok(pedidos);
               }
               catch (PostgresException ex)
               {
                   Console.WriteLine($"Database error retrieving vidrio pedidos for user {idUsuario}: {ex.Message}");
                   return StatusCode(500, $"Internal server error: {ex.Message}");
               }
               catch (Exception ex)
               {
                   Console.WriteLine($"Error retrieving vidrio pedidos for user {idUsuario}: {ex.Message}");
                   return StatusCode(500, $"Internal server error: {ex.Message}");
               }
           }*/

        [HttpGet("pedidos-vidrios-by-user/{idUsuario}")]
        public async Task<IActionResult> GetPedidosVidriosByUserId(int idUsuario)
        {
            List<PedidoVidrioDetail1> pedidos = new List<PedidoVidrioDetail1>();

            if (idUsuario <= 0)
            {
                return BadRequest("User ID must be a positive value.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Consulta SQL corregida basada en la estructura real de las tablas
                    string sql = @"
            SELECT
                pv.id AS IdPedido,
                pv.idvidrio AS IdVidrio,
                pv.cantidad AS CantidadSolicitada,
                pv.ancho AS AnchoPedido,
                pv.alto AS AltoPedido,
                pv.tipo_vidrio AS TipoVidrioPedido,
                pv.fecha AS FechaPedido,
                pv.fecha_modificacion AS FechaModificacionPedido,
                pv.estado AS EstadoPedido,
                pv.idusuario AS IdUsuarioSolicitante,
                v.codigo_vidrio AS CodigoVidrio,
                v.descripcion AS DescripcionVidrio,
                v.dimensiones AS DimensionesVidrio,
                v.grosor_mm AS GrosorVidrio,
                v.tipo_vidrio AS TipoVidrio,
                v.estado AS EstadoVidrio,
                v.id_proveedor AS IdProveedor,
                pr.nombre_proveedor AS NombreProveedor
            FROM pedidos_vidrios pv
            INNER JOIN vidrios v ON pv.idvidrio = v.id
            LEFT JOIN proveedores_oil pr ON v.id_proveedor = pr.id_proveedor
            WHERE pv.idusuario = @IdUsuario
            ORDER BY pv.fecha DESC, pv.id DESC;";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdUsuario", idUsuario);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoVidrioDetail1
                                {
                                    // Datos del Pedido
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdVidrio = reader.GetInt32(reader.GetOrdinal("IdVidrio")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),

                                    // Dimensiones solicitadas en el pedido
                                    AnchoPedido = reader.IsDBNull(reader.GetOrdinal("AnchoPedido"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("AnchoPedido")),
                                    AltoPedido = reader.IsDBNull(reader.GetOrdinal("AltoPedido"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("AltoPedido")),
                                    TipoVidrioPedido = reader.IsDBNull(reader.GetOrdinal("TipoVidrioPedido"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("TipoVidrioPedido")),

                                    // Fechas y estado del pedido
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),

                                    // Datos del Vidrio (Catálogo)
                                    CodigoVidrio = reader.GetString(reader.GetOrdinal("CodigoVidrio")),
                                    DescripcionVidrio = reader.GetString(reader.GetOrdinal("DescripcionVidrio")),
                                    DimensionesVidrio = reader.IsDBNull(reader.GetOrdinal("DimensionesVidrio"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("DimensionesVidrio")),
                                    GrosorVidrio = reader.IsDBNull(reader.GetOrdinal("GrosorVidrio"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("GrosorVidrio")),
                                    TipoVidrio = reader.IsDBNull(reader.GetOrdinal("TipoVidrio"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("TipoVidrio")),
                                    EstadoVidrio = reader.IsDBNull(reader.GetOrdinal("EstadoVidrio"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("EstadoVidrio")),

                                    // Datos del Proveedor
                                    IdProveedor = reader.IsDBNull(reader.GetOrdinal("IdProveedor"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.IsDBNull(reader.GetOrdinal("NombreProveedor"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("NombreProveedor"))
                                });
                            }
                        }
                    }

                    if (pedidos.Count == 0)
                    {
                        return Ok(new { message = "No se encontraron pedidos para este usuario", data = pedidos });
                    }

                    return Ok(pedidos);
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving vidrio pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, new
                {
                    error = "Error al consultar la base de datos",
                    message = ex.Message,
                    detail = ex.Detail
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving vidrio pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, new
                {
                    error = "Internal server error",
                    message = ex.Message
                });
            }
        }

        public class PedidoVidrioDetail1
        {
            // Información del Pedido
            public int IdPedido { get; set; }
            public int IdVidrio { get; set; }
            public int CantidadSolicitada { get; set; }

            // Dimensiones solicitadas en el pedido (pueden ser personalizadas)
            public decimal? AnchoPedido { get; set; }
            public decimal? AltoPedido { get; set; }
            public string? TipoVidrioPedido { get; set; }

            // Fechas y estado del pedido
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; } = string.Empty;
            public int IdUsuarioSolicitante { get; set; }

            // Información del Vidrio (del catálogo)
            public string CodigoVidrio { get; set; } = string.Empty;
            public string DescripcionVidrio { get; set; } = string.Empty;
            public string? DimensionesVidrio { get; set; }
            public decimal? GrosorVidrio { get; set; }
            public string? TipoVidrio { get; set; }
            public string? EstadoVidrio { get; set; }

            // Información del Proveedor
            public int? IdProveedor { get; set; }
            public string? NombreProveedor { get; set; }
        }

        public class PedidoVidrioDetail2
        {
            public int IdPedido { get; set; }
            public int IdVidrio { get; set; }
            public int CantidadSolicitada { get; set; }
            public decimal? Ancho { get; set; }
            public decimal? Alto { get; set; }
            public string? TipoVidrio { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public string CodigoVidrio { get; set; }
            public string? DescripcionVidrio { get; set; }
            public string? DimensionesVidrio { get; set; }
            public decimal? GrosorMm { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public int IdUsuarioSolicitante { get; set; }
            public string NombreUsuarioSolicitante { get; set; }
            public string Agencia { get; set; }
        }


        [HttpGet("pedidos-oil-by-user/{idUsuario}")] // New route for clarity
        public async Task<IActionResult> GetPedidosOilByUserId(int idUsuario)
        {
            List<PedidoOilDetail> pedidos = new List<PedidoOilDetail>();

            if (idUsuario <= 0)
            {
                return BadRequest("User ID must be a positive value.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Simplified SQL query to filter only by idusuario
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idoil AS IdOil,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoOil,
                            o.descripcion AS DescripcionOil,
                            o.presentacion AS PresentacionOil,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor,
                            po.idusuario AS IdUsuarioSolicitante -- Assuming this column exists in pedidos_oil
                        FROM pedidos_oil po
                        JOIN oil o ON po.idoil = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        WHERE po.idusuario = @IdUsuario
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdUsuario", idUsuario);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-filter-by-user/{idUsuario}")] // New route for clarity
        public async Task<IActionResult> GetPedidosFilterByUserId(int idUsuario)
        {
            List<PedidoFilterDetail> pedidos = new List<PedidoFilterDetail>();

            if (idUsuario <= 0)
            {
                return BadRequest("User ID must be a positive value.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Simplified SQL query to filter only by idusuario
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idfilter AS IdFilter,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoFilter,
                            o.descripcion AS DescripcionFilter,
                            o.presentacion AS PresentacionFilter,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor,
                            po.idusuario AS IdUsuarioSolicitante -- Assuming this column exists in pedidos_filter
                        FROM pedidos_filter po
                        JOIN filter o ON po.idfilter = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        WHERE po.idusuario = @IdUsuario
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdUsuario", idUsuario);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoFilterDetail
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdFilter = reader.GetInt32(reader.GetOrdinal("IdFilter")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoFilter = reader.GetString(reader.GetOrdinal("CodigoFilter")),
                                    DescripcionFilter = reader.GetString(reader.GetOrdinal("DescripcionFilter")),
                                    PresentacionFilter = reader.IsDBNull(reader.GetOrdinal("PresentacionFilter")) ? null : reader.GetString(reader.GetOrdinal("PresentacionFilter")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-insumo-by-user/{idUsuario}")] // New route for clarity
        public async Task<IActionResult> GetPedidosInsumoByUserId(int idUsuario)
        {
            List<PedidoInsumoDetail> pedidos = new List<PedidoInsumoDetail>();

            if (idUsuario <= 0)
            {
                return BadRequest("User ID must be a positive value.");
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Simplified SQL query to filter only by idusuario
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idinsumo AS IdInsumo,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoInsumo,
                            o.descripcion AS DescripcionInsumo,
                            o.presentacion AS PresentacionInsumo,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor,
                            po.idusuario AS IdUsuarioSolicitante -- Assuming this column exists in pedidos_filter
                        FROM pedidos_insumos po
                        JOIN insumos o ON po.idinsumo = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        WHERE po.idusuario = @IdUsuario
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("IdUsuario", idUsuario);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoInsumoDetail
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdInsumo = reader.GetInt32(reader.GetOrdinal("IdInsumo")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoInsumo = reader.GetString(reader.GetOrdinal("CodigoInsumo")),
                                    DescripcionInsumo = reader.GetString(reader.GetOrdinal("DescripcionInsumo")),
                                    PresentacionInsumo = reader.IsDBNull(reader.GetOrdinal("PresentacionInsumo")) ? null : reader.GetString(reader.GetOrdinal("PresentacionInsumo")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumo pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumo pedidos for user {idUsuario}: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("pedidos-oil-all")] // Route remains the same
        public async Task<IActionResult> GetPedidosOilAll()
        {
            List<PedidoOilDetail1> pedidos = new List<PedidoOilDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idoil AS IdOil,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoOil,
                            o.descripcion AS DescripcionOil,
                            o.presentacion AS PresentacionOil,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante -- Joined from usuarios table
                        FROM pedidos_oil po
                        JOIN oil o ON po.idoil = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'PENDIENTE'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")) // Map the user's name
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-oil-all-asignado")] // Route remains the same
        public async Task<IActionResult> GetPedidosOilAllAsignado()
        {
            List<PedidoOilDetail1> pedidos = new List<PedidoOilDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idoil AS IdOil,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoOil,
                            o.descripcion AS DescripcionOil,
                            o.presentacion AS PresentacionOil,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_oil po
                        JOIN oil o ON po.idoil = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ASIGNADO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),// Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-oil-all-asignadoPro")] // Route remains the same
        public async Task<IActionResult> GetPedidosOilAllAsignadoPro()
        {
            List<PedidoOilDetail1> pedidos = new List<PedidoOilDetail1>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idoil AS IdOil,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoOil,
                            o.descripcion AS DescripcionOil,
                            o.presentacion AS PresentacionOil,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante -- Joined from usuarios table
                        FROM pedidos_oil po
                        JOIN oil o ON po.idoil = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ASIGNADO' and pr.nombre_proveedor='AUTOVENTAS WAY'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")) // Map the user's name
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-oil-all-asignadoPro1")]
        public async Task<IActionResult> GetPedidosOilAllAsignadoPro1([FromQuery] string nombreProveedor)
        {
            List<PedidoOilDetail1> pedidos = new List<PedidoOilDetail1>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Base SQL query - construcción dinámica basada en si hay filtro o no
                    string sql;
                    if (!string.IsNullOrWhiteSpace(nombreProveedor))
                    {
                        sql = @"
                SELECT
                    po.id AS IdPedido,
                    po.idoil AS IdOil,
                    po.cantidad AS CantidadSolicitada,
                    po.fecha AS FechaPedido,
                    po.fecha_modificacion AS FechaModificacionPedido,
                    po.estado AS EstadoPedido,
                    o.codigo AS CodigoOil,
                    o.descripcion AS DescripcionOil,
                    o.presentacion AS PresentacionOil,
                    o.idproveedor AS IdProveedor,
                    pr.nombre_proveedor AS NombreProveedor,
                    po.idusuario AS IdUsuarioSolicitante,
                    u.username AS NombreUsuarioSolicitante, 
                    u.agencia AS UsuarioAgencia
                FROM pedidos_oil po
                JOIN oil o ON po.idoil = o.id
                JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                JOIN usuarios u ON po.idusuario = u.idusimport
                WHERE po.estado != 'PENDIENTE' AND UPPER(pr.nombre_proveedor) = UPPER(@nombreProveedor)
                ORDER BY po.id ASC";
                    }
                    else
                    {
                        sql = @"
                SELECT
                    po.id AS IdPedido,
                    po.idoil AS IdOil,
                    po.cantidad AS CantidadSolicitada,
                    po.fecha AS FechaPedido,
                    po.fecha_modificacion AS FechaModificacionPedido,
                    po.estado AS EstadoPedido,
                    o.codigo AS CodigoOil,
                    o.descripcion AS DescripcionOil,
                    o.presentacion AS PresentacionOil,
                    o.idproveedor AS IdProveedor,
                    pr.nombre_proveedor AS NombreProveedor,
                    po.idusuario AS IdUsuarioSolicitante,
                    u.username AS NombreUsuarioSolicitante,
                    u.agencia AS UsuarioAgencia
                FROM pedidos_oil po
                JOIN oil o ON po.idoil = o.id
                JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                JOIN usuarios u ON po.idusuario = u.idusimport
                WHERE po.estado != 'PENDIENTE'
                ORDER BY po.id ASC";
                    }

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        // Add parameter only if provider name is specified
                        if (!string.IsNullOrWhiteSpace(nombreProveedor))
                        {
                            cmd.Parameters.AddWithValue("@nombreProveedor", nombreProveedor.Trim());
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia")),
                                });
                            }
                        }
                    }
                }

                return Ok(new
                {
                    TotalPedidos = pedidos.Count,
                    FiltroProveedor = nombreProveedor ?? "Sin filtro",
                    Pedidos = pedidos
                });
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-filter-all-asignadoPro1")]
        public async Task<IActionResult> GetPedidosFilterAllAsignadoPro1([FromQuery] string? nombreProveedor = null)
        {
            List<PedidoFilterDetail1> pedidos = new List<PedidoFilterDetail1>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Base SQL query
                    string sql = @"
                SELECT
                    po.id AS IdPedido,
                    po.idfilter AS IdFilter,
                    po.cantidad AS CantidadSolicitada,
                    po.fecha AS FechaPedido,
                    po.fecha_modificacion AS FechaModificacionPedido,
                    po.estado AS EstadoPedido,
                    o.codigo AS CodigoFilter,
                    o.descripcion AS DescripcionFilter,
                    o.presentacion AS PresentacionFilter,
                    o.idproveedor AS IdProveedor,
                    pr.nombre_proveedor AS NombreProveedor,
                    po.idusuario AS IdUsuarioSolicitante,
                    u.username AS NombreUsuarioSolicitante,
                    u.agencia AS UsuarioAgencia
                FROM pedidos_filter po
                JOIN filter o ON po.idfilter = o.id
                JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                JOIN usuarios u ON po.idusuario = u.idusimport
                WHERE po.estado != 'PENDIENTE'";

                    // Add provider filter if specified
                    if (!string.IsNullOrWhiteSpace(nombreProveedor))
                    {
                        sql += " AND UPPER(pr.nombre_proveedor) = UPPER(@nombreProveedor)";
                    }

                    sql += " ORDER BY po.id ASC";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        // Add parameter if provider name is specified
                        if (!string.IsNullOrWhiteSpace(nombreProveedor))
                        {
                            cmd.Parameters.AddWithValue("@nombreProveedor", nombreProveedor.Trim());
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoFilterDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdFilter = reader.GetInt32(reader.GetOrdinal("IdFilter")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoFilter = reader.GetString(reader.GetOrdinal("CodigoFilter")),
                                    DescripcionFilter = reader.GetString(reader.GetOrdinal("DescripcionFilter")),
                                    PresentacionFilter = reader.IsDBNull(reader.GetOrdinal("PresentacionFilter")) ? null : reader.GetString(reader.GetOrdinal("PresentacionFilter")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia")),
                                });
                            }
                        }
                    }
                }

                return Ok(new
                {
                    TotalPedidos = pedidos.Count,
                    FiltroProveedor = nombreProveedor ?? "Sin filtro",
                    Pedidos = pedidos
                });
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving filter pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving filter pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-insumos-all-asignadoPro1")]
        public async Task<IActionResult> GetPedidosInsumosAllAsignadoPro1([FromQuery] string? nombreProveedor = null)
        {
            List<PedidoInsumoDetail1> pedidos = new List<PedidoInsumoDetail1>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Base SQL query
                    string sql = @"
                SELECT
                    po.id AS IdPedido,
                    po.idinsumo AS IdInsumo,
                    po.cantidad AS CantidadSolicitada,
                    po.fecha AS FechaPedido,
                    po.fecha_modificacion AS FechaModificacionPedido,
                    po.estado AS EstadoPedido,
                    o.codigo AS CodigoInsumo,
                    o.descripcion AS DescripcionInsumo,
                    o.presentacion AS PresentacionInsumo,
                    o.idproveedor AS IdProveedor,
                    pr.nombre_proveedor AS NombreProveedor,
                    po.idusuario AS IdUsuarioSolicitante,
                    u.username AS NombreUsuarioSolicitante,
                    u.agencia AS UsuarioAgencia
                FROM pedidos_insumos po
                JOIN insumos o ON po.idinsumo = o.id
                JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                JOIN usuarios u ON po.idusuario = u.idusimport
                WHERE po.estado != 'PENDIENTE'";

                    // Add provider filter if specified
                    if (!string.IsNullOrWhiteSpace(nombreProveedor))
                    {
                        sql += " AND UPPER(pr.nombre_proveedor) = UPPER(@nombreProveedor)";
                    }

                    sql += " ORDER BY po.id ASC";

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        // Add parameter if provider name is specified
                        if (!string.IsNullOrWhiteSpace(nombreProveedor))
                        {
                            cmd.Parameters.AddWithValue("@nombreProveedor", nombreProveedor.Trim());
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoInsumoDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdInsumo = reader.GetInt32(reader.GetOrdinal("IdInsumo")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoInsumo = reader.GetString(reader.GetOrdinal("CodigoInsumo")),
                                    DescripcionInsumo = reader.GetString(reader.GetOrdinal("DescripcionInsumo")),
                                    PresentacionInsumo = reader.IsDBNull(reader.GetOrdinal("PresentacionInsumo")) ? null : reader.GetString(reader.GetOrdinal("PresentacionInsumo")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia")),
                                });
                            }
                        }
                    }
                }

                return Ok(new
                {
                    TotalPedidos = pedidos.Count,
                    InsumoProveedor = nombreProveedor ?? "Sin filtro",
                    Pedidos = pedidos
                });
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumo pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumo pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-vidrios-all-asignadoPro1")]
        public async Task<IActionResult> GetPedidosVidriosAllAsignadoPro1(
      [FromQuery] string? nombreProveedor = null)
        {
            const string sql = @"
                SELECT  pv.id                                    AS IdPedido,
                        pv.idvidrio                              AS IdVidrio,
                        pv.cantidad                              AS CantidadSolicitada,
                        pv.fecha                                 AS FechaPedido,
                        pv.fecha_modificacion                    AS FechaModificacionPedido,
                        pv.estado                                AS EstadoPedido,
                        v.codigo_vidrio                          AS CodigoVidrio,
                        v.descripcion                            AS DescripcionVidrio,
                        v.dimensiones                            AS Dimensiones,
                        v.id_proveedor                           AS IdProveedor,
                        COALESCE(pr.nombre_proveedor,'SIN PROV') AS NombreProveedor,
                        pv.idusuario                             AS IdUsuarioSolicitante,
                        u.username                               AS NombreUsuarioSolicitante,
                        u.agencia                                AS UsuarioAgencia
                FROM   pedidos_vidrios pv
                JOIN   vidrios         v  ON v.id = pv.idvidrio
                LEFT JOIN proveedores_oil pr ON pr.id_proveedor = v.id_proveedor
                LEFT JOIN usuarios         u  ON u.idusimport   = pv.idusuario
                WHERE  pv.estado <> 'PENDIENTE'
                  AND  (@nombreProveedor IS NULL OR UPPER(pr.nombre_proveedor) = UPPER(@nombreProveedor))
                ORDER  BY pv.id ASC";

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@nombreProveedor",
                string.IsNullOrWhiteSpace(nombreProveedor) ? DBNull.Value : nombreProveedor.Trim());

            await using var rd = await cmd.ExecuteReaderAsync();

            var pedidos = new List<PedidoVidriosDetail2>();
            while (await rd.ReadAsync())
            {
                pedidos.Add(new PedidoVidriosDetail2
                {
                    IdPedido = rd.GetInt32("IdPedido"),
                    IdVidrio = rd.GetInt32("IdVidrio"),
                    CantidadSolicitada = rd.GetInt32("CantidadSolicitada"),
                    FechaPedido = rd.GetDateTime("FechaPedido"),
                    FechaModificacionPedido = rd.GetDateTime("FechaModificacionPedido"),
                    EstadoPedido = rd.GetString("EstadoPedido"),
                    CodigoVidrio = rd.GetString("CodigoVidrio"),
                    DescripcionVidrio = rd.GetString("DescripcionVidrio"),
                    Dimensiones = rd.IsDBNull("Dimensiones") ? null : rd.GetString("Dimensiones"),
                    IdProveedor = rd.GetInt32("IdProveedor"),
                    NombreProveedor = rd.GetString("NombreProveedor"),
                    IdUsuarioSolicitante = rd.GetInt32("IdUsuarioSolicitante"),
                    NombreUsuarioSolicitante = rd.GetString("NombreUsuarioSolicitante"),
                    Agencia = rd.GetString("UsuarioAgencia")
                });
            }

            return Ok(new
            {
                TotalPedidos = pedidos.Count,
                InsumoProveedor = nombreProveedor ?? "Sin filtro",
                Pedidos = pedidos
            });
        }

        [HttpGet("pedidos-oil-all-proceso")] // Route remains the same
        public async Task<IActionResult> GetPedidosOilAllProceso()
        {
            List<PedidoOilDetail1> pedidos = new List<PedidoOilDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idoil AS IdOil,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoOil,
                            o.descripcion AS DescripcionOil,
                            o.presentacion AS PresentacionOil,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_oil po
                        JOIN oil o ON po.idoil = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'PROCESO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("pedidos-oil-all-enviado")] // Route remains the same
        public async Task<IActionResult> GetPedidosOilAllEnviado()
        {
            List<PedidoOilDetail1> pedidos = new List<PedidoOilDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idoil AS IdOil,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoOil,
                            o.descripcion AS DescripcionOil,
                            o.presentacion AS PresentacionOil,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_oil po
                        JOIN oil o ON po.idoil = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ENVIADO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoOilDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdOil = reader.GetInt32(reader.GetOrdinal("IdOil")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoOil = reader.GetString(reader.GetOrdinal("CodigoOil")),
                                    DescripcionOil = reader.GetString(reader.GetOrdinal("DescripcionOil")),
                                    PresentacionOil = reader.IsDBNull(reader.GetOrdinal("PresentacionOil")) ? null : reader.GetString(reader.GetOrdinal("PresentacionOil")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("pedidos-filter-all")] // Route remains the same
        public async Task<IActionResult> GetPedidosFilterAll()
        {
            List<PedidoFilterDetail1> pedidos = new List<PedidoFilterDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idfilter AS IdFilter,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoFilter,
                            o.descripcion AS DescripcionFilter,
                            o.presentacion AS PresentacionFilter,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante -- Joined from usuarios table
                        FROM pedidos_filter po
                        JOIN filter o ON po.idfilter = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'PENDIENTE'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoFilterDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdFilter = reader.GetInt32(reader.GetOrdinal("IdFilter")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoFilter = reader.GetString(reader.GetOrdinal("CodigoFilter")),
                                    DescripcionFilter = reader.GetString(reader.GetOrdinal("DescripcionFilter")),
                                    PresentacionFilter = reader.IsDBNull(reader.GetOrdinal("PresentacionFilter")) ? null : reader.GetString(reader.GetOrdinal("PresentacionFilter")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")) // Map the user's name
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving filter pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-filter-all-asignado")] // Route remains the same
        public async Task<IActionResult> GetPedidosFilterAllA()
        {
            List<PedidoFilterDetail1> pedidos = new List<PedidoFilterDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idfilter AS IdFilter,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoFilter,
                            o.descripcion AS DescripcionFilter,
                            o.presentacion AS PresentacionFilter,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_filter po
                        JOIN filter o ON po.idfilter = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ASIGNADO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoFilterDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdFilter = reader.GetInt32(reader.GetOrdinal("IdFilter")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoFilter = reader.GetString(reader.GetOrdinal("CodigoFilter")),
                                    DescripcionFilter = reader.GetString(reader.GetOrdinal("DescripcionFilter")),
                                    PresentacionFilter = reader.IsDBNull(reader.GetOrdinal("PresentacionFilter")) ? null : reader.GetString(reader.GetOrdinal("PresentacionFilter")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving filter pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-filter-all-proceso")] // Route remains the same
        public async Task<IActionResult> GetPedidosFilterAllP()
        {
            List<PedidoFilterDetail1> pedidos = new List<PedidoFilterDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idfilter AS IdFilter,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoFilter,
                            o.descripcion AS DescripcionFilter,
                            o.presentacion AS PresentacionFilter,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_filter po
                        JOIN filter o ON po.idfilter = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'PROCESO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoFilterDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdFilter = reader.GetInt32(reader.GetOrdinal("IdFilter")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoFilter = reader.GetString(reader.GetOrdinal("CodigoFilter")),
                                    DescripcionFilter = reader.GetString(reader.GetOrdinal("DescripcionFilter")),
                                    PresentacionFilter = reader.IsDBNull(reader.GetOrdinal("PresentacionFilter")) ? null : reader.GetString(reader.GetOrdinal("PresentacionFilter")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving filter pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-filter-all-enviado")] // Route remains the same
        public async Task<IActionResult> GetPedidosFilterAllE()
        {
            List<PedidoFilterDetail1> pedidos = new List<PedidoFilterDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idfilter AS IdFilter,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoFilter,
                            o.descripcion AS DescripcionFilter,
                            o.presentacion AS PresentacionFilter,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_filter po
                        JOIN filter o ON po.idfilter = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ENVIADO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoFilterDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdFilter = reader.GetInt32(reader.GetOrdinal("IdFilter")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoFilter = reader.GetString(reader.GetOrdinal("CodigoFilter")),
                                    DescripcionFilter = reader.GetString(reader.GetOrdinal("DescripcionFilter")),
                                    PresentacionFilter = reader.IsDBNull(reader.GetOrdinal("PresentacionFilter")) ? null : reader.GetString(reader.GetOrdinal("PresentacionFilter")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving oil pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving filter pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("pedidos-insumos-all")] // Route remains the same
        public async Task<IActionResult> GetPedidosInsumosAll()
        {
            List<PedidoInsumoDetail1> pedidos = new List<PedidoInsumoDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idinsumo AS IdInsumo,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoInsumo,
                            o.descripcion AS DescripcionInsumo,
                            o.presentacion AS PresentacionInsumo,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante -- Joined from usuarios table
                        FROM pedidos_insumos po
                        JOIN insumos o ON po.idinsumo = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'PENDIENTE'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoInsumoDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdInsumo = reader.GetInt32(reader.GetOrdinal("IdInsumo")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoInsumo = reader.GetString(reader.GetOrdinal("CodigoInsumo")),
                                    DescripcionInsumo = reader.GetString(reader.GetOrdinal("DescripcionInsumo")),
                                    PresentacionInsumo = reader.IsDBNull(reader.GetOrdinal("PresentacionInsumo")) ? null : reader.GetString(reader.GetOrdinal("PresentacionInsumo")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")) // Map the user's name
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-insumos-all-asignado")] // Route remains the same
        public async Task<IActionResult> GetPedidosInsumosAllA()
        {
            List<PedidoInsumoDetail1> pedidos = new List<PedidoInsumoDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idinsumo AS IdInsumo,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoInsumo,
                            o.descripcion AS DescripcionInsumo,
                            o.presentacion AS PresentacionInsumo,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_insumos po
                        JOIN insumos o ON po.idinsumo = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ASIGNADO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoInsumoDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdInsumo = reader.GetInt32(reader.GetOrdinal("IdInsumo")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoInsumo = reader.GetString(reader.GetOrdinal("CodigoInsumo")),
                                    DescripcionInsumo = reader.GetString(reader.GetOrdinal("DescripcionInsumo")),
                                    PresentacionInsumo = reader.IsDBNull(reader.GetOrdinal("PresentacionInsumo")) ? null : reader.GetString(reader.GetOrdinal("PresentacionInsumo")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-insumos-all-proceso")] // Route remains the same
        public async Task<IActionResult> GetPedidosInsumosAllP()
        {
            List<PedidoInsumoDetail1> pedidos = new List<PedidoInsumoDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idinsumo AS IdInsumo,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoInsumo,
                            o.descripcion AS DescripcionInsumo,
                            o.presentacion AS PresentacionInsumo,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_insumos po
                        JOIN insumos o ON po.idinsumo = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'PROCESO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoInsumoDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdInsumo = reader.GetInt32(reader.GetOrdinal("IdInsumo")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoInsumo = reader.GetString(reader.GetOrdinal("CodigoInsumo")),
                                    DescripcionInsumo = reader.GetString(reader.GetOrdinal("DescripcionInsumo")),
                                    PresentacionInsumo = reader.IsDBNull(reader.GetOrdinal("PresentacionInsumo")) ? null : reader.GetString(reader.GetOrdinal("PresentacionInsumo")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("pedidos-insumos-all-enviado")] // Route remains the same
        public async Task<IActionResult> GetPedidosInsumosAllE()
        {
            List<PedidoInsumoDetail1> pedidos = new List<PedidoInsumoDetail1>();


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // SQL query to filter by idusuario and join with 'usuarios' table for user name
                    string sql = @"
                        SELECT
                            po.id AS IdPedido,
                            po.idinsumo AS IdInsumo,
                            po.cantidad AS CantidadSolicitada,
                            po.fecha AS FechaPedido,
                            po.fecha_modificacion AS FechaModificacionPedido,
                            po.estado AS EstadoPedido,
                            o.codigo AS CodigoInsumo,
                            o.descripcion AS DescripcionInsumo,
                            o.presentacion AS PresentacionInsumo,
                            o.idproveedor AS IdProveedor,
                            pr.nombre_proveedor AS NombreProveedor, -- Changed to nombre_proveedor as per your schema
                            po.idusuario AS IdUsuarioSolicitante,
                            u.username AS NombreUsuarioSolicitante, -- Joined from usuarios table
                            u.agencia AS UsuarioAgencia
                        FROM pedidos_insumos po
                        JOIN insumos o ON po.idinsumo = o.id
                        JOIN proveedores_oil pr ON o.idproveedor = pr.id_proveedor
                        JOIN usuarios u ON po.idusuario = u.idusimport -- Join with your users table
                        where po.estado = 'ENVIADO'
                        ORDER BY po.id ASC;"; // Order as requested

                    using (var cmd = new NpgsqlCommand(sql, connection))
                    {


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                pedidos.Add(new PedidoInsumoDetail1
                                {
                                    IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                                    IdInsumo = reader.GetInt32(reader.GetOrdinal("IdInsumo")),
                                    CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                                    FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                                    FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                                    EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                                    CodigoInsumo = reader.GetString(reader.GetOrdinal("CodigoInsumo")),
                                    DescripcionInsumo = reader.GetString(reader.GetOrdinal("DescripcionInsumo")),
                                    PresentacionInsumo = reader.IsDBNull(reader.GetOrdinal("PresentacionInsumo")) ? null : reader.GetString(reader.GetOrdinal("PresentacionInsumo")),
                                    IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                                    NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                                    IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                                    NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")), // Map the user's name
                                    Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                                });
                            }
                        }
                    }
                }
                return Ok(pedidos);
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"Database error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving insumo pedidos : {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }



        /* ============================
         * GET: api/pedidos-vidrios/all
         * ============================ */
        [HttpGet("pedidos-vidrios-all")]
        public async Task<IActionResult> GetPedidosVidriosAll()
        {
            var pedidos = new List<PedidoVidrioDetail2>();

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
                SELECT
                    pv.id AS IdPedido,
                    pv.idvidrio AS IdVidrio,
                    pv.cantidad AS CantidadSolicitada,
                    pv.fecha AS FechaPedido,
                    pv.fecha_modificacion AS FechaModificacionPedido,
                    pv.estado AS EstadoPedido,
                    v.codigo_vidrio AS CodigoVidrio,
                    v.descripcion AS DescripcionVidrio,
                   -- v.presentacion AS PresentacionVidrio,
                    v.id_proveedor AS IdProveedor,
                    pr.nombre_proveedor AS NombreProveedor,
                    pv.idusuario AS IdUsuarioSolicitante,
                    u.username AS NombreUsuarioSolicitante,
                    u.agencia AS UsuarioAgencia
                FROM pedidos_vidrios pv
                JOIN vidrios v ON pv.idvidrio = v.id
                JOIN proveedores_oil pr ON v.id_proveedor = pr.id_proveedor
                JOIN usuarios u ON pv.idusuario = u.idusimport
                WHERE pv.estado = 'PENDIENTE'
                ORDER BY pv.id ASC;";

                using var cmd = new NpgsqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    pedidos.Add(new PedidoVidrioDetail2
                    {
                        IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                        IdVidrio = reader.GetInt32(reader.GetOrdinal("IdVidrio")),
                        CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                        FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                        FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                        EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                        CodigoVidrio = reader.GetString(reader.GetOrdinal("CodigoVidrio")),
                        DescripcionVidrio = reader.GetString(reader.GetOrdinal("DescripcionVidrio")),
                        // PresentacionVidrio = reader.IsDBNull(reader.GetOrdinal("PresentacionVidrio")) ? null : reader.GetString(reader.GetOrdinal("PresentacionVidrio")),
                        IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                        NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                        IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                        NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                        Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                    });
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"DB error retrieving vidrios pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving vidrios pedidos: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }

            return Ok(pedidos);
        }

        /* ===================================
         * GET: api/pedidos-vidrios/all-asignado
         * =================================== */
        [HttpGet("pedidos-vidrios-all-asignado")]
        public async Task<IActionResult> GetPedidosVidriosAllA()
        {
            var pedidos = new List<PedidoVidrioDetail2>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
        SELECT
            pv.id AS IdPedido,
            pv.idvidrio AS IdVidrio,
            pv.cantidad AS CantidadSolicitada,
            pv.fecha AS FechaPedido,
            pv.fecha_modificacion AS FechaModificacionPedido,
            pv.estado AS EstadoPedido,
            v.codigo_vidrio AS CodigoVidrio,
            v.descripcion AS DescripcionVidrio,
            v.id_proveedor AS IdProveedor,
            pr.nombre_proveedor AS NombreProveedor,
            pv.idusuario AS IdUsuarioSolicitante,
            u.username AS NombreUsuarioSolicitante,
            u.agencia AS UsuarioAgencia
        FROM pedidos_vidrios pv
        JOIN vidrios v ON pv.idvidrio = v.id
        JOIN proveedores_oil pr ON v.id_proveedor = pr.id_proveedor
        JOIN usuarios u ON pv.idusuario = u.idusimport
        WHERE pv.estado = 'ASIGNADO'
        ORDER BY pv.id ASC;";

                using var cmd = new NpgsqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    pedidos.Add(new PedidoVidrioDetail2
                    {
                        IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                        IdVidrio = reader.GetInt32(reader.GetOrdinal("IdVidrio")),
                        CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                        FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                        FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                        EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                        CodigoVidrio = reader.GetString(reader.GetOrdinal("CodigoVidrio")),
                        DescripcionVidrio = reader.IsDBNull(reader.GetOrdinal("DescripcionVidrio"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("DescripcionVidrio")),
                        IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                        NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                        IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                        NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                        Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                    });
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"DB error retrieving vidrios asignados: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving vidrios asignados: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }

            return Ok(pedidos);
        }


        /* ===================================
         * GET: api/pedidos-vidrios/all-proceso
         * =================================== */
        [HttpGet("pedidos-vidrios-all-proceso")]
        public async Task<IActionResult> GetPedidosVidriosAllP()
        {
            var pedidos = new List<PedidoVidrioDetail2>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
        SELECT
            pv.id AS IdPedido,
            pv.idvidrio AS IdVidrio,
            pv.cantidad AS CantidadSolicitada,
            pv.fecha AS FechaPedido,
            pv.fecha_modificacion AS FechaModificacionPedido,
            pv.estado AS EstadoPedido,
            v.codigo_vidrio AS CodigoVidrio,
            v.descripcion AS DescripcionVidrio,
            v.id_proveedor AS IdProveedor,
            pr.nombre_proveedor AS NombreProveedor,
            pv.idusuario AS IdUsuarioSolicitante,
            u.username AS NombreUsuarioSolicitante,
            u.agencia AS UsuarioAgencia
        FROM pedidos_vidrios pv
        JOIN vidrios v ON pv.idvidrio = v.id
        JOIN proveedores_oil pr ON v.id_proveedor = pr.id_proveedor
        JOIN usuarios u ON pv.idusuario = u.idusimport
        WHERE pv.estado = 'PROCESO'
        ORDER BY pv.id ASC;";

                using var cmd = new NpgsqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    pedidos.Add(new PedidoVidrioDetail2
                    {
                        IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                        IdVidrio = reader.GetInt32(reader.GetOrdinal("IdVidrio")),
                        CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                        FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                        FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                        EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                        CodigoVidrio = reader.GetString(reader.GetOrdinal("CodigoVidrio")),
                        DescripcionVidrio = reader.IsDBNull(reader.GetOrdinal("DescripcionVidrio"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("DescripcionVidrio")),
                        IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                        NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                        IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                        NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                        Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                    });
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"DB error retrieving vidrios en proceso: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving vidrios en proceso: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }

            return Ok(pedidos);
        }


        /* ===================================
         * GET: api/pedidos-vidrios/all-enviado
         * =================================== */
        [HttpGet("pedidos-vidrios-all-enviado")]
        public async Task<IActionResult> GetPedidosVidriosAllE()
        {
            var pedidos = new List<PedidoVidrioDetail2>();

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
                SELECT
                    pv.id AS IdPedido,
                    pv.idvidrio AS IdVidrio,
                    pv.cantidad AS CantidadSolicitada,
                    pv.fecha AS FechaPedido,
                    pv.fecha_modificacion AS FechaModificacionPedido,
                    pv.estado AS EstadoPedido,
                    v.codigo_vidrio AS CodigoVidrio,
                    v.descripcion AS DescripcionVidrio,
                  --  v.presentacion AS PresentacionVidrio,
                    v.id_proveedor AS IdProveedor,
                    pr.nombre_proveedor AS NombreProveedor,
                    pv.idusuario AS IdUsuarioSolicitante,
                    u.username AS NombreUsuarioSolicitante,
                    u.agencia AS UsuarioAgencia
                FROM pedidos_vidrios pv
                JOIN vidrios v ON pv.idvidrio = v.id
                JOIN proveedores_oil pr ON v.id_proveedor = pr.id_proveedor
                JOIN usuarios u ON pv.idusuario = u.idusimport
                WHERE pv.estado = 'ENVIADO'
                ORDER BY pv.id ASC;";

                using var cmd = new NpgsqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    pedidos.Add(new PedidoVidrioDetail2
                    {
                        IdPedido = reader.GetInt32(reader.GetOrdinal("IdPedido")),
                        IdVidrio = reader.GetInt32(reader.GetOrdinal("IdVidrio")),
                        CantidadSolicitada = reader.GetInt32(reader.GetOrdinal("CantidadSolicitada")),
                        FechaPedido = reader.GetDateTime(reader.GetOrdinal("FechaPedido")),
                        FechaModificacionPedido = reader.GetDateTime(reader.GetOrdinal("FechaModificacionPedido")),
                        EstadoPedido = reader.GetString(reader.GetOrdinal("EstadoPedido")),
                        CodigoVidrio = reader.GetString(reader.GetOrdinal("CodigoVidrio")),
                        DescripcionVidrio = reader.GetString(reader.GetOrdinal("DescripcionVidrio")),
                        IdProveedor = reader.GetInt32(reader.GetOrdinal("IdProveedor")),
                        NombreProveedor = reader.GetString(reader.GetOrdinal("NombreProveedor")),
                        IdUsuarioSolicitante = reader.GetInt32(reader.GetOrdinal("IdUsuarioSolicitante")),
                        NombreUsuarioSolicitante = reader.GetString(reader.GetOrdinal("NombreUsuarioSolicitante")),
                        Agencia = reader.GetString(reader.GetOrdinal("UsuarioAgencia"))
                    });
                }
            }
            catch (PostgresException ex)
            {
                Console.WriteLine($"DB error retrieving vidrios enviados: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving vidrios enviados: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }

            return Ok(pedidos);
        }

        /* ===================================
         * PUT: api/pedidos-vidrios/{id}/estado
         * =================================== */
        [HttpPut("{id}/estado")]
        public async Task<IActionResult> UpdateEstadoVidrio(int id, [FromBody] EstadoUpdateRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Estado))
                return BadRequest("El estado no puede estar vacío.");

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = "UPDATE pedidos_vidrio SET estado = @estado, fecha_modificacion = NOW() WHERE id = @id";
                using var cmd = new NpgsqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("estado", request.Estado);
                cmd.Parameters.AddWithValue("id", id);

                int rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0) return NotFound($"No se encontró pedido de vidrio con id {id}");

                return Ok(new { message = "Estado actualizado correctamente." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error actualizando estado vidrio: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // Define primero la ruta física (ajusta según tu servidor)
        private readonly string _uploadPathFisico = @"C:\inetpub\wwwroot\bodega\api\pedidos\images";

        private async Task<(string fileName, string rutaBD)> GuardarImagenAsync(IFormFile image)
        {
            if (!Directory.Exists(_uploadPathFisico))
                Directory.CreateDirectory(_uploadPathFisico);

            // Genera un nombre único para evitar que archivos con el mismo nombre se sobreescriban
            string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(image.FileName);
            string filePath = Path.Combine(_uploadPathFisico, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await image.CopyToAsync(stream);

            return (fileName, fileName); // Retorna el nombre para guardarlo en la base de datos
        }

        [HttpPost("crear-con-imagenes")]
        public async Task<IActionResult> CreatePedidoWithImages([FromForm] PedidoUploadRequest request)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Insertar el Pedido y obtener su ID
                string sqlPedido = @"INSERT INTO pedidos (codigo, descripcion, observaciones, cantidad, modelo, cliente, ot, estado, id_usuario_creacion, fecha_creacion) 
                            VALUES (@codigo, @descripcion, @obs, @cant, @mod, @cli, @ot, 'PENDIENTE', @user, NOW()) 
                            RETURNING id_pedido";

                int pedidoId;
                using (var cmd = new NpgsqlCommand(sqlPedido, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@codigo", request.Codigo);
                    cmd.Parameters.AddWithValue("@descripcion", request.Descripcion);
                    cmd.Parameters.AddWithValue("@obs", request.Observaciones ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@cant", request.Cantidad);
                    cmd.Parameters.AddWithValue("@mod", request.Modelo ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@cli", request.Cliente ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@ot", request.Ot ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@user", request.IdUsuarioCreacion);
                    pedidoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                // 2. Procesar y guardar las imágenes si existen
                if (request.Images != null && request.Images.Count > 0)
                {
                    foreach (var image in request.Images)
                    {
                        var (fileName, rutaBD) = await GuardarImagenAsync(image);

                        string sqlImagen = @"INSERT INTO imagenes (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                                    VALUES (@id, @nom, @ruta, @tipo, @size, NOW())";

                        using (var cmdImg = new NpgsqlCommand(sqlImagen, connection, transaction))
                        {
                            cmdImg.Parameters.AddWithValue("@id", pedidoId);
                            cmdImg.Parameters.AddWithValue("@nom", image.FileName);
                            cmdImg.Parameters.AddWithValue("@ruta", rutaBD);
                            cmdImg.Parameters.AddWithValue("@tipo", image.ContentType);
                            cmdImg.Parameters.AddWithValue("@size", (int)image.Length / 1024);
                            await cmdImg.ExecuteNonQueryAsync();
                        }
                    }
                }

                await transaction.CommitAsync();
                return Ok(new { success = true, pedidoId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest($"Error: {ex.Message}");
            }
        }

        /* ===================================
         * DTO para el PUT
         * =================================== */

        public class PedidoVidriosDetail2
        {
            public int IdPedido { get; set; }

            [JsonPropertyName("IdInsumo")]        // System.Text.Json
            public int IdVidrio { get; set; }

            public int CantidadSolicitada { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; } = default!;

            [JsonPropertyName("CodigoInsumo")]
            public string CodigoVidrio { get; set; } = default!;

            [JsonPropertyName("DescripcionInsumo")]
            public string DescripcionVidrio { get; set; } = default!;

            [JsonPropertyName("PresentacionInsumo")]
            public string? Dimensiones { get; set; }

            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; } = default!;

            public int IdUsuarioSolicitante { get; set; }
            public string NombreUsuarioSolicitante { get; set; } = default!;
            public string Agencia { get; set; } = default!;
        }
        public class EstadoUpdateRequest
        {
            public string Estado { get; set; } = string.Empty;
        }

        public class PedidoVidrioDetail
        {
            // Datos del Pedido
            public int IdPedido { get; set; }
            public int CantidadSolicitada { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; }

            // Datos del Vidrio (Item)
            public int IdVidrio { get; set; }
            public string CodigoVidrio { get; set; }
            public string DescripcionVidrio { get; set; }

            // Propiedades específicas de Vidrios
            public string DimensionesVidrio { get; set; } // Renombrado de PresentacionOil
            public decimal GrosorVidrio { get; set; }
            public string TipoVidrio { get; set; }

            // Datos del Proveedor
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
        }
        // Define the model for the API response (combines data from multiple tables)
        public class PedidoOilDetail1
        {
            public int IdPedido { get; set; }
            public int IdOil { get; set; }
            public string CodigoOil { get; set; }
            public string DescripcionOil { get; set; }
            public string PresentacionOil { get; set; }
            public int CantidadSolicitada { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; }
            public string NombreUsuarioSolicitante { get; set; } // New property for user's name
            public string Agencia { get; set; }
        }

        public class PedidoFilterDetail1
        {
            public int IdPedido { get; set; }
            public int IdFilter { get; set; }
            public string CodigoFilter { get; set; }
            public string DescripcionFilter { get; set; }
            public string PresentacionFilter { get; set; }
            public int CantidadSolicitada { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; }
            public string NombreUsuarioSolicitante { get; set; } // New property for user's name
            public string Agencia { get; set; }
        }

        public class PedidoInsumoDetail1
        {
            public int IdPedido { get; set; }
            public int IdInsumo { get; set; }
            public string CodigoInsumo { get; set; }
            public string DescripcionInsumo { get; set; }
            public string PresentacionInsumo { get; set; }
            public int CantidadSolicitada { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; }
            public string NombreUsuarioSolicitante { get; set; } // New property for user's name
            public string Agencia { get; set; }
        }

        // Define the model for the API response (combines data from multiple tables)
        public class PedidoOilDetail
        {
            public int IdPedido { get; set; }
            public int IdOil { get; set; }
            public string CodigoOil { get; set; }
            public string DescripcionOil { get; set; }
            public string PresentacionOil { get; set; }
            public int CantidadSolicitada { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; } // This property assumes 'idusuario' exists in 'pedidos_oil'
        }

        public class PedidoFilterDetail
        {
            public int IdPedido { get; set; }
            public int IdFilter { get; set; }
            public string CodigoFilter { get; set; }
            public string DescripcionFilter { get; set; }
            public string PresentacionFilter { get; set; }
            public int CantidadSolicitada { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; } // This property assumes 'idusuario' exists in 'pedidos_oil'
        }

        public class PedidoInsumoDetail
        {
            public int IdPedido { get; set; }
            public int IdInsumo { get; set; }
            public string CodigoInsumo { get; set; }
            public string DescripcionInsumo { get; set; }
            public string PresentacionInsumo { get; set; }
            public int CantidadSolicitada { get; set; }
            public int IdProveedor { get; set; }
            public string NombreProveedor { get; set; }
            public DateTime FechaPedido { get; set; }
            public DateTime FechaModificacionPedido { get; set; }
            public string EstadoPedido { get; set; }
            public int IdUsuarioSolicitante { get; set; } // This property assumes 'idusuario' exists in 'pedidos_oil'
        }


    }


    public class ProveedorOil
    {
        public string NombreProveedor { get; set; }
        public string ContactoPrincipal { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public string Direccion { get; set; }
        public string Tipo { get; set; }
        // Add any other fields relevant to your ProveedorOil table
    }

    public class PedidoDetail
    {
        public int IdPedido { get; set; }
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Observaciones { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; } // Nullable, as it might not always have a value
        public int IdUsuarioCreacion { get; set; }
        public int? IdUsuarioModificacion { get; set; } // Nullable
        public int Cantidad { get; set; }
        public string Modelo { get; set; }
        public string Cliente { get; set; }
        public string Ot { get; set; }
        public string Estado { get; set; }
        public string Tipo { get; set; }
        public string NombreUsuarioCreacion { get; set; } // Derived from 'usuarios' table
        public string ApellidoUsuarioCreacion { get; set; } // Derived from 'usuarios' table

        // Navigation properties for related data
        public List<PedidoImage> PedidoImages { get; set; } = new List<PedidoImage>();
        public List<CommentDetail> Comentarios { get; set; } = new List<CommentDetail>();
    }

    /// <summary>
    /// Represents an image directly associated with a Pedido.
    /// Corresponds to the 'imagenes' table.
    /// </summary>
    public class PedidoImage
    {
        public int IdImagen { get; set; }
        // public int IdPedido { get; set; } // Typically not needed in the child object if it's nested under PedidoDetail
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string TipoArchivo { get; set; }
        public int TamanoKb { get; set; }
        public DateTime FechaCarga { get; set; }
    }

    /// <summary>
    /// Represents a comment (observación) made on a Pedido.
    /// Corresponds to the 'pedidos_observaciones' table.
    /// </summary>
    public class CommentDetail
    {
        public int IdObservacion { get; set; }
        public int IdPedido { get; set; } // Foreign key to Pedido
        public string Mensaje { get; set; }
        public DateTime FechaCreacion { get; set; }
        public string Usuario { get; set; } // The 'usuario' column from pedidos_observaciones (assuming it's the display name)

        // Navigation property for images attached to this specific comment
        public List<CommentImage> CommentImages { get; set; } = new List<CommentImage>();
    }

    /// <summary>
    /// Represents an image associated with a specific comment (observación).
    /// Corresponds to the 'pedidos_observaciones_imagenes' table.
    /// </summary>
    public class CommentImage
    {
        public int IdImagen { get; set; }
        public int IdObservacion { get; set; } // Foreign key to CommentDetail
        public string RutaImagen { get; set; }
        public string NombreArchivo { get; set; }
        public string TipoArchivo { get; set; }
        public int TamanoKb { get; set; }
        public DateTime FechaSubida { get; set; }
    }
    public class PedidoRequest
    {
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Observaciones { get; set; }
        public int Cantidad { get; set; }
        public string? Modelo { get; set; }
        public string? Cliente { get; set; }
        public string? Ot { get; set; }

        public int IdUsuarioCreacion { get; set; }
        public int IdUsuarioModificacion { get; set; }
        // public List<string> ImagenesBase64 { get; set; } // Cambio aquí

    }

    public class Base64Model
    {
        public int IdPedido { get; set; } // ID del pedido al que pertenece la imagen
        public string Base64Image { get; set; } // La cadena base64 de la imagen
    }

    public class ResultadoCarga
    {
        public string NombreArchivo { get; set; }
        public long TamanoKb { get; set; }
        public string Ruta { get; set; }
        public string TipoContenido { get; set; }
    }

    public class PedidoUploadRequest
    {
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Observaciones { get; set; }
        public int Cantidad { get; set; }
        public string? Modelo { get; set; }
        public string? Cliente { get; set; }
        public string? Ot { get; set; }
        public int IdUsuarioCreacion { get; set; }
        // Esta es la clave: permite recibir múltiples archivos reales
        public List<IFormFile>? Images { get; set; }
    }

}
