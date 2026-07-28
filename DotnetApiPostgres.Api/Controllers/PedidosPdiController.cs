using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.IO;
using OfficeOpenXml; // Required for Excel functionality
using OfficeOpenXml.Drawing; // Required for images in Excel

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PedidosPdiController : ControllerBase
    {
        // Connection strings - ensure these are correctly configured for your environment
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";
        private readonly string _connectionString2 = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        // Paths for image uploads, specific to PedidosPdi
        private readonly string _uploadPathPdiImages = "PedidosPdi/Images";
        private readonly string _uploadPathPdiObservations = "PedidosPdi/Observaciones"; // Assuming PDI observations might have their own path

        // Constructor (if you need to inject services like IWebHostEnvironment)
        // public PedidosPdiController(IWebHostEnvironment env)
        // {
        //     _uploadPathPdiImages = Path.Combine(env.ContentRootPath, "Uploads", "PedidosPdi", "Images");
        //     _uploadPathPdiObservations = Path.Combine(env.ContentRootPath, "Uploads", "PedidosPdi", "Observaciones");
        // }

        // GET: api/PedidosPdi
        // Retrieves all 'PENDIENTE' pedidos from 'pedidospdi' table
        [HttpGet("user={id}")]
        public async Task<IActionResult> GetPedidoByUser(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Obtener todos los pedidos del usuario
                    var command = new NpgsqlCommand("SELECT a.*,COUNT(b.mensaje) AS total_mensajes FROM pedidospdi a LEFT JOIN   pedidospdi_observaciones b ON a.id_pedido = b.id_pedido WHERE   a.id_usuario_creacion =@id  GROUP BY    a.id_pedido", connection);
                    command.Parameters.AddWithValue("@id", id);
                    var pedidosList = new List<Dictionary<string, object>>();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var pedido = new Dictionary<string, object>
                    {
                        { "id_pedido", reader["id_pedido"] },
                        { "chasis", reader["chasis"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "observaciones", reader["total_mensajes"] },
                        { "modelo", reader["modelo"] },
                        { "cliente", reader["cliente"] },
                        { "ot", reader["ot"] },
                        { "estado", reader["estado"] },
                        { "fecha_creacion", reader["fecha_creacion"] },
                        { "fecha_modificacion", reader["fecha_modificacion"] },
                        { "id_usuario_creacion", reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion", reader["id_usuario_modificacion"] }
                    };
                            pedidosList.Add(pedido);
                        }
                    }

                    if (pedidosList.Count == 0)
                    {
                        return NotFound($"No se encontraron pedidos para el usuario con ID {id}");
                    }

                    // Procesar cada pedido para obtener sus imágenes
                    var resultado = new List<object>();

                    foreach (var pedido in pedidosList)
                    {
                        int idPedido = Convert.ToInt32(pedido["id_pedido"]);

                        // Obtener imágenes relacionadas al pedido
                        var imagesCommand = new NpgsqlCommand("SELECT * FROM imagenespdi WHERE id_pedido = @idPedido", connection);
                        imagesCommand.Parameters.AddWithValue("@idPedido", idPedido);

                        var images = new List<Dictionary<string, object>>();
                        using (var imagesReader = await imagesCommand.ExecuteReaderAsync())
                        {
                            while (await imagesReader.ReadAsync())
                            {
                                var image = new Dictionary<string, object>
                        {
                            { "id_imagen", imagesReader["id_imagen"] },
                            { "nombre_archivo", imagesReader["nombre_archivo"] },
                            { "ruta_archivo", imagesReader["ruta_archivo"] },
                            { "tipo_archivo", imagesReader["tipo_archivo"] },
                            { "tamaño_kb", imagesReader["tamaño_kb"] },
                            { "fecha_carga", imagesReader["fecha_carga"] }
                        };
                                images.Add(image);
                            }
                        }

                        resultado.Add(new
                        {
                            Pedido = pedido,
                            Imagenes = images
                        });
                    }

                    return Ok(resultado);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }


        [HttpGet]
        public async Task<IActionResult> GetAllPedidosPdi()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidos_observaciones obs -- Assuming common observations table
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE p.estado = 'PENDIENTE' and p.tipo = 'pdi'
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
                        ORDER BY p.id_pedido desc", connection);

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
                                { "chasis", reader["chasis"] },
                                { "estado", reader["estado"] },
                                { "observaciones", reader["observaciones"] },
                                { "fecha_creacion", reader["fecha_creacion"] },
                                { "fecha_modificacion", reader["fecha_modificacion"] },
                                { "id_usuario_creacion", reader["id_usuario_creacion"] },
                                { "id_usuario_modificacion", reader["id_usuario_modificacion"] },
                                { "nombre", reader["nombre_usuario"] },
                                { "apellido", reader["apellido_usuario"] },
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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

        [HttpGet("proceso")]
        public async Task<IActionResult> GetAllPedidosPdiProceso()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidos_observaciones obs -- Assuming common observations table
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE p.estado = 'PROCESO' and p.tipo = 'pdi'
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
                        ORDER BY p.id_pedido desc", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_pedido", reader["id_pedido"] },
                                { "codigo", reader["codigo"] },
                                { "chasis", reader["chasis"] },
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
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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

        [HttpGet("asignado")]
        public async Task<IActionResult> GetAllPedidosPdiAsignado()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidos_observaciones obs -- Assuming common observations table
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE p.estado = 'ASIGNADO' and p.tipo = 'pdi'
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
                        ORDER BY p.id_pedido desc", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_pedido", reader["id_pedido"] },
                                { "codigo", reader["codigo"] },
                                { "chasis", reader["chasis"] },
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
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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
        public async Task<IActionResult> GetAllPedidosPdiRevisado()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidos_observaciones obs -- Assuming common observations table
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE p.estado = 'REVISADO' and p.tipo = 'pdi'
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
                        ORDER BY p.id_pedido desc", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_pedido", reader["id_pedido"] },
                                { "codigo", reader["codigo"] },
                                { "chasis", reader["chasis"] },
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
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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

        [HttpGet("user/{id}")]
        public async Task<IActionResult> GetPedidosPdiByUser(int id)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            string username = ""; // Variable para almacenar el nombre de usuario

            try
            {
                // Paso 1: Buscar el nombre de usuario en la tabla 'usuarios'
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sqlUser = "SELECT nombre_usuario FROM usuarios WHERE id = @idUsuario";
                    using (var commandUser = new NpgsqlCommand(sqlUser, connection2))
                    {
                        commandUser.Parameters.AddWithValue("@idUsuario", id);
                        using (var readerUser = await commandUser.ExecuteReaderAsync())
                        {
                            if (await readerUser.ReadAsync())
                            {
                                username = readerUser.GetString(0);
                            }
                            else
                            {
                                return NotFound($"Usuario con ID {id} no encontrado.");
                            }
                        }
                    }
                }

                // Paso 2: Usar el nombre de usuario para filtrar los pedidos PDI
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidospdi_observaciones obs
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE u.username = @username AND p.estado = 'PENDIENTE' -- Filtrar por username y estado
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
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
                                 { "chasis", reader["chasis"] },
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
                                { "nombre_usuario", reader["nombre_usuario"] },
                                { "apellido_usuario", reader["apellido_usuario"] },
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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

        // GET: api/PedidosPdi/proceuser={id}
        // Oñeikuave'ẽ opaite pedido PDI ojejapo va'ekue peteĩ usuario específico-re ha estado 'PROCESO'-pe
        [HttpGet("proceuser={id}")]
        public async Task<IActionResult> GetAllPedidosPdiProcesoByUser(int id)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            string username = ""; // Variable para almacenar el nombre de usuario

            try
            {
                // Paso 1: Buscar el nombre de usuario en la tabla 'usuarios'
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sqlUser = "SELECT nombre_usuario FROM usuarios WHERE id = @idUsuario";
                    using (var commandUser = new NpgsqlCommand(sqlUser, connection2))
                    {
                        commandUser.Parameters.AddWithValue("@idUsuario", id);
                        using (var readerUser = await commandUser.ExecuteReaderAsync())
                        {
                            if (await readerUser.ReadAsync())
                            {
                                username = readerUser.GetString(0);
                            }
                            else
                            {
                                return NotFound($"Usuario con ID {id} no encontrado.");
                            }
                        }
                    }
                }

                // Paso 2: Usar el nombre de usuario para filtrar los pedidos PDI
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidospdi_observaciones obs
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE u.username = @username AND p.estado = 'PROCESO' -- Filtrar por username y estado
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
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
                                { "chasis", reader["chasis"] },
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
                                { "nombre_usuario", reader["nombre_usuario"] },
                                { "apellido_usuario", reader["apellido_usuario"] },
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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
        public async Task<IActionResult> GetAllPedidosPdiAsignadoByUser(int id)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            string username = ""; // Variable para almacenar el nombre de usuario

            try
            {
                // Paso 1: Buscar el nombre de usuario en la tabla 'usuarios'
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sqlUser = "SELECT nombre_usuario FROM usuarios WHERE id = @idUsuario";
                    using (var commandUser = new NpgsqlCommand(sqlUser, connection2))
                    {
                        commandUser.Parameters.AddWithValue("@idUsuario", id);
                        using (var readerUser = await commandUser.ExecuteReaderAsync())
                        {
                            if (await readerUser.ReadAsync())
                            {
                                username = readerUser.GetString(0);
                            }
                            else
                            {
                                return NotFound($"Usuario con ID {id} no encontrado.");
                            }
                        }
                    }
                }

                // Paso 2: Usar el nombre de usuario para filtrar los pedidos PDI
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidospdi_observaciones obs
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE u.username = @username AND p.estado = 'ASIGNADO' -- Filtrar por username y estado
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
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
                                { "chasis", reader["chasis"] },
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
                                { "nombre_usuario", reader["nombre_usuario"] },
                                { "apellido_usuario", reader["apellido_usuario"] },
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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
        public async Task<IActionResult> GetAllPedidosPdiRevisadoByUser(int id)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            string username = ""; // Variable para almacenar el nombre de usuario

            try
            {
                // Paso 1: Buscar el nombre de usuario en la tabla 'usuarios'
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sqlUser = "SELECT nombre_usuario FROM usuarios WHERE id = @idUsuario";
                    using (var commandUser = new NpgsqlCommand(sqlUser, connection2))
                    {
                        commandUser.Parameters.AddWithValue("@idUsuario", id);
                        using (var readerUser = await commandUser.ExecuteReaderAsync())
                        {
                            if (await readerUser.ReadAsync())
                            {
                                username = readerUser.GetString(0);
                            }
                            else
                            {
                                return NotFound($"Usuario con ID {id} no encontrado.");
                            }
                        }
                    }
                }

                // Paso 2: Usar el nombre de usuario para filtrar los pedidos PDI
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidospdi_observaciones obs
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE u.username = @username AND p.estado = 'REVISADO' -- Filtrar por username y estado
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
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
                                { "chasis", reader["chasis"] },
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
                                { "nombre_usuario", reader["nombre_usuario"] },
                                { "apellido_usuario", reader["apellido_usuario"] },
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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

        [HttpGet("pederror={id}")]
        public async Task<IActionResult> GetAllPedidosPdiErroneoByUser(int id)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            string username = ""; // Variable para almacenar el nombre de usuario

            try
            {
                // Paso 1: Buscar el nombre de usuario en la tabla 'usuarios'
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sqlUser = "SELECT nombre_usuario FROM usuarios WHERE id = @idUsuario";
                    using (var commandUser = new NpgsqlCommand(sqlUser, connection2))
                    {
                        commandUser.Parameters.AddWithValue("@idUsuario", id);
                        using (var readerUser = await commandUser.ExecuteReaderAsync())
                        {
                            if (await readerUser.ReadAsync())
                            {
                                username = readerUser.GetString(0);
                            }
                            else
                            {
                                return NotFound($"Usuario con ID {id} no encontrado.");
                            }
                        }
                    }
                }

                // Paso 2: Usar el nombre de usuario para filtrar los pedidos PDI
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT p.*,
                               u.nombre AS nombre_usuario,
                               u.apellido AS apellido_usuario,
                               ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                               po.mensaje AS ultimo_mensaje,
                               po.fecha_creacion AS fecha_ultimo_mensaje,
                               po.usuario AS usuario_ultimo_mensaje
                        FROM pedidospdi p
                        LEFT JOIN imagenespdi pi ON p.id_pedido = pi.id_pedido
                        LEFT JOIN usuarios u ON p.id_usuario_creacion = u.id_usuario
                        LEFT JOIN LATERAL (
                            SELECT mensaje, fecha_creacion, usuario
                            FROM pedidospdi_observaciones obs
                            WHERE obs.id_pedido = p.id_pedido
                            ORDER BY obs.fecha_creacion DESC
                            LIMIT 1
                        ) po ON true
                        WHERE u.username = @username AND p.estado = 'ERRONEO' -- Filtrar por username y estado
                        GROUP BY p.id_pedido, u.nombre, u.apellido, po.mensaje, po.fecha_creacion, po.usuario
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
                                { "chasis", reader["chasis"] },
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
                                { "nombre_usuario", reader["nombre_usuario"] },
                                { "apellido_usuario", reader["apellido_usuario"] },
                                { "imagenes", reader["imagenes"] },
                                { "ultimo_mensaje", reader["ultimo_mensaje"] ?? "" },
                                { "fecha_ultimo_mensaje", reader["fecha_ultimo_mensaje"] },
                                { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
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
        public async Task<IActionResult> GetPedidoPdiById(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // 1. Fetch PedidoPdi details
                    var pedido = new Dictionary<string, object>();
                    var commandPedido = new NpgsqlCommand("SELECT * FROM pedidospdi WHERE id_pedido = @id", connection);
                    commandPedido.Parameters.AddWithValue("@id", id);

                    using (var readerPedido = await commandPedido.ExecuteReaderAsync())
                    {
                        if (await readerPedido.ReadAsync())
                        {
                            pedido.Add("id_pedido", readerPedido["id_pedido"]);
                            pedido.Add("codigo", readerPedido["codigo"]);
                            pedido.Add("descripcion", readerPedido["descripcion"]);
                            pedido.Add("cantidad", readerPedido["cantidad"]);
                            pedido.Add("observaciones", readerPedido["observaciones"]);
                            pedido.Add("fecha_creacion", readerPedido["fecha_creacion"]);
                            pedido.Add("fecha_modificacion", readerPedido["fecha_modificacion"]);
                            pedido.Add("id_usuario_creacion", readerPedido["id_usuario_creacion"]);
                            pedido.Add("id_usuario_modificacion", readerPedido["id_usuario_modificacion"]);
                            if (readerPedido["modelo"] != DBNull.Value) pedido.Add("modelo", readerPedido["modelo"]);
                            if (readerPedido["cliente"] != DBNull.Value) pedido.Add("cliente", readerPedido["cliente"]);
                            if (readerPedido["ot"] != DBNull.Value) pedido.Add("ot", readerPedido["ot"]);
                            if (readerPedido["estado"] != DBNull.Value) pedido.Add("estado", readerPedido["estado"]);
                            if (readerPedido["tipo"] != DBNull.Value) pedido.Add("tipo", readerPedido["tipo"]);
                        }
                        else
                        {
                            return NotFound($"Pedido PDI con ID {id} no encontrado");
                        }
                    }

                    // 2. Fetch related images from 'imagenespdi'
                    var images = new List<Dictionary<string, object>>();
                    var imagesCommand = new NpgsqlCommand("SELECT * FROM imagenespdi WHERE id_pedido = @id", connection);
                    imagesCommand.Parameters.AddWithValue("@id", id);

                    using (var imagesReader = await imagesCommand.ExecuteReaderAsync())
                    {
                        while (await imagesReader.ReadAsync())
                        {
                            var image = new Dictionary<string, object>
                            {
                                { "id_imagen", imagesReader["id_imagen"] },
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
                Console.WriteLine($"Error al obtener pedido PDI por ID: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // POST: api/PedidosPdi
        // Creates a new pedido in 'pedidospdi'
        [HttpPost]
        public async Task<IActionResult> CreatePedidoPdi([FromBody] PedidoPdiRequest pedido)
        {
            string username = "";
            int idusuario = -1;

            try
            {
                // Get username from importaciones database using IdUsuarioCreacion
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @username";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        command.Parameters.AddWithValue("@username", pedido.IdUsuarioCreacion);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                username = reader.GetString(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontró el usuario con ID: {pedido.IdUsuarioCreacion}");
                            }
                        }
                    }
                }

                // Get id_usuario from pedidosvhcr database using username
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                idusuario = reader.GetInt32(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontró el ID para el usuario: {username}");
                            }
                        }
                    }
                }

                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener un ID de usuario válido");
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var insertSql = @"
                        INSERT INTO pedidospdi (
                            codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                            id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo, chasis
                        ) VALUES (
                            @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                            @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo, @chasis
                        ) RETURNING id_pedido;";

                    using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                    {
                        insertCommand.Parameters.AddWithValue("@codigo", pedido.Codigo);
                        insertCommand.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                        insertCommand.Parameters.AddWithValue("@observaciones",
                            string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                        insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuario);
                        insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuario);
                        insertCommand.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                        insertCommand.Parameters.AddWithValue("@modelo", pedido.Modelo);
                        insertCommand.Parameters.AddWithValue("@cliente", pedido.Cliente);
                        insertCommand.Parameters.AddWithValue("@ot", pedido.Ot);
                        insertCommand.Parameters.AddWithValue("@tipo", "pdi"); // Set type as 'pdi'
                        insertCommand.Parameters.AddWithValue("@chasis", pedido.Chasis); 

                        var pedidoId = await insertCommand.ExecuteScalarAsync();
                        int newPdiId = Convert.ToInt32(pedidoId);

                        return CreatedAtAction(nameof(GetPedidoPdiById), new { id = newPdiId }, new
                        {
                            id_pedido = newPdiId,
                            message = "Pedido PDI creado exitosamente"
                        });
                    }
                }
           
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                return Conflict("Ya existe un pedido PDI con ese código.");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear pedido PDI: {ex.Message}");
            }
        }


        [HttpPost("pedido")]
        public async Task<IActionResult> CreatePedido([FromBody] PedidoPdiRequest pedido)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var insertSql = @"
                        INSERT INTO pedidospdi (
                            codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                            id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo, chasis
                        ) VALUES (
                            @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                            @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo, @chasis
                        ) RETURNING id_pedido;";

                    using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                    {
                        insertCommand.Parameters.AddWithValue("@codigo", pedido.Codigo);
                        insertCommand.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                        insertCommand.Parameters.AddWithValue("@observaciones",
                            string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                        insertCommand.Parameters.AddWithValue("@id_usuario_creacion", pedido.IdUsuarioCreacion);
                        insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", pedido.IdUsuarioModificacion);
                        insertCommand.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                        insertCommand.Parameters.AddWithValue("@modelo", pedido.Modelo);
                        insertCommand.Parameters.AddWithValue("@cliente", pedido.Cliente);
                        insertCommand.Parameters.AddWithValue("@ot", pedido.Ot);
                        insertCommand.Parameters.AddWithValue("@tipo", "pdi"); // Set type as 'pdi'
                        insertCommand.Parameters.AddWithValue("@chasis", pedido.Chasis);

                        var pedidoId = await insertCommand.ExecuteScalarAsync();
                        int newPdiId = Convert.ToInt32(pedidoId);

                        return CreatedAtAction(nameof(GetPedidoPdiById), new { id = newPdiId }, new
                        {
                            id_pedido = newPdiId,
                            message = "Pedido PDI creado exitosamente"
                        });
                    }
                }

                return BadRequest("No se pudo crear el pedido tras varios intentos.");

            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear pedido: {ex.Message}");
            }
        }

        // PUT: api/PedidosPdi/{id}
        // Updates an existing pedido in 'pedidospdi'
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdatePedidoPdi(int id, [FromBody] PedidoPdiUpdateRequest pedido)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var sql = @"UPDATE pedidospdi
                               SET codigo = @codigo,
                                   descripcion = @descripcion,
                                   observaciones = @observaciones,
                                   cantidad = @cantidad,
                                   modelo = @modelo,
                                   cliente = @cliente,
                                   ot = @ot,
                                   estado = @estado,
                                   fecha_modificacion = CURRENT_TIMESTAMP,
                                   id_usuario_modificacion = @id_usuario_modificacion
                               WHERE id_pedido = @id";
                    var command = new NpgsqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    command.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                    command.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                    command.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                    command.Parameters.AddWithValue("@modelo", pedido.Modelo);
                    command.Parameters.AddWithValue("@cliente", pedido.Cliente);
                    command.Parameters.AddWithValue("@ot", pedido.Ot);
                    command.Parameters.AddWithValue("@estado", pedido.Estado);
                    command.Parameters.AddWithValue("@id_usuario_modificacion", pedido.IdUsuarioModificacion);
                    command.Parameters.AddWithValue("@id", id);
                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected == 0)
                    {
                        return NotFound($"Pedido PDI con ID {id} no encontrado");
                    }

                    // Retrieve and return the updated pedido
                    var updatedPedido = new Dictionary<string, object>();
                    var selectSql = "SELECT * FROM pedidospdi WHERE id_pedido = @id";
                    var selectCommand = new NpgsqlCommand(selectSql, connection);
                    selectCommand.Parameters.AddWithValue("@id", id);

                    using (var reader = await selectCommand.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            updatedPedido.Add("id_pedido", reader["id_pedido"]);
                            updatedPedido.Add("codigo", reader["codigo"]);
                            updatedPedido.Add("descripcion", reader["descripcion"]);
                            updatedPedido.Add("observaciones", reader["observaciones"]);
                            updatedPedido.Add("cantidad", reader["cantidad"]);
                            updatedPedido.Add("modelo", reader["modelo"]);
                            updatedPedido.Add("cliente", reader["cliente"]);
                            updatedPedido.Add("ot", reader["ot"]);
                            updatedPedido.Add("estado", reader["estado"]);
                            updatedPedido.Add("fecha_creacion", reader["fecha_creacion"]);
                            updatedPedido.Add("fecha_modificacion", reader["fecha_modificacion"]);
                            updatedPedido.Add("id_usuario_creacion", reader["id_usuario_creacion"]);
                            updatedPedido.Add("id_usuario_modificacion", reader["id_usuario_modificacion"]);
                            updatedPedido.Add("tipo", reader["tipo"]);
                        }
                    }
                    return Ok(updatedPedido);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar pedido PDI: {ex.Message}");
            }
        }

        // DELETE: api/PedidosPdi/{id}
        // Deletes a pedido from 'pedidospdi' and its related images from 'imagenespdi'
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePedidoPdi(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // First delete related images from 'imagenespdi'
                    var deleteImagesCommand = new NpgsqlCommand("DELETE FROM imagenespdi WHERE id_pedido = @id", connection);
                    deleteImagesCommand.Parameters.AddWithValue("@id", id);
                    await deleteImagesCommand.ExecuteNonQueryAsync();

                    // Then delete the pedido from 'pedidospdi'
                    var command = new NpgsqlCommand("DELETE FROM pedidospdi WHERE id_pedido = @id", connection);
                    command.Parameters.AddWithValue("@id", id);

                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        return Ok(new { message = $"Pedido PDI con ID {id} eliminado exitosamente" });
                    }
                    else
                    {
                        return NotFound($"Pedido PDI con ID {id} no encontrado");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar pedido PDI: {ex.Message}");
            }
        }

        // POST: api/PedidosPdi/images/upload/{pedidoId}
        // Uploads images for a specific 'pedidospdi' entry
        [HttpPost("images/upload/{pedidoId}")]
        public async Task<IActionResult> UploadImagesPdi(List<IFormFile> files, int pedidoId)
        {
            try
            {
                if (files == null || !files.Any() || files.All(f => f.Length == 0))
                    return BadRequest("No se han proporcionado archivos");

                // Ensure upload directory exists
                if (!Directory.Exists(_uploadPathPdiImages))
                    Directory.CreateDirectory(_uploadPathPdiImages);

                var uploadedFiles = new List<string>();

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_uploadPathPdiImages, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var contentType = file.ContentType;
                    long fileSizeKb = file.Length / 1024;

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();
                        var sql = @"INSERT INTO imagenespdi (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga)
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
                return StatusCode(500, $"Error interno del servidor al subir imágenes: {ex.Message}");
            }
        }

        // GET: api/PedidosPdi/images/{filename}
        // Retrieves an image file from the PDI images directory
        [HttpGet("images/{filename}")]
        public IActionResult GetImagePdi(string filename)
        {
            var path = Path.Combine(_uploadPathPdiImages, filename);

            if (!System.IO.File.Exists(path))
                return NotFound();

            var image = System.IO.File.OpenRead(path);
            string contentType = GetContentType(filename);

            return File(image, contentType);
        }

        // Helper method to determine content type from file extension
        private string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }

        // POST: api/PedidosPdi/upload-excel
        // Uploads and processes an Excel file to create new 'pedidospdi' entries
        [HttpPost("upload-excel")]
        public async Task<IActionResult> UploadExcelPdi(IFormFile excelFile, [FromForm] int idUsuario)
        {
            if (excelFile == null || excelFile.Length <= 0)
            {
                return BadRequest("No se ha proporcionado ningún archivo");
            }

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");
            }

            var processingDetails = new List<object>();
            int successCount = 0;
            int failedCount = 0;

            string username = "";
            int idusuarioDb = -1; // Use a different variable name to avoid conflict with parameter

            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                // Get username from importaciones database
                using (var connection2 = new NpgsqlConnection(_connectionString2))
                {
                    await connection2.OpenAsync();
                    string sql = "SELECT nombre_usuario FROM usuarios WHERE id = @idUsuario";
                    using (var command = new NpgsqlCommand(sql, connection2))
                    {
                        command.Parameters.AddWithValue("@idUsuario", idUsuario);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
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

                // Get id_usuario from pedidosvhcr database
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    string sql = "SELECT id_usuario FROM usuarios WHERE username = @username";
                    using (var command = new NpgsqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@username", username);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                idusuarioDb = reader.GetInt32(0);
                            }
                            else
                            {
                                return BadRequest($"No se encontraron datos completos para el usuario con ID: {idUsuario}");
                            }
                        }
                    }
                }

                if (idusuarioDb <= 0)
                {
                    return BadRequest("No se pudo obtener o crear un ID de usuario válido");
                }

                using (var package = new ExcelPackage(excelFile.OpenReadStream()))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                    if (worksheet == null || worksheet.Dimension == null)
                    {
                        return BadRequest("El archivo Excel está vacío o tiene un formato incorrecto");
                    }

                    int rowCount = worksheet.Dimension.Rows;

                    if (rowCount <= 1)
                    {
                        return BadRequest("El archivo Excel no contiene datos para importar");
                    }

                    if (!ValidateHeaders(worksheet))
                    {
                        return BadRequest("El archivo no contiene las columnas requeridas: Codigo, Descripcion, Cantidad");
                    }

                    int idxCodigo = GetColumnIndex(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex(worksheet, "Cantidad");
                    int idxModelo = GetColumnIndex(worksheet, "Modelo");
                    int idxCliente = GetColumnIndex(worksheet, "Cliente");
                    int idxOT = GetColumnIndex(worksheet, "OT");
                    int idxObservaciones = GetColumnIndex(worksheet, "Observaciones");
                    int idxTipo = GetColumnIndex(worksheet, "Tipo");
                    int idxImagen = GetColumnIndex(worksheet, "Imagen");

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();

                        using (var transaction = connection.BeginTransaction())
                        {
                            try
                            {
                                for (int row = 2; row <= rowCount; row++)
                                {
                                    try
                                    {
                                        string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                        string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                        string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";

                                        if (string.IsNullOrWhiteSpace(codigo) && string.IsNullOrWhiteSpace(descripcion) &&
                                            (string.IsNullOrWhiteSpace(cantidadStr) || cantidadStr == "0"))
                                        {
                                            continue;
                                        }

                                        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion))
                                        {
                                            processingDetails.Add(new { row, codigo, descripcion, status = "error", message = "Falta código o descripción" });
                                            failedCount++;
                                            continue;
                                        }

                                        if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0)
                                        {
                                            processingDetails.Add(new { row, codigo, descripcion, status = "error", message = "Cantidad debe ser un número positivo" });
                                            failedCount++;
                                            continue;
                                        }

                                        string modelo = idxModelo > 0 ? worksheet.Cells[row, idxModelo].Value?.ToString().Trim() ?? "" : "";
                                        string cliente = idxCliente > 0 ? worksheet.Cells[row, idxCliente].Value?.ToString().Trim() ?? "" : "";
                                        string ot = idxOT > 0 ? worksheet.Cells[row, idxOT].Value?.ToString().Trim() ?? "" : "";
                                        string observaciones = idxObservaciones > 0 ? worksheet.Cells[row, idxObservaciones].Value?.ToString().Trim() ?? "" : "";
                                        string tipo = idxTipo > 0 ? worksheet.Cells[row, idxTipo].Value?.ToString().Trim().ToUpper() ?? "PDI" : "PDI";

                                        bool codigoExiste = false;
                                        using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM pedidospdi WHERE codigo = @codigo", connection))
                                        {
                                            checkCmd.Parameters.AddWithValue("@codigo", codigo);
                                            checkCmd.Transaction = transaction;
                                            int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                                            codigoExiste = count > 0;
                                        }

                                        if (codigoExiste)
                                        {
                                            processingDetails.Add(new { row, codigo, descripcion, status = "error", message = "Código duplicado" });
                                            failedCount++;
                                            continue;
                                        }

                                        var insertSql = @"
                                            INSERT INTO pedidospdi (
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
                                            insertCommand.Parameters.AddWithValue("@id_usuario_creacion", idusuarioDb);
                                            insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", idusuarioDb);
                                            insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                            insertCommand.Parameters.AddWithValue("@modelo", string.IsNullOrEmpty(modelo) ? DBNull.Value : (object)modelo);
                                            insertCommand.Parameters.AddWithValue("@cliente", string.IsNullOrEmpty(cliente) ? DBNull.Value : (object)cliente);
                                            insertCommand.Parameters.AddWithValue("@ot", string.IsNullOrEmpty(ot) ? DBNull.Value : (object)ot);
                                            insertCommand.Parameters.AddWithValue("@tipo", tipo);

                                            pedidoId = Convert.ToInt32(await insertCommand.ExecuteScalarAsync());
                                        }

                                        if (idxImagen > 0)
                                        {
                                            await ProcessImageFromExcelPdi(worksheet, row, idxImagen, pedidoId, connection, transaction);
                                        }

                                        processingDetails.Add(new { row, codigo, descripcion, status = "success", id = pedidoId });
                                        successCount++;
                                    }
                                    catch (PostgresException ex) when (ex.SqlState == "23505")
                                    {
                                        processingDetails.Add(new { row, status = "error", message = "Código duplicado" });
                                        failedCount++;
                                    }
                                    catch (Exception ex)
                                    {
                                        processingDetails.Add(new { row, status = "error", message = ex.Message });
                                        failedCount++;
                                    }
                                }
                                transaction.Commit();
                            }
                            catch (Exception)
                            {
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

        // Helper method to process images embedded in Excel for PDI
        private async Task ProcessImageFromExcelPdi(ExcelWorksheet worksheet, int row, int imageColumn, int pedidoId, NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            try
            {
                var drawings = worksheet.Drawings.Where(d =>
                    d.From.Row >= row - 1 && d.From.Row <= row &&
                    d.From.Column >= imageColumn - 1 && d.From.Column <= imageColumn).ToList();

                foreach (var drawing in drawings)
                {
                    if (drawing is ExcelPicture picture)
                    {
                        byte[] imageBytes = picture.Image.ImageBytes;
                        string mimeType = GetMimeTypeFromBytes(imageBytes);
                        string extension = GetExtensionFromMimeType(mimeType);

                        string fileName = Guid.NewGuid().ToString() + extension;
                        long fileSizeKb = imageBytes.Length / 1024;

                        string filePath = await SaveImageToFileSystemPdi(imageBytes, fileName);

                        if (filePath != null)
                        {
                            var insertImageSql = @"
                                INSERT INTO imagenespdi (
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
                Console.WriteLine($"Error processing image for PDI pedido {pedidoId}: {ex.Message}");
            }
        }

        // Helper method to save image to file system for PDI
        private async Task<string> SaveImageToFileSystemPdi(byte[] imageBytes, string fileName)
        {
            try
            {
                if (!Directory.Exists(_uploadPathPdiImages))
                    Directory.CreateDirectory(_uploadPathPdiImages);

                string filePath = Path.Combine(_uploadPathPdiImages, fileName);

                await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);

                return filePath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving image to PDI file system: {ex.Message}");
                return null;
            }
        }

        // Helper method to determine MIME type from image bytes
        private string GetMimeTypeFromBytes(byte[] bytes)
        {
            if (bytes.Length >= 8)
            {
                if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) return "image/png";
                if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) return "image/jpeg";
                if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46) return "image/gif";
                if (bytes[0] == 0x42 && bytes[1] == 0x4D) return "image/bmp";
                if (bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
                    bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50) return "image/webp";
            }
            return "image/unknown";
        }

        // Helper method to get file extension from MIME type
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

        // Helper method to validate Excel headers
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
                return headers.Any(h => h.Equals("Codigo", StringComparison.OrdinalIgnoreCase)) &&
                       headers.Any(h => h.Equals("Descripcion", StringComparison.OrdinalIgnoreCase)) &&
                       headers.Any(h => h.Equals("Cantidad", StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        // Helper method to get column index by name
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


        // Agregar estos endpoints al controlador existente
        [HttpGet("observaciones/{idPedido}")]
        public async Task<IActionResult> GetObservaciones(int idPedido)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var observacionesSql = @"
            SELECT o.id_observacion, o.mensaje, o.fecha_creacion , o.usuario   ,                       
                       ARRAY_AGG(
                           CASE WHEN i.ruta_imagen IS NOT NULL 
                           THEN json_build_object(
                               'idImagen', i.id_imagen,
                               'rutaImagen', i.ruta_imagen,
                               'nombreArchivo', i.nombre_archivo,
                               'tipoArchivo', i.tipo_archivo,
                               'tamañoKb', i.tamaño_kb
                           )::text
                           ELSE NULL END
                       ) FILTER (WHERE i.ruta_imagen IS NOT NULL) AS imagenes
            FROM pedidospdi_observaciones o
            LEFT JOIN pedidospdi_observaciones_imagenes i ON o.id_observacion = i.id_observacion
            WHERE o.id_pedido = @idPedido
            GROUP BY o.id_observacion, o.mensaje, o.fecha_creacion
            ORDER BY o.fecha_creacion DESC";

                    var cmd = new NpgsqlCommand(observacionesSql, connection);
                    cmd.Parameters.AddWithValue("@idPedido", idPedido);
                    var observaciones = new List<object>();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            // Manejar el array de PostgreSQL con objetos JSON
                            var imagenes = new List<object>();
                            var imagenesOrdinal = reader.GetOrdinal("imagenes");

                            if (!reader.IsDBNull(imagenesOrdinal))
                            {
                                var pgArray = reader.GetValue(imagenesOrdinal) as Array;
                                if (pgArray != null)
                                {
                                    foreach (var item in pgArray)
                                    {
                                        if (item != null && !string.IsNullOrEmpty(item.ToString()))
                                        {
                                            try
                                            {
                                                using (JsonDocument doc = JsonDocument.Parse(item.ToString()))
                                                {
                                                    imagenes.Add(new
                                                    {
                                                        IdImagen = doc.RootElement.GetProperty("idImagen").GetInt32(),
                                                        RutaImagen = doc.RootElement.GetProperty("rutaImagen").GetString(),
                                                        NombreArchivo = doc.RootElement.GetProperty("nombreArchivo").GetString(),
                                                        TipoArchivo = doc.RootElement.GetProperty("tipoArchivo").GetString(),
                                                        TamañoKb = doc.RootElement.GetProperty("tamañoKb").GetInt32()
                                                    });
                                                }
                                            }
                                            catch (JsonException)
                                            {
                                                // Si no es JSON válido, agregar como string simple
                                                imagenes.Add(new { RutaImagen = item.ToString() });
                                            }
                                        }
                                    }
                                }
                            }

                            observaciones.Add(new
                            {
                                IdObservacion = reader.GetInt32(reader.GetOrdinal("id_observacion")),
                                Mensaje = reader.GetString(reader.GetOrdinal("mensaje")),
                                FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                                Usuario = reader.GetString(reader.GetOrdinal("usuario")),
                                Imagenes = imagenes
                            });
                        }
                    }
                    return Ok(observaciones);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener observaciones: {ex.Message}");
            }
        }

        [HttpGet("Observaciones/imagen/{nombreArchivo}")]
        public async Task<IActionResult> GetImagenObservacion(string nombreArchivo)
        {
            try
            {
                var rutaCompleta = Path.Combine("C:\\Users\\Administrator\\Desktop\\importaciones\\DotnetApiPostgres.Api\\PedidosPdi\\Observaciones\\", nombreArchivo);
                if (!System.IO.File.Exists(rutaCompleta))
                {
                    return NotFound("Imagen no encontrada");
                }
                var bytes = await System.IO.File.ReadAllBytesAsync(rutaCompleta);
                var contentType = GetContentType(nombreArchivo);
                return File(bytes, contentType);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener imagen: {ex.Message}");
            }
        }

        


        // Model classes for PedidosPdiController
        public class PedidoPdiRequest
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public string Observaciones { get; set; }
            public int Cantidad { get; set; }
            public string Modelo { get; set; }
            public string Chasis { get; set; }
            public string Cliente { get; set; }
            public string Ot { get; set; }
            public int IdUsuarioCreacion { get; set; }
            public int IdUsuarioModificacion { get; set; }
        }

        public class PedidoPdiUpdateRequest
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public string Observaciones { get; set; }
            public int Cantidad { get; set; }
            public string Modelo { get; set; }
            public string Cliente { get; set; }
            public string Ot { get; set; }
            public string Estado { get; set; }
            public int IdUsuarioModificacion { get; set; }
        }

        // You might need to define models for observations and images if they are specific to PDI
        // For now, assuming 'pedidos_observaciones' and 'pedidos_observaciones_imagenes' are generic.
        // If you need PDI-specific observation tables, you'd create PedidoPdiObservacion, PedidoPdiObservacionImage etc.
        // and adjust the queries accordingly.
    }
}
