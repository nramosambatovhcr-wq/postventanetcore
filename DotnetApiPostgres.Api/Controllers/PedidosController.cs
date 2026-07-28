using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using FirebaseAdmin.Messaging;
using Microsoft.AspNetCore.Hosting;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PedidosController : ControllerBase
    {
        private readonly string _connectionString =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr;" +
            "Pooling=true;Minimum Pool Size=2;Maximum Pool Size=20;Timeout=15;Command Timeout=30";

      /*  private readonly string _connectionString2 =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones;" +
            "Pooling=true;Minimum Pool Size=2;Maximum Pool Size=20;Timeout=15;Command Timeout=30";*/

        // ✅ Rutas RELATIVAS — se combinan con ContentRootPath en runtime
        private readonly string _uploadPath = "Pedidos/Observaciones";
        private readonly string _uploadPath1 = "Pedidos/ObservacionesOil";
        private readonly string _uploadPath2 = "Pedidos/ObservacionesFilter";
        private readonly string _uploadPath3 = "Pedidos/ObservacionesInsumos";
        private readonly string _uploadPathVidrios = "Pedidos/ObservacionesVidrios";
        private readonly string _uploadPath4 = "Pedidos/clocal";

        // ✅ IWebHostEnvironment inyectado para obtener ContentRootPath
        private readonly IWebHostEnvironment _env;

        public PedidosController(IWebHostEnvironment env)
        {
            _env = env;
        }

        // =====================================================================
        // HELPERS DE RUTAS
        // =====================================================================

        /// <summary>Convierte una ruta relativa a ruta física absoluta usando ContentRootPath.</summary>
        private string PhysicalPath(string relPath) =>
            Path.Combine(_env.ContentRootPath, relPath);

        // =====================================================================
        // HELPER CENTRAL DE CONEXION
        // =====================================================================
        private async Task<NpgsqlConnection> GetOpenConnectionAsync()
        {
            var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            return conn;
        }

        // =====================================================================
        // GET /api/pedidos
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> GetAllPedidos()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT p.*,
                           u.nombre  AS nombre_usuario,
                           u.apellido AS apellido_usuario,
                           ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                           po.mensaje       AS ultimo_mensaje,
                           po.fecha_creacion AS fecha_ultimo_mensaje,
                           po.usuario       AS usuario_ultimo_mensaje
                      FROM pedidos p
                      LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                      LEFT JOIN usuarios u  ON p.id_usuario_creacion = u.id_usuario
                      LEFT JOIN LATERAL (
                          SELECT mensaje, fecha_creacion, usuario
                          FROM   pedidos_observaciones obs
                          WHERE  obs.id_pedido = p.id_pedido
                          ORDER  BY obs.fecha_creacion DESC
                          LIMIT  1
                      ) po ON true
                     WHERE p.estado = 'PENDIENTE' AND p.tipo = 'pedido'
                     GROUP BY p.id_pedido, u.nombre, u.apellido,
                              po.mensaje, po.fecha_creacion, po.usuario
                     ORDER BY p.id_pedido DESC", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "compra_local",           reader["compralocal"] },
                        { "observaciones",          reader["observaciones"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] },
                        { "nombre",                 reader["nombre_usuario"] },
                        { "apellido",               reader["apellido_usuario"] },
                        { "imagenes",               reader["imagenes"] },
                        { "ultimo_mensaje",         reader["ultimo_mensaje"] ?? "" },
                        { "fecha_ultimo_mensaje",   reader["fecha_ultimo_mensaje"] },
                        { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // =====================================================================
        // GET /api/pedidos/clocal
        // =====================================================================
        [HttpGet("clocal")]
        public async Task<IActionResult> GetAllPedidosCl()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT p.*,
                           u.nombre  AS nombre_usuario,
                           u.apellido AS apellido_usuario,
                           pr.nombre_proveedor AS nombre_proveedor,
                           ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                           po.mensaje        AS ultimo_mensaje,
                           po.fecha_creacion  AS fecha_ultimo_mensaje,
                           po.usuario        AS usuario_ultimo_mensaje
                      FROM pedidos p
                      LEFT JOIN proveedores_cl pr ON p.id_proveedor    = pr.id_proveedor
                      LEFT JOIN imagenes pi       ON p.id_pedido        = pi.id_pedido
                      LEFT JOIN usuarios u        ON p.id_usuario_creacion = u.id_usuario
                      LEFT JOIN LATERAL (
                          SELECT mensaje, fecha_creacion, usuario
                          FROM   pedidos_observaciones obs
                          WHERE  obs.id_pedido = p.id_pedido
                          ORDER  BY obs.fecha_creacion DESC
                          LIMIT  1
                      ) po ON true
                     WHERE p.estado NOT IN ('ENVIADO','REVISADO')
                       AND p.compralocal = true
                       AND p.tipo = 'pedido'
                     GROUP BY p.id_pedido, u.nombre, u.apellido, pr.nombre_proveedor,
                              po.mensaje, po.fecha_creacion, po.usuario
                     ORDER BY p.id_pedido DESC", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "compra_local",           reader["compralocal"] },
                        { "observaciones",          reader["observaciones"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "proveedor",              reader["nombre_proveedor"] },
                        { "fecha_entrega",          reader["fecha_entrega"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] },
                        { "nombre",                 reader["nombre_usuario"] },
                        { "apellido",               reader["apellido_usuario"] },
                        { "imagenes",               reader["imagenes"] },
                        { "ultimo_mensaje",         reader["ultimo_mensaje"] ?? "" },
                        { "fecha_ultimo_mensaje",   reader["fecha_ultimo_mensaje"] },
                        { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // =====================================================================
        // GET por estado
        // =====================================================================
        private async Task<IActionResult> GetPedidosPorEstado(string estado)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT p.*,
                           u.nombre  AS nombre_usuario,
                           u.apellido AS apellido_usuario,
                           ARRAY_AGG(DISTINCT pi.ruta_archivo) FILTER (WHERE pi.ruta_archivo IS NOT NULL) AS imagenes,
                           po.mensaje        AS ultimo_mensaje,
                           po.fecha_creacion  AS fecha_ultimo_mensaje,
                           po.usuario        AS usuario_ultimo_mensaje
                      FROM pedidos p
                      LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                      LEFT JOIN usuarios u  ON p.id_usuario_creacion = u.id_usuario
                      LEFT JOIN LATERAL (
                          SELECT mensaje, fecha_creacion, usuario
                          FROM   pedidos_observaciones obs
                          WHERE  obs.id_pedido = p.id_pedido
                          ORDER  BY obs.fecha_creacion DESC
                          LIMIT  1
                      ) po ON true
                     WHERE p.estado = @estado AND p.tipo = 'pedido'
                     GROUP BY p.id_pedido, u.nombre, u.apellido,
                              po.mensaje, po.fecha_creacion, po.usuario
                     ORDER BY p.id_pedido DESC", connection);

                command.Parameters.AddWithValue("@estado", estado);
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "observaciones",          reader["observaciones"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] },
                        { "nombre",                 reader["nombre_usuario"] },
                        { "apellido",               reader["apellido_usuario"] },
                        { "imagenes",               reader["imagenes"] },
                        { "ultimo_mensaje",         reader["ultimo_mensaje"] ?? "" },
                        { "fecha_ultimo_mensaje",   reader["fecha_ultimo_mensaje"] },
                        { "usuario_ultimo_mensaje", reader["usuario_ultimo_mensaje"] ?? "" }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        [HttpGet("asignado")] public Task<IActionResult> GetAllPedidosAsignado() => GetPedidosPorEstado("ASIGNADO");
        [HttpGet("proceso")] public Task<IActionResult> GetAllPedidosProceso() => GetPedidosPorEstado("PROCESO");
        [HttpGet("enviado")] public Task<IActionResult> GetAllPedidosEnviado() => GetPedidosPorEstado("ENVIADO");

        // =====================================================================
        // GET /api/pedidos/rev
        // =====================================================================
        [HttpGet("rev")]
        public async Task<IActionResult> GetAllPedidosRev()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT p.*,
                           u.nombre  AS nombre_usuario,
                           u.apellido AS apellido_usuario,
                           ARRAY_AGG(pi.ruta_archivo) AS imagenes
                      FROM pedidos p
                      LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                      LEFT JOIN usuarios u  ON p.id_usuario_creacion = u.id_usuario
                     WHERE p.estado = 'REVISADO' OR p.estado = 'ENVIADO'
                     GROUP BY p.id_pedido, u.nombre, u.apellido
                     ORDER BY p.id_pedido DESC", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "observaciones",          reader["observaciones"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] },
                        { "nombre",                 reader["nombre_usuario"] },
                        { "apellido",               reader["apellido_usuario"] },
                        { "imagenes",               reader["imagenes"] }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // =====================================================================
        // GET /api/pedidos/error
        // =====================================================================
        [HttpGet("error")]
        public async Task<IActionResult> GetAllPedidosError()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT p.*,
                           ARRAY_AGG(pi.ruta_archivo) AS imagenes
                      FROM pedidos p
                      LEFT JOIN imagenes pi ON p.id_pedido = pi.id_pedido
                     WHERE p.estado = 'ERRONEO'
                     GROUP BY p.id_pedido
                     ORDER BY p.id_pedido", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "observaciones",          reader["observaciones"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] },
                        { "imagenes",               reader["imagenes"] }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // =====================================================================
        // GET /api/pedidos/{id}
        // =====================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPedidoById(int id)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                var pedido = new Dictionary<string, object>();

                using (var commandPedido = new NpgsqlCommand(
                    "SELECT * FROM pedidos WHERE id_pedido = @id", connection))
                {
                    commandPedido.Parameters.AddWithValue("@id", id);
                    using var readerPedido = await commandPedido.ExecuteReaderAsync();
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
                    }
                    else return NotFound($"Pedido con ID {id} no encontrado");
                }

                var images = new List<Dictionary<string, object>>();
                using (var imagesCommand = new NpgsqlCommand(
                    "SELECT * FROM imagenes WHERE id_pedido = @id", connection))
                {
                    imagesCommand.Parameters.AddWithValue("@id", id);
                    using var imagesReader = await imagesCommand.ExecuteReaderAsync();
                    while (await imagesReader.ReadAsync())
                        images.Add(new Dictionary<string, object>
                        {
                            { "id_imagen",      imagesReader["id_imagen"] },
                            { "nombre_archivo", imagesReader["nombre_archivo"] },
                            { "ruta_archivo",   imagesReader["ruta_archivo"] },
                            { "tipo_archivo",   imagesReader["tipo_archivo"] },
                            { "tamaño_kb",      imagesReader["tamaño_kb"] },
                            { "fecha_carga",    imagesReader["fecha_carga"] }
                        });
                }
                return Ok(new { Pedido = pedido, Imagenes = images });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener pedido: {ex.Message}\n{ex.StackTrace}");
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // =====================================================================
        // GET /api/pedidos/user={id}
        // =====================================================================
        [HttpGet("user={id}")]
        public async Task<IActionResult> GetPedidoByUser(int id)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT a.*,
                           COUNT(DISTINCT b.mensaje) AS total_mensajes,
                           ARRAY_AGG(DISTINCT i.ruta_archivo)   FILTER (WHERE i.ruta_archivo   IS NOT NULL) AS imagenes,
                           ARRAY_AGG(DISTINCT i.id_imagen)      FILTER (WHERE i.id_imagen      IS NOT NULL) AS imagenes_ids,
                           ARRAY_AGG(DISTINCT i.nombre_archivo) FILTER (WHERE i.nombre_archivo IS NOT NULL) AS imagenes_nombres,
                           ARRAY_AGG(DISTINCT i.tipo_archivo)   FILTER (WHERE i.tipo_archivo   IS NOT NULL) AS imagenes_tipos,
                           ARRAY_AGG(DISTINCT i.tamaño_kb)      FILTER (WHERE i.tamaño_kb      IS NOT NULL) AS imagenes_tamanios,
                           ARRAY_AGG(DISTINCT i.fecha_carga)    FILTER (WHERE i.fecha_carga    IS NOT NULL) AS imagenes_fechas
                      FROM pedidos a
                      LEFT JOIN pedidos_observaciones b ON a.id_pedido = b.id_pedido
                      LEFT JOIN imagenes i              ON a.id_pedido = i.id_pedido
                     WHERE a.id_usuario_creacion = @id
                     GROUP BY a.id_pedido
                     ORDER BY a.id_pedido DESC", connection);

                command.Parameters.AddWithValue("@id", id);
                var resultado = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var pedido = new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "observaciones",          reader["total_mensajes"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] }
                    };
                    resultado.Add(new { Pedido = pedido, Imagenes = BuildImageList(reader) });
                }
                if (!resultado.Any()) return NotFound($"No se encontraron pedidos para el usuario con ID {id}");
                return Ok(resultado);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // =====================================================================
        // GET /api/pedidos/suge={id}
        // =====================================================================
        [HttpGet("suge={id}")]
        public async Task<IActionResult> GetSugeridoByUser(int id)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT s.*,
                           ARRAY_AGG(DISTINCT i.ruta_archivo)   FILTER (WHERE i.ruta_archivo   IS NOT NULL) AS imagenes,
                           ARRAY_AGG(DISTINCT i.id_imagen)      FILTER (WHERE i.id_imagen      IS NOT NULL) AS imagenes_ids,
                           ARRAY_AGG(DISTINCT i.nombre_archivo) FILTER (WHERE i.nombre_archivo IS NOT NULL) AS imagenes_nombres,
                           ARRAY_AGG(DISTINCT i.tipo_archivo)   FILTER (WHERE i.tipo_archivo   IS NOT NULL) AS imagenes_tipos,
                           ARRAY_AGG(DISTINCT i.tamaño_kb)      FILTER (WHERE i.tamaño_kb      IS NOT NULL) AS imagenes_tamanios,
                           ARRAY_AGG(DISTINCT i.fecha_carga)    FILTER (WHERE i.fecha_carga    IS NOT NULL) AS imagenes_fechas
                      FROM sugeridos s
                      LEFT JOIN imagensuge i ON s.id_sugerido = i.id_sugerido
                     WHERE s.id_usuario_creacion = @id
                     GROUP BY s.id_sugerido
                     ORDER BY s.id_sugerido DESC", connection);

                command.Parameters.AddWithValue("@id", id);
                var resultado = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var pedido = new Dictionary<string, object>
                    {
                        { "id_sugerido",            reader["id_sugerido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "observaciones",          reader["observaciones"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] }
                    };
                    resultado.Add(new { Pedido = pedido, Imagenes = BuildImageList(reader) });
                }
                if (!resultado.Any()) return NotFound($"No se encontraron sugeridos para el usuario con ID {id}");
                return Ok(resultado);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // =====================================================================
        // GET /api/pedidos/usuario={id}
        // =====================================================================
        [HttpGet("usuario={id}")]
        public async Task<IActionResult> GetPedidoByUserWeb(int id)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using var command = new NpgsqlCommand(
                    @"SELECT p.*,
                           ARRAY_AGG(DISTINCT i.ruta_archivo)   FILTER (WHERE i.ruta_archivo   IS NOT NULL) AS imagenes,
                           ARRAY_AGG(DISTINCT i.id_imagen)      FILTER (WHERE i.id_imagen      IS NOT NULL) AS imagenes_ids,
                           ARRAY_AGG(DISTINCT i.nombre_archivo) FILTER (WHERE i.nombre_archivo IS NOT NULL) AS imagenes_nombres,
                           ARRAY_AGG(DISTINCT i.tipo_archivo)   FILTER (WHERE i.tipo_archivo   IS NOT NULL) AS imagenes_tipos,
                           ARRAY_AGG(DISTINCT i.tamaño_kb)      FILTER (WHERE i.tamaño_kb      IS NOT NULL) AS imagenes_tamanios,
                           ARRAY_AGG(DISTINCT i.fecha_carga)    FILTER (WHERE i.fecha_carga    IS NOT NULL) AS imagenes_fechas
                      FROM pedidos p
                      LEFT JOIN imagenes i ON p.id_pedido = i.id_pedido
                     WHERE p.id_usuario_creacion = @id
                     GROUP BY p.id_pedido
                     ORDER BY p.id_pedido DESC", connection);

                command.Parameters.AddWithValue("@id", id);
                var resultado = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var pedido = new Dictionary<string, object>
                    {
                        { "id_pedido",              reader["id_pedido"] },
                        { "codigo",                 reader["codigo"] },
                        { "descripcion",            reader["descripcion"] },
                        { "cantidad",               reader["cantidad"] },
                        { "observaciones",          reader["observaciones"] },
                        { "modelo",                 reader["modelo"] },
                        { "cliente",                reader["cliente"] },
                        { "ot",                     reader["ot"] },
                        { "estado",                 reader["estado"] },
                        { "fecha_creacion",         reader["fecha_creacion"] },
                        { "fecha_modificacion",     reader["fecha_modificacion"] },
                        { "id_usuario_creacion",    reader["id_usuario_creacion"] },
                        { "id_usuario_modificacion",reader["id_usuario_modificacion"] }
                    };
                    resultado.Add(new { Pedido = pedido, Imagenes = BuildImageList(reader) });
                }
                if (!resultado.Any()) return NotFound($"No se encontraron pedidos para el usuario con ID {id}");
                return Ok(resultado);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // Helper para construir lista de imágenes desde arrays de PostgreSQL
        private static List<Dictionary<string, object>> BuildImageList(NpgsqlDataReader reader)
        {
            var images = new List<Dictionary<string, object>>();
            var rutasArray = reader["imagenes"] as string[];
            var idsArray = reader["imagenes_ids"] as int[];
            var nombresArray = reader["imagenes_nombres"] as string[];
            var tiposArray = reader["imagenes_tipos"] as string[];
            var tamaniosArray = reader["imagenes_tamanios"] as long[];
            var fechasArray = reader["imagenes_fechas"] as DateTime[];

            if (rutasArray == null) return images;
            for (int idx = 0; idx < rutasArray.Length; idx++)
                images.Add(new Dictionary<string, object>
                {
                    { "id_imagen",      idsArray      != null && idx < idsArray.Length      ? idsArray[idx]      : (object)DBNull.Value },
                    { "nombre_archivo", nombresArray  != null && idx < nombresArray.Length  ? nombresArray[idx]  : "" },
                    { "ruta_archivo",   rutasArray[idx] },
                    { "tipo_archivo",   tiposArray    != null && idx < tiposArray.Length    ? tiposArray[idx]    : "" },
                    { "tamaño_kb",      tamaniosArray != null && idx < tamaniosArray.Length ? tamaniosArray[idx] : 0L },
                    { "fecha_carga",    fechasArray   != null && idx < fechasArray.Length   ? fechasArray[idx]   : (object)DBNull.Value }
                });
            return images;
        }

        // =====================================================================
        // POST /api/pedidos
        // =====================================================================
        [HttpPost]
        public async Task<IActionResult> CreatePedido([FromBody] Pedido pedido)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                try
                {
                    using var insertCommand = new NpgsqlCommand(
                        @"INSERT INTO pedidos (
                            codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                            id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                        ) VALUES (
                            @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                            @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, @estado, @tipo
                        ) RETURNING id_pedido", connection);
                    insertCommand.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    insertCommand.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                    insertCommand.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                    insertCommand.Parameters.AddWithValue("@id_usuario_creacion", pedido.IdUsuarioCreacion);
                    insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", pedido.IdUsuarioModificacion);
                    insertCommand.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                    insertCommand.Parameters.AddWithValue("@modelo", pedido.Modelo);
                    insertCommand.Parameters.AddWithValue("@cliente", pedido.Cliente);
                    insertCommand.Parameters.AddWithValue("@ot", pedido.Ot);
                    insertCommand.Parameters.AddWithValue("@estado", "PENDIENTE");
                    insertCommand.Parameters.AddWithValue("@tipo", pedido.Tipo);
                    pedido.id_pedido = Convert.ToInt32(await insertCommand.ExecuteScalarAsync());
                    return CreatedAtAction(nameof(GetPedidoById), new { id = pedido.id_pedido }, pedido);
                }
                catch (PostgresException ex) when (ex.SqlState == "23505")
                { return Conflict("Ya existe un pedido con ese codigo."); }
            }
            catch (Exception ex) { return BadRequest($"Error al crear pedido: {ex.Message}"); }
        }

        // =====================================================================
        // POST /api/pedidos/sugerido
        // =====================================================================
        [HttpPost("sugerido")]
        public async Task<IActionResult> CreateSugerido([FromBody] Pedido pedido)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using (var checkCmd = new NpgsqlCommand(
                    @"SELECT COUNT(*) FROM sugeridos
                       WHERE codigo = @codigo
                         AND EXTRACT(MONTH FROM fecha_creacion) = EXTRACT(MONTH FROM CURRENT_DATE)
                         AND EXTRACT(YEAR  FROM fecha_creacion) = EXTRACT(YEAR  FROM CURRENT_DATE)", connection))
                {
                    checkCmd.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest(new { Error = "Error al crear sugerido: Sugerido ya existe", message = "Sugerido ya existe" });
                }
                try
                {
                    using var insertCommand = new NpgsqlCommand(
                        @"INSERT INTO sugeridos (
                            codigo, descripcion, observaciones, fecha_creacion, fecha_modificacion,
                            id_usuario_creacion, id_usuario_modificacion, cantidad, modelo, cliente, ot, estado, tipo
                        ) VALUES (
                            @codigo, @descripcion, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP,
                            @id_usuario_creacion, @id_usuario_modificacion, @cantidad, @modelo, @cliente, @ot, 'PENDIENTE', @tipo
                        ) RETURNING id_sugerido", connection);
                    insertCommand.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    insertCommand.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                    insertCommand.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                    insertCommand.Parameters.AddWithValue("@id_usuario_creacion", pedido.IdUsuarioCreacion);
                    insertCommand.Parameters.AddWithValue("@id_usuario_modificacion", pedido.IdUsuarioModificacion);
                    insertCommand.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                    insertCommand.Parameters.AddWithValue("@modelo", pedido.Modelo);
                    insertCommand.Parameters.AddWithValue("@cliente", pedido.Cliente);
                    insertCommand.Parameters.AddWithValue("@ot", pedido.Ot);
                    insertCommand.Parameters.AddWithValue("@tipo", "sugerido");
                    pedido.id_pedido = Convert.ToInt32(await insertCommand.ExecuteScalarAsync());
                    return CreatedAtAction(nameof(GetPedidoById), new { id = pedido.id_pedido }, pedido);
                }
                catch (PostgresException ex) when (ex.SqlState == "23505")
                { return Conflict("Ya existe un sugerido con ese codigo."); }

                return BadRequest("No se pudo crear el sugerido.");
            }
            catch (Exception ex) { return BadRequest($"Error al crear sugerido: {ex.Message}"); }
        }

        // =====================================================================
        // PUT /api/pedidos/{id}
        // =====================================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdatePedido(int id, [FromBody] Pedido1 pedido)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using (var command = new NpgsqlCommand(
                    @"UPDATE pedidos
                         SET codigo=@codigo, descripcion=@descripcion, observaciones=@observaciones,
                             cantidad=@cantidad, modelo=@modelo, cliente=@cliente, ot=@ot,
                             estado=@estado, fecha_modificacion=CURRENT_TIMESTAMP
                       WHERE id_pedido=@id", connection))
                {
                    command.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    command.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                    command.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                    command.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                    command.Parameters.AddWithValue("@modelo", pedido.Modelo);
                    command.Parameters.AddWithValue("@cliente", pedido.Cliente);
                    command.Parameters.AddWithValue("@ot", pedido.Ot);
                    command.Parameters.AddWithValue("@estado", pedido.Estado);
                    command.Parameters.AddWithValue("@id", id);
                    if (await command.ExecuteNonQueryAsync() == 0) return NotFound($"Pedido con ID {id} no encontrado");
                }
                using var sel = new NpgsqlCommand("SELECT * FROM pedidos WHERE id_pedido = @id", connection);
                sel.Parameters.AddWithValue("@id", id);
                using var reader = await sel.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    return Ok(new Pedido1
                    {
                        id_pedido = reader.GetInt32(reader.GetOrdinal("id_pedido")),
                        Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                        Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                        Cantidad = reader.GetInt32(reader.GetOrdinal("cantidad")),
                        Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                        Cliente = reader.GetString(reader.GetOrdinal("cliente")),
                        Ot = reader.GetString(reader.GetOrdinal("ot")),
                        Estado = reader.GetString(reader.GetOrdinal("estado"))
                    });
                return NotFound($"Pedido con ID {id} no encontrado");
            }
            catch (Exception ex) { return BadRequest($"Error al actualizar pedido: {ex.Message}"); }
        }

        // =====================================================================
        // PUT /api/pedidos/actualiza/{id}
        // =====================================================================
        [HttpPut("actualiza/{id}")]
        public async Task<IActionResult> UpdatePedido1(int id, [FromBody] Pedido2 pedido)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using (var command = new NpgsqlCommand(
                    @"UPDATE pedidos
                         SET codigo=@codigo, descripcion=@descripcion, observaciones=@observaciones,
                             cantidad=@cantidad, modelo=@modelo, cliente=@cliente, ot=@ot,
                             estado=@estado, compralocal=@compra_local,
                             fecha_modificacion=CURRENT_TIMESTAMP
                       WHERE id_pedido=@id", connection))
                {
                    command.Parameters.AddWithValue("@codigo", pedido.Codigo);
                    command.Parameters.AddWithValue("@descripcion", pedido.Descripcion);
                    command.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(pedido.Observaciones) ? DBNull.Value : (object)pedido.Observaciones);
                    command.Parameters.AddWithValue("@cantidad", pedido.Cantidad);
                    command.Parameters.AddWithValue("@modelo", pedido.Modelo);
                    command.Parameters.AddWithValue("@cliente", pedido.Cliente);
                    command.Parameters.AddWithValue("@ot", pedido.Ot);
                    command.Parameters.AddWithValue("@estado", pedido.Estado);
                    command.Parameters.AddWithValue("@compra_local", pedido.compra_local);
                    command.Parameters.AddWithValue("@id", id);
                    if (await command.ExecuteNonQueryAsync() == 0) return NotFound($"Pedido con ID {id} no encontrado");
                }
                using var sel = new NpgsqlCommand("SELECT * FROM pedidos WHERE id_pedido = @id", connection);
                sel.Parameters.AddWithValue("@id", id);
                using var reader = await sel.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    return Ok(new Pedido2
                    {
                        id_pedido = reader.GetInt32(reader.GetOrdinal("id_pedido")),
                        Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                        Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                        Cantidad = reader.GetInt32(reader.GetOrdinal("cantidad")),
                        Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                        Cliente = reader.GetString(reader.GetOrdinal("cliente")),
                        Ot = reader.GetString(reader.GetOrdinal("ot")),
                        Estado = reader.GetString(reader.GetOrdinal("estado")),
                        compra_local = reader.IsDBNull(reader.GetOrdinal("compralocal")) ? false : reader.GetBoolean(reader.GetOrdinal("compralocal"))
                    });
                return NotFound($"Pedido con ID {id} no encontrado");
            }
            catch (Exception ex) { return BadRequest($"Error al actualizar pedido: {ex.Message}"); }
        }

        // =====================================================================
        // PUT /api/pedidos/obser={id}
        // =====================================================================
        [HttpPut("obser={id}")]
        public async Task<IActionResult> UpdatePedidoObservacion(int id, [FromBody] PedidoUpdateRequest request)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                await using var transaction = await connection.BeginTransactionAsync();
                try
                {
                    using (var cmdUpdatePedido = new NpgsqlCommand(
                        @"UPDATE pedidos
                             SET codigo=@codigo, descripcion=@descripcion, observaciones=@observaciones,
                                 cantidad=@cantidad, modelo=@modelo, cliente=@cliente, ot=@ot,
                                 estado=@estado, fecha_modificacion=CURRENT_TIMESTAMP,
                                 id_usuario_modificacion=@id_usuario_modificacion
                           WHERE id_pedido=@id", connection, transaction))
                    {
                        cmdUpdatePedido.Parameters.AddWithValue("@codigo", request.Pedido.Codigo);
                        cmdUpdatePedido.Parameters.AddWithValue("@descripcion", request.Pedido.Descripcion);
                        cmdUpdatePedido.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(request.Pedido.Observaciones) ? DBNull.Value : (object)request.Pedido.Observaciones);
                        cmdUpdatePedido.Parameters.AddWithValue("@cantidad", request.Pedido.Cantidad);
                        cmdUpdatePedido.Parameters.AddWithValue("@modelo", request.Pedido.Modelo);
                        cmdUpdatePedido.Parameters.AddWithValue("@cliente", request.Pedido.Cliente);
                        cmdUpdatePedido.Parameters.AddWithValue("@ot", request.Pedido.Ot);
                        cmdUpdatePedido.Parameters.AddWithValue("@estado", request.Pedido.Estado);
                        cmdUpdatePedido.Parameters.AddWithValue("@id_usuario_modificacion", request.IdUsuario);
                        cmdUpdatePedido.Parameters.AddWithValue("@id", id);
                        if (await cmdUpdatePedido.ExecuteNonQueryAsync() == 0)
                        { await transaction.RollbackAsync(); return NotFound($"Pedido con ID {id} no encontrado"); }
                    }

                    int? observationId = null;
                    if (!string.IsNullOrEmpty(request.NuevaObservacion))
                    {
                        using var cmdInsert = new NpgsqlCommand(
                            @"INSERT INTO pedidos_observaciones (id_pedido, id_usuario_creacion, mensaje, fecha_creacion)
                              VALUES (@id_pedido, @id_usuario_creacion, @mensaje, CURRENT_TIMESTAMP)
                              RETURNING id_observacion", connection, transaction);
                        cmdInsert.Parameters.AddWithValue("@id_pedido", id);
                        cmdInsert.Parameters.AddWithValue("@id_usuario_creacion", request.IdUsuario);
                        cmdInsert.Parameters.AddWithValue("@mensaje", request.NuevaObservacion);
                        observationId = (int)await cmdInsert.ExecuteScalarAsync();
                    }

                    if (request.Imagenes?.Count > 0 && observationId.HasValue)
                        await SaveObservationImages(request.Imagenes, observationId.Value,
                            _uploadPath, "pedidos_observaciones_imagenes", "id_observacion",
                            connection, transaction);

                    await transaction.CommitAsync();
                    var updated = await GetPedidoWithObservationsAsync(id, connection);
                    return Ok(updated);
                }
                catch (Exception ex) { await transaction.RollbackAsync(); throw new Exception($"Error en la transaccion: {ex.Message}", ex); }
            }
            catch (Exception ex) { return BadRequest($"Error al actualizar pedido: {ex.Message}"); }
        }

        // =====================================================================
        // POST /api/pedidos/asignar-proveedor
        // =====================================================================
        [HttpPost("asignar-proveedor")]
        public async Task<IActionResult> AsignarProveedor([FromForm] AsignarProveedorRequest request)
        {
            if (request.Id_pedido <= 0 || request.Id_proveedor <= 0 || request.Factura_archivo == null)
                return BadRequest(new { message = "Datos de proveedor o archivo de factura incompletos." });

            string facturaPath = null;
            try
            {
                string uniqueFileName = Guid.NewGuid().ToString() + "_" + request.Factura_archivo.FileName;

                // ✅ CAMBIO: ContentRootPath en lugar de AppContext.BaseDirectory
                var absoluteFolder = PhysicalPath(_uploadPath4);

                Directory.CreateDirectory(absoluteFolder);

                string absoluteFilePath = Path.Combine(absoluteFolder, uniqueFileName);
                await using (var fileStream = new FileStream(absoluteFilePath, FileMode.Create))
                    await request.Factura_archivo.CopyToAsync(fileStream);

                // ✅ Solo guardamos el nombre, no la ruta física
                facturaPath = uniqueFileName;
            }
            catch (Exception ex)
            { return StatusCode(500, new { message = $"Error al guardar el archivo: {ex.Message}" }); }

            await using var connection = await GetOpenConnectionAsync();
            using var command = new NpgsqlCommand(
                @"UPDATE pedidos
                     SET id_proveedor=@Id_proveedor, fecha_cotizacion=@Fecha_cotizacion,
                         fecha_entrega=@Fecha_entrega, numero_factura=@Numero_factura,
                         factura_path=@Factura_path, estado='ASIGNADO'
                   WHERE id_pedido=@Id_pedido", connection);
            command.Parameters.AddWithValue("Id_proveedor", request.Id_proveedor);
            command.Parameters.AddWithValue("Fecha_cotizacion", request.Fecha_cotizacion);
            command.Parameters.AddWithValue("Fecha_entrega", request.Fecha_entrega);
            command.Parameters.AddWithValue("Numero_factura", request.Numero_factura);
            command.Parameters.AddWithValue("Factura_path", (object)facturaPath ?? DBNull.Value);
            command.Parameters.AddWithValue("Id_pedido", request.Id_pedido);
            await command.ExecuteNonQueryAsync();
            return Ok(new { message = "Proveedor asignado y datos de factura actualizados." });
        }

        // =====================================================================
        // GET observaciones
        // =====================================================================
        private static readonly Dictionary<string, (string obsTable, string imgTable, string obsFk, string imgFk)>
            _obsConfig = new()
            {
                ["pedido"] = ("pedidos_observaciones", "pedidos_observaciones_imagenes", "id_pedido", "id_observacion"),
                ["oil"] = ("pedidosoil_observaciones", "pedidosoil_observaciones_imagenes", "id_pedidooil", "id_observacionoil"),
                ["filter"] = ("pedidosfilter_observaciones", "pedidosfilter_observaciones_imagenes", "id_pedidofilter", "id_observacionfilter"),
                ["vidrios"] = ("pedidos_vidrios_observaciones", "pedidos_vidrios_observaciones_imagenes", "id_pedido_vidrio", "id_observacion_vidrio"),
                ["insumos"] = ("pedidosinsumos_observaciones", "pedidosinsumos_observaciones_imagenes", "id_pedidoinsumos", "id_observacioninsumos"),
            };

        private async Task<IActionResult> GetObservacionesGenerico(int idPedido, string tipo)
        {
            try
            {
                var (obsTable, imgTable, obsFk, imgFk) = _obsConfig[tipo];
                await using var connection = await GetOpenConnectionAsync();
                using var cmd = new NpgsqlCommand($@"
                    SELECT o.id_observacion, o.mensaje, o.fecha_creacion, o.usuario,
                           ARRAY_AGG(
                               CASE WHEN i.ruta_imagen IS NOT NULL
                               THEN json_build_object(
                                   'idImagen', i.id_imagen, 'rutaImagen', i.ruta_imagen,
                                   'nombreArchivo', i.nombre_archivo, 'tipoArchivo', i.tipo_archivo, 'tamanoKb', i.tamaño_kb
                               )::text ELSE NULL END
                           ) FILTER (WHERE i.ruta_imagen IS NOT NULL) AS imagenes
                      FROM {obsTable} o
                      LEFT JOIN {imgTable} i ON o.id_observacion = i.{imgFk}
                     WHERE o.{obsFk} = @idPedido
                     GROUP BY o.id_observacion, o.mensaje, o.fecha_creacion, o.usuario
                     ORDER BY o.fecha_creacion DESC", connection);
                cmd.Parameters.AddWithValue("@idPedido", idPedido);
                return Ok(await ReadObservacionesAsync(cmd));
            }
            catch (Exception ex) { return BadRequest($"Error al obtener observaciones: {ex.Message}"); }
        }

        [HttpGet("observaciones/{idPedido}")] public Task<IActionResult> GetObservaciones(int idPedido) => GetObservacionesGenerico(idPedido, "pedido");
        [HttpGet("observacionesoil/{idPedido}")] public Task<IActionResult> GetObservacionesoil(int idPedido) => GetObservacionesGenerico(idPedido, "oil");
        [HttpGet("observacionesfilter/{idPedido}")] public Task<IActionResult> GetObservacionesfilter(int idPedido) => GetObservacionesGenerico(idPedido, "filter");
        [HttpGet("observacionesvidrios/{idPedido}")] public Task<IActionResult> GetObservacionesVidrio(int idPedido) => GetObservacionesGenerico(idPedido, "vidrios");
        [HttpGet("observacionesinsumos/{idPedido}")] public Task<IActionResult> GetObservacionesinsumos(int idPedido) => GetObservacionesGenerico(idPedido, "insumos");

        private async Task<List<object>> ReadObservacionesAsync(NpgsqlCommand cmd)
        {
            var observaciones = new List<object>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var imagenes = new List<object>();
                var imgOrdinal = reader.GetOrdinal("imagenes");
                if (!reader.IsDBNull(imgOrdinal))
                {
                    var pgArray = reader.GetValue(imgOrdinal) as Array;
                    if (pgArray != null)
                        foreach (var item in pgArray)
                        {
                            if (item == null || string.IsNullOrEmpty(item.ToString())) continue;
                            try
                            {
                                using var doc = JsonDocument.Parse(item.ToString());
                                imagenes.Add(new
                                {
                                    IdImagen = doc.RootElement.GetProperty("idImagen").GetInt32(),
                                    RutaImagen = doc.RootElement.GetProperty("rutaImagen").GetString(),
                                    NombreArchivo = doc.RootElement.GetProperty("nombreArchivo").GetString(),
                                    TipoArchivo = doc.RootElement.GetProperty("tipoArchivo").GetString(),
                                    TamanoKb = doc.RootElement.GetProperty("tamanoKb").GetInt32()
                                });
                            }
                            catch (JsonException) { imagenes.Add(new { RutaImagen = item.ToString() }); }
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
            return observaciones;
        }

        // =====================================================================
        // POST observaciones
        // =====================================================================
        private async Task<IActionResult> AddObservacionGenerico(
            int idPedido, string mensaje, string usuario,
            List<IFormFile> imagenes, string tipo,
            string uploadPath,
            bool actualizarFechaPedido = false)
        {
            try
            {
                var (obsTable, imgTable, obsFk, imgFk) = _obsConfig[tipo];
                await using var connection = await GetOpenConnectionAsync();
                await using var transaction = await connection.BeginTransactionAsync();
                try
                {
                    using var cmdInsert = new NpgsqlCommand($@"
                        INSERT INTO {obsTable} ({obsFk}, mensaje, fecha_creacion, usuario)
                        VALUES (@idPedido, @mensaje, CURRENT_TIMESTAMP, @usuario)
                        RETURNING id_observacion", connection, transaction);
                    cmdInsert.Parameters.AddWithValue("@idPedido", idPedido);
                    cmdInsert.Parameters.AddWithValue("@mensaje", mensaje ?? string.Empty);
                    cmdInsert.Parameters.AddWithValue("@usuario", usuario ?? string.Empty);
                    int obsId = (int)await cmdInsert.ExecuteScalarAsync();

                    if (imagenes?.Count > 0)
                        await SaveObservationImages(imagenes, obsId, uploadPath, imgTable, imgFk, connection, transaction);

                    if (actualizarFechaPedido)
                    {
                        using var cmdUpdate = new NpgsqlCommand(
                            "UPDATE pedidos SET fecha_modificacion = CURRENT_TIMESTAMP WHERE id_pedido = @id",
                            connection, transaction);
                        cmdUpdate.Parameters.AddWithValue("@id", idPedido);
                        await cmdUpdate.ExecuteNonQueryAsync();
                    }

                    await transaction.CommitAsync();
                    return Ok(new { IdObservacion = obsId, Mensaje = "Observacion agregada correctamente" });
                }
                catch (Exception ex) { await transaction.RollbackAsync(); throw new Exception($"Error en la transaccion: {ex.Message}", ex); }
            }
            catch (Exception ex) { return BadRequest($"Error al agregar observacion: {ex.Message}"); }
        }

        [HttpPost("observacion")]
        public Task<IActionResult> AddObservacion([FromForm] ObservacionRequest r) =>
            AddObservacionGenerico(r.IdPedido, r.Mensaje, r.Usuario, r.Imagenes, "pedido", _uploadPath, actualizarFechaPedido: true);

        [HttpPost("observacionoil")]
        public Task<IActionResult> AddObservacionoil([FromForm] ObservacionOilRequest r) =>
            AddObservacionGenerico(r.IdPedido, r.Mensaje, r.Usuario, r.Imagenes, "oil", _uploadPath1);

        [HttpPost("observacionfilter")]
        public Task<IActionResult> AddObservacionfilter([FromForm] ObservacionFilterRequest r) =>
            AddObservacionGenerico(r.IdPedido, r.Mensaje, r.Usuario, r.Imagenes, "filter", _uploadPath2);

        [HttpPost("observacionvidrios")]
        public Task<IActionResult> AddObservacionVidrio([FromForm] ObservacionVidrioRequest r) =>
            AddObservacionGenerico(r.IdPedido, r.Mensaje, r.Usuario, r.Imagenes, "vidrios", _uploadPathVidrios);

        [HttpPost("observacioninsumos")]
        public Task<IActionResult> AddObservacioninsumos([FromForm] ObservacionInsumosRequest r) =>
            AddObservacionGenerico(r.IdPedido, r.Mensaje, r.Usuario, r.Imagenes, "insumos", _uploadPath3);

        // =====================================================================
        // HELPER: guardar imágenes de observación
        // =====================================================================
        private async Task SaveObservationImages(
            List<IFormFile> imagenes, int observationId,
            string uploadPathRel, string tableName, string fkColumnName,
            NpgsqlConnection connection, Npgsql.NpgsqlTransaction transaction)
        {
            // ✅ CAMBIO 1: construir ruta física usando ContentRootPath
            var carpetaFisica = PhysicalPath(uploadPathRel);
            if (!Directory.Exists(carpetaFisica))
                Directory.CreateDirectory(carpetaFisica);

            foreach (var imagen in imagenes)
            {
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);
                string filePath = Path.Combine(carpetaFisica, fileName);

                await using (var stream = new FileStream(filePath, FileMode.Create))
                    await imagen.CopyToAsync(stream);

                using var cmdInsertImage = new NpgsqlCommand($@"
                    INSERT INTO {tableName} ({fkColumnName}, ruta_imagen, nombre_archivo, tipo_archivo, tamaño_kb, fecha_subida)
                    VALUES (@fk, @ruta_imagen, @nombre_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP)",
                    connection, transaction);
                cmdInsertImage.Parameters.AddWithValue("@fk", observationId);
                // ✅ CAMBIO 2: solo el nombre del archivo en BD, no la ruta física completa
                cmdInsertImage.Parameters.AddWithValue("@ruta_imagen", fileName);
                cmdInsertImage.Parameters.AddWithValue("@nombre_archivo", imagen.FileName);
                cmdInsertImage.Parameters.AddWithValue("@tipo_archivo", imagen.ContentType);
                cmdInsertImage.Parameters.AddWithValue("@tamaño_kb", imagen.Length / 1024);
                await cmdInsertImage.ExecuteNonQueryAsync();
            }
        }

        // =====================================================================
        // HELPER: GetPedidoWithObservationsAsync
        // =====================================================================
        private async Task<PedidoResponse> GetPedidoWithObservationsAsync(int pedidoId, NpgsqlConnection connection)
        {
            Pedido1 pedido = null;
            using (var cmdPedido = new NpgsqlCommand("SELECT * FROM pedidos WHERE id_pedido = @id", connection))
            {
                cmdPedido.Parameters.AddWithValue("@id", pedidoId);
                using var reader = await cmdPedido.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    pedido = new Pedido1
                    {
                        id_pedido = reader.GetInt32(reader.GetOrdinal("id_pedido")),
                        Codigo = reader.GetString(reader.GetOrdinal("codigo")),
                        Descripcion = reader.GetString(reader.GetOrdinal("descripcion")),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                        Cantidad = reader.GetInt32(reader.GetOrdinal("cantidad")),
                        Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                        Cliente = reader.GetString(reader.GetOrdinal("cliente")),
                        Ot = reader.GetString(reader.GetOrdinal("ot")),
                        Estado = reader.GetString(reader.GetOrdinal("estado"))
                    };
                else return null;
            }

            var observaciones = new List<ObservacionResumen>();
            using (var cmdObs = new NpgsqlCommand(
                @"SELECT o.id_observacion, o.mensaje, o.fecha_creacion, o.id_usuario_creacion,
                         COUNT(i.id_imagen) AS cantidad_imagenes
                    FROM pedidos_observaciones o
                    LEFT JOIN pedidos_observaciones_imagenes i ON o.id_observacion = i.id_observacion
                   WHERE o.id_pedido = @id_pedido
                   GROUP BY o.id_observacion, o.mensaje, o.fecha_creacion, o.id_usuario_creacion
                   ORDER BY o.fecha_creacion DESC
                   LIMIT 10", connection))
            {
                cmdObs.Parameters.AddWithValue("@id_pedido", pedidoId);
                using var reader = await cmdObs.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    observaciones.Add(new ObservacionResumen
                    {
                        IdObservacion = reader.GetInt32(reader.GetOrdinal("id_observacion")),
                        Mensaje = reader.GetString(reader.GetOrdinal("mensaje")),
                        FechaCreacion = reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                        IdUsuarioCreacion = reader.GetInt32(reader.GetOrdinal("id_usuario_creacion")),
                        CantidadImagenes = reader.GetInt32(reader.GetOrdinal("cantidad_imagenes"))
                    });
            }
            return new PedidoResponse { Pedido = pedido, Observaciones = observaciones };
        }

        // =====================================================================
        // DELETE /api/pedidos/{id}
        // =====================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePedido(int id)
        {
            try
            {
                await using var connection = await GetOpenConnectionAsync();
                using (var deleteImages = new NpgsqlCommand("DELETE FROM imagenes WHERE id_pedido = @id", connection))
                {
                    deleteImages.Parameters.AddWithValue("@id", id);
                    await deleteImages.ExecuteNonQueryAsync();
                }
                using var command = new NpgsqlCommand("DELETE FROM pedidos WHERE id_pedido = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                return await command.ExecuteNonQueryAsync() > 0
                    ? Ok(new { message = $"Pedido con ID {id} eliminado exitosamente" })
                    : NotFound($"Pedido con ID {id} no encontrado");
            }
            catch (Exception ex) { return BadRequest($"Error al eliminar pedido: {ex.Message}"); }
        }

        // =====================================================================
        // SERVIR IMÁGENES
        // =====================================================================

        /// <summary>Sirve un archivo desde una carpeta relativa al ContentRootPath.</summary>
        private IActionResult ServeFile(string relFolder, string nombreArchivo)
        {
            // ✅ Sanitizar para evitar path traversal
            var nombreSanitizado = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombreSanitizado)) return BadRequest("Nombre de archivo inválido.");

            // ✅ CAMBIO: usar ContentRootPath en lugar de la ruta relativa directa
            var path = Path.Combine(PhysicalPath(relFolder), nombreSanitizado);
            if (!System.IO.File.Exists(path)) return NotFound("Imagen no encontrada");
            return PhysicalFile(Path.GetFullPath(path), GetContentType(nombreSanitizado));
        }

        [HttpGet("Observaciones/imagen/{nombreArchivo}")]
        public IActionResult GetImagenObservacion(string nombreArchivo) =>
            ServeFile(_uploadPath, nombreArchivo);

        [HttpGet("ObservacionesOil/imagen/{nombreArchivo}")]
        public IActionResult GetImagenObservacionOil(string nombreArchivo) =>
            ServeFile(_uploadPath1, nombreArchivo);

        [HttpGet("ObservacionesFilter/imagen/{nombreArchivo}")]
        public IActionResult GetImagenObservacionFilter(string nombreArchivo) =>
            ServeFile(_uploadPath2, nombreArchivo);

        [HttpGet("ObservacionesVidrio/imagen/{nombreArchivo}")]
        public IActionResult GetImagenObservacionVidrio(string nombreArchivo) =>
            ServeFile(_uploadPathVidrios, nombreArchivo);

        [HttpGet("ObservacionesInsumos/imagen/{nombreArchivo}")]
        public IActionResult GetImagenObservacionInsumos(string nombreArchivo) =>
            ServeFile(_uploadPath3, nombreArchivo);

        // ✅ CAMBIO: GetImage ya no tiene ruta hardcodeada del Desktop
        [HttpGet("images/{filename}")]
        public IActionResult GetImage(string filename) =>
            ServeFile("Pedidos/Images", filename);

        private string GetContentType(string fileName) =>
            Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

        // =====================================================================
        // FCM NOTIFICACIONES
        // =====================================================================
        private async Task SendPedidoNotificationInternal(int pedidoId, string messageBody, int userIdWhoMadeObservation)
        {
            try
            {
                var fcmTokens = new List<string>();
                await using var connection = await GetOpenConnectionAsync();

                using (var cmd = new NpgsqlCommand(
                    "SELECT DISTINCT fcm_token FROM user_device_tokens WHERE user_id = @userId", connection))
                {
                    cmd.Parameters.AddWithValue("@userId", userIdWhoMadeObservation);
                    using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync()) fcmTokens.Add(reader.GetString(0));
                }

                int? creatorId = null;
                using (var cmdCreatorId = new NpgsqlCommand(
                    "SELECT id_usuario_creacion FROM pedidos WHERE id_pedido = @pedidoId", connection))
                {
                    cmdCreatorId.Parameters.AddWithValue("@pedidoId", pedidoId);
                    var result = await cmdCreatorId.ExecuteScalarAsync();
                    if (result != null && result != DBNull.Value) creatorId = Convert.ToInt32(result);
                }

                if (creatorId.HasValue && creatorId.Value != userIdWhoMadeObservation)
                {
                    using var cmdCreator = new NpgsqlCommand(
                        "SELECT DISTINCT fcm_token FROM user_device_tokens WHERE user_id = @id", connection);
                    cmdCreator.Parameters.AddWithValue("@id", creatorId.Value);
                    using var readerCreator = await cmdCreator.ExecuteReaderAsync();
                    while (await readerCreator.ReadAsync())
                    {
                        var token = readerCreator.GetString(0);
                        if (!fcmTokens.Contains(token)) fcmTokens.Add(token);
                    }
                }

                if (!fcmTokens.Any()) { Console.WriteLine($"FCM: No se encontraron tokens para Pedido ID {pedidoId}."); return; }

                var msg = new MulticastMessage
                {
                    Tokens = fcmTokens,
                    Notification = new Notification { Title = "Nueva Observacion de Pedido", Body = $"Pedido #{pedidoId}: {messageBody}" },
                    Data = new Dictionary<string, string> { { "pedidoId", pedidoId.ToString() }, { "type", "new_observation" } },
                    Apns = new ApnsConfig
                    {
                        Headers = new Dictionary<string, string> { { "apns-priority", "10" } },
                        Aps = new Aps { Sound = "default", ContentAvailable = true }
                    },
                    Android = new AndroidConfig
                    {
                        Priority = FirebaseAdmin.Messaging.Priority.High,
                        Notification = new AndroidNotification { Sound = "default", Tag = pedidoId.ToString(), ClickAction = "FLUTTER_NOTIFICATION_CLICK" }
                    }
                };

                var response = await FirebaseMessaging.DefaultInstance.SendMulticastAsync(msg);
                Console.WriteLine($"FCM: {response.SuccessCount} enviados, {response.FailureCount} fallaron.");
            }
            catch (Exception ex) { Console.WriteLine($"Error FCM: {ex.Message}"); }
        }

        [HttpPost("sendObservationNotification")]
        public async Task<IActionResult> SendObservationNotification(int pedidoId, string message, int? targetUserId = null)
        {
            try
            {
                var fcmTokens = new List<string>();
                await using var connection = await GetOpenConnectionAsync();
                using var cmd = targetUserId.HasValue
                    ? new NpgsqlCommand("SELECT fcm_token FROM user_device_tokens WHERE user_id = @userId", connection)
                    : new NpgsqlCommand("SELECT fcm_token FROM user_device_tokens", connection);
                if (targetUserId.HasValue) cmd.Parameters.AddWithValue("@userId", targetUserId.Value);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) fcmTokens.Add(reader.GetString(0));
                if (!fcmTokens.Any()) return BadRequest("No FCM tokens found.");

                var msg = new MulticastMessage
                {
                    Tokens = fcmTokens,
                    Notification = new Notification { Title = "Nueva Observacion de Pedido", Body = $"Pedido #{pedidoId}: {message}" },
                    Data = new Dictionary<string, string> { { "pedidoId", pedidoId.ToString() }, { "type", "new_observation" } },
                    Apns = new ApnsConfig
                    {
                        Headers = new Dictionary<string, string> { { "apns-priority", "10" } },
                        Aps = new Aps { Sound = "default", ContentAvailable = true }
                    },
                    Android = new AndroidConfig
                    {
                        Priority = FirebaseAdmin.Messaging.Priority.High,
                        Notification = new AndroidNotification { Sound = "default", Tag = pedidoId.ToString(), ClickAction = "FLUTTER_NOTIFICATION_CLICK" }
                    }
                };

                var response = await FirebaseMessaging.DefaultInstance.SendMulticastAsync(msg);
                return Ok(new { SuccessCount = response.SuccessCount, FailureCount = response.FailureCount });
            }
            catch (Exception ex) { return StatusCode(500, $"Error: {ex.Message}"); }
        }
       

        // =====================================================================
        // MODELOS
        // =====================================================================
        public class ObservacionVidrioRequest { public int IdPedido { get; set; } public string? Mensaje { get; set; } public string? Usuario { get; set; } public List<IFormFile>? Imagenes { get; set; } }
        public class ObservacionRequest { [Required] public int IdPedido { get; set; } [Required][StringLength(1000)] public string Mensaje { get; set; } [Required] public string Usuario { get; set; } public int IdUsuario { get; set; } public List<IFormFile>? Imagenes { get; set; } }
        public class ObservacionOilRequest { [Required] public int IdPedido { get; set; } [Required] public string Mensaje { get; set; } [Required] public string Usuario { get; set; } public List<IFormFile>? Imagenes { get; set; } }
        public class ObservacionFilterRequest { [Required] public int IdPedido { get; set; } [Required] public string Mensaje { get; set; } [Required] public string Usuario { get; set; } public List<IFormFile>? Imagenes { get; set; } }
        public class ObservacionInsumosRequest { [Required] public int IdPedido { get; set; } [Required] public string Mensaje { get; set; } [Required] public string Usuario { get; set; } public List<IFormFile>? Imagenes { get; set; } }
    }

    // =====================================================================
    // MODELOS GLOBALES
    // =====================================================================
    public class AsignarProveedorRequest { public int Id_pedido { get; set; } public int Id_proveedor { get; set; } public DateTime Fecha_cotizacion { get; set; } public DateTime Fecha_entrega { get; set; } public string Numero_factura { get; set; } public IFormFile Factura_archivo { get; set; } }
    public class Pedido { public int id_pedido { get; set; } public string Codigo { get; set; } public string Descripcion { get; set; } public string Observaciones { get; set; } public int Cantidad { get; set; } public string Modelo { get; set; } public string Cliente { get; set; } public string Ot { get; set; } public string Tipo { get; set; } public int IdUsuarioCreacion { get; set; } public int IdUsuarioModificacion { get; set; } }
    public class Pedido1 { public int id_pedido { get; set; } public string Codigo { get; set; } public string Descripcion { get; set; } public string Observaciones { get; set; } public int Cantidad { get; set; } public string Modelo { get; set; } public string Cliente { get; set; } public string Ot { get; set; } public string Estado { get; set; } public int IdUsuarioCreacion { get; set; } public int IdUsuarioModificacion { get; set; } }
    public class Pedido2 { public int id_pedido { get; set; } public string Codigo { get; set; } public string Descripcion { get; set; } public string Observaciones { get; set; } public int Cantidad { get; set; } public string Modelo { get; set; } public string Cliente { get; set; } public string Ot { get; set; } public string Estado { get; set; } public bool compra_local { get; set; } }
    public class PedidoObservacion { public string Mensaje { get; set; } public int IdUsuarioCreacion { get; set; } }
    public class PedidoUpdateRequest { public Pedido1 Pedido { get; set; } public string NuevaObservacion { get; set; } public int IdUsuario { get; set; } public List<IFormFile> Imagenes { get; set; } }
    public class PedidoResponse { public Pedido1 Pedido { get; set; } public List<ObservacionResumen> Observaciones { get; set; } }
    public class ObservacionResumen { public int IdObservacion { get; set; } public string Mensaje { get; set; } public DateTime FechaCreacion { get; set; } public int IdUsuarioCreacion { get; set; } public int CantidadImagenes { get; set; } }
}