using Microsoft.AspNetCore.Mvc;
using Npgsql;
using NpgsqlTypes;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LaboratorioController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";
        private readonly string _connectionString2 = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        private readonly string UploadPathFisico = @"C:\inetpub\wwwroot\bodega\api\Laboratorio\Images";

        private readonly string _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "Images");
        private readonly string _uploadPath1 = "Laboratorio/Sugeridos";
        private readonly string _motorImagesUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "MotorImages");
        private readonly string _cabinaImagesUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "CabinaImages");
        private readonly string _cabinarepImagesUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "CabinaRepImages");
        private readonly string _cajaaImagesUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "CajaImages");
        private readonly string _cajarepImagesUploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "CajaRepImages");

        // private readonly string _uploadPath1 = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "Sugeridos");

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Query to join repuestoslab with imgrepuestos and vehiculo/modelos
                    var command = new NpgsqlCommand(
                        @"SELECT r.*,
                               ARRAY_AGG(DISTINCT i.ruta1) FILTER (WHERE i.ruta1 IS NOT NULL) as imagenes,
                               m.codigo as modelo_codigo,
                               li.nombre as linea_nombre
                        FROM repuestoslab r
                        LEFT JOIN imgrepuestos i ON r.id = i.idrepuesto
                        INNER JOIN vehiculo v ON r.idvehiculo = v.id
                        INNER JOIN modelos m ON v.idmodelo = m.id
                        INNER JOIN linea li ON li.id = m.idlinea
                        WHERE r.revisado = 'pendiente'
                        GROUP BY r.id, m.codigo, li.nombre
                        ORDER BY r.id", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "nombre", reader["nombre"] },
                        { "categoria", reader["categoria"] },
                        { "descripcion", reader["descripcion"] },
                        { "codigo", reader["codigo"] },
                        { "cantidad", reader["cantidad"] },
                        { "fecha", reader["fecha"] },
                        { "usuario", reader["usuario"] },
                        { "observacion", reader["observacion"] },
                        { "idvehiculo", reader["idvehiculo"] },
                        { "revisado", reader["revisado"] },
                        { "revuser", reader["revuser"] },
                        { "imagenes", reader["imagenes"] },
                        { "modelo", reader["modelo_codigo"] != DBNull.Value ? reader["modelo_codigo"] : null },
                        { "linea", reader["linea_nombre"] != DBNull.Value ? reader["linea_nombre"] : null }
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

        [HttpGet("disponibles")]
        public async Task<IActionResult> GetUsuariosDisponiblesParaAsignar()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
            SELECT id, username, email, rol, idimportaciones
            FROM users
            WHERE rol IS NOT NULL
              AND rol != 'admin'
              AND status = 'activo'
            ORDER BY username";

                using var command = new NpgsqlCommand(query, connection);
                using var reader = await command.ExecuteReaderAsync();

                var usuarios = new List<object>();

                while (await reader.ReadAsync())
                {
                    usuarios.Add(new
                    {
                        id = reader["id"],
                        nombre = reader["username"],
                        email = reader["email"],
                        rol = reader["rol"],
                        idimportaciones = reader["idimportaciones"]
                    });
                }

                return Ok(usuarios);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener usuarios: {ex.Message}");
            }
        }

        [HttpGet("pendiente/{id?}")]   // id opcional: liv | lk | pesa | sc
        public async Task<IActionResult> GetAll(string? id = null)
        {
            // 1. Mapeo texto → lista de idlinea
            var map = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["liv"] = new[] { 3, 9, 10 },
                ["lk"] = new[] { 5 },
                ["pesa"] = new[] { 8 },
                ["sc"] = new[] { 11 }
            };

            // Si llegó un id, validamos; si no, tratamos lineas = null (sin filtro)
            int[]? lineas = null;
            if (id != null && !map.TryGetValue(id, out lineas))
                return BadRequest("Parámetro no válido. Use: liv, lk, pesa, sc o ninguno.");

            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                /* Query base siempre igual; agregamos la condición AND v.idlinea = ANY(@lineas)
                   solo cuando lineas != null */
                var sql = new System.Text.StringBuilder(@"
SELECT r.id,
       r.nombre,
       r.categoria,
       r.descripcion,
       r.codigo,
       r.cantidad,
       r.fecha,
       r.usuario,
       r.observacion,
       r.idvehiculo,
       r.revisado,
       r.revuser,
       ARRAY_AGG(DISTINCT i.ruta1) FILTER (WHERE i.ruta1 IS NOT NULL) AS imagenes,
       m.codigo AS modelo_codigo,
       li.nombre AS linea_nombre
FROM repuestoslab r
LEFT JOIN imgrepuestos i ON r.id = i.idrepuesto
INNER JOIN vehiculo v ON r.idvehiculo = v.id
INNER JOIN modelos m ON v.idmodelo = m.id
INNER JOIN linea li ON li.id = m.idlinea
WHERE r.revisado = 'pendiente'");

                if (lineas != null)
                    sql.Append(" AND v.idlinea = ANY(@lineas)");

                sql.Append(" GROUP BY r.id, m.codigo, li.nombre ORDER BY r.id");

                await using var cmd = new NpgsqlCommand(sql.ToString(), connection);

                // Solo agregamos el parámetro si hay filtro
                if (lineas != null)
                    cmd.Parameters.AddWithValue("lineas", NpgsqlDbType.Array | NpgsqlDbType.Integer, lineas);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["id"] = reader["id"],
                        ["nombre"] = reader["nombre"],
                        ["categoria"] = reader["categoria"],
                        ["descripcion"] = reader["descripcion"],
                        ["codigo"] = reader["codigo"],
                        ["cantidad"] = reader["cantidad"],
                        ["fecha"] = reader["fecha"],
                        ["usuario"] = reader["usuario"],
                        ["observacion"] = reader["observacion"],
                        ["idvehiculo"] = reader["idvehiculo"],
                        ["revisado"] = reader["revisado"],
                        ["revuser"] = reader["revuser"],
                        ["imagenes"] = reader["imagenes"],
                        ["modelo"] = reader["modelo_codigo"] is DBNull ? null : reader["modelo_codigo"],
                        ["linea"] = reader["linea_nombre"] is DBNull ? null : reader["linea_nombre"]
                    });
                }

                return result.Count == 0
                    ? NotFound(lineas == null
                               ? "No hay repuestos pendientes."
                               : $"No se encontraron repuestos pendientes para {id}.")
                    : Ok(result);
            }
            catch (Exception ex)
            {
                // Loguear ex completo en producción
                return Problem(statusCode: 500, title: "Error interno", detail: ex.Message);
            }
        }

        [HttpGet("revisado")]
        public async Task<IActionResult> GetAllRev()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Query mejorada para traer información del vehículo, chasis, modelo y categoría
                    var command = new NpgsqlCommand(
                        @"SELECT r.*,
                               v.id as vehiculo_id,
                               v.idchasis as vehiculo_idchasis,
                               v.idmodelo as vehiculo_idmodelo,
                               c.codigo as chasis_codigo,
                               c.estado as chasis_estado,
                               m.codigo as modelo_codigo,
                               m.fecha as modelo_fecha,
                               m.usuario as modelo_usuario,
                               m.estado as modelo_estado,
                               m.idlinea as modelo_idlinea,
                               cat.codigo as categoria_codigo,

                               -- Motor
                               mo.id as motor_id,
                               mo.codigo as motor_codigo,
                               mo.estado as motor_estado,

                               -- Diferencial
                               d.id as diferencial_id,
                               d.codigo as diferencial_codigo,
                               d.estado as diferencial_estado,

                               -- Transmisión
                               t.id as frontal_id,
                               t.codigo as frontal_codigo,
                               t.estado as frontal_estado,

                             

                               ARRAY_AGG(i.ruta1) as imagenes
                        FROM repuestoslab r
                        LEFT JOIN imgrepuestos i ON r.id = i.idrepuesto
                        LEFT JOIN vehiculo v ON r.idvehiculo = v.id
                        LEFT JOIN chasis c ON v.idchasis = c.id
                        LEFT JOIN modelos m ON v.idmodelo = m.id
                        LEFT JOIN categoriap cat ON r.categoria = cat.id

                        -- Nuevos joins
                        LEFT JOIN motor mo ON v.idmotor = mo.id
                        LEFT JOIN diferencial d ON v.iddiferencial = d.id
                        LEFT JOIN frontal t ON v.idfrontal = t.id

                        WHERE r.revisado = 'revisado'
                        GROUP BY r.id, v.id, c.id, m.id, cat.id,
                                 mo.id, d.id, t.id
                        ORDER BY r.id DESC;", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        // Información del repuesto
                        { "id", reader["id"] },
                        { "nombre", reader["nombre"] },
                        { "descripcion", reader["descripcion"] },
                        { "codigo", reader["codigo"] },
                        { "cantidad", reader["cantidad"] },
                        { "fecha", reader["fecha"] },
                        { "usuario", reader["usuario"] },
                        { "observacion", reader["observacion"] },
                        { "idvehiculo", reader["idvehiculo"] },
                        { "revisado", reader["revisado"] },
                        { "revuser", reader["revuser"] },
                        { "imagenes", reader["imagenes"] },
                        
                        // Información del vehículo
                        { "vehiculo", new Dictionary<string, object>
                            {
                                { "id", reader["vehiculo_id"] ?? DBNull.Value },
                                { "idchasis", reader["vehiculo_idchasis"] ?? DBNull.Value },
                                { "idmodelo", reader["vehiculo_idmodelo"] ?? DBNull.Value }
                            }
                        },
                        
                        // Información del chasis
                        { "chasis", new Dictionary<string, object>
                            {
                                { "codigo", reader["chasis_codigo"] ?? DBNull.Value },
                                { "estado", reader["chasis_estado"] ?? DBNull.Value }
                            }
                        },
                        
                        // Información del modelo
                        { "modelo", new Dictionary<string, object>
                            {
                                { "codigo", reader["modelo_codigo"] ?? DBNull.Value },
                                { "fecha", reader["modelo_fecha"] ?? DBNull.Value },
                                { "usuario", reader["modelo_usuario"] ?? DBNull.Value },
                                { "estado", reader["modelo_estado"] ?? DBNull.Value },
                                { "idlinea", reader["modelo_idlinea"] ?? DBNull.Value }
                            }
                        },
                        
                        // Información de la categoría
                        { "categoria", new Dictionary<string, object>
                            {
                                { "codigo", reader["categoria_codigo"] ?? DBNull.Value }
                            }
                        },
                        // Información del motor
                        { "motor", new Dictionary<string, object>
                            {
                                { "id", reader["motor_id"] ?? DBNull.Value },
                                { "codigo", reader["motor_codigo"] ?? DBNull.Value },
                                { "estado", reader["motor_estado"] ?? DBNull.Value }
                            }
                        },

                        // Información del diferencial
                        { "diferencial", new Dictionary<string, object>
                            {
                                { "id", reader["diferencial_id"] ?? DBNull.Value },
                                { "codigo", reader["diferencial_codigo"] ?? DBNull.Value },
                                { "estado", reader["diferencial_estado"] ?? DBNull.Value }
                            }
                        },

                        // Información de la transmisión
                        { "frontal", new Dictionary<string, object>
                            {
                                { "id", reader["frontal_id"] ?? DBNull.Value },
                                { "codigo", reader["frontal_codigo"] ?? DBNull.Value },
                                { "estado", reader["frontal_estado"] ?? DBNull.Value }
                            }
                        }

                        // Información de la cabina
                       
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


        [HttpGet("revisado/{id}")]   // id puede ser: liv | lk | pesa | sc
        public async Task<IActionResult> GetAllRevByLinea(string id)
        {
            // 1. Mapeo texto → lista de idlinea
            var map = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["liv"] = new[] { 3, 9, 10 },
                ["lk"] = new[] { 5 },
                ["pesa"] = new[] { 8 },
                ["sc"] = new[] { 11 }
            };

            if (!map.TryGetValue(id, out var lineas))
                return BadRequest("Parámetro no válido. Use: liv, lk, pesa o sc.");

            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
WITH filtros AS (
    SELECT r.*,
           v.id           AS vehiculo_id,
           v.idchasis     AS vehiculo_idchasis,
           v.idmodelo     AS vehiculo_idmodelo,
           c.codigo       AS chasis_codigo,
           c.estado       AS chasis_estado,
           m.codigo       AS modelo_codigo,
           m.fecha        AS modelo_fecha,
           m.usuario      AS modelo_usuario,
           m.estado       AS modelo_estado,
           m.idlinea      AS modelo_idlinea,
           cat.codigo     AS categoria_codigo
    FROM repuestoslab r
    JOIN vehiculo   v ON v.id = r.idvehiculo
    JOIN chasis     c ON c.id = v.idchasis
    JOIN modelos    m ON m.id = v.idmodelo
    JOIN categoriap cat ON cat.id = r.categoria
    WHERE r.revisado = 'revisado'
      AND v.idlinea = ANY(@lineas)
), imgs AS (
    SELECT idrepuesto,
           COALESCE(ARRAY_AGG(ruta1) FILTER (WHERE ruta1 IS NOT NULL), '{}') AS imagenes
    FROM imgrepuestos
    GROUP BY idrepuesto
)
SELECT f.*,
       i.imagenes
FROM filtros f
LEFT JOIN imgs i ON i.idrepuesto = f.id
ORDER BY f.id DESC;";

                await using var cmd = new NpgsqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("lineas", NpgsqlDbType.Array | NpgsqlDbType.Integer, lineas);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, object>
                    {
                        // repuesto
                        ["id"] = reader["id"],
                        ["nombre"] = reader["nombre"],
                        ["descripcion"] = reader["descripcion"],
                        ["codigo"] = reader["codigo"],
                        ["cantidad"] = reader["cantidad"],
                        ["fecha"] = reader["fecha"],
                        ["usuario"] = reader["usuario"],
                        ["observacion"] = reader["observacion"],
                        ["idvehiculo"] = reader["idvehiculo"],
                        ["revisado"] = reader["revisado"],
                        ["revuser"] = reader["revuser"],
                        ["imagenes"] = reader["imagenes"],

                        // vehículo
                        ["vehiculo"] = new Dictionary<string, object>
                        {
                            ["id"] = reader["vehiculo_id"] ?? DBNull.Value,
                            ["idchasis"] = reader["vehiculo_idchasis"] ?? DBNull.Value,
                            ["idmodelo"] = reader["vehiculo_idmodelo"] ?? DBNull.Value
                        },

                        // chasis
                        ["chasis"] = new Dictionary<string, object>
                        {
                            ["codigo"] = reader["chasis_codigo"] ?? DBNull.Value,
                            ["estado"] = reader["chasis_estado"] ?? DBNull.Value
                        },

                        // modelo
                        ["modelo"] = new Dictionary<string, object>
                        {
                            ["codigo"] = reader["modelo_codigo"] ?? DBNull.Value,
                            ["fecha"] = reader["modelo_fecha"] ?? DBNull.Value,
                            ["usuario"] = reader["modelo_usuario"] ?? DBNull.Value,
                            ["estado"] = reader["modelo_estado"] ?? DBNull.Value,
                            ["idlinea"] = reader["modelo_idlinea"] ?? DBNull.Value
                        },

                        // categoría
                        ["categoria"] = new Dictionary<string, object>
                        {
                            ["codigo"] = reader["categoria_codigo"] ?? DBNull.Value
                        }
                    };
                    result.Add(row);
                }

                return result.Count == 0
                    ? NotFound($"No se encontraron repuestos revisados para {id}.")
                    : Ok(result);
            }
            catch (Exception ex)
            {
                // En producción loguear el stack-trace completo
                return Problem(statusCode: 500, title: "Error interno", detail: ex.Message);
            }
        }

        [HttpGet("imagen/{nombreArchivo}")]
        public IActionResult GetImagenLiquidacionBl(string nombreArchivo)
        {
            var nombreSanitizado = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombreSanitizado)) return BadRequest("Nombre de archivo inválido.");
            var path = Path.Combine(UploadPathFisico, nombreSanitizado);
            if (!System.IO.File.Exists(path)) return NotFound($"Archivo no encontrado: {nombreSanitizado}");
            Response.Headers["ngrok-skip-browser-warning"] = "true";
            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return File(System.IO.File.OpenRead(path), DetermineContentType(nombreSanitizado));
        }

        [HttpGet("estadisticas")]
        public async Task<IActionResult> GetEstadisticas()
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var estadisticas = new Dictionary<string, object>();

                    // 1. Total de carros (vehículos únicos)
                    var commandCarros = new NpgsqlCommand(
                        @"SELECT COUNT(DISTINCT idvehiculo) as total_carros 
                  FROM repuestoslab 
                  WHERE idvehiculo IS NOT NULL",
                        connection);

                    var totalCarros = await commandCarros.ExecuteScalarAsync();
                    estadisticas["total_carros"] = totalCarros ?? 0;

                    // 2. Total de partes revisadas
                    var commandRevisadas = new NpgsqlCommand(
                        @"SELECT COUNT(*) as total_revisadas 
                  FROM repuestoslab 
                  WHERE revisado = 'revisado'",
                        connection);

                    var totalRevisadas = await commandRevisadas.ExecuteScalarAsync();
                    estadisticas["total_partes_revisadas"] = totalRevisadas ?? 0;

                    // 3. Total de partes pendientes (no revisadas)
                    var commandPendientes = new NpgsqlCommand(
                        @"SELECT COUNT(*) as total_pendientes 
                  FROM repuestoslab 
                  WHERE revisado != 'revisado' OR revisado IS NULL",
                        connection);

                    var totalPendientes = await commandPendientes.ExecuteScalarAsync();
                    estadisticas["total_partes_pendientes"] = totalPendientes ?? 0;

                    // 4. Total general de partes
                    estadisticas["total_partes"] =
                        Convert.ToInt64(totalRevisadas ?? 0) + Convert.ToInt64(totalPendientes ?? 0);

                    return Ok(estadisticas);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("estadisticas/por-linea")]
        public async Task<IActionResult> GetEstadisticasPorLinea([FromQuery] int? idLinea = null)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Si se proporciona un idLinea específico, filtramos por esa línea
                    string whereClause = idLinea.HasValue ? "WHERE m.idlinea = @idLinea" : "";

                    var command = new NpgsqlCommand(
                        $@"SELECT 
                    l.id as linea_id,
                    l.codigo as linea_codigo,
                    l.nombre as linea_nombre,
                    COUNT(DISTINCT v.id) FILTER (WHERE v.id IS NOT NULL) as total_carros,
                    COUNT(r.id) FILTER (WHERE r.revisado = 'revisado') as total_partes_revisadas,
                    COUNT(r.id) FILTER (WHERE r.revisado != 'revisado' OR r.revisado IS NULL) as total_partes_pendientes,
                    COUNT(r.id) as total_partes
                  FROM linea l
                  LEFT JOIN modelos m ON l.id = m.idlinea
                  LEFT JOIN vehiculo v ON m.id = v.idmodelo
                  LEFT JOIN repuestoslab r ON v.id = r.idvehiculo
                  {whereClause}
                  GROUP BY l.id, l.codigo, l.nombre
                  ORDER BY l.codigo",
                        connection);

                    if (idLinea.HasValue)
                    {
                        command.Parameters.AddWithValue("@idLinea", idLinea.Value);
                    }

                    var resultados = new List<Dictionary<string, object>>();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var estadistica = new Dictionary<string, object>
                    {
                        { "linea_id", reader["linea_id"] },
                        { "linea_codigo", reader["linea_codigo"] ?? DBNull.Value },
                        { "linea_nombre", reader["linea_nombre"] ?? DBNull.Value },
                        { "total_carros", reader["total_carros"] },
                        { "total_partes_revisadas", reader["total_partes_revisadas"] },
                        { "total_partes_pendientes", reader["total_partes_pendientes"] },
                        { "total_partes", reader["total_partes"] }
                    };

                            resultados.Add(estadistica);
                        }
                    }

                    // Si se solicitó una línea específica y se encontró, devolver solo ese objeto
                    if (idLinea.HasValue && resultados.Count > 0)
                    {
                        return Ok(resultados[0]);
                    }

                    // Si se solicitó una línea específica pero no se encontró
                    if (idLinea.HasValue && resultados.Count == 0)
                    {
                        return NotFound($"No se encontró la línea con id {idLinea}");
                    }

                    // Devolver todas las líneas con sus estadísticas
                    return Ok(resultados);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // Endpoint adicional para obtener la lista de líneas disponibles
        [HttpGet("lineasvehi")]
        public async Task<IActionResult> GetLineas()
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT id, codigo, nombre 
                  FROM linea 
                  ORDER BY codigo",
                        connection);

                    var lineas = new List<Dictionary<string, object>>();

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var linea = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] ?? DBNull.Value },
                        { "nombre", reader["nombre"] ?? DBNull.Value }
                    };

                            lineas.Add(linea);
                        }
                    }

                    return Ok(lineas);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        //select a.id, a.fecha, b.codigo as chasis, c.codigo as motor, d.codigo as frontal,e.codigo as caja, f.codigo as drive, g.codigo as modelo, h.codigo as linea, j.codigo as diferencial from vehiculo a, chasis b, motor c, frontal d,caja e, drive f, modelos g, linea h, diferencial j where
        // a.idchasis=b.id and a.idmotor=c.id and a.idfrontal=d.id and a.idcaja=e.id and a.iddrive=f.id and a.idmodelo=g.id and a.idlinea=h.id and a.iddiferencial=j.id
        [HttpGet("total={id}")]
        public async Task<IActionResult> GetAlld(int id)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Query to join repuestoslab with imgrepuestos, filter by idvehiculo, and group by r.id
                    var command = new NpgsqlCommand(
                        @"SELECT r.*,
        c.codigo as catcod,
        m.codigo as modcod,
        ARRAY_AGG(i.ruta1) as imagenes  
        FROM repuestoslab r
        LEFT JOIN imgrepuestos i ON r.id = i.idrepuesto
        LEFT JOIN vehiculo v ON r.idvehiculo = v.id
        LEFT JOIN categoriap c ON r.categoria = c.id
        LEFT JOIN modelos m ON v.idmodelo = m.id
        WHERE r.idvehiculo = @id 
        GROUP BY r.id, r.nombre, r.categoria, r.descripcion, r.codigo, r.cantidad, 
                 r.fecha, r.usuario, r.observacion, r.idvehiculo, r.revisado, r.revuser,
                 c.codigo, m.codigo
        ORDER BY r.id", connection);

                    // Add the parameter for idvehiculo
                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "nombre", reader["nombre"] },
                        { "categoria", reader["categoria"] },
                        { "descripcion", reader["descripcion"] },
                        { "codigo", reader["codigo"] },
                        { "cantidad", reader["cantidad"] },
                        { "fecha", reader["fecha"] },
                        { "usuario", reader["usuario"] },
                        { "observacion", reader["observacion"] },
                        { "idvehiculo", reader["idvehiculo"] },
                        { "modelo", reader["modcod"] },
                        { "categoriam", reader["catcod"] }, // Corregido: era "catmod"
                        { "revisado", reader["revisado"] },
                        { "revuser", reader["revuser"] },
                        { "imagenes", reader["imagenes"] }  // Array of image paths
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
        [HttpGet("repuesto/{id}")] // Define the route: e.g., /api/Laboratorio/repuesto/123
        public async Task<IActionResult> GetRepuestoById(int id)
        {
            Dictionary<string, object> result = null; // We expect a single result, not a list
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var command = new NpgsqlCommand(
                        @"SELECT r.*,
                      ARRAY_AGG(i.ruta1) as imagenes
                      FROM repuestoslab r
                      LEFT JOIN imgrepuestos i ON r.id = i.idrepuesto
                      WHERE r.id = @idRepuesto
                      GROUP BY r.id
                      ORDER BY r.id", connection); // Filter by r.id

                    // Add the parameter for idRepuesto
                    command.Parameters.AddWithValue("idRepuesto", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) // Check if a row was returned
                        {
                            result = new Dictionary<string, object>
                        {
                            { "id", reader["id"] },
                            { "nombre", reader["nombre"] },
                            { "categoria", reader["categoria"] },
                            { "descripcion", reader["descripcion"] },
                            { "codigo", reader["codigo"] },
                            { "cantidad", reader["cantidad"] },
                            { "fecha", reader["fecha"] },
                            { "usuario", reader["usuario"] },
                            { "observacion", reader["observacion"] },
                            { "idvehiculo", reader["idvehiculo"] },
                            { "revisado", reader["revisado"] },
                            { "revuser", reader["revuser"] },
                            { "imagenes", reader["imagenes"] }
                        };
                        }
                        else
                        {
                            return NotFound($"Repuesto con ID {id} no encontrado."); // Return 404 if no item found
                        }
                    }
                }
                return Ok(result); // Return the single result
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // --- NEW: Function to update a vehicle ---
        [HttpPut("part/{id}")]
        public async Task<IActionResult> UpdateVehicle(int id, [FromBody] Dictionary<string, object> updatedVehicle)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Construct your UPDATE query
                    // Ensure field names match your database columns and the keys in updatedVehicle
                    var command = new NpgsqlCommand(
                        @"UPDATE repuestoslab SET
                      nombre = @nombre,
                      categoria = @categoria,
                      descripcion = @descripcion,
                      codigo = @codigo,
                      cantidad = @cantidad,
                      fecha = @fecha,
                      observacion = @observacion,
                      revisado = @revisado,
                      revuser = @revuser
                      WHERE id = @idvehiculo_param", connection); // Assuming 'idvehiculo' is the unique identifier for the update

                    // Add parameters for update
                    command.Parameters.AddWithValue("nombre", updatedVehicle["nombre"]);
                    command.Parameters.AddWithValue("categoria", updatedVehicle["categoria"]);
                    command.Parameters.AddWithValue("descripcion", updatedVehicle["descripcion"]);
                    command.Parameters.AddWithValue("codigo", updatedVehicle["codigo"]);
                    command.Parameters.AddWithValue("cantidad", updatedVehicle["cantidad"]);
                    command.Parameters.AddWithValue("fecha", updatedVehicle["fecha"]); // Make sure the date format is compatible
                    command.Parameters.AddWithValue("observacion", updatedVehicle["observacion"]);
                    command.Parameters.AddWithValue("revisado", updatedVehicle["revisado"]);
                    command.Parameters.AddWithValue("revuser", updatedVehicle["revuser"]);
                    command.Parameters.AddWithValue("idvehiculo_param", id); // Use the ID from the route for the WHERE clause

                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        // If you also need to update images, you'd add logic here.
                        // This might involve deleting old images and inserting new ones for the repuesto.
                        return Ok(new { success = true, message = "Repuesto actualizado exitosamente." });
                    }
                    else
                    {
                        return NotFound($"Repuesto con ID {id} no encontrado o no se pudo actualizar.");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar: {ex.Message}");
            }
        }

        [HttpGet("vehiculos")]
        public async Task<IActionResult> GetAllVehis()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Query to join requestoslab with imgrequestos to get the related images
                    var command = new NpgsqlCommand(
                        @"select a.id, a.fecha, b.codigo as chasis, c.codigo as motor, d.codigo as frontal,e.codigo as caja, f.codigo as drive, g.codigo as modelo, h.codigo as linea, j.codigo as diferencial from vehiculo a, chasis b, motor c, frontal d,caja e, drive f, modelos g, linea h, diferencial j where
                     a.idchasis=b.id and a.idmotor=c.id and a.idfrontal=d.id and a.idcaja=e.id and a.iddrive=f.id and a.idmodelo=g.id and a.idlinea=h.id and a.iddiferencial=j.id", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "fecha", reader["fecha"] },
                       { "motor", reader["motor"] },
                        { "chasis", reader["chasis"] },
                        { "frontal", reader["frontal"] },
                        { "caja", reader["caja"] },
                        { "drive", reader["drive"] },
                        { "modelo", reader["modelo"] },
                        { "linea", reader["linea"] },
                        { "diferencial", reader["diferencial"] }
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


        [HttpGet("vehiculos-completos")]
        public async Task<IActionResult> GetVehiculosCompletos()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                const string sql = @"
SELECT  v.id,
        v.fecha,
        h.codigo        AS linea,
        g.codigo        AS modelo,
        b.codigo        AS chasis,
        c.codigo        AS motor,
        d.codigo        AS frontal,
        e.codigo        AS caja,
        f.codigo        AS drive,
        j.codigo        AS diferencial,
        COALESCE(
            JSON_AGG(
                DISTINCT JSONB_BUILD_OBJECT(
                    'id',            av.id,
                    'usuarioId',     av.usuario_asignado,
                    'nombre',        u.username, 
                    'fecha',         av.fecha_asignacion,
                    'estado',        av.estado_asignacion
                )
            ) FILTER (WHERE av.id IS NOT NULL),
            '[]'
        ) AS asignaciones,
        JSONB_BUILD_OBJECT(
            'id',           rv.id,
            'estado',       rv.estado_revision,
            'fechaInicio',  rv.fecha_inicio
        ) AS revision
FROM    vehiculo v
JOIN    linea   h ON h.id = v.idlinea
JOIN    modelos g ON g.id = v.idmodelo
JOIN    chasis  b ON b.id = v.idchasis
LEFT JOIN motor      c ON c.id = v.idmotor
LEFT JOIN frontal    d ON d.id = v.idfrontal
LEFT JOIN caja       e ON e.id = v.idcaja
LEFT JOIN drive      f ON f.id = v.iddrive
LEFT JOIN diferencial j ON j.id = v.iddiferencial
LEFT JOIN asignacion_vehiculo av ON av.vehiculo_id = v.id
LEFT JOIN revision_vehiculo  rv ON rv.vehiculo_id = v.id
LEFT JOIN users u ON u.id = av.usuario_asignado
GROUP BY v.id, v.fecha, h.codigo, g.codigo, b.codigo,
         c.codigo, d.codigo, e.codigo, f.codigo, j.codigo,
         rv.id, rv.estado_revision, rv.fecha_inicio
ORDER BY v.id DESC;";

                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["id"] = reader["id"],
                        ["fecha"] = reader["fecha"],
                        ["linea"] = reader["linea"],
                        ["modelo"] = reader["modelo"],
                        ["chasis"] = reader["chasis"],
                        ["motor"] = reader["motor"],
                        ["frontal"] = reader["frontal"],
                        ["caja"] = reader["caja"],
                        ["drive"] = reader["drive"],
                        ["diferencial"] = reader["diferencial"],
                        ["asignaciones"] = reader["asignaciones"],   // ← array JSON
                        ["revision"] = reader["revision"]           // ← objeto JSON
                    });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = ex.Message });
            }

            return Ok(new { success = true, data = result });
        }

        [HttpGet("reporte-repuestos-por-vehiculo")]
        public async Task<IActionResult> GetReporteRepuestosPorVehiculo(
    [FromQuery] DateTime? fechaFinRevision = null)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                const string sql = @"
WITH ultima_revision AS (
    SELECT DISTINCT ON (vehiculo_id)
        id, estado_revision, fecha_inicio, fecha_fin, vehiculo_id
    FROM revision_vehiculo
    WHERE (@fecha_fin_revision IS NULL OR fecha_fin <= @fecha_fin_revision)
    ORDER BY vehiculo_id, fecha_inicio DESC
),
ultima_asignacion AS (
    SELECT DISTINCT ON (vehiculo_id)
        usuario_asignado, fecha_asignacion, vehiculo_id
    FROM asignacion_vehiculo
    ORDER BY vehiculo_id, fecha_asignacion DESC
),
fechas_repuestos AS (
    SELECT 
        idvehiculo,
        MIN(fecha) AS primera_fecha_repuesto,
        MAX(fecha) AS ultima_fecha_repuesto
    FROM repuestoslab
    GROUP BY idvehiculo
)
SELECT
    v.id                                                AS vehiculo_id,
    h.codigo                                            AS linea,
    g.codigo                                            AS modelo,
    b.codigo                                            AS chasis,
    
    u_asig.username                                     AS asignado_por,
    av.fecha_asignacion,
    
    rv.id                                               AS revision_id,
    rv.estado_revision,
    rv.fecha_inicio,
    rv.fecha_fin,
    
    -- Tiempo que tardó la revisión del vehículo
    CASE
        WHEN rv.fecha_fin IS NOT NULL AND rv.fecha_inicio IS NOT NULL
        THEN rv.fecha_fin - rv.fecha_inicio
        ELSE NULL
    END                                                 AS duracion_revision,
    
    -- En minutos para facilitar cálculos en el front
    CASE
        WHEN rv.fecha_fin IS NOT NULL AND rv.fecha_inicio IS NOT NULL
        THEN EXTRACT(EPOCH FROM (rv.fecha_fin - rv.fecha_inicio)) / 60
        ELSE NULL
    END                                                 AS duracion_minutos,

    COUNT(rp.id)                                        AS total_repuestos,
    COUNT(rp.id) FILTER (WHERE rp.revisado = 'revisado') AS repuestos_revisados,
    COUNT(rp.id) FILTER (WHERE rp.revisado = 'pendiente' 
                            OR rp.revisado IS NULL)     AS repuestos_pendientes,
    SUM(rp.cantidad)                                    AS cantidad_total_repuestos,
    
    fr.primera_fecha_repuesto,
    fr.ultima_fecha_repuesto,

    -- NUEVO: Tiempo de revisión de repuestos (desde primera hasta última fecha)
    CASE
        WHEN fr.ultima_fecha_repuesto IS NOT NULL 
             AND fr.primera_fecha_repuesto IS NOT NULL
        THEN fr.ultima_fecha_repuesto - fr.primera_fecha_repuesto
        ELSE NULL
    END                                                 AS tiempo_revision_repuestos,

    -- NUEVO: Tiempo en minutos para el front
    CASE
        WHEN fr.ultima_fecha_repuesto IS NOT NULL 
             AND fr.primera_fecha_repuesto IS NOT NULL
        THEN EXTRACT(EPOCH FROM (fr.ultima_fecha_repuesto - fr.primera_fecha_repuesto)) / 60
        ELSE NULL
    END                                                 AS tiempo_revision_repuestos_minutos,

    COALESCE(
        JSON_AGG(
            DISTINCT JSONB_BUILD_OBJECT(
                'repuesto_id',  rp.id,
                'nombre',       rp.nombre,
                'codigo',       rp.codigo,
                'cantidad',     rp.cantidad,
                'revisado',     rp.revisado,
                'revisado_por', u_rev.username,
                'fecha',        rp.fecha,
                'observacion',  rp.observacion
            )
        ) FILTER (WHERE rp.id IS NOT NULL),
        '[]'::json
    )                                                   AS detalle_repuestos

FROM vehiculo v
JOIN linea    h  ON h.id = v.idlinea
JOIN modelos  g  ON g.id = v.idmodelo
JOIN chasis   b  ON b.id = v.idchasis

LEFT JOIN ultima_revision      rv    ON rv.vehiculo_id  = v.id
LEFT JOIN ultima_asignacion    av    ON av.vehiculo_id  = v.id
LEFT JOIN users                u_asig ON u_asig.id    = av.usuario_asignado

LEFT JOIN repuestoslab         rp    ON rp.idvehiculo   = v.id
LEFT JOIN users                u_rev ON u_rev.id        = rp.revuser

LEFT JOIN fechas_repuestos     fr    ON fr.idvehiculo   = v.id

GROUP BY
    v.id, h.codigo, g.codigo, b.codigo,
    u_asig.username, av.fecha_asignacion,
    rv.id, rv.estado_revision, rv.fecha_inicio, rv.fecha_fin,
    fr.primera_fecha_repuesto, fr.ultima_fecha_repuesto

ORDER BY v.id DESC;";

                await using var cmd = new NpgsqlCommand(sql, conn);

                var param = new NpgsqlParameter("@fecha_fin_revision", NpgsqlTypes.NpgsqlDbType.Timestamp);
                param.Value = fechaFinRevision.HasValue ? fechaFinRevision.Value : DBNull.Value;
                cmd.Parameters.Add(param);

                await using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["vehiculoId"] = reader["vehiculo_id"],
                        ["linea"] = reader["linea"],
                        ["modelo"] = reader["modelo"],
                        ["chasis"] = reader["chasis"],
                        ["asignadoPor"] = reader["asignado_por"],
                        ["fechaAsignacion"] = reader["fecha_asignacion"],
                        ["revisionId"] = reader["revision_id"],
                        ["estadoRevision"] = reader["estado_revision"],
                        ["fechaInicio"] = reader["fecha_inicio"],
                        ["fechaFin"] = reader["fecha_fin"],
                        ["duracionRevision"] = reader["duracion_revision"],
                        ["duracionMinutos"] = reader["duracion_minutos"],
                        ["totalRepuestos"] = reader["total_repuestos"],
                        ["repuestosRevisados"] = reader["repuestos_revisados"],
                        ["repuestosPendientes"] = reader["repuestos_pendientes"],
                        ["cantidadTotalRepuestos"] = reader["cantidad_total_repuestos"],
                        ["primeraFechaRepuesto"] = reader["primera_fecha_repuesto"],
                        ["ultimaFechaRepuesto"] = reader["ultima_fecha_repuesto"],
                        // NUEVOS CAMPOS
                        ["tiempoRevisionRepuestos"] = reader["tiempo_revision_repuestos"],
                        ["tiempoRevisionRepuestosMinutos"] = reader["tiempo_revision_repuestos_minutos"],
                        ["detalleRepuestos"] = reader["detalle_repuestos"],
                    });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = ex.Message });
            }

            return Ok(new { success = true, data = result });
        }


        [HttpGet("asignados/{usuarioId}")]
        public async Task<IActionResult> GetVehiculosPorUsuario(int usuarioId)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                const string sql = @"
                    SELECT  v.id,
                            v.fecha,
                            h.id            AS idlinea,   -- <-- nuevo
                            h.codigo        AS linea,
                            g.codigo        AS modelo,
                            b.codigo        AS chasis,
                            c.codigo        AS motor,
                            d.codigo        AS frontal,
                            e.codigo        AS caja,
                            f.codigo        AS drive,
                            j.codigo        AS diferencial,
                            rv.estado_revision,
                            rv.fecha_inicio
                    FROM   asignacion_vehiculo av
                    JOIN   vehiculo v ON v.id = av.vehiculo_id
                    JOIN   linea   h ON h.id = v.idlinea
                    JOIN   modelos g ON g.id = v.idmodelo
                    JOIN   chasis  b ON b.id = v.idchasis
                    LEFT   JOIN motor      c ON c.id = v.idmotor
                    LEFT   JOIN frontal    d ON d.id = v.idfrontal
                    LEFT   JOIN caja       e ON e.id = v.idcaja
                    LEFT   JOIN drive      f ON f.id = v.iddrive
                    LEFT   JOIN diferencial j ON j.id = v.iddiferencial
                    LEFT   JOIN revision_vehiculo rv ON rv.vehiculo_id = v.id
                    WHERE  av.usuario_asignado = @usuarioId
                      AND  av.estado_asignacion = 'asignado'
                    ORDER  BY v.id DESC;";

                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                await using var reader = await cmd.ExecuteReaderAsync();

                var list = new List<object>();
                while (await reader.ReadAsync())
                {
                    list.Add(new
                    {
                        id = reader["id"],
                        fecha = reader["fecha"],
                        idlinea = reader["idlinea"],   // <-- nuevo
                        linea = reader["linea"],
                        modelo = reader["modelo"],
                        chasis = reader["chasis"],
                        motor = reader["motor"] ?? "--",
                        frontal = reader["frontal"] ?? "--",
                        caja = reader["caja"] ?? "--",
                        drive = reader["drive"] ?? "--",
                        diferencial = reader["diferencial"] ?? "--",
                        estadoRevision = reader["estado_revision"] ?? "Sin revisar"
                    });
                }

                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = ex.Message });
            }
        }

        [HttpPut("vehiculo/actualizar/{id}")]
        public async Task<IActionResult> ActualizarVehiculo(int id, [FromBody] VehiculoUpdateRequest req)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            try
            {
                // 1. Actualizar vehículo
                const string sqlVehiculo = @"
            UPDATE vehiculo
            SET idmotor = @motor,
                idcaja = @caja,
                iddrive = @drive,
                idfrontal = @frontal,
                iddiferencial = @diferencial
            WHERE id = @id";

                await using var cmdVehiculo = new NpgsqlCommand(sqlVehiculo, conn, tx);
                cmdVehiculo.Parameters.AddWithValue("@motor", req.idmotor);
                cmdVehiculo.Parameters.AddWithValue("@caja", req.idcaja);
                cmdVehiculo.Parameters.AddWithValue("@drive", req.iddrive);
                cmdVehiculo.Parameters.AddWithValue("@frontal", req.idfrontal);
                cmdVehiculo.Parameters.AddWithValue("@diferencial", req.iddiferencial);
                cmdVehiculo.Parameters.AddWithValue("@id", id);
                await cmdVehiculo.ExecuteNonQueryAsync();

                // 2. Actualizar estado de revisión
                const string sqlRevision = @"
            UPDATE revision_vehiculo
            SET estado_revision = @estado,
                fecha_fin = NOW()
            WHERE vehiculo_id = @vehiculoId";

                await using var cmdRevision = new NpgsqlCommand(sqlRevision, conn, tx);
                cmdRevision.Parameters.AddWithValue("@estado", "en_proceso"); // o "en proceso"
                cmdRevision.Parameters.AddWithValue("@vehiculoId", id);
                await cmdRevision.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new { success = true, msg = "Vehículo y revisión actualizados" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { success = false, msg = ex.Message });
            }
        }


        [HttpPut("vehiculo/actualizar-completo/{id}")]
        public async Task<IActionResult> ActualizarVehiculoCompleto(int id, [FromBody] VehiculoFullUpdateRequest req)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            try
            {
                // 1. Actualizar vehículo
                const string sqlVehiculo = @"
        UPDATE vehiculo
        SET idlinea = @linea,
            idmodelo = @modelo,
            idchasis = @chasis,
            idmotor = @motor,
            idcaja = @caja,
            iddrive = @drive,
            idfrontal = @frontal,
            iddiferencial = @diferencial
        WHERE id = @id";

                await using var cmdVehiculo = new NpgsqlCommand(sqlVehiculo, conn, tx);
                cmdVehiculo.Parameters.AddWithValue("@linea", req.idlinea);
                cmdVehiculo.Parameters.AddWithValue("@modelo", req.idmodelo);
                cmdVehiculo.Parameters.AddWithValue("@chasis", req.idchasis);
                cmdVehiculo.Parameters.AddWithValue("@motor", req.idmotor);
                cmdVehiculo.Parameters.AddWithValue("@caja", req.idcaja);
                cmdVehiculo.Parameters.AddWithValue("@drive", req.iddrive);
                cmdVehiculo.Parameters.AddWithValue("@frontal", req.idfrontal);
                cmdVehiculo.Parameters.AddWithValue("@diferencial", req.iddiferencial);
                cmdVehiculo.Parameters.AddWithValue("@id", id);
                await cmdVehiculo.ExecuteNonQueryAsync();

                // 2. Eliminar asignaciones actuales
                const string sqlDeleteAsig = "DELETE FROM asignacion_vehiculo WHERE vehiculo_id = @vehiculoId";
                await using var cmdDeleteAsig = new NpgsqlCommand(sqlDeleteAsig, conn, tx);
                cmdDeleteAsig.Parameters.AddWithValue("@vehiculoId", id);
                await cmdDeleteAsig.ExecuteNonQueryAsync();

                // 3. Insertar nuevas asignaciones
                if (req.usuariosAsignar != null && req.usuariosAsignar.Length > 0)
                {
                    const string sqlInsertAsig = @"
            INSERT INTO asignacion_vehiculo (vehiculo_id, usuario_asignado, fecha_asignacion, estado_asignacion)
            VALUES (@v, @u, NOW(), 'asignado')";

                    foreach (var usuarioId in req.usuariosAsignar)
                    {
                        await using var cmdInsert = new NpgsqlCommand(sqlInsertAsig, conn, tx);
                        cmdInsert.Parameters.AddWithValue("@v", id);
                        cmdInsert.Parameters.AddWithValue("@u", usuarioId);
                        await cmdInsert.ExecuteNonQueryAsync();
                    }
                }

                await tx.CommitAsync();
                return Ok(new { success = true, msg = "Vehículo actualizado con éxito" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { success = false, msg = ex.Message });
            }
        }

        [HttpDelete("vehiculo/eliminar/{id}")]
        public async Task<IActionResult> EliminarVehiculo(int id)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            try
            {
                // 1. Eliminar asignaciones
                const string sqlDeleteAsig = "DELETE FROM asignacion_vehiculo WHERE vehiculo_id = @id";
                await using var cmdDeleteAsig = new NpgsqlCommand(sqlDeleteAsig, conn);
                cmdDeleteAsig.Parameters.AddWithValue("@id", id);
                await cmdDeleteAsig.ExecuteNonQueryAsync();

                // 2. Eliminar revisión (si existe)
                const string sqlDeleteRev = "DELETE FROM revision_vehiculo WHERE vehiculo_id = @id";
                await using var cmdDeleteRev = new NpgsqlCommand(sqlDeleteRev, conn);
                cmdDeleteRev.Parameters.AddWithValue("@id", id);
                await cmdDeleteRev.ExecuteNonQueryAsync();

                // 3. Eliminar vehículo
                const string sqlDeleteVeh = "DELETE FROM vehiculo WHERE id = @id";
                await using var cmdDeleteVeh = new NpgsqlCommand(sqlDeleteVeh, conn);
                cmdDeleteVeh.Parameters.AddWithValue("@id", id);
                var rows = await cmdDeleteVeh.ExecuteNonQueryAsync();

                if (rows == 0)
                    return NotFound(new { success = false, msg = "Vehículo no encontrado" });

                return Ok(new { success = true, msg = "Vehículo eliminado con éxito" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = ex.Message });
            }
        }

        /*
        [HttpGet("vehiculos/{id}")] // Modified route to accept an ID
        public async Task<IActionResult> GetVehiculoById(string id) // Changed method name and added 'id' parameter
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Query to join vehiculo with related tables and filter by vehicle ID
                    var command = new NpgsqlCommand(
                        @"select a.id, a.fecha, b.codigo as chasis, c.codigo as motor, d.codigo as frontal, e.codigo as caja, f.codigo as drive, g.codigo as modelo, h.codigo as linea, j.codigo as diferencial 
                  from vehiculo a, chasis b, motor c, frontal d, caja e, drive f, modelos g, linea h, diferencial j 
                  where a.idchasis=b.id and a.idmotor=c.id and a.idfrontal=d.id and a.idcaja=e.id and a.iddrive=f.id and a.idmodelo=g.id and a.idlinea=h.id and a.iddiferencial=j.id
                  ", connection); // Added filter by ID

                   // Add the ID parameter

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "fecha", reader["fecha"] },
                        { "motor", reader["motor"] },
                        { "chasis", reader["chasis"] },
                        { "frontal", reader["frontal"] },
                        { "caja", reader["caja"] },
                        { "drive", reader["drive"] },
                        { "modelo", reader["modelo"] },
                        { "linea", reader["linea"] },
                        { "diferencial", reader["diferencial"] }
                    };
                            result.Add(row);
                        }
                    }
                }
                if (result.Count == 0)
                {
                    return NotFound($"Vehiculo with ID {id} not found."); // Return 404 if no vehicle is found
                }
                return Ok(result.FirstOrDefault()); // Return the first (and only) vehicle found
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }
        */

        [HttpGet("vehiculos/{id}")]   // id puede ser: liv | lk | pesa | sc
        public async Task<IActionResult> GetVehiculoById(string id)
        {
            // Mapeo texto → lista de idlinea
            var map = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["liv"] = new[] { 3, 9, 10 },
                ["lk"] = new[] { 5 },
                ["pesa"] = new[] { 8 },
                ["sc"] = new[] { 11 }
            };

            if (!map.TryGetValue(id, out var lineas))
                return BadRequest("Parámetro no válido. Use: liv, lk, pesa o sc.");

            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                const string sql = @"
                            SELECT a.id,
                                   a.fecha,
                                   b.codigo AS chasis,
                                   c.codigo AS motor,
                                   d.codigo AS frontal,
                                   e.codigo AS caja,
                                   f.codigo AS drive,
                                   g.codigo AS modelo,
                                   h.codigo AS linea,
                                   j.codigo AS diferencial
                            FROM   vehiculo a
                            JOIN   chasis      b ON b.id = a.idchasis
                            JOIN   motor       c ON c.id = a.idmotor
                            JOIN   frontal     d ON d.id = a.idfrontal
                            JOIN   caja        e ON e.id = a.idcaja
                            JOIN   drive       f ON f.id = a.iddrive
                            JOIN   modelos     g ON g.id = a.idmodelo
                            JOIN   linea       h ON h.id = a.idlinea
                            JOIN   diferencial j ON j.id = a.iddiferencial
                            WHERE  a.idlinea = ANY(@lineas)
                            ORDER  BY a.id;";

                await using var cmd = new NpgsqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("lineas", NpgsqlDbType.Array | NpgsqlDbType.Integer, lineas);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["id"] = reader["id"],
                        ["fecha"] = reader["fecha"],
                        ["motor"] = reader["motor"],
                        ["chasis"] = reader["chasis"],
                        ["frontal"] = reader["frontal"],
                        ["caja"] = reader["caja"],
                        ["drive"] = reader["drive"],
                        ["modelo"] = reader["modelo"],
                        ["linea"] = reader["linea"],
                        ["diferencial"] = reader["diferencial"]
                    });
                }

                return result.Count == 0
                    ? NotFound($"No se encontraron vehículos para {id}.")
                    : Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("lineas")]
        public async Task<IActionResult> GetAllLineas()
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
                        @"SELECT * FROM linea where id in(3,5,8,9,10,11)", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                       // This will contain an array of image URLs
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

        [HttpGet("categorias/{codigo}")]
        public async Task<IActionResult> GetCategoriasByLinea(int codigo)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT a.* FROM categoriap a, lineacatego b 
                          WHERE a.id=b.idcategoriap AND b.idlinea=@codigo", connection);

                    command.Parameters.AddWithValue("@codigo", codigo);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "codigo", reader["codigo"] }
                            };
                            result.Add(row);
                        }
                    }
                }

                return Ok(new { success = true, result = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("motores")]
        public async Task<IActionResult> GetAllMotores()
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
                        @"SELECT * FROM motor", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "selected", "false" },
                       // This will contain an array of image URLs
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

        [HttpGet("drive")]
        public async Task<IActionResult> GetAllDrive()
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
                        @"SELECT * FROM drive", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        
                       // This will contain an array of image URLs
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

        [HttpGet("chasis")]
        public async Task<IActionResult> GetAllChasis()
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
                        @"SELECT * FROM chasis", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "selected", "false" },
                       // This will contain an array of image URLs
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


        [HttpGet("caja")]
        public async Task<IActionResult> GetAllCaja()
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
                        @"SELECT * FROM caja", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "selected", "false" },
                       // This will contain an array of image URLs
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

        [HttpGet("frontal")]
        public async Task<IActionResult> GetAllFrontal()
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
                        @"SELECT * FROM frontal", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "selected", "false" },
                       // This will contain an array of image URLs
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

        [HttpGet("diferencial")]
        public async Task<IActionResult> GetAllDiferencial()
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
                        @"SELECT * FROM diferencial", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "selected", "false" },
                       // This will contain an array of image URLs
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

        [HttpGet("cabina")]
        public async Task<IActionResult> GetAllCabimna()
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
                        @"SELECT * FROM cabina", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "selected", "false" },
                       // This will contain an array of image URLs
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

        [HttpGet("cabina/{id}")] // Cambia el atributo para aceptar un ID en la ruta
        public async Task<IActionResult> GetCabinaById(int id) // Renombra el método y añade el parámetro 'id'
        {
            Dictionary<string, object> cabinaResult = null; // Usaremos un solo diccionario para la cabina
            List<string> imageUrls = new List<string>(); // Lista para almacenar las URLs de las imágenes

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // 1. Obtener los detalles de la cabina principal
                    var cabinaCommand = new NpgsqlCommand(
                        "SELECT id, codigo, fecha, usuario, estado FROM cabina WHERE id = @id", connection);
                    cabinaCommand.Parameters.AddWithValue("@id", id);

                    using (var reader = await cabinaCommand.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) // Si encontramos la cabina
                        {
                            cabinaResult = new Dictionary<string, object>
                        {
                            { "id", reader["id"] },
                            { "codigo", reader["codigo"] },
                            { "fecha", reader["fecha"] },
                            { "usuario", reader["usuario"] },
                            { "estado", reader["estado"] },
                            { "selected", "false" } // Mantener si es necesario para el frontend
                        };
                        }
                    }

                    // Si no se encontró la cabina, retornar 404 Not Found
                    if (cabinaResult == null)
                    {
                        return NotFound($"Cabina con ID {id} no encontrada.");
                    }

                    // 2. Obtener las URLs de las imágenes relacionadas con esta cabina
                    var imagesCommand = new NpgsqlCommand(
                        "SELECT ruta FROM imgcabina WHERE idcabina = @id", connection);
                    imagesCommand.Parameters.AddWithValue("@id", id);

                    using (var imageReader = await imagesCommand.ExecuteReaderAsync())
                    {
                        while (await imageReader.ReadAsync())
                        {
                            imageUrls.Add(imageReader["ruta"].ToString());
                        }
                    }

                    // 3. Agregar la lista de imágenes al resultado de la cabina
                    cabinaResult.Add("imagenes", imageUrls);

                    // Retornar el objeto de la cabina con sus imágenes
                    return Ok(cabinaResult);
                }
            }
            catch (Exception ex)
            {
                // Considera loggear el error completo (ex) para depuración en el servidor
                Console.Error.WriteLine($"Error al obtener la cabina por ID: {ex.Message}");
                return BadRequest($"Error: {ex.Message}");
            }
        }


        // [HttpPost("categoriasLinea")]
        // public async Task<IActionResult> GetCategoriasByLineaCode([FromBody] dynamic data)
        // {
        [HttpGet("categoriasLinea")]
        public async Task<IActionResult> GetCategoriasByLineaCode([FromQuery] string cod)
        {
            if (string.IsNullOrEmpty(cod))
            {
                return BadRequest(new { success = false, msg = "Código de línea no proporcionado" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // First query: Get line ID from line code
                    var query1 = "SELECT id FROM linea WHERE codigo=@codigo";
                    var command1 = new NpgsqlCommand(query1, connection);
                    command1.Parameters.AddWithValue("@codigo", cod);

                    var idLineaObj = await command1.ExecuteScalarAsync();

                    if (idLineaObj == null || idLineaObj == DBNull.Value)
                    {
                        return Ok(new { success = false, msg = "error en busqueda" });
                    }

                    int idLinea = Convert.ToInt32(idLineaObj);

                    // Second query: Get categories related to the line ID
                    var query2 = "SELECT a.* FROM categoriap a, lineacatego b WHERE a.id=b.idcategoriap AND b.idlinea=@idlinea";
                    var command2 = new NpgsqlCommand(query2, connection);
                    command2.Parameters.AddWithValue("@idlinea", idLinea);

                    var dataLinea = new List<Dictionary<string, object>>();

                    using (var reader = await command2.ExecuteReaderAsync())
                    {
                        if (!reader.HasRows)
                        {
                            return Ok(new { success = false, msg = "unregister account" });
                        }

                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "codigo", reader["codigo"] }
                            };
                            dataLinea.Add(row);
                        }
                    }

                    return Ok(new { success = true, result = dataLinea });
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpGet("buscarvehiall")]
        public async Task<IActionResult> GetAllVehi()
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
                        @"SELECT b.*, a.id as idvehi, a.idlinea FROM vehiculo a, chasis b where a.idchasis=b.id ", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "vehiculo", reader["idvehi"] },
                         { "idlinea", reader["idlinea"] },
                       // This will contain an array of image URLs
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


        [HttpGet("porCodigoLinea")]
        public async Task<IActionResult> GetModelosPorCodigoLinea([FromQuery] string codigo)
        {
            if (string.IsNullOrEmpty(codigo))
            {
                return BadRequest(new { success = false, msg = "Código de línea no proporcionado" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Primero buscar el ID de la línea por código
                    int idLinea;
                    using (var command = new NpgsqlCommand("SELECT id FROM linea WHERE codigo = @codigo", connection))
                    {
                        command.Parameters.AddWithValue("@codigo", codigo);
                        var result = await command.ExecuteScalarAsync();

                        if (result == null || result == DBNull.Value)
                        {
                            return NotFound(new { success = false, msg = "Línea no encontrada" });
                        }

                        idLinea = Convert.ToInt32(result);
                    }

                    // Luego buscar todos los modelos de esa línea
                    var modelos = new List<Dictionary<string, object>>();
                    using (var command = new NpgsqlCommand("SELECT * FROM modelos WHERE idlinea = @idLinea", connection))
                    {
                        command.Parameters.AddWithValue("@idLinea", idLinea);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                modelos.Add(new Dictionary<string, object>
                                {
                                    { "id", reader["id"] },
                                    { "codigo", reader["codigo"] },
                                    { "selected", "false" }
                                });
                            }
                        }
                    }

                    return Ok(new { success = true, result = modelos });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPost("crear")]
        public async Task<IActionResult> CrearChasis([FromBody] ChasisRequest request)
        {
            if (string.IsNullOrEmpty(request?.Chasis))
            {
                return Ok(new { success = false, msg = "campo vacio" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO chasis(codigo, estado, fecha, usuario) VALUES (@chasis, 'activo', NOW(), 1) RETURNING id;";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@chasis", request.Chasis);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = new[] { new { id = Convert.ToInt32(id) } }
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpPost("crearchasis")]
        public async Task<IActionResult> CrearChasis1([FromBody] ChasisRequest1 request)
        {
            if (string.IsNullOrEmpty(request?.Codigo))
            {
                return Ok(new { success = false, msg = "campo vacío" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO chasis (codigo, estado, fecha, usuario) " +
                                "VALUES (@codigo, 'activo', NOW(), 1) RETURNING id;";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@codigo", request.Codigo);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = new[] { new { id = Convert.ToInt32(id) } }
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpPost("crearmodelo")]
        public async Task<IActionResult> CrearModelo([FromBody] ModeloRequest request)
        {
            if (string.IsNullOrEmpty(request?.Codigo) || request.IdLinea <= 0)
            {
                return Ok(new { success = false, msg = "campos incompletos" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO modelos (codigo, fecha, usuario, estado, idlinea) " +
                                "VALUES (@codigo, NOW(), 1, 'activo', @idlinea) RETURNING id;";

                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@codigo", request.Codigo);
                        command.Parameters.AddWithValue("@idlinea", request.IdLinea);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = new[] { new { id = Convert.ToInt32(id) } }
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = ex.Message });
            }
        }


        [HttpPost("crearcaja")]
        public async Task<IActionResult> CrearCaja([FromBody] CajaRequest request)
        {
            if (string.IsNullOrEmpty(request?.Caja))
            {
                return Ok(new { success = false, msg = "campo vacio" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO caja (codigo, fecha, usuario, estado) VALUES (@caja, NOW(), 1, 'activo') RETURNING id;";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@caja", request.Caja);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = new[] { new { id = Convert.ToInt32(id) } }
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpPost("crearcabina")]
        public async Task<IActionResult> CrearCabina([FromBody] CabinaRequest request)
        {
            if (string.IsNullOrEmpty(request?.Cabina))
            {
                return Ok(new { success = false, msg = "campo vacio" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO cabina (codigo, fecha, usuario, estado) VALUES (@cabina, NOW(), 1, 'activo') RETURNING id;";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@cabina", request.Cabina);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = Convert.ToInt32(id) // Corrección: Devuelve el ID directamente como un entero
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                // Considera loggear el error real para depuración en el servidor
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpPost("crearfrontal")]
        public async Task<IActionResult> CrearFrontal([FromBody] FrontalRequest request)
        {
            if (string.IsNullOrEmpty(request?.Frontal))
            {
                return Ok(new { success = false, msg = "campo vacio" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO frontal (codigo, fecha, usuario, estado) VALUES (@frontal, NOW(), 1, 'activo') RETURNING id;";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@frontal", request.Frontal);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = new[] { new { id = Convert.ToInt32(id) } }
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpPost("creardiferencial")]
        public async Task<IActionResult> CrearDiferencial([FromBody] DiferencialRequest request)
        {
            if (string.IsNullOrEmpty(request?.Diferencial))
            {
                return Ok(new { success = false, msg = "campo vacio" });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var query = "INSERT INTO diferencial (codigo, fecha, usuario, estado) VALUES (@diferencial, NOW(), 1, 'activo') RETURNING id;";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@diferencial", request.Diferencial);
                        var id = await command.ExecuteScalarAsync();

                        if (id != null)
                        {
                            return Ok(new
                            {
                                success = true,
                                result = "ingreso exitoso",
                                id = new[] { new { id = Convert.ToInt32(id) } }
                            });
                        }

                        return Ok(new { success = false, msg = "error en registro" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, msg = "error, please try again" });
            }
        }

        [HttpPost("guardar")]
        public async Task<IActionResult> GuardarRepuesto([FromBody] RepuestoFormModel rawModel)
        {

            var jsonString = System.Text.Json.JsonSerializer.Serialize(rawModel);
            Console.WriteLine($"Received JSON: {jsonString}");

            // Deserializa manualmente
            var model = System.Text.Json.JsonSerializer.Deserialize<RepuestoFormModel>(jsonString);


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Obtener el ID de la categoría
                    /*    int idCategoria;
                        using (var command = new NpgsqlCommand("SELECT id FROM categoriap WHERE codigo = @categoria", connection))
                        {
                            command.Parameters.AddWithValue("@categoria", model.Cat);
                            var result = await command.ExecuteScalarAsync();

                            if (result == null || result == DBNull.Value)
                            {
                                return BadRequest(new { success = false, msg = "Error en la categoría" });
                            }

                            idCategoria = Convert.ToInt32(result);
                        }*/

                    // Insertar el repuesto
                    int idRepuesto;
                    using (var command = new NpgsqlCommand(
                        @"INSERT INTO repuestoslab(nombre, categoria, descripcion, codigo, cantidad, fecha, usuario, observacion, idvehiculo, revisado, revuser)
                        VALUES (@nombre, @categoria, @descripcion, @codigo, @cantidad, now(), 1, @observacion, @idvehiculo, 'pendiente', 0)
                        RETURNING id", connection))
                    {
                        command.Parameters.AddWithValue("@nombre", model.Nom);
                        command.Parameters.AddWithValue("@categoria", model.Cat);
                        command.Parameters.AddWithValue("@descripcion", model.Desc);
                        command.Parameters.AddWithValue("@codigo", model.Cod);
                        command.Parameters.AddWithValue("@cantidad", model.Cant);
                        command.Parameters.AddWithValue("@observacion", model.Obser);
                        command.Parameters.AddWithValue("@idvehiculo", model.Vehi);

                        var result = await command.ExecuteScalarAsync();
                        idRepuesto = Convert.ToInt32(result);

                        return Ok(new { id = idRepuesto });
                    }
                    /*return (new  {
                        success = true,
                        msg = "Repuesto e imagen guardadas",
                        id = idRepuesto
                    });*/


                    // Procesar la imagen si se ha proporcionado
                    /*  if (model.Img != null && model.Img.Length > 0)
                      {
                          // Crear directorio si no existe
                          if (!Directory.Exists(_uploadPath))
                              Directory.CreateDirectory(_uploadPath);

                          // Generar nombre de archivo único
                          string fileName = $"{model.Cod}_{Guid.NewGuid().ToString()}{Path.GetExtension(model.Img.FileName)}";
                          string filePath = Path.Combine(_uploadPath, fileName);

                          // Guardar el archivo
                          using (var stream = new FileStream(filePath, FileMode.Create))
                          {
                              await model.Img.CopyToAsync(stream);
                          }

                          // Obtener tamaño del archivo en KB
                          long fileSizeKb = model.Img.Length / 1024;

                          // Guardar información de la imagen en la base de datos
                          using (var command = new NpgsqlCommand(
                              @"INSERT INTO imgrepuestos( nombre, ruta, imagen, idrepuesto, ruta1)
                              VALUES (@nombre, @ruta, null, @idrepuesto, @ruta1)
                              RETURNING id", connection))
                          {
                              command.Parameters.AddWithValue("@nombre", model.Cod);
                              command.Parameters.AddWithValue("@ruta", filePath);
                             // command.Parameters.AddWithValue("@imagen", );
                              command.Parameters.AddWithValue("@idrepuesto", idRepuesto);
                              command.Parameters.AddWithValue("@ruta1", fileName);


                              var result = await command.ExecuteScalarAsync();

                              if (result == null || result == DBNull.Value)
                              {
                                  return Ok(new { success = false, msg = "No se guardó la imagen" });
                              }
                          }
                      }*/


                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPost("guardar1")]
        public async Task<IActionResult> GuardarRepuesto1([FromBody] RepuestoFormModel rawModel)
        {

            var jsonString = System.Text.Json.JsonSerializer.Serialize(rawModel);
            Console.WriteLine($"Received JSON: {jsonString}");

            // Deserializa manualmente
            var model = System.Text.Json.JsonSerializer.Deserialize<RepuestoFormModel>(jsonString);


            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Obtener el ID de la categoría
                    /*    int idCategoria;
                        using (var command = new NpgsqlCommand("SELECT id FROM categoriap WHERE codigo = @categoria", connection))
                        {
                            command.Parameters.AddWithValue("@categoria", model.Cat);
                            var result = await command.ExecuteScalarAsync();

                            if (result == null || result == DBNull.Value)
                            {
                                return BadRequest(new { success = false, msg = "Error en la categoría" });
                            }

                            idCategoria = Convert.ToInt32(result);
                        }*/

                    // Insertar el repuesto
                    int idRepuesto;
                    using (var command = new NpgsqlCommand(
                        @"INSERT INTO repuestoslab(nombre, categoria, descripcion, codigo, cantidad, fecha, usuario, observacion, idvehiculo, revisado, revuser)
                        VALUES (@nombre, @categoria, @descripcion, @codigo, @cantidad, now(), @user, @observacion, @idvehiculo, 'pendiente', 0)
                        RETURNING id", connection))
                    {
                        command.Parameters.AddWithValue("@nombre", model.Nom);
                        command.Parameters.AddWithValue("@categoria", model.Cat);
                        command.Parameters.AddWithValue("@descripcion", model.Desc);
                        command.Parameters.AddWithValue("@codigo", model.Cod);
                        command.Parameters.AddWithValue("@cantidad", model.Cant);
                        command.Parameters.AddWithValue("@observacion", model.Obser);
                        command.Parameters.AddWithValue("@idvehiculo", model.Vehi);
                        command.Parameters.AddWithValue("@user", model.User);

                        var result = await command.ExecuteScalarAsync();
                        idRepuesto = Convert.ToInt32(result);

                        return Ok(new { id = idRepuesto });
                    }
                    /*return (new  {
                        success = true,
                        msg = "Repuesto e imagen guardadas",
                        id = idRepuesto
                    });*/


                    // Procesar la imagen si se ha proporcionado
                    /*  if (model.Img != null && model.Img.Length > 0)
                      {
                          // Crear directorio si no existe
                          if (!Directory.Exists(_uploadPath))
                              Directory.CreateDirectory(_uploadPath);

                          // Generar nombre de archivo único
                          string fileName = $"{model.Cod}_{Guid.NewGuid().ToString()}{Path.GetExtension(model.Img.FileName)}";
                          string filePath = Path.Combine(_uploadPath, fileName);

                          // Guardar el archivo
                          using (var stream = new FileStream(filePath, FileMode.Create))
                          {
                              await model.Img.CopyToAsync(stream);
                          }

                          // Obtener tamaño del archivo en KB
                          long fileSizeKb = model.Img.Length / 1024;

                          // Guardar información de la imagen en la base de datos
                          using (var command = new NpgsqlCommand(
                              @"INSERT INTO imgrepuestos( nombre, ruta, imagen, idrepuesto, ruta1)
                              VALUES (@nombre, @ruta, null, @idrepuesto, @ruta1)
                              RETURNING id", connection))
                          {
                              command.Parameters.AddWithValue("@nombre", model.Cod);
                              command.Parameters.AddWithValue("@ruta", filePath);
                             // command.Parameters.AddWithValue("@imagen", );
                              command.Parameters.AddWithValue("@idrepuesto", idRepuesto);
                              command.Parameters.AddWithValue("@ruta1", fileName);


                              var result = await command.ExecuteScalarAsync();

                              if (result == null || result == DBNull.Value)
                              {
                                  return Ok(new { success = false, msg = "No se guardó la imagen" });
                              }
                          }
                      }*/


                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }


        [HttpPost("vehicle/register")]
        public async Task<IActionResult> RegisterVehicle([FromBody] VehicleRegistrationRequest request)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // First query: Get line ID from line code
                    var queryGetLineId = "SELECT id FROM linea WHERE codigo=@codigo";
                    var commandGetLineId = new NpgsqlCommand(queryGetLineId, connection);
                    commandGetLineId.Parameters.AddWithValue("@codigo", request.idlinea);
                    var lineIdObj = await commandGetLineId.ExecuteScalarAsync();

                    if (lineIdObj == null || lineIdObj == DBNull.Value)
                    {
                        return Ok(new { success = false, msg = "Línea no registrada" });
                    }

                    int idLinea = Convert.ToInt32(lineIdObj);

                    // Check if vehicle with this chassis already exists
                    var queryCheckVehicle = "SELECT * FROM vehiculo WHERE idchasis=@idchasis";
                    var commandCheckVehicle = new NpgsqlCommand(queryCheckVehicle, connection);

                    // Ensure proper parsing - handle potential format exceptions
                    int idChasis;
                    if (!int.TryParse(request.idchasis, out idChasis))
                    {
                        return Ok(new { success = false, msg = "Formato de chasis inválido" });
                    }

                    commandCheckVehicle.Parameters.AddWithValue("@idchasis", idChasis);

                    using (var reader = await commandCheckVehicle.ExecuteReaderAsync())
                    {
                        if (reader.HasRows)
                        {
                            return Ok(new { success = false, msg = "Vehículo ya ingresado" });
                        }
                    }

                    // Insert new vehicle - use parameters safely with proper parsing
                    var queryInsertVehicle = @"
                INSERT INTO vehiculo(
                    fecha, usuario, idchasis, idmotor, idfrontal, 
                    idcaja, iddrive, idmodelo, idlinea, iddiferencial
                )
                VALUES (
                    now(), 1, @idchasis, @idmotor, @idfrontal,
                    @idcaja, @iddrive, @idmodelo, @idlinea, @iddiferencial
                )
                RETURNING id;";

                    var commandInsert = new NpgsqlCommand(queryInsertVehicle, connection);

                    // Safely parse all numeric parameters
                    commandInsert.Parameters.AddWithValue("@idchasis", int.Parse(request.idchasis));
                    commandInsert.Parameters.AddWithValue("@idmotor", int.Parse(request.idmotor));
                    commandInsert.Parameters.AddWithValue("@idfrontal", int.Parse(request.idfrontal));
                    commandInsert.Parameters.AddWithValue("@idcaja", int.Parse(request.idcaja));
                    commandInsert.Parameters.AddWithValue("@iddrive", int.Parse(request.iddrive));
                    commandInsert.Parameters.AddWithValue("@idmodelo", int.Parse(request.idmodelo));
                    commandInsert.Parameters.AddWithValue("@idlinea", idLinea);
                    commandInsert.Parameters.AddWithValue("@iddiferencial", int.Parse(request.iddiferencial));

                    var dataMotor = new List<Dictionary<string, object>>();

                    using (var reader = await commandInsert.ExecuteReaderAsync())
                    {
                        if (!reader.HasRows)
                        {
                            return Ok(new { success = false, msg = "Error en registro" });
                        }

                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] }
                    };
                            dataMotor.Add(row);
                        }
                    }

                    return Ok(new { success = true, msg = "Ingreso exitoso", id = dataMotor });
                }
            }
            catch (FormatException ex)
            {
                return Ok(new { success = false, msg = "Error de formato en los datos" });
            }
            catch (Exception ex)
            {
                // Log the exception for debugging
                Console.WriteLine(ex.Message);
                return Ok(new { success = false, msg = "Error, por favor intente nuevamente" });
            }
        }

        [HttpPost("vehicle/register-minimal")]
        public async Task<IActionResult> RegisterVehicleMinimal([FromBody] VehicleMinimalRequest req)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            try
            {
                /* 1. Validar línea ----------------------------------------------*/
                int idLinea;
                await using (var cmdL = new NpgsqlCommand(
                                 "SELECT id FROM linea WHERE codigo = @codigo", conn, tx))
                {
                    cmdL.Parameters.AddWithValue("@codigo", req.idlinea);
                    var lineIdObj = await cmdL.ExecuteScalarAsync();
                    if (lineIdObj == null || lineIdObj == DBNull.Value)
                        return Ok(new { success = false, msg = "Línea no registrada" });
                    idLinea = Convert.ToInt32(lineIdObj);
                }

                /* 2. Validar modelo ---------------------------------------------*/
                if (!int.TryParse(req.idmodelo, out int idModelo))
                    return Ok(new { success = false, msg = "Modelo inválido" });

                await using (var cmdM = new NpgsqlCommand(
                                 "SELECT 1 FROM modelos WHERE id = @id", conn, tx))
                {
                    cmdM.Parameters.AddWithValue("@id", idModelo);
                    var modeloObj = await cmdM.ExecuteScalarAsync();
                    if (modeloObj == null || modeloObj == DBNull.Value)
                        return Ok(new { success = false, msg = "Modelo no registrado" });
                }

                /* 3. Validar chasis ---------------------------------------------*/
                if (!int.TryParse(req.idchasis, out int idChasis))
                    return Ok(new { success = false, msg = "Chasis inválido" });

                await using (var cmdC = new NpgsqlCommand(
                                 "SELECT 1 FROM vehiculo WHERE idchasis = @idchasis", conn, tx))
                {
                    cmdC.Parameters.AddWithValue("@idchasis", idChasis);
                    var dupObj = await cmdC.ExecuteScalarAsync();
                    if (dupObj != null && dupObj != DBNull.Value)
                        return Ok(new { success = false, msg = "Vehículo ya ingresado" });
                }

                /* 4. Insertar vehículo ------------------------------------------*/
                int vehiculoId;
                await using (var cmdIns = new NpgsqlCommand(@"
    INSERT INTO vehiculo(fecha, usuario, idlinea, idmodelo, idchasis)
    VALUES (now(), 1, @idlinea, @idmodelo, @idchasis)
    RETURNING id;", conn, tx))
                {
                    cmdIns.Parameters.AddWithValue("@idlinea", idLinea);
                    cmdIns.Parameters.AddWithValue("@idmodelo", idModelo);
                    cmdIns.Parameters.AddWithValue("@idchasis", idChasis);
                    vehiculoId = Convert.ToInt32(await cmdIns.ExecuteScalarAsync());
                }

                /* 5. Asignar usuarios (si se enviaron) --------------------------*/
                if (req.usuariosAsignar != null && req.usuariosAsignar.Any())
                {
                    foreach (var usuarioId in req.usuariosAsignar)
                    {
                        await using var cmdA = new NpgsqlCommand(@"
        INSERT INTO asignacion_vehiculo(vehiculo_id, usuario_asignado,
                                        fecha_asignacion, estado_asignacion)
        VALUES (@v, @u, now(), 'asignado')
        ON CONFLICT (vehiculo_id, usuario_asignado) DO NOTHING", conn, tx);
                        cmdA.Parameters.AddWithValue("@v", vehiculoId);
                        cmdA.Parameters.AddWithValue("@u", usuarioId);
                        await cmdA.ExecuteNonQueryAsync();
                    }
                }

                /* 6. Crear revisión inicial ------------------------------------*/
                int revId;
                await using (var cmdR = new NpgsqlCommand(@"
    INSERT INTO revision_vehiculo(vehiculo_id, estado_revision, fecha_inicio)
    VALUES (@v, 'pendiente', now())
    RETURNING id;", conn, tx))
                {
                    cmdR.Parameters.AddWithValue("@v", vehiculoId);
                    revId = Convert.ToInt32(await cmdR.ExecuteScalarAsync());
                }

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    msg = "Ingreso exitoso",
                    vehiculoId,
                    revisionId = revId
                    // ❌ ya no devuelves asignacionId
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                Console.WriteLine(ex.Message);
                return Ok(new { success = false, msg = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarEstadoPedido(int id, [FromBody] PedidoUpdateModel model)
        {
            var jsonString = System.Text.Json.JsonSerializer.Serialize(model);
            Console.WriteLine($"Received JSON: {jsonString}");
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    // Verificar si el pedido existe
                    bool pedidoExists;
                    using (var command = new NpgsqlCommand(
                        "SELECT COUNT(1) FROM repuestoslab WHERE id = @id", connection))
                    {
                        command.Parameters.AddWithValue("@id", id);
                        var count = await command.ExecuteScalarAsync();
                        pedidoExists = Convert.ToInt32(count) > 0;
                    }
                    if (!pedidoExists)
                    {
                        return NotFound(new { success = false, message = $"No se encontró el pedido con ID {id}" });
                    }
                    // Actualizar el pedido
                    using (var command = new NpgsqlCommand(
                        @"UPDATE repuestoslab SET 
                    cantidad = @cantidad,
                    codigo = @codigo,
                    descripcion = @descripcion,
                    observacion = @observaciones,
                    revisado = @estado,
                    revuser = @idUsuarioModificacion,
                    nombre = @nombre
                WHERE id = @id
                RETURNING id", connection))
                    {
                        command.Parameters.AddWithValue("@id", id);
                        command.Parameters.AddWithValue("@cantidad", model.Cantidad);
                        command.Parameters.AddWithValue("@codigo", model.Codigo);
                        command.Parameters.AddWithValue("@descripcion", model.Descripcion);
                        command.Parameters.AddWithValue("@observaciones", model.Observaciones);
                        command.Parameters.AddWithValue("@estado", model.Estado);
                        command.Parameters.AddWithValue("@idUsuarioModificacion", model.IdUsuarioModificacion);
                        command.Parameters.AddWithValue("@nombre", model.Nombre);

                        var result = await command.ExecuteScalarAsync();
                        if (result == null || result == DBNull.Value)
                        {
                            return BadRequest(new { success = false, message = "Error al actualizar el repuesto" });
                        }
                        return Ok(new
                        {
                            success = true,
                            message = "Repuesto revisado correctamente",
                            id = Convert.ToInt32(result)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = $"Error: {ex.Message}" });
            }
        }


        [HttpPost("{vehiculoId}/asignar-usuarios")]
        public async Task<IActionResult> AsignarUsuariosAVehiculo(int vehiculoId, [FromBody] AsignarUsuariosRequest request)
        {
            if (request?.UsuarioIds == null || !request.UsuarioIds.Any())
                return BadRequest("Debe enviar al menos un usuario.");

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                foreach (var usuarioId in request.UsuarioIds)
                {
                    var query = @"
                INSERT INTO asignacion_vehiculo (vehiculo_id, usuario_asignado, fecha_asignacion, estado_asignacion)
                VALUES (@vehiculoId, @usuarioId, NOW(), 'asignado')
                ON CONFLICT (vehiculo_id, usuario_asignado) DO NOTHING";

                    using var cmd = new NpgsqlCommand(query, connection);
                    cmd.Parameters.AddWithValue("@vehiculoId", vehiculoId);
                    cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await cmd.ExecuteNonQueryAsync();
                }

                return Ok(new { success = true, msg = "Usuarios asignados correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = ex.Message });
            }
        }

        public class CambiarEstadoRevisionRequest
        {
            public string EstadoRevision { get; set; }
        }

        [HttpPatch("revision/{revisionId}/estado")]
        public async Task<IActionResult> CambiarEstadoRevision(int revisionId, [FromBody] CambiarEstadoRevisionRequest req)
        {
            if (string.IsNullOrWhiteSpace(req?.EstadoRevision))
                return Ok(new { success = false, msg = "Debe enviar el estado" });

            // Estados válidos (ajústalos a los que manejes)
            var estadosValidos = new[] { "pendiente", "en_proceso", "completado", "finalizado", "aprobado", "rechazado" };
            var nuevoEstado = req.EstadoRevision.Trim().ToLower();

            if (!estadosValidos.Contains(nuevoEstado))
                return Ok(new { success = false, msg = $"Estado inválido: {req.EstadoRevision}" });

            // Estados que cierran la revisión -> marcan fecha_fin
            var estadosTerminales = new[] { "completado", "finalizado", "aprobado", "rechazado" };
            bool esTerminal = estadosTerminales.Contains(nuevoEstado);

            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                // fecha_fin = now() si es terminal, NULL si vuelve a un estado abierto
                var query = @"
UPDATE revision_vehiculo
SET estado_revision = @estado,
    fecha_fin = CASE WHEN @esTerminal THEN now() ELSE NULL END
WHERE id = @id
RETURNING id, vehiculo_id, estado_revision, fecha_inicio, fecha_fin;";

                await using var cmd = new NpgsqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@estado", nuevoEstado);
                cmd.Parameters.AddWithValue("@esTerminal", esTerminal);
                cmd.Parameters.AddWithValue("@id", revisionId);

                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return Ok(new { success = false, msg = "Revisión no encontrada" });

                var result = new
                {
                    id = reader.GetInt32(0),
                    vehiculoId = reader.GetInt32(1),
                    estadoRevision = reader.GetString(2),
                    fechaInicio = reader.GetDateTime(3),
                    fechaFin = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4)
                };

                return Ok(new { success = true, msg = "Estado actualizado", revision = result });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return Ok(new { success = false, msg = ex.Message });
            }
        }

        [HttpGet("sugeridos/{filename}")]
        public IActionResult GetImage2(string filename)
        {
            var path = Path.Combine(_uploadPath1, filename);

            if (!System.IO.File.Exists(path))
                return NotFound();

            Response.Headers.Add("ngrok-skip-browser-warning", "true");
            var image = System.IO.File.OpenRead(path);
            return File(image, DetermineContentType(filename));
        }

        private string DetermineContentType(string filename)
        {
            if (filename.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                filename.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                return "image/jpeg";
            if (filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return "image/png";
            if (filename.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
                return "image/gif";

            return "application/octet-stream";
        }


        [HttpPost("sugerido")]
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
                                return BadRequest($"No se encontró el usuario1 con ID: {pedido.IdUsuarioCreacion}");
                            }
                        }
                    }
                }

                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    connection.Open();

                    // Paso 5.2: Crear comando para buscar al usuario por username
                    string sql = "SELECT id FROM users WHERE username = @username";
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
                                return BadRequest($"No se encontró el ID2 para el usuario: {username}");
                            }
                        }
                    }
                }

                // Verificamos que idusuario tenga un valor válido antes de continuar
                if (idusuario <= 0)
                {
                    return BadRequest("No se pudo obtener un ID de usuario válido");
                }

                /*   bool codigoExiste = false;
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
                   }*/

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



        [HttpPost("images/suge/{pedidoId}")]
        public async Task<IActionResult> UploadImagessuge(List<IFormFile> files, int pedidoId)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest("No se han proporcionado archivos");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFiles = new List<string>();

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                if (!Directory.Exists(_uploadPath1))
                    Directory.CreateDirectory(_uploadPath1);

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_uploadPath1, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var sql = @"INSERT INTO imagensuge (id_sugerido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                        VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP)";
                    using (var command = new NpgsqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("id_pedido", pedidoId);
                        command.Parameters.AddWithValue("nombre_archivo", fileName);
                        command.Parameters.AddWithValue("ruta_archivo", fileName); // solo nombre, no ruta completa
                        command.Parameters.AddWithValue("tipo_archivo", file.ContentType);
                        command.Parameters.AddWithValue("tamaño_kb", file.Length / 1024);
                        await command.ExecuteNonQueryAsync();
                    }

                    uploadedFiles.Add(fileName);
                }

                await transaction.CommitAsync();
                return Ok(new { message = $"Archivos subidos correctamente ({uploadedFiles.Count})", fileNames = uploadedFiles });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
            finally
            {
                if (connection != null) { await connection.CloseAsync(); connection.Dispose(); }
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

                    // 1. Fetch Pedido details
                    var pedido = new Dictionary<string, object>();
                    var commandPedido = new NpgsqlCommand("SELECT * FROM sugeridos WHERE id_sugerido = @id", connection);
                    commandPedido.Parameters.AddWithValue("@id", id);

                    using (var readerPedido = await commandPedido.ExecuteReaderAsync())
                    {
                        if (await readerPedido.ReadAsync())
                        {
                            // Populate pedido dictionary from the reader
                            pedido.Add("id_sugerido", readerPedido["id_sugerido"]);
                            pedido.Add("codigo", readerPedido["codigo"]);
                            pedido.Add("descripcion", readerPedido["descripcion"]);
                            // Corrected: reader["cantidad"] instead of reader["descripcion"]
                            pedido.Add("cantidad", readerPedido["cantidad"]);
                            pedido.Add("observaciones", readerPedido["observaciones"]);
                            pedido.Add("fecha_creacion", readerPedido["fecha_creacion"]);
                            pedido.Add("fecha_modificacion", readerPedido["fecha_modificacion"]);
                            pedido.Add("id_usuario_creacion", readerPedido["id_usuario_creacion"]);
                            pedido.Add("id_usuario_modificacion", readerPedido["id_usuario_modificacion"]);
                            // Assuming 'modelo', 'cliente', 'ot', 'estado' also exist in 'pedidos' table
                            // and are needed for the response based on the previous context.
                            // Add them if they are part of your 'Pedido1' or expected structure.
                            // Example:
                            if (readerPedido["modelo"] != DBNull.Value) pedido.Add("modelo", readerPedido["modelo"]);
                            if (readerPedido["cliente"] != DBNull.Value) pedido.Add("cliente", readerPedido["cliente"]);
                            if (readerPedido["ot"] != DBNull.Value) pedido.Add("ot", readerPedido["ot"]);
                            if (readerPedido["estado"] != DBNull.Value) pedido.Add("estado", readerPedido["estado"]);
                        }
                        else
                        {
                            // Pedido not found, return NotFound immediately
                            return NotFound($"Sugerido con ID {id} no encontrado");
                        }
                    } // readerPedido is disposed here, releasing the connection for the next command

                    // 2. Fetch related images - This command now executes *after* the first reader is closed
                    var images = new List<Dictionary<string, object>>();
                    var imagesCommand = new NpgsqlCommand("SELECT * FROM imagensuge WHERE id_sugerido = @id", connection); // Assuming 'pedido_imagenes' table, not 'imagenes'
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
                    } // imagesReader is disposed here.

                    // Construct and return the response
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
                // Log the exception for debugging purposes
                Console.WriteLine($"Error al obtener pedido por ID: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");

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
                               u.username AS nombre_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN users u ON p.id_usuario_creacion = u.id
                        WHERE p.estado = 'PENDIENTE' and p.tipo= 'sugerido' and u.username=@username
                        GROUP BY p.id_sugerido, u.username 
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


        [HttpGet("sugeslab")]
        public async Task<IActionResult> GetAllSugeridosIdLab()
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
                               u.username AS nombre_usuario,
                               ARRAY_AGG(pi.ruta_archivo) AS imagenes
                        FROM sugeridos p
                        LEFT JOIN imagensuge pi ON p.id_sugerido = pi.id_sugerido
                        LEFT JOIN users u ON p.id_usuario_creacion = u.id
                        WHERE p.estado = 'PENDIENTE' and p.tipo= 'sugerido'  
                        GROUP BY p.id_sugerido, u.username 
                        ORDER BY p.id_sugerido", connection);

                    //  command.Parameters.AddWithValue("@username", username);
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

        // Método para verificar que las columnas requeridas estén presentes

        private bool ValidateHeaders(ExcelWorksheet worksheet)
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
        private int GetColumnIndex(ExcelWorksheet worksheet, string columnName)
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
                    string sql = "SELECT id FROM users WHERE username = @username";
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
                    if (!ValidateHeaders2(worksheet))
                    {
                        return BadRequest(new { error = "El archivo no contiene las columnas requeridas: Codigo, Descripcion, Cantidad" });
                    }

                    // Obtener índices de columnas
                    int idxCodigo = GetColumnIndex2(worksheet, "Codigo");
                    int idxDescripcion = GetColumnIndex2(worksheet, "Descripcion");
                    int idxCantidad = GetColumnIndex2(worksheet, "Cantidad");
                    int idxModelo = GetColumnIndex2(worksheet, "Modelo");
                    int idxCliente = GetColumnIndex2(worksheet, "Cliente");
                    int idxOT = GetColumnIndex2(worksheet, "OT");
                    int idxObservaciones = GetColumnIndex2(worksheet, "Observaciones");
                    int idxTipo = GetColumnIndex2(worksheet, "Tipo");
                    int idxImagen = GetColumnIndex2(worksheet, "Imagen");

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
                                        await ProcessImageFromExcelSu2(worksheet, row, idxImagen, sugeridoId, connection, transaction);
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
        private bool ValidateHeaders2(ExcelWorksheet worksheet)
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

        private int GetColumnIndex2(ExcelWorksheet worksheet, string columnName)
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

        private async Task ProcessImageFromExcelSu2(ExcelWorksheet worksheet, int row, int imageColumn, int pedidoId, NpgsqlConnection connection, NpgsqlTransaction transaction)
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
                        string mimeType = GetMimeTypeFromBytes2(imageBytes);
                        string extension = GetExtensionFromMimeType2(mimeType);

                        // Generar nombre único para la imagen (consistente con el endpoint)
                        string fileName = Guid.NewGuid().ToString() + extension;

                        // Calcular tamaño en KB
                        long fileSizeKb = imageBytes.Length / 1024;

                        // Guardar imagen en el sistema de archivos
                        string filePath = await SaveImageToFileSystem2(imageBytes, fileName);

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


        private string GetMimeTypeFromBytes2(byte[] bytes)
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
        private string GetExtensionFromMimeType2(string mimeType)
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
        private async Task<string> SaveImageToFileSystem2(byte[] imageBytes, string fileName)
        {
            try
            {
                // Usar la ruta específica para pedidos
                string uploadPath = "Laboratorio/Sugeridos";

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


        [HttpPost("upload-motor-image/{idMotor}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(100 * 1024 * 1024)]
        public async Task<IActionResult> UploadMotorImage(int idMotor, [FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest("No se han proporcionado archivos.");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            const long maxFileSizeBytes = 5 * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest($"Tipo de archivo no permitido: {file.FileName}.");
                if (file.Length > maxFileSizeBytes)
                    return BadRequest($"El archivo {file.FileName} excede el tamaño máximo de 5 MB.");
            }

            if (idMotor <= 0) return BadRequest("ID de motor inválido.");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFileNames = new List<string>();
            var uploadedImageIds = new List<int>();

            try
            {
                if (!Directory.Exists(_motorImagesUploadPath))
                    Directory.CreateDirectory(_motorImagesUploadPath);

                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_motorImagesUploadPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var command = new NpgsqlCommand(
                        @"INSERT INTO imgrepmotor(nombre, ruta, tipo_archivo, tamano, fecha_carga, idmotor)
                          VALUES (@nombre, @ruta, @tipo_archivo, @tamano, @fecha_carga, @idmotor)
                          RETURNING id;",
                        connection, transaction);

                    command.Parameters.AddWithValue("@nombre", file.FileName);
                    command.Parameters.AddWithValue("@ruta", fileName); // solo nombre de archivo
                    command.Parameters.AddWithValue("@tipo_archivo", file.ContentType);
                    command.Parameters.AddWithValue("@tamano", file.Length / 1024);
                    command.Parameters.AddWithValue("@fecha_carga", DateTime.UtcNow);
                    command.Parameters.AddWithValue("@idmotor", idMotor);

                    var newId = await command.ExecuteScalarAsync();
                    uploadedFileNames.Add(fileName);
                    if (newId != null) uploadedImageIds.Add(Convert.ToInt32(newId));
                }

                await transaction.CommitAsync();
                return Ok(new
                {
                    success = true,
                    message = $"Imágenes subidas exitosamente ({uploadedFileNames.Count} archivos).",
                    imageIds = uploadedImageIds,
                    fileNames = uploadedFileNames
                });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                Console.Error.WriteLine($"Error al subir imagen para el motor {idMotor}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
            finally
            {
                if (connection != null) { await connection.CloseAsync(); connection.Dispose(); }
            }
        }

        [HttpGet("motor-images/{filename}")]
        public IActionResult GetMotorImage(string filename)
        {
            var path = Path.Combine(_motorImagesUploadPath, filename);

            if (!System.IO.File.Exists(path))
                return NotFound($"La imagen '{filename}' no fue encontrada.");

            try
            {
                Response.Headers.Add("ngrok-skip-browser-warning", "true");
                var image = System.IO.File.OpenRead(path);
                return File(image, DetermineContentType(filename));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener la imagen '{filename}': {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        // Endpoint to list all motor spare parts with their associated images
        [HttpGet("motor-repuestos")]
        public async Task<IActionResult> GetAllMotorRepuestos()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to join repuestos_motor with imgrepmotor to get the associated images
                    // ARRAY_AGG is used to collect all image paths for a given repuesto_motor into an array
                    var command = new NpgsqlCommand(
                        @"SELECT rm.id, rm.codigo, rm.descripcion, rm.cantidad, rm.fecha, rm.usuario,
                                 ARRAY_AGG(img.ruta) AS imagenes
                          FROM repuestos_motor rm
                          LEFT JOIN imgrepmotor img ON rm.id = img.idmotor
                          GROUP BY rm.id, rm.codigo, rm.descripcion, rm.cantidad, rm.fecha, rm.usuario
                          ORDER BY rm.fecha DESC;", // Order by date, newest first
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
                                { "cantidad", reader["cantidad"] },
                                { "fecha", reader["fecha"] },
                                { "usuario", reader["usuario"] },
                                // 'imagenes' will be an array of image filenames
                                { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                            };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de motor: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        [HttpGet("motor-repuestos/{motorId}")]
        public async Task<IActionResult> GetMotorRepuestosByMotorId(int motorId)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to join repuestos_motor with imgrepmotor to get the associated images
                    // Filtered by motor ID (assuming there's a motor_id field in repuestos_motor table)
                    var command = new NpgsqlCommand(
                        @"SELECT rm.id, rm.codigo, rm.descripcion, rm.cantidad, rm.fecha, rm.usuario, rm.idmotor,
                         ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                  FROM repuestos_motor rm
                  LEFT JOIN imgrepmotor img ON rm.id = img.idmotor
                  WHERE rm.idmotor = @motorId
                  GROUP BY rm.id, rm.codigo, rm.descripcion, rm.cantidad, rm.fecha, rm.usuario, rm.idmotor
                  ORDER BY rm.fecha DESC;", // Order by date, newest first
                        connection);

                    command.Parameters.AddWithValue("@motorId", motorId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "fecha", reader["fecha"] },
                        { "usuario", reader["usuario"] },
                        { "motor_id", reader["idmotor"] },
                        // 'imagenes' will be an array of image filenames, empty array if no images
                        { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).Where(x => x != null).ToList() }
                    };
                            result.Add(row);
                        }
                    }
                }

                // Return 404 if no repuestos found for this motor
                if (result.Count == 0)
                {
                    return NotFound($"No se encontraron repuestos para el motor con ID: {motorId}");
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos del motor {motorId}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        public class MotorRepuestoRequest
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int Cantidad { get; set; }
            public int Usuario { get; set; } // ID of the user creating the spare part
            public int Idmotor { get; set; }
        }

        [HttpPost("create-motor-repuesto")]
        public async Task<IActionResult> CreateMotorRepuesto([FromBody] MotorRepuestoRequest request)
        {
            // Basic validation
            if (request == null || string.IsNullOrWhiteSpace(request.Codigo) || string.IsNullOrWhiteSpace(request.Descripcion) || request.Cantidad <= 0 || request.Usuario <= 0)
            {
                return BadRequest(new { success = false, message = "Datos de repuesto de motor incompletos o inválidos." });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Check if a spare part with the same code already exists to avoid duplicates
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM repuestos_motor WHERE codigo = @codigo", connection);
                    checkCommand.Parameters.AddWithValue("@codigo", request.Codigo);
                    long existingCount = (long)await checkCommand.ExecuteScalarAsync();

                    if (existingCount > 0)
                    {
                        return Conflict(new { success = false, message = $"Ya existe un repuesto de motor con el código '{request.Codigo}'." });
                    }

                    // SQL query to insert a new motor spare part
                    var command = new NpgsqlCommand(
                        @"INSERT INTO repuestos_motor(codigo, descripcion, cantidad, fecha, usuario, idmotor)
                          VALUES (@codigo, @descripcion, @cantidad, NOW(), @usuario, @idmotor)
                          RETURNING id;", // Returns the ID of the newly inserted spare part
                        connection);

                    // Add parameters to prevent SQL injection
                    command.Parameters.AddWithValue("@codigo", request.Codigo);
                    command.Parameters.AddWithValue("@descripcion", request.Descripcion);
                    command.Parameters.AddWithValue("@cantidad", request.Cantidad);
                    command.Parameters.AddWithValue("@usuario", request.Usuario);
                    command.Parameters.AddWithValue("@idmotor", request.Idmotor);

                    // Execute the query and get the ID of the new record
                    var newRepuestoId = await command.ExecuteScalarAsync();

                    if (newRepuestoId != null)
                    {
                        return CreatedAtAction(nameof(CreateMotorRepuesto), new { id = newRepuestoId }, new
                        {
                            success = true,
                            message = "Repuesto de motor creado exitosamente.",
                            id = Convert.ToInt32(newRepuestoId)
                        });
                    }
                    else
                    {
                        return StatusCode(500, new { success = false, message = "Error al crear el repuesto de motor: No se pudo obtener el ID." });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al crear repuesto de motor: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }


        [HttpGet("cabina-repuestos")]
        public async Task<IActionResult> GetAllCabinaRepuestos()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to join repuestos_motor with imgrepmotor to get the associated images
                    // ARRAY_AGG is used to collect all image paths for a given repuesto_motor into an array
                    var command = new NpgsqlCommand(
                        @"SELECT rm.id, rm.codigo, rm.descripcion, rm.cantidad, rm.fecha, rm.usuario,
                                 ARRAY_AGG(img.ruta) AS imagenes
                          FROM repuestos_cabina rm
                          LEFT JOIN imgrecabina img ON rm.id = img.idcabina
                          GROUP BY rm.id, rm.codigo, rm.descripcion, rm.cantidad, rm.fecha, rm.usuario
                          ORDER BY rm.fecha DESC;", // Order by date, newest first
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
                                { "cantidad", reader["cantidad"] },
                                { "fecha", reader["fecha"] },
                                { "usuario", reader["usuario"] },
                                // 'imagenes' will be an array of image filenames
                                { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                            };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de motor: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        [HttpPost("upload-cabina-image/{idCabina}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadCabinaImage(int idCabina, [FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest("No se han proporcionado archivos.");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            const long maxFileSizeBytes = 5 * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest($"Tipo de archivo no permitido: {file.FileName}.");
                if (file.Length > maxFileSizeBytes)
                    return BadRequest($"El archivo {file.FileName} excede el tamaño máximo de 5 MB.");
            }

            if (idCabina <= 0) return BadRequest("ID de cabina inválido.");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFileNames = new List<string>();
            var uploadedImageIds = new List<int>();

            try
            {
                if (!Directory.Exists(_cabinaImagesUploadPath))
                    Directory.CreateDirectory(_cabinaImagesUploadPath);

                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_cabinaImagesUploadPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var command = new NpgsqlCommand(
                        @"INSERT INTO imgcabina(nombre, ruta, idcabina)
                          VALUES (@nombre, @ruta, @idcabina)
                          RETURNING id;",
                        connection, transaction);

                    command.Parameters.AddWithValue("@nombre", file.FileName);
                    command.Parameters.AddWithValue("@ruta", fileName); // solo nombre de archivo
                    command.Parameters.AddWithValue("@idcabina", idCabina);

                    var newId = await command.ExecuteScalarAsync();
                    uploadedFileNames.Add(fileName);
                    if (newId != null) uploadedImageIds.Add(Convert.ToInt32(newId));
                }

                await transaction.CommitAsync();
                return Ok(new
                {
                    success = true,
                    message = $"Imágenes de cabina subidas exitosamente ({uploadedFileNames.Count} archivos).",
                    imageIds = uploadedImageIds,
                    fileNames = uploadedFileNames
                });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                Console.Error.WriteLine($"Error al subir imagen para la cabina {idCabina}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
            finally
            {
                if (connection != null) { await connection.CloseAsync(); connection.Dispose(); }
            }
        }

        public class CabinaRepuestoRequest
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int Cantidad { get; set; }
            public int Usuario { get; set; }
            public int Idcabina { get; set; }

        }

        [HttpPost("create-cabina-repuesto")]
        public async Task<IActionResult> CreateCabinaRepuesto([FromBody] CabinaRepuestoRequest request)
        {
            // Basic validation for required fields
            if (request == null || string.IsNullOrWhiteSpace(request.Codigo) || string.IsNullOrWhiteSpace(request.Descripcion) || request.Cantidad <= 0 || request.Usuario <= 0)
            {
                return BadRequest(new { success = false, message = "Datos de repuesto de cabina incompletos o inválidos." });
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Check if a spare part with the same code already exists to avoid duplicates
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM repuestos_cabina WHERE codigo = @codigo", connection);
                    checkCommand.Parameters.AddWithValue("@codigo", request.Codigo);
                    long existingCount = (long)await checkCommand.ExecuteScalarAsync();

                    if (existingCount > 0)
                    {
                        return Conflict(new { success = false, message = $"Ya existe un repuesto de cabina con el código '{request.Codigo}'." });
                    }

                    // SQL query to insert a new cabin spare part.
                    // 'id' is an IDENTITY column and will be generated automatically.
                    var command = new NpgsqlCommand(
                        @"INSERT INTO repuestos_cabina(codigo, descripcion, cantidad, fecha, usuario, idcabina)
                      VALUES (@codigo, @descripcion, @cantidad, NOW(), @usuario, @idcabina)
                      RETURNING id;", // Returns the ID of the newly inserted spare part
                        connection);

                    // Add parameters to prevent SQL injection
                    command.Parameters.AddWithValue("@codigo", request.Codigo);
                    command.Parameters.AddWithValue("@descripcion", request.Descripcion);
                    command.Parameters.AddWithValue("@cantidad", request.Cantidad);
                    command.Parameters.AddWithValue("@usuario", request.Usuario);
                    command.Parameters.AddWithValue("@idcabina", request.Idcabina);

                    // Execute the query and get the ID of the new record
                    var newRepuestoId = await command.ExecuteScalarAsync();

                    if (newRepuestoId != null)
                    {
                        return CreatedAtAction(nameof(CreateCabinaRepuesto), new { id = newRepuestoId }, new
                        {
                            success = true,
                            message = "Repuesto de cabina creado exitosamente.",
                            id = Convert.ToInt32(newRepuestoId)
                        });
                    }
                    else
                    {
                        return StatusCode(500, new { success = false, message = "Error al crear el repuesto de cabina: No se pudo obtener el ID." });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al crear repuesto de cabina: {ex.Message}");
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        [HttpGet("cabina-repuestosall")]
        public async Task<IActionResult> GetAllCabinaRepuestos1()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to join repuestos_cabina with imgrecabina to get the associated images
                    // ARRAY_AGG is used to collect all image paths for a given repuesto_cabina into an array
                    var command = new NpgsqlCommand(
                        @"SELECT rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario,
                             ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                      FROM repuestos_cabina rc
                      LEFT JOIN imgrepcabina img ON rc.id = img.idcabina
                      GROUP BY rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario
                      ORDER BY rc.fecha DESC;", // Order by date, newest first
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
                            { "cantidad", reader["cantidad"] },
                            { "fecha", reader["fecha"] },
                            { "usuario", reader["usuario"] },
                            // 'imagenes' will be an array of image filenames. Handle DBNull explicitly.
                            { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                        };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de cabina: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        [HttpGet("RepuestosByCabina/{cabinaId}")]
        public async Task<IActionResult> GetCabinaRepuestosByCabinaId(int cabinaId)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario,
                          ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                      FROM repuestos_cabina rc
                      LEFT JOIN imgrepcabina img ON rc.id = img.idcabina
                      WHERE rc.idcabina = @cabinaId -- Add this WHERE clause to filter by cabinaId
                      GROUP BY rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario
                      ORDER BY rc.fecha DESC;",
                        connection);

                    // Add the parameter for cabinaId
                    command.Parameters.AddWithValue("cabinaId", cabinaId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "cantidad", reader["cantidad"] },
                        { "fecha", reader["fecha"] },
                        { "usuario", reader["usuario"] },
                        { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                    };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de cabina: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        // Existing API for UploadCabinaImage (provided by user)
        [HttpPost("upload-repcabina-image/{idCabina}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadCabinaImagerep(int idCabina, [FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest("No se han proporcionado archivos.");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            const long maxFileSizeBytes = 5 * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest($"Tipo de archivo no permitido: {file.FileName}.");
                if (file.Length > maxFileSizeBytes)
                    return BadRequest($"El archivo {file.FileName} excede el tamaño máximo de 5 MB.");
            }

            if (idCabina <= 0) return BadRequest("ID de cabina inválido.");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFileNames = new List<string>();
            var uploadedImageIds = new List<int>();

            try
            {
                if (!Directory.Exists(_cabinarepImagesUploadPath))
                    Directory.CreateDirectory(_cabinarepImagesUploadPath);

                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_cabinarepImagesUploadPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var command = new NpgsqlCommand(
                        @"INSERT INTO imgrepcabina(nombre, ruta, tipo_archivo, tamano, fecha_carga, idcabina)
                          VALUES (@nombre, @ruta, @tipo_archivo, @tamano, NOW(), @idcabina)
                          RETURNING id;",
                        connection, transaction);

                    command.Parameters.AddWithValue("@nombre", file.FileName);
                    command.Parameters.AddWithValue("@ruta", fileName); // solo nombre de archivo
                    command.Parameters.AddWithValue("@tipo_archivo", file.ContentType);
                    command.Parameters.AddWithValue("@tamano", file.Length / 1024);
                    command.Parameters.AddWithValue("@idcabina", idCabina);

                    var newId = await command.ExecuteScalarAsync();
                    uploadedFileNames.Add(fileName);
                    if (newId != null) uploadedImageIds.Add(Convert.ToInt32(newId));
                }

                await transaction.CommitAsync();
                return Ok(new
                {
                    success = true,
                    message = $"Imágenes de cabina subidas exitosamente ({uploadedFileNames.Count} archivos).",
                    imageIds = uploadedImageIds,
                    fileNames = uploadedFileNames
                });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                Console.Error.WriteLine($"Error al subir imagen para la cabina {idCabina}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
            finally
            {
                if (connection != null) { await connection.CloseAsync(); connection.Dispose(); }
            }
        }

        [HttpGet("cabina-images/{filename}")]
        public IActionResult GetCabinaImage(string filename)
        {
            var path = Path.Combine(_cabinaImagesUploadPath, filename);

            if (!System.IO.File.Exists(path))
                return NotFound($"La imagen de cabina '{filename}' no fue encontrada.");

            try
            {
                Response.Headers.Add("ngrok-skip-browser-warning", "true");
                var image = System.IO.File.OpenRead(path);
                return File(image, DetermineContentType(filename));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener la imagen de cabina '{filename}': {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        [HttpGet("cabinarep-images/{filename}")]
        public IActionResult GetCabinarepImage(string filename)
        {
            var path = Path.Combine(_cabinarepImagesUploadPath, filename);

            if (!System.IO.File.Exists(path))
                return NotFound($"La imagen de cabina '{filename}' no fue encontrada.");

            try
            {
                Response.Headers.Add("ngrok-skip-browser-warning", "true");
                var image = System.IO.File.OpenRead(path);
                return File(image, DetermineContentType(filename));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener la imagen de cabina '{filename}': {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        [HttpGet("caja-repuestos")]
        public async Task<IActionResult> GetAllCajaRepuestos()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to join repuestos_caja with imgrepcaja to get the associated images
                    // ARRAY_AGG is used to collect all image paths for a given repuesto_caja into an array
                    var command = new NpgsqlCommand(
                        @"SELECT rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario,
                                 ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                          FROM repuestos_caja rc -- Changed 'rm' alias to 'rc' for consistency with 'repuestos_caja'
                          LEFT JOIN imgrepcaja img ON rc.id = img.idcabina -- Corrected table name and used img.idcabina as per schema
                          GROUP BY rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario
                          ORDER BY rc.fecha DESC;", // Order by date, newest first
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
                                { "cantidad", reader["cantidad"] },
                                { "fecha", reader["fecha"] },
                                { "usuario", reader["usuario"] },
                                // 'imagenes' will be an array of image filenames
                                { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                            };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de caja: {ex.Message}"); // Changed log message
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        [HttpPost("upload-caja-image/{idCaja}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadCajaImage(int idCaja, [FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest("No se han proporcionado archivos.");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            const long maxFileSizeBytes = 5 * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest($"Tipo de archivo no permitido: {file.FileName}.");
                if (file.Length > maxFileSizeBytes)
                    return BadRequest($"El archivo {file.FileName} excede el tamaño máximo de 5 MB.");
            }

            if (idCaja <= 0) return BadRequest("ID de caja inválido.");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFileNames = new List<string>();
            var uploadedImageIds = new List<int>();

            try
            {
                if (!Directory.Exists(_cajaaImagesUploadPath))
                    Directory.CreateDirectory(_cajaaImagesUploadPath);

                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_cajaaImagesUploadPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var command = new NpgsqlCommand(
                        @"INSERT INTO imgcaja(nombre, ruta, idcaja)
                          VALUES (@nombre, @ruta, @idcaja)
                          RETURNING id;",
                        connection, transaction);

                    command.Parameters.AddWithValue("@nombre", file.FileName);
                    command.Parameters.AddWithValue("@ruta", fileName); // solo nombre de archivo
                    command.Parameters.AddWithValue("@idcaja", idCaja);

                    var newId = await command.ExecuteScalarAsync();
                    uploadedFileNames.Add(fileName);
                    if (newId != null) uploadedImageIds.Add(Convert.ToInt32(newId));
                }

                await transaction.CommitAsync();
                return Ok(new
                {
                    success = true,
                    message = $"Imágenes de caja subidas exitosamente ({uploadedFileNames.Count} archivos).",
                    imageIds = uploadedImageIds,
                    fileNames = uploadedFileNames
                });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                Console.Error.WriteLine($"Error al subir imagen para la caja {idCaja}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
            finally
            {
                if (connection != null) { await connection.CloseAsync(); connection.Dispose(); }
            }
        }

        public class CajaRepuestoRequest
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public int Cantidad { get; set; }
            public int Usuario { get; set; }
            public int IdCaja { get; set; } // Changed property name to IdCaja for consistency
        }

        [HttpPost("create-caja-repuesto")]
        public async Task<IActionResult> CreateCajaRepuesto([FromBody] CajaRepuestoRequest request)
        {
            // Basic validation for required fields
            if (request == null || string.IsNullOrWhiteSpace(request.Codigo) || string.IsNullOrWhiteSpace(request.Descripcion) || request.Cantidad <= 0 || request.Usuario <= 0)
            {
                return BadRequest(new { success = false, message = "Datos de repuesto de caja incompletos o inválidos." }); // Changed message
            }

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Check if a spare part with the same code already exists to avoid duplicates
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM repuestos_caja WHERE codigo = @codigo", connection); // Changed table name
                    checkCommand.Parameters.AddWithValue("@codigo", request.Codigo);
                    long existingCount = (long)await checkCommand.ExecuteScalarAsync();

                    if (existingCount > 0)
                    {
                        return Conflict(new { success = false, message = $"Ya existe un repuesto de caja con el código '{request.Codigo}'." }); // Changed message
                    }

                    // SQL query to insert a new caja spare part.
                    // 'id' is an IDENTITY column and will be generated automatically.
                    var command = new NpgsqlCommand(
                        @"INSERT INTO repuestos_caja(codigo, descripcion, cantidad, fecha, usuario, idcaja) -- Changed table name and column to idcaja
                          VALUES (@codigo, @descripcion, @cantidad, NOW(), @usuario, @idcaja)
                          RETURNING id;", // Returns the ID of the newly inserted spare part
                        connection);

                    // Add parameters to prevent SQL injection
                    command.Parameters.AddWithValue("@codigo", request.Codigo);
                    command.Parameters.AddWithValue("@descripcion", request.Descripcion);
                    command.Parameters.AddWithValue("@cantidad", request.Cantidad);
                    command.Parameters.AddWithValue("@usuario", request.Usuario);
                    command.Parameters.AddWithValue("@idcaja", request.IdCaja); // Used corrected property name and column name

                    // Execute the query and get the ID of the new record
                    var newRepuestoId = await command.ExecuteScalarAsync();

                    if (newRepuestoId != null)
                    {
                        return CreatedAtAction(nameof(CreateCajaRepuesto), new { id = newRepuestoId }, new // Changed nameof
                        {
                            success = true,
                            message = "Repuesto de caja creado exitosamente.", // Changed message
                            id = Convert.ToInt32(newRepuestoId)
                        });
                    }
                    else
                    {
                        return StatusCode(500, new { success = false, message = "Error al crear el repuesto de caja: No se pudo obtener el ID." }); // Changed message
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al crear repuesto de caja: {ex.Message}"); // Changed log message
                return StatusCode(500, new { success = false, message = $"Error interno del servidor: {ex.Message}" });
            }
        }

        [HttpGet("caja-repuestosall")]
        public async Task<IActionResult> GetAllCajaRepuestos1()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to join repuestos_caja with imgrepcaja to get the associated images
                    var command = new NpgsqlCommand(
                        @"SELECT rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario,
                                 ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                          FROM repuestos_caja rc -- Changed table name
                          LEFT JOIN imgrepcaja img ON rc.id = img.idcaja -- Changed table name and confirmed img.idcabina
                          GROUP BY rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario
                          ORDER BY rc.fecha DESC;", // Order by date, newest first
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
                                { "cantidad", reader["cantidad"] },
                                { "fecha", reader["fecha"] },
                                { "usuario", reader["usuario"] },
                                // 'imagenes' will be an array of image filenames. Handle DBNull explicitly.
                                { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                            };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de caja (all): {ex.Message}"); // Changed log message
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        [HttpGet("RepuestosByCaja/{cajaId}")]
        public async Task<IActionResult> GetCajaRepuestosByCajaId(int cajaId)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario,
                                 ARRAY_AGG(img.ruta) FILTER (WHERE img.ruta IS NOT NULL) AS imagenes
                          FROM repuestos_caja rc -- Changed table name
                          LEFT JOIN imgrepcaja img ON rc.id = img.idcaja -- Changed table name and confirmed img.idcabina
                          WHERE rc.idcaja = @cajaId -- Changed rc.idcabina to rc.idcaja and parameter name
                          GROUP BY rc.id, rc.codigo, rc.descripcion, rc.cantidad, rc.fecha, rc.usuario
                          ORDER BY rc.fecha DESC;",
                        connection);

                    // Add the parameter for cajaId
                    command.Parameters.AddWithValue("cajaId", cajaId); // Changed parameter name

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "cantidad", reader["cantidad"] },
                                { "fecha", reader["fecha"] },
                                { "usuario", reader["usuario"] },
                                { "imagenes", (reader["imagenes"] is DBNull) ? new List<string>() : ((string[])reader["imagenes"]).ToList() }
                            };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al listar repuestos de caja por ID de caja: {ex.Message}"); // Changed log message
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        [HttpPost("upload-repcaja-image/{idCaja}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadCajaImagerep(int idCaja, [FromForm] List<IFormFile> files)
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest("No se han proporcionado archivos.");

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            const long maxFileSizeBytes = 5 * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest($"Tipo de archivo no permitido: {file.FileName}.");
                if (file.Length > maxFileSizeBytes)
                    return BadRequest($"El archivo {file.FileName} excede el tamaño máximo de 5 MB.");
            }

            if (idCaja <= 0) return BadRequest("ID de caja inválido.");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFileNames = new List<string>();
            var uploadedImageIds = new List<int>();

            try
            {
                if (!Directory.Exists(_cajarepImagesUploadPath))
                    Directory.CreateDirectory(_cajarepImagesUploadPath);

                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                foreach (var file in files)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    string filePath = Path.Combine(_cajarepImagesUploadPath, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var command = new NpgsqlCommand(
                        @"INSERT INTO imgrepcaja(nombre, ruta, tipo_archivo, tamano, fecha_carga, idcaja)
                          VALUES (@nombre, @ruta, @tipo_archivo, @tamano, NOW(), @idcaja)
                          RETURNING id;",
                        connection, transaction);

                    command.Parameters.AddWithValue("@nombre", file.FileName);
                    command.Parameters.AddWithValue("@ruta", fileName); // solo nombre de archivo
                    command.Parameters.AddWithValue("@tipo_archivo", file.ContentType);
                    command.Parameters.AddWithValue("@tamano", file.Length / 1024);
                    command.Parameters.AddWithValue("@idcaja", idCaja);

                    var newId = await command.ExecuteScalarAsync();
                    uploadedFileNames.Add(fileName);
                    if (newId != null) uploadedImageIds.Add(Convert.ToInt32(newId));
                }

                await transaction.CommitAsync();
                return Ok(new
                {
                    success = true,
                    message = $"Imágenes de repuesto de caja subidas exitosamente ({uploadedFileNames.Count} archivos).",
                    imageIds = uploadedImageIds,
                    fileNames = uploadedFileNames
                });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                Console.Error.WriteLine($"Error al subir imagen para el repuesto de caja {idCaja}: {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
            finally
            {
                if (connection != null) { await connection.CloseAsync(); connection.Dispose(); }
            }
        }

        [HttpGet("caja-images/{filename}")]
        public IActionResult GetCajaImage(string filename)
        {
            var path = Path.Combine(_cajaaImagesUploadPath, filename);

            if (!System.IO.File.Exists(path))
                return NotFound($"La imagen de caja '{filename}' no fue encontrada.");

            try
            {
                Response.Headers.Add("ngrok-skip-browser-warning", "true");
                var image = System.IO.File.OpenRead(path);
                return File(image, DetermineContentType(filename));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener la imagen de caja '{filename}': {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }


        [HttpGet("cajarep-images/{filename}")]
        public IActionResult GetCajarepImage(string filename)
        {
            var path = Path.Combine(_cajarepImagesUploadPath, filename);

            if (!System.IO.File.Exists(path))
                return NotFound($"La imagen de repuesto de caja '{filename}' no fue encontrada.");

            try
            {
                Response.Headers.Add("ngrok-skip-browser-warning", "true");
                var image = System.IO.File.OpenRead(path);
                return File(image, DetermineContentTypeCaja(filename));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al obtener la imagen de repuesto de caja '{filename}': {ex.Message}");
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }
        }

        // You might have a helper method like this in your controller or a utility class
        private string DetermineContentTypeCaja(string filename)
        {
            var extension = Path.GetExtension(filename).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                // Add more types as needed
                _ => "application/octet-stream", // Default if type is unknown
            };
        }


        [HttpGet("images/{filename}")]
        public IActionResult GetImage(string filename)
        {
            var path = Path.Combine(_uploadPath, filename);

            if (!System.IO.File.Exists(path))
                return NotFound();

            Response.Headers.Add("ngrok-skip-browser-warning", "true");
            Response.Headers.Add("Access-Control-Allow-Origin", "*");

            var image = System.IO.File.OpenRead(path);
            return File(image, DetermineContentType(filename));
        }


    }

    public class VehiculoUpdateRequest
    {
        public int idmotor { get; set; }
        public int idcaja { get; set; }
        public int iddrive { get; set; }
        public int idfrontal { get; set; }
        public int iddiferencial { get; set; }
    }

    public class ChasisRequest1
    {
        public string Codigo { get; set; }
    }

    public class ModeloRequest
    {
        public string Codigo { get; set; }
        public long IdLinea { get; set; }
    }
    public class ChasisRequest
    {
        public string Chasis { get; set; }
    }

    public class CajaRequest
    {
        public string Caja { get; set; }
    }

    public class CabinaRequest
    {
        public string Cabina { get; set; }
    }

    public class FrontalRequest
    {
        public string Frontal { get; set; }
    }

    public class DiferencialRequest
    {
        public string Diferencial { get; set; }
    }

    public class RepuestoFormModel
    {
        //   public IFormFile Img { get; set; }
        public string Nom { get; set; }
        public int Cat { get; set; }
        public string Desc { get; set; }
        public string Cod { get; set; }
        public int Cant { get; set; }
        public string Obser { get; set; }
        public int Vehi { get; set; }

        public int User { get; set; }
    }

    public class VehicleRegistrationRequest
    {
        public string idlinea { get; set; }
        public string idchasis { get; set; }
        public string idmotor { get; set; }
        public string idfrontal { get; set; }
        public string idcaja { get; set; }
        public string iddrive { get; set; }
        public string idmodelo { get; set; }
        public string iddiferencial { get; set; }
    }

    public class VehicleMinimalRequest
    {
        public string idlinea { get; set; }   // código de línea
        public string idmodelo { get; set; }   // código de modelo
        public string idchasis { get; set; }   // número de chasis

        public List<int> usuariosAsignar { get; set; } = new List<int>();
    }

    public class PedidoUpdateModel
    {
        public int Id { get; set; }
        public int Cantidad { get; set; }
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Observaciones { get; set; }
        public string Estado { get; set; }
        public int IdUsuarioCreacion { get; set; }
        public int IdUsuarioModificacion { get; set; }
        public string Nombre { get; set; }

    }

    public class Sugerido
    {
        public int id_sugerido { get; set; }
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Observaciones { get; set; }
        public int Cantidad { get; set; }
        public string Modelo { get; set; }
        public string Cliente { get; set; }
        public string Ot { get; set; }
        public string Tipo { get; set; }

        public int IdUsuarioCreacion { get; set; }
        public int IdUsuarioModificacion { get; set; }
    }

    public class AsignarUsuariosRequest
    {
        public List<int> UsuarioIds { get; set; }
    }

    public class VehiculoFullUpdateRequest
    {
        public int idlinea { get; set; }
        public int idmodelo { get; set; }
        public int idchasis { get; set; }
        public int idmotor { get; set; }
        public int idcaja { get; set; }
        public int iddrive { get; set; }
        public int idfrontal { get; set; }
        public int iddiferencial { get; set; }
        public int[] usuariosAsignar { get; set; } = Array.Empty<int>();
    }
}