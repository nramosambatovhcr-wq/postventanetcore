using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    public class RepuestosController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=repuestosvhcr";

        // Rutas de almacenamiento de imágenes por categoría
        private readonly string _uploadPathBase = Path.Combine(Directory.GetCurrentDirectory(), "Repuestos");
        private readonly string _motorImagesPath;
        private readonly string _cabinaImagesPath;
        private readonly string _transmisionImagesPath;
        private readonly string _frenosImagesPath;
        private readonly string _suspensionImagesPath;
        private readonly string _electricoImagesPath;
        private readonly string _generalImagesPath;

        public RepuestosController()
        {
            // Inicializar rutas específicas por categoría
            _motorImagesPath = Path.Combine(_uploadPathBase, "Motor");
            _cabinaImagesPath = Path.Combine(_uploadPathBase, "Cabina");
            _transmisionImagesPath = Path.Combine(_uploadPathBase, "Transmision");
            _frenosImagesPath = Path.Combine(_uploadPathBase, "Frenos");
            _suspensionImagesPath = Path.Combine(_uploadPathBase, "Suspension");
            _electricoImagesPath = Path.Combine(_uploadPathBase, "Electrico");
            _generalImagesPath = Path.Combine(_uploadPathBase, "General");

            // Crear directorios si no existen
            EnsureDirectoriesExist();
        }

        private void EnsureDirectoriesExist()
        {
            var directories = new[]
            {
                _uploadPathBase, _motorImagesPath, _cabinaImagesPath,
                _transmisionImagesPath, _frenosImagesPath,
                _suspensionImagesPath, _electricoImagesPath, _generalImagesPath
            };

            foreach (var dir in directories)
            {
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
            }
        }

        private string GetUploadPathForCategory(string categoria)
        {
            return categoria?.ToLower() switch
            {
                "motor" => _motorImagesPath,
                "cabina" => _cabinaImagesPath,
                "transmision" => _transmisionImagesPath,
                "frenos" => _frenosImagesPath,
                "suspension" => _suspensionImagesPath,
                "electrico" => _electricoImagesPath,
                _ => _generalImagesPath
            };
        }

        // ============================================
        // GET ENDPOINTS
        // ============================================

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                             m.nombre as marca_nombre,
                             mo.nombre_modelo,
                             e.nombre as estado_nombre,
                             c.codigo_color,
                             c.nombre as color_nombre,
                             tm.nombre as material_nombre,
                             u.nombre as ubicacion_nombre,
                             ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
                      FROM repuestos r
                      LEFT JOIN marcas m ON r.id_marca = m.id_marca
                      LEFT JOIN modelos mo ON r.id_modelo = mo.id_modelo
                      LEFT JOIN estados e ON r.id_estado = e.id_estado
                      LEFT JOIN colores c ON r.id_color = c.id_color
                      LEFT JOIN tipos_material tm ON r.id_tipo_material = tm.id_material
                      LEFT JOIN ubicaciones u ON r.id_ubicacion = u.id_ubicacion
                      LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
                      WHERE r.activo = TRUE
                      GROUP BY r.id_repuesto, m.nombre, mo.nombre_modelo, e.nombre, 
                               c.codigo_color, c.nombre, tm.nombre, u.nombre
                      ORDER BY r.fecha_registro DESC", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var row = BuildRepuestoDictionary(reader);
                    result.Add(row);
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                             m.nombre as marca_nombre,
                             mo.nombre_modelo,
                             e.nombre as estado_nombre,
                             c.codigo_color,
                             c.nombre as color_nombre,
                             tm.nombre as material_nombre,
                             u.nombre as ubicacion_nombre,
                             ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
                      FROM repuestos r
                      LEFT JOIN marcas m ON r.id_marca = m.id_marca
                      LEFT JOIN modelos mo ON r.id_modelo = mo.id_modelo
                      LEFT JOIN estados e ON r.id_estado = e.id_estado
                      LEFT JOIN colores c ON r.id_color = c.id_color
                      LEFT JOIN tipos_material tm ON r.id_tipo_material = tm.id_material
                      LEFT JOIN ubicaciones u ON r.id_ubicacion = u.id_ubicacion
                      LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
                      WHERE r.id_repuesto = @id AND r.activo = TRUE
                      GROUP BY r.id_repuesto, m.nombre, mo.nombre_modelo, e.nombre, 
                               c.codigo_color, c.nombre, tm.nombre, u.nombre", connection);

                command.Parameters.AddWithValue("@id", id);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var result = BuildRepuestoDictionary(reader);
                    return Ok(new { success = true, data = result });
                }

                return NotFound(new { success = false, msg = $"Repuesto con ID {id} no encontrado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("codigo/{codigo}")]
        public async Task<IActionResult> GetByCodigo(string codigo)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                             m.nombre as marca_nombre,
                             mo.nombre_modelo,
                             ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
                      FROM repuestos r
                      LEFT JOIN marcas m ON r.id_marca = m.id_marca
                      LEFT JOIN modelos mo ON r.id_modelo = mo.id_modelo
                      LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
                      WHERE r.codigo = @codigo AND r.activo = TRUE
                      GROUP BY r.id_repuesto, m.nombre, mo.nombre_modelo", connection);

                command.Parameters.AddWithValue("@codigo", codigo);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var result = BuildRepuestoDictionary(reader);
                    return Ok(new { success = true, data = result });
                }

                return NotFound(new { success = false, msg = $"Repuesto con código {codigo} no encontrado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("por-marca/{idMarca}")]
        public async Task<IActionResult> GetByMarcaCompleto(int idMarca)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                     m.nombre as marca_nombre,
                     e.nombre as estado_nombre,
                     e.color_indicador as estado_color,
                     c.nombre as color_nombre,
                     c.codigo_hex as color_hex,
                     tm.nombre as material_nombre,
                     tm.categoria as material_categoria,
                     u.codigo_ubicacion as ubicacion_codigo,
                     u.nombre as ubicacion_nombre,
                     u.seccion as ubicacion_seccion,
                     u.estante as ubicacion_estante,
                     u.nivel as ubicacion_nivel,
                     ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
              FROM repuestos r
              LEFT JOIN marcas m ON r.id_marca = m.id_marca
              LEFT JOIN estados e ON r.id_estado = e.id_estado
              LEFT JOIN colores c ON r.id_color = c.id_color
              LEFT JOIN tipos_material tm ON r.id_tipo_material = tm.id_material
              LEFT JOIN ubicaciones u ON r.id_ubicacion = u.id_ubicacion
              LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
              WHERE r.id_marca = @idMarca AND r.activo = TRUE
              GROUP BY r.id_repuesto, m.nombre, e.nombre, e.color_indicador,
                       c.nombre, c.codigo_hex, tm.nombre, tm.categoria,
                       u.codigo_ubicacion, u.nombre, u.seccion, u.estante, u.nivel
              ORDER BY r.fecha_registro DESC", connection);

                command.Parameters.AddWithValue("@idMarca", idMarca);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    // Datos básicos
                    row["id_repuesto"] = reader["id_repuesto"];
                    row["codigo"] = reader["codigo"];
                    row["descripcion"] = reader["descripcion"];
                    row["qty"] = reader["qty"];

                    // Marca
                    row["marca_nombre"] = reader["marca_nombre"] is DBNull ? null : reader["marca_nombre"];

                    // Estado con color
                    row["estado_nombre"] = reader["estado_nombre"] is DBNull ? null : reader["estado_nombre"];
                    row["estado_color"] = reader["estado_color"] is DBNull ? null : reader["estado_color"];

                    // Color con código hex
                    row["color_nombre"] = reader["color_nombre"] is DBNull ? null : reader["color_nombre"];
                    row["color_hex"] = reader["color_hex"] is DBNull ? null : reader["color_hex"];
                    row["color_descripcion"] = reader["color_descripcion"] is DBNull ? null : reader["color_descripcion"];

                    // Material
                    row["material_nombre"] = reader["material_nombre"] is DBNull ? null : reader["material_nombre"];
                    row["material_categoria"] = reader["material_categoria"] is DBNull ? null : reader["material_categoria"];
                    row["tipo_material"] = reader["tipo_material"] is DBNull ? null : reader["tipo_material"];

                    // Ubicación completa
                    row["ubicacion_codigo"] = reader["ubicacion_codigo"] is DBNull ? null : reader["ubicacion_codigo"];
                    row["ubicacion_nombre"] = reader["ubicacion_nombre"] is DBNull ? null : reader["ubicacion_nombre"];
                    row["ubicacion_seccion"] = reader["ubicacion_seccion"] is DBNull ? null : reader["ubicacion_seccion"];
                    row["ubicacion_estante"] = reader["ubicacion_estante"] is DBNull ? null : reader["ubicacion_estante"];
                    row["ubicacion_nivel"] = reader["ubicacion_nivel"] is DBNull ? null : reader["ubicacion_nivel"];
                    row["ubicacion_detalle"] = reader["ubicacion_detalle"] is DBNull ? null : reader["ubicacion_detalle"];

                    // Datos del vehículo
                    row["modelo"] = reader["modelo"] is DBNull ? null : reader["modelo"];
                    row["linea"] = reader["linea"] is DBNull ? null : reader["linea"];
                    row["ano"] = reader["año"] is DBNull ? null : reader["año"];
                    row["ubicacion_vehiculo"] = reader["ubicacion_vehiculo"] is DBNull ? null : reader["ubicacion_vehiculo"];
                    row["lado"] = reader["lado"] is DBNull ? null : reader["lado"];
                    row["posicion"] = reader["posicion"] is DBNull ? null : reader["posicion"];

                    // Medidas principales
                    row["diametro"] = reader["diametro"] is DBNull ? null : reader["diametro"];
                    row["altura"] = reader["altura"] is DBNull ? null : reader["altura"];
                    row["ancho"] = reader["ancho"] is DBNull ? null : reader["ancho"];
                    row["longitud"] = reader["longitud"] is DBNull ? null : reader["longitud"];
                    row["espesor"] = reader["espesor"] is DBNull ? null : reader["espesor"];
                    row["peso"] = reader["peso"] is DBNull ? null : reader["peso"];

                    // Específicos
                    row["tipo_rosca"] = reader["tipo_rosca"] is DBNull ? null : reader["tipo_rosca"];
                    row["tipo_conexion"] = reader["tipo_conexion"] is DBNull ? null : reader["tipo_conexion"];
                    row["sistema_fijacion"] = reader["sistema_fijacion"] is DBNull ? null : reader["sistema_fijacion"];

                    // Imágenes
                    if (reader["imagenes"] is DBNull)
                    {
                        row["imagenes"] = new List<string>();
                    }
                    else
                    {
                        var imagenesArray = reader["imagenes"] as string[];
                        row["imagenes"] = imagenesArray?.ToList() ?? new List<string>();
                    }

                    result.Add(row);
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("por-categoria/{categoria}")]
        public async Task<IActionResult> GetByCategoria(string categoria)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                             ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
                      FROM repuestos r
                      LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
                      WHERE r.ubicacion_vehiculo = @categoria AND r.activo = TRUE
                      GROUP BY r.id_repuesto
                      ORDER BY r.fecha_registro DESC", connection);

                command.Parameters.AddWithValue("@categoria", categoria);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(BuildRepuestoDictionary(reader));
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("por-estado/{idEstado}")]
        public async Task<IActionResult> GetByEstado(int idEstado)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                             e.nombre as estado_nombre,
                             ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
                      FROM repuestos r
                      LEFT JOIN estados e ON r.id_estado = e.id_estado
                      LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
                      WHERE r.id_estado = @idEstado AND r.activo = TRUE
                      GROUP BY r.id_repuesto, e.nombre
                      ORDER BY r.fecha_registro DESC", connection);

                command.Parameters.AddWithValue("@idEstado", idEstado);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(BuildRepuestoDictionary(reader));
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> Buscar([FromQuery] string termino)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT r.*, 
                             m.nombre as marca_nombre,
                             ARRAY_AGG(DISTINCT i.url_imagen) FILTER (WHERE i.url_imagen IS NOT NULL) as imagenes
                      FROM repuestos r
                      LEFT JOIN marcas m ON r.id_marca = m.id_marca
                      LEFT JOIN imagenes i ON r.id_repuesto = i.id_repuesto AND i.activo = TRUE
                      WHERE (r.codigo ILIKE @termino 
                             OR r.descripcion ILIKE @termino
                             OR r.modelo ILIKE @termino
                             OR m.nombre ILIKE @termino)
                        AND r.activo = TRUE
                      GROUP BY r.id_repuesto, m.nombre
                      ORDER BY r.fecha_registro DESC", connection);

                command.Parameters.AddWithValue("@termino", $"%{termino}%");

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(BuildRepuestoDictionary(reader));
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ============================================
        // CATÁLOGOS (Lookup tables)
        // ============================================

        [HttpGet("catalogos/marcas")]
        public async Task<IActionResult> GetMarcas()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    "SELECT * FROM marcas WHERE activo = TRUE ORDER BY nombre", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_marca", reader["id_marca"] },
                        { "nombre", reader["nombre"] },
                        { "pais_origen", reader["pais_origen"] },
                        { "descripcion", reader["descripcion"] }
                    });
                }

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("catalogos/modelos")]
        public async Task<IActionResult> GetModelos([FromQuery] int? idMarca = null)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"SELECT mo.*, m.nombre as marca_nombre 
                           FROM modelos mo
                           LEFT JOIN marcas m ON mo.id_marca = m.id_marca
                           WHERE mo.activo = TRUE";

                if (idMarca.HasValue)
                    sql += " AND mo.id_marca = @idMarca";

                sql += " ORDER BY mo.nombre_modelo";

                var command = new NpgsqlCommand(sql, connection);

                if (idMarca.HasValue)
                    command.Parameters.AddWithValue("@idMarca", idMarca.Value);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_modelo", reader["id_modelo"] },
                        { "id_marca", reader["id_marca"] },
                        { "marca_nombre", reader["marca_nombre"] },
                        { "nombre_modelo", reader["nombre_modelo"] },
                        { "tipo_carroceria", reader["tipo_carroceria"] },
                        { "año_inicio", reader["año_inicio"] },
                        { "año_fin", reader["año_fin"] }
                    });
                }

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("catalogos/estados")]
        public async Task<IActionResult> GetEstados()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    "SELECT * FROM estados WHERE activo = TRUE ORDER BY nombre", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_estado", reader["id_estado"] },
                        { "codigo_estado", reader["codigo_estado"] },
                        { "nombre", reader["nombre"] },
                        { "descripcion", reader["descripcion"] },
                        { "color_indicador", reader["color_indicador"] }
                    });
                }

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("catalogos/colores")]
        public async Task<IActionResult> GetColores()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    "SELECT * FROM colores WHERE activo = TRUE ORDER BY nombre", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_color", reader["id_color"] },
                        { "codigo_color", reader["codigo_color"] },
                        { "nombre", reader["nombre"] },
                        { "tono", reader["tono"] },
                        { "acabado", reader["acabado"] },
                        { "codigo_hex", reader["codigo_hex"] }
                    });
                }

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("catalogos/materiales")]
        public async Task<IActionResult> GetMateriales()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    "SELECT * FROM tipos_material WHERE activo = TRUE ORDER BY nombre", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_material", reader["id_material"] },
                        { "codigo_material", reader["codigo_material"] },
                        { "nombre", reader["nombre"] },
                        { "categoria", reader["categoria"] },
                        { "descripcion", reader["descripcion"] }
                    });
                }

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("catalogos/ubicaciones")]
        public async Task<IActionResult> GetUbicaciones()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    "SELECT * FROM ubicaciones WHERE activo = TRUE ORDER BY nombre", connection);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_ubicacion", reader["id_ubicacion"] },
                        { "codigo_ubicacion", reader["codigo_ubicacion"] },
                        { "nombre", reader["nombre"] },
                        { "seccion", reader["seccion"] },
                        { "estante", reader["estante"] },
                        { "nivel", reader["nivel"] }
                    });
                }

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }



        [HttpPost("catalogos/modelosing")]
        public async Task<IActionResult> CreateModelo([FromBody] CreateModeloRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"INSERT INTO modelos 
                    (id_marca, nombre_modelo, tipo_carroceria, año_inicio, año_fin, descripcion, activo, fecha_creacion)
                    VALUES 
                    (@idMarca, @nombreModelo, @tipoCarroceria, @añoInicio, @añoFin, @descripcion, TRUE, NOW())
                    RETURNING id_modelo";

                var command = new NpgsqlCommand(sql, connection);

                command.Parameters.AddWithValue("@idMarca", request.IdMarca);
                command.Parameters.AddWithValue("@nombreModelo", request.NombreModelo);
                command.Parameters.AddWithValue("@tipoCarroceria", request.TipoCarroceria ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@añoInicio", request.AñoInicio ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@añoFin", request.AñoFin ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@descripcion", request.Descripcion ?? (object)DBNull.Value);

                var idModelo = await command.ExecuteScalarAsync();

                return Ok(new
                {
                    success = true,
                    msg = "Modelo creado correctamente",
                    id_modelo = idModelo
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPut("catalogos/modelos/{idModelo}")]
        public async Task<IActionResult> UpdateModelo(int idModelo, [FromBody] UpdateModeloRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"UPDATE modelos SET 
                        id_marca = @idMarca,
                        nombre_modelo = @nombreModelo,
                        tipo_carroceria = @tipoCarroceria,
                        año_inicio = @añoInicio,
                        año_fin = @añoFin,
                        descripcion = @descripcion
                    WHERE id_modelo = @idModelo";

                var command = new NpgsqlCommand(sql, connection);

                command.Parameters.AddWithValue("@idModelo", idModelo);
                command.Parameters.AddWithValue("@idMarca", request.IdMarca);
                command.Parameters.AddWithValue("@nombreModelo", request.NombreModelo);
                command.Parameters.AddWithValue("@tipoCarroceria", request.TipoCarroceria ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@añoInicio", request.AñoInicio ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@añoFin", request.AñoFin ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@descripcion", request.Descripcion ?? (object)DBNull.Value);

                var rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                    return NotFound(new { success = false, msg = "Modelo no encontrado" });

                return Ok(new { success = true, msg = "Modelo actualizado correctamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // DTO para actualización
        public class UpdateModeloRequest
        {
            public int IdMarca { get; set; }
            public string NombreModelo { get; set; }
            public string TipoCarroceria { get; set; }
            public int? AñoInicio { get; set; }
            public int? AñoFin { get; set; }
            public string Descripcion { get; set; }
        }

        // DTO para la petición
        public class CreateModeloRequest
        {
            public int IdMarca { get; set; }
            public string NombreModelo { get; set; }
            public string TipoCarroceria { get; set; }
            public int? AñoInicio { get; set; }
            public int? AñoFin { get; set; }
            public string Descripcion { get; set; }
        }


        // ============================================
        // POST ENDPOINTS
        // ============================================

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RepuestoCreateRequest request)
        {
            try
            {
                // ============================================
                // IGNORAR VALIDACIÓN DE CAMPOS OPCIONALES
                // Estos campos pueden venir como null o vacíos
                // ============================================
                var camposOpcionales = new[]
                {
            "Linea", "Modelo", "Notas", "Etiquetas", "TipoRosca", "Graduacion",
            "TipoPaleta", "CodigoMotor", "Composicion", "FormaPerfil", "Flexibilidad",
            "TipoConexion", "TipoMaterial", "NumeroParteOem", "TipoCarroceria",
            "CapacidadFiltro", "CapacidadUnidad", "IndiceVelocidad", "SistemaFijacion",
            "ColorDescripcion", "UbicacionDetalle", "NormativaSeguridad",
            "VersionEquipamiento", "NumeroParteFabricante", "Lado", "Posicion",
            "UbicacionVehiculo", "Descripcion" // Agrega aquí los que necesites
        };

                // Remover errores de campos opcionales del ModelState
                foreach (var campo in camposOpcionales)
                {
                    if (ModelState.ContainsKey(campo))
                    {
                        ModelState.Remove(campo);
                    }
                }

                // Si aún hay errores en campos reales, retornar bad request
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        errors = ModelState.ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray()
                        )
                    });
                }

                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"INSERT INTO repuestos (
                codigo, descripcion, id_marca, modelo, linea, año, año_inicio, año_fin,
                codigo_motor, numero_parte_oem, numero_parte_fabricante, qty,
                id_ubicacion, ubicacion_detalle, id_estado, lado, posicion, ubicacion_vehiculo,
                diametro, altura, ancho, longitud, espesor, profundidad, radio_curvatura,
                area, volumen, recorrido, paso, gap_holgura, distancia_centros,
                peso, gramaje, indice_carga, capacidad, capacidad_unidad,
                dureza_shore_a, flexibilidad, resistencia_traccion, torque, fuerza_traccion,
                potencia, rpm, presion, voltaje, amperaje, resistencia_ohm, capacidad_ah,
                num_pines, potencia_salida, tipo_material, id_tipo_material, composicion,
                densidad, porosidad, forma_perfil, tipo_rosca, num_dientes, num_espiras,
                num_eslabones, tipo_conexion, sistema_fijacion, eficiencia_filtro,
                indice_velocidad, capacidad_filtro, area_vision, angulo_ajuste, graduacion,
                version_equipamiento, tipo_carroceria, normativa_seguridad, especif_airbag,
                tipo_paleta, calefaccion_integrada, id_color, color_descripcion,
                usuario_registro, notas, etiquetas
            ) VALUES (
                @codigo, @descripcion, @id_marca, @modelo, @linea, @año, @año_inicio, @año_fin,
                @codigo_motor, @numero_parte_oem, @numero_parte_fabricante, @qty,
                @id_ubicacion, @ubicacion_detalle, @id_estado, @lado, @posicion, @ubicacion_vehiculo,
                @diametro, @altura, @ancho, @longitud, @espesor, @profundidad, @radio_curvatura,
                @area, @volumen, @recorrido, @paso, @gap_holgura, @distancia_centros,
                @peso, @gramaje, @indice_carga, @capacidad, @capacidad_unidad,
                @dureza_shore_a, @flexibilidad, @resistencia_traccion, @torque, @fuerza_traccion,
                @potencia, @rpm, @presion, @voltaje, @amperaje, @resistencia_ohm, @capacidad_ah,
                @num_pines, @potencia_salida, @tipo_material, @id_tipo_material, @composicion,
                @densidad, @porosidad, @forma_perfil, @tipo_rosca, @num_dientes, @num_espiras,
                @num_eslabones, @tipo_conexion, @sistema_fijacion, @eficiencia_filtro,
                @indice_velocidad, @capacidad_filtro, @area_vision, @angulo_ajuste, @graduacion,
                @version_equipamiento, @tipo_carroceria, @normativa_seguridad, @especif_airbag,
                @tipo_paleta, @calefaccion_integrada, @id_color, @color_descripcion,
                @usuario_registro, @notas, @etiquetas
            ) RETURNING id_repuesto", connection);

                AddRepuestoParameters(command, request);
                // No necesitas esta línea porque ya se agrega en AddRepuestoParameters
                // command.Parameters.AddWithValue("@usuario_registro", request.UsuarioRegistro ?? "sistema");

                var idRepuesto = await command.ExecuteScalarAsync();

                return CreatedAtAction(nameof(GetById), new { id = idRepuesto }, new
                {
                    success = true,
                    msg = "Repuesto creado exitosamente",
                    id_repuesto = idRepuesto
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }


        [HttpPost("upload-imagen/{idRepuesto}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(100 * 1024 * 1024)]
        public async Task<IActionResult> UploadImagen(int idRepuesto, [FromForm] List<IFormFile> files, [FromForm] string tipoImagen = "general")
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest(new { success = false, msg = "No se han proporcionado archivos" });

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tiff" };
            const long maxFileSizeMb = 10;
            const long maxFileSizeBytes = maxFileSizeMb * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest(new { success = false, msg = $"Tipo no permitido: {file.FileName}. Extensiones permitidas: {string.Join(", ", allowedExtensions)}" });

                if (file.Length > maxFileSizeBytes)
                    return BadRequest(new { success = false, msg = $"Archivo muy grande: {file.FileName}. Máximo {maxFileSizeMb}MB" });
            }

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            var uploadedFiles = new List<object>();
            var archivosGuardados = new List<string>();

            try
            {
                string categoria = "general";
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var cmd = new NpgsqlCommand("SELECT ubicacion_vehiculo FROM repuestos WHERE id_repuesto = @id", conn);
                    cmd.Parameters.AddWithValue("@id", idRepuesto);
                    var result = await cmd.ExecuteScalarAsync();
                    if (result != null && result != DBNull.Value)
                        categoria = result.ToString();
                }

                string uploadPath = GetUploadPathForCategory(categoria);
                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                int fileIndex = 0;
                foreach (var file in files)
                {
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                    string filePath = Path.Combine(uploadPath, fileName);
                    string savepointName = $"sp_file_{fileIndex}";
                    fileIndex++;

                    // ✅ FIX #1: Savepoint por cada archivo para no matar toda la transacción
                    await transaction.SaveAsync(savepointName);

                    try
                    {
                        // ✅ FIX #2: Guardar archivo físico ANTES de registrar en archivosGuardados
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }
                        archivosGuardados.Add(filePath); // Solo se registra si el guardado fue exitoso

                        long fileSizeKb = file.Length / 1024;

                        var checkPrincipalCmd = new NpgsqlCommand(
                            "SELECT COUNT(*) FROM imagenes WHERE id_repuesto = @id_repuesto AND activo = TRUE",
                            connection, transaction);
                        checkPrincipalCmd.Parameters.AddWithValue("@id_repuesto", idRepuesto);
                        var countImagenes = Convert.ToInt32(await checkPrincipalCmd.ExecuteScalarAsync());
                        bool esPrincipal = (countImagenes == 0 && uploadedFiles.Count == 0);

                        var command = new NpgsqlCommand(
                            @"INSERT INTO imagenes (
                        id_repuesto, nombre_archivo, nombre_original, url_imagen,
                        ruta_almacenamiento, tipo_archivo, extension, tamaño_bytes,
                        tamaño_mb, ancho_pixeles, alto_pixeles, tipo_imagen,
                        descripcion, orden, es_principal, usuario_subida, fecha_subida, activo
                    ) VALUES (
                        @id_repuesto, @nombre_archivo, @nombre_original, @url_imagen,
                        @ruta_almacenamiento, @tipo_archivo, @extension, @tamaño_bytes,
                        @tamaño_mb, @ancho_pixeles, @alto_pixeles, @tipo_imagen,
                        @descripcion, @orden, @es_principal, @usuario_subida, @fecha_subida, TRUE
                    ) RETURNING id_imagen", connection, transaction);

                        command.Parameters.AddWithValue("@id_repuesto", idRepuesto);
                        command.Parameters.AddWithValue("@nombre_archivo", fileName);
                        command.Parameters.AddWithValue("@nombre_original", file.FileName);
                        command.Parameters.AddWithValue("@url_imagen", $"/api/repuestos/imagen/archivo/{fileName}");
                        command.Parameters.AddWithValue("@ruta_almacenamiento", filePath);
                        command.Parameters.AddWithValue("@tipo_archivo", file.ContentType ?? "application/octet-stream");
                        command.Parameters.AddWithValue("@extension", Path.GetExtension(file.FileName).ToLowerInvariant());
                        // ✅ FIX #3: tamaño_bytes como long, no int (evita overflow en archivos grandes)
                        command.Parameters.AddWithValue("@tamaño_bytes", file.Length);
                        command.Parameters.AddWithValue("@tamaño_mb", Math.Round(file.Length / (1024.0 * 1024.0), 2));
                        command.Parameters.AddWithValue("@ancho_pixeles", DBNull.Value);
                        command.Parameters.AddWithValue("@alto_pixeles", DBNull.Value);
                        command.Parameters.AddWithValue("@tipo_imagen", tipoImagen);
                        command.Parameters.AddWithValue("@descripcion", DBNull.Value);
                        command.Parameters.AddWithValue("@orden", uploadedFiles.Count);
                        command.Parameters.AddWithValue("@es_principal", esPrincipal);
                        command.Parameters.AddWithValue("@usuario_subida", "sistema");
                        command.Parameters.AddWithValue("@fecha_subida", DateTime.UtcNow);

                        var idImagen = await command.ExecuteScalarAsync();

                        uploadedFiles.Add(new
                        {
                            id_imagen = idImagen,
                            nombre_archivo = fileName,
                            nombre_original = file.FileName,
                            url = $"/api/repuestos/imagen/archivo/{fileName}",
                            es_principal = esPrincipal,
                            tamaño_kb = fileSizeKb,
                            status = "ok"
                        });
                    }
                    catch (Exception fileEx)
                    {
                        // ✅ FIX #4: Revertir SOLO este archivo, la transacción sigue viva
                        await transaction.RollbackAsync(savepointName);

                        // Eliminar el archivo físico si alcanzó a guardarse
                        if (System.IO.File.Exists(filePath))
                        {
                            System.IO.File.Delete(filePath);
                            archivosGuardados.Remove(filePath);
                        }

                        // ✅ FIX #5: Exponer el error real para diagnóstico
                        uploadedFiles.Add(new
                        {
                            nombre_original = file.FileName,
                            rutaIntentada = filePath,
                            error = fileEx.Message,
                            innerError = fileEx.InnerException?.Message,
                            tipoError = fileEx.GetType().Name,
                            status = "failed"
                        });
                    }
                }

                var exitosas = uploadedFiles.Where(f => f.GetType().GetProperty("id_imagen") != null).ToList();

                if (exitosas.Any())
                {
                    await transaction.CommitAsync();
                    return Ok(new
                    {
                        success = true,
                        msg = $"{exitosas.Count} imagen(es) subida(s) exitosamente",
                        id_repuesto = idRepuesto,
                        imagenes = uploadedFiles
                    });
                }
                else
                {
                    await transaction.RollbackAsync();

                    foreach (var archivo in archivosGuardados)
                        if (System.IO.File.Exists(archivo))
                            System.IO.File.Delete(archivo);

                    // ✅ FIX #6: Retorna el detalle de errores para que puedas diagnosticar
                    return BadRequest(new
                    {
                        success = false,
                        msg = "No se pudo procesar ninguna imagen",
                        detalle = uploadedFiles
                    });
                }
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();

                foreach (var archivo in archivosGuardados)
                    if (System.IO.File.Exists(archivo))
                        System.IO.File.Delete(archivo);

                return StatusCode(500, new
                {
                    success = false,
                    msg = $"Error general: {ex.Message}",
                    innerError = ex.InnerException?.Message,
                    tipoError = ex.GetType().Name
                });
            }
            finally
            {
                if (connection != null)
                {
                    await connection.CloseAsync();
                    connection.Dispose();
                }
            }
        }



        [HttpPost("catalogos/marcas")]
        public async Task<IActionResult> CreateMarca([FromBody] MarcaRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"INSERT INTO marcas (nombre, pais_origen, descripcion)
                      VALUES (@nombre, @pais_origen, @descripcion)
                      RETURNING id_marca", connection);

                command.Parameters.AddWithValue("@nombre", request.Nombre);
                command.Parameters.AddWithValue("@pais_origen", request.PaisOrigen ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@descripcion", request.Descripcion ?? (object)DBNull.Value);

                var id = await command.ExecuteScalarAsync();
                return Ok(new { success = true, id_marca = id, msg = "Marca creada exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPost("catalogos/modelos")]
        public async Task<IActionResult> CreateModelo([FromBody] ModeloCreateRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"INSERT INTO modelos (id_marca, nombre_modelo, tipo_carroceria, año_inicio, año_fin, descripcion)
                      VALUES (@id_marca, @nombre_modelo, @tipo_carroceria, @año_inicio, @año_fin, @descripcion)
                      RETURNING id_modelo", connection);

                command.Parameters.AddWithValue("@id_marca", request.IdMarca);
                command.Parameters.AddWithValue("@nombre_modelo", request.NombreModelo);
                command.Parameters.AddWithValue("@tipo_carroceria", request.TipoCarroceria ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@año_inicio", request.AñoInicio ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@año_fin", request.AñoFin ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@descripcion", request.Descripcion ?? (object)DBNull.Value);

                var id = await command.ExecuteScalarAsync();
                return Ok(new { success = true, id_modelo = id, msg = "Modelo creado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ============================================
        // PUT ENDPOINTS
        // ============================================

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] RepuestoUpdateRequest2 request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE repuestos SET
                        codigo = @codigo,
                        descripcion = @descripcion,
                        id_marca = @id_marca,
                        modelo = @modelo,
                        linea = @linea,
                        año = @año,
                        qty = @qty,
                        id_ubicacion = @id_ubicacion,
                        id_estado = @id_estado,
                        lado = @lado,
                        posicion = @posicion,
                        ubicacion_vehiculo = @ubicacion_vehiculo,
                        diametro = @diametro,
                        altura = @altura,
                        ancho = @ancho,
                        longitud = @longitud,
                        espesor = @espesor,
                        peso = @peso,
                        voltaje = @voltaje,
                        tipo_material = @tipo_material,
                        id_color = @id_color,
                        notas = @notas,
                        etiquetas = @etiquetas,
                        fecha_actualizacion = CURRENT_TIMESTAMP,
                        usuario_actualizacion = @usuario_actualizacion
                      WHERE id_repuesto = @id_repuesto
                      RETURNING id_repuesto", connection);

                command.Parameters.AddWithValue("@id_repuesto", id);
                AddRepuestoUpdateParameters(command, request);

                var result = await command.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Repuesto no encontrado" });

                return Ok(new { success = true, msg = "Repuesto actualizado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPut("{id}/estado")]
        public async Task<IActionResult> UpdateEstado(int id, [FromBody] EstadoUpdateRequest2 request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE repuestos SET
                        id_estado = @id_estado,
                        fecha_actualizacion = CURRENT_TIMESTAMP,
                        usuario_actualizacion = @usuario
                      WHERE id_repuesto = @id
                      RETURNING id_repuesto", connection);

                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@id_estado", request.IdEstado);
                command.Parameters.AddWithValue("@usuario", request.Usuario ?? "sistema");

                var result = await command.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Repuesto no encontrado" });

                return Ok(new { success = true, msg = "Estado actualizado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPut("{id}/cantidad")]
        public async Task<IActionResult> UpdateCantidad(int id, [FromBody] CantidadUpdateRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE repuestos SET
                        qty = @qty,
                        fecha_actualizacion = CURRENT_TIMESTAMP,
                        usuario_actualizacion = @usuario
                      WHERE id_repuesto = @id
                      RETURNING id_repuesto, qty", connection);

                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@qty", request.Cantidad);
                command.Parameters.AddWithValue("@usuario", request.Usuario ?? "sistema");

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        success = true,
                        msg = "Cantidad actualizada",
                        id_repuesto = reader["id_repuesto"],
                        qty = reader["qty"]
                    });
                }

                return NotFound(new { success = false, msg = "Repuesto no encontrado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPut("imagen/{idImagen}/principal")]
        public async Task<IActionResult> SetImagenPrincipal(int idImagen)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // El trigger se encargará de quitar la marca principal de otras imágenes
                var command = new NpgsqlCommand(
                    @"UPDATE imagenes SET es_principal = TRUE 
                      WHERE id_imagen = @id 
                      RETURNING id_repuesto", connection);

                command.Parameters.AddWithValue("@id", idImagen);
                var idRepuesto = await command.ExecuteScalarAsync();

                if (idRepuesto == null)
                    return NotFound(new { success = false, msg = "Imagen no encontrada" });

                return Ok(new { success = true, msg = "Imagen principal actualizada" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpPut("imagen/{idImagen}/orden")]
        public async Task<IActionResult> UpdateOrdenImagen(int idImagen, [FromBody] OrdenUpdateRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE imagenes SET orden = @orden 
                      WHERE id_imagen = @id 
                      RETURNING id_imagen", connection);

                command.Parameters.AddWithValue("@id", idImagen);
                command.Parameters.AddWithValue("@orden", request.Orden);

                var result = await command.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Imagen no encontrada" });

                return Ok(new { success = true, msg = "Orden actualizado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ============================================
        // DELETE ENDPOINTS (Desactivación lógica)
        // ============================================

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"UPDATE repuestos SET 
                        activo = FALSE,
                        fecha_actualizacion = CURRENT_TIMESTAMP
                      WHERE id_repuesto = @id
                      RETURNING id_repuesto", connection);

                command.Parameters.AddWithValue("@id", id);
                var result = await command.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Repuesto no encontrado" });

                return Ok(new { success = true, msg = "Repuesto desactivado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        [HttpDelete("imagen/{idImagen}")]
        public async Task<IActionResult> DeleteImagen(int idImagen)
        {
            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;
            string rutaArchivo = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                // Obtener ruta del archivo antes de eliminar (con bloqueo)
                var getPathCmd = new NpgsqlCommand(
                    "SELECT ruta_almacenamiento FROM imagenes WHERE id_imagen = @id FOR UPDATE",
                    connection, transaction);
                getPathCmd.Parameters.AddWithValue("@id", idImagen);
                var ruta = await getPathCmd.ExecuteScalarAsync();

                if (ruta == null || ruta == DBNull.Value)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { success = false, msg = "Imagen no encontrada" });
                }

                rutaArchivo = ruta.ToString();

                // Desactivar en base de datos (eliminación lógica)
                var command = new NpgsqlCommand(
                    @"UPDATE imagenes SET 
                activo = FALSE,
                fecha_actualizacion = CURRENT_TIMESTAMP
              WHERE id_imagen = @id
              RETURNING id_imagen, id_repuesto",
                    connection, transaction);

                command.Parameters.AddWithValue("@id", idImagen);

                using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { success = false, msg = "Imagen no encontrada" });
                }

                var idRepuesto = reader["id_repuesto"];
                await reader.CloseAsync();

                // Si la imagen eliminada era principal, asignar otra como principal
                var checkPrincipalCmd = new NpgsqlCommand(
                    @"SELECT id_imagen FROM imagenes 
              WHERE id_repuesto = @id_repuesto AND activo = TRUE AND es_principal = TRUE",
                    connection, transaction);
                checkPrincipalCmd.Parameters.AddWithValue("@id_repuesto", idRepuesto);
                var tienePrincipal = await checkPrincipalCmd.ExecuteScalarAsync();

                if (tienePrincipal == null || tienePrincipal == DBNull.Value)
                {
                    // Buscar la imagen más antigua y hacerla principal
                    var updatePrincipalCmd = new NpgsqlCommand(
                        @"UPDATE imagenes SET es_principal = TRUE 
                  WHERE id_imagen = (
                      SELECT id_imagen FROM imagenes 
                      WHERE id_repuesto = @id_repuesto AND activo = TRUE 
                      ORDER BY fecha_subida ASC LIMIT 1
                  )",
                        connection, transaction);
                    updatePrincipalCmd.Parameters.AddWithValue("@id_repuesto", idRepuesto);
                    await updatePrincipalCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();

                // Eliminar archivo físico después del commit exitoso
                if (!string.IsNullOrEmpty(rutaArchivo) && System.IO.File.Exists(rutaArchivo))
                {
                    try
                    {
                        System.IO.File.Delete(rutaArchivo);
                    }
                    catch (Exception fileEx)
                    {
                        // Loggear pero no fallar si no se puede eliminar el archivo físico
                        Console.WriteLine($"No se pudo eliminar archivo físico: {fileEx.Message}");
                    }
                }

                return Ok(new { success = true, msg = "Imagen eliminada exitosamente" });
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();

                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
            finally
            {
                if (connection != null)
                {
                    await connection.CloseAsync();
                    connection.Dispose();
                }
            }
        }


        // ============================================
        // SERVIR IMÁGENES
        // ============================================

        [HttpGet("imagen/{filename}")]
        public IActionResult GetImagen(string filename)
        {
            // Buscar en todas las carpetas de categorías
            var possiblePaths = new[]
            {
                Path.Combine(_motorImagesPath, filename),
                Path.Combine(_cabinaImagesPath, filename),
                Path.Combine(_transmisionImagesPath, filename),
                Path.Combine(_frenosImagesPath, filename),
                Path.Combine(_suspensionImagesPath, filename),
                Path.Combine(_electricoImagesPath, filename),
                Path.Combine(_generalImagesPath, filename)
            };

            var path = possiblePaths.FirstOrDefault(p => System.IO.File.Exists(p));

            if (path == null)
                return NotFound(new { success = false, msg = "Imagen no encontrada" });

            try
            {
                var image = System.IO.File.OpenRead(path);
                string contentType = DetermineContentType(filename);

                Response.Headers.Add("Access-Control-Allow-Origin", "*");
                return File(image, contentType);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ============================================
        // IMPORTACIÓN EXCEL
        // ============================================

        [HttpPost("importar-excel")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportarExcel(IFormFile excelFile)
        {
            if (excelFile == null || excelFile.Length == 0)
                return BadRequest(new { success = false, msg = "No se proporcionó archivo" });

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { success = false, msg = "Solo archivos .xlsx" });

            var resultado = new List<object>();
            int exitosos = 0, fallidos = 0;

            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

                using var package = new ExcelPackage(excelFile.OpenReadStream());
                var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                if (worksheet?.Dimension == null)
                    return BadRequest(new { success = false, msg = "Excel vacío o inválido" });

                int rowCount = worksheet.Dimension.Rows;
                if (rowCount <= 1)
                    return BadRequest(new { success = false, msg = "Sin datos para importar" });

                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                for (int row = 2; row <= rowCount; row++)
                {
                    try
                    {
                        var codigo = worksheet.Cells[row, 1].Value?.ToString()?.Trim();
                        var descripcion = worksheet.Cells[row, 2].Value?.ToString()?.Trim();

                        if (string.IsNullOrEmpty(codigo) || string.IsNullOrEmpty(descripcion))
                        {
                            fallidos++;
                            resultado.Add(new { row, status = "error", msg = "Código o descripción vacíos" });
                            continue;
                        }

                        var cmd = new NpgsqlCommand(
                            @"INSERT INTO repuestos (codigo, descripcion, qty, fecha_registro, usuario_registro, activo)
                              VALUES (@codigo, @descripcion, 0, CURRENT_TIMESTAMP, 'import_excel', TRUE)
                              RETURNING id_repuesto", connection);

                        cmd.Parameters.AddWithValue("@codigo", codigo);
                        cmd.Parameters.AddWithValue("@descripcion", descripcion);

                        var id = await cmd.ExecuteScalarAsync();
                        exitosos++;
                        resultado.Add(new { row, status = "success", id_repuesto = id });
                    }
                    catch (Exception ex)
                    {
                        fallidos++;
                        resultado.Add(new { row, status = "error", msg = ex.Message });
                    }
                }

                return Ok(new
                {
                    success = true,
                    resumen = new { exitosos, fallidos, total = rowCount - 1 },
                    detalles = resultado
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }


        // ============================================
        // ENDPOINTS PARA IMÁGENES
        // ============================================

        /// <summary>
        /// Obtiene todas las imágenes activas de un repuesto específico
        /// </summary>
        [HttpGet("{idRepuesto}/imagenes")]
        public async Task<IActionResult> GetImagenesByRepuesto(int idRepuesto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT id_imagen, id_repuesto, nombre_archivo, nombre_original, 
                     url_imagen, tipo_imagen, descripcion, orden, es_principal, 
                     fecha_subida
              FROM imagenes
              WHERE id_repuesto = @idRepuesto AND activo = TRUE
              ORDER BY es_principal DESC, orden ASC, fecha_subida DESC", connection);

                command.Parameters.AddWithValue("@idRepuesto", idRepuesto);

                var imagenes = new List<Dictionary<string, object>>();
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    imagenes.Add(new Dictionary<string, object>
            {
                { "id_imagen", reader["id_imagen"] },
                { "id_repuesto", reader["id_repuesto"] },
                { "nombre_archivo", reader["nombre_archivo"] },
                { "nombre_original", reader["nombre_original"] },
                { "url_imagen", reader["url_imagen"] },
                { "tipo_imagen", reader["tipo_imagen"] },
                { "descripcion", reader["descripcion"] is DBNull ? null : reader["descripcion"] },
                { "orden", reader["orden"] },
                { "es_principal", reader["es_principal"] },
                { "fecha_subida", reader["fecha_subida"] },
                // URL completa para acceder directamente
                { "url_completa", $"/api/repuestos/imagen/archivo/{reader["nombre_archivo"]}" }
            });
                }

                return Ok(new
                {
                    success = true,
                    data = imagenes,
                    count = imagenes.Count,
                    repuesto_id = idRepuesto
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Obtiene la imagen principal de un repuesto
        /// </summary>
        [HttpGet("{idRepuesto}/imagen-principal")]
        public async Task<IActionResult> GetImagenPrincipal(int idRepuesto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Buscar imagen principal
                var command = new NpgsqlCommand(
                    @"SELECT id_imagen, nombre_archivo, url_imagen, es_principal
              FROM imagenes
              WHERE id_repuesto = @idRepuesto AND activo = TRUE AND es_principal = TRUE
              LIMIT 1", connection);

                command.Parameters.AddWithValue("@idRepuesto", idRepuesto);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        success = true,
                        data = new
                        {
                            id_imagen = reader["id_imagen"],
                            nombre_archivo = reader["nombre_archivo"],
                            url_imagen = reader["url_imagen"],
                            url_completa = $"/api/repuestos/imagen/archivo/{reader["nombre_archivo"]}"
                        }
                    });
                }

                // Si no hay principal, buscar la primera activa
                await reader.CloseAsync();
                command = new NpgsqlCommand(
                    @"SELECT id_imagen, nombre_archivo, url_imagen
              FROM imagenes
              WHERE id_repuesto = @idRepuesto AND activo = TRUE
              ORDER BY orden ASC, fecha_subida DESC
              LIMIT 1", connection);

                command.Parameters.AddWithValue("@idRepuesto", idRepuesto);
                using var reader2 = await command.ExecuteReaderAsync();

                if (await reader2.ReadAsync())
                {
                    return Ok(new
                    {
                        success = true,
                        data = new
                        {
                            id_imagen = reader2["id_imagen"],
                            nombre_archivo = reader2["nombre_archivo"],
                            url_imagen = reader2["url_imagen"],
                            url_completa = $"/api/repuestos/imagen/archivo/{reader2["nombre_archivo"]}"
                        }
                    });
                }

                return NotFound(new { success = false, msg = "No se encontraron imágenes para este repuesto" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Obtiene información de una imagen específica por su ID
        /// </summary>
        [HttpGet("imagen/info/{idImagen}")]
        public async Task<IActionResult> GetImagenInfo(int idImagen)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT i.*, r.codigo as repuesto_codigo, r.descripcion as repuesto_descripcion
              FROM imagenes i
              LEFT JOIN repuestos r ON i.id_repuesto = r.id_repuesto
              WHERE i.id_imagen = @idImagen AND i.activo = TRUE", connection);

                command.Parameters.AddWithValue("@idImagen", idImagen);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        success = true,
                        data = new
                        {
                            id_imagen = reader["id_imagen"],
                            id_repuesto = reader["id_repuesto"],
                            repuesto_codigo = reader["repuesto_codigo"],
                            repuesto_descripcion = reader["repuesto_descripcion"],
                            nombre_archivo = reader["nombre_archivo"],
                            nombre_original = reader["nombre_original"],
                            url_imagen = reader["url_imagen"],
                            url_completa = $"/api/repuestos/imagen/archivo/{reader["nombre_archivo"]}",
                            tipo_imagen = reader["tipo_imagen"],
                            descripcion = reader["descripcion"] is DBNull ? null : reader["descripcion"],
                            orden = reader["orden"],
                            es_principal = reader["es_principal"],
                            fecha_subida = reader["fecha_subida"]
                        }
                    });
                }

                return NotFound(new { success = false, msg = "Imagen no encontrada" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Sirve el archivo físico de la imagen (mejorado)
        /// </summary>
        [HttpGet("imagen/archivo/{filename}")]
        [ResponseCache(Duration = 86400)] // Cache por 24 horas
        public IActionResult GetImagenArchivo(string filename)
        {
            // Validar que no haya path traversal
            if (filename.Contains("..") || filename.Contains("/") || filename.Contains("\\"))
            {
                return BadRequest(new { success = false, msg = "Nombre de archivo inválido" });
            }

            // Buscar en todas las carpetas de categorías
            var possiblePaths = new[]
            {
        Path.Combine(_motorImagesPath, filename),
        Path.Combine(_cabinaImagesPath, filename),
        Path.Combine(_transmisionImagesPath, filename),
        Path.Combine(_frenosImagesPath, filename),
        Path.Combine(_suspensionImagesPath, filename),
        Path.Combine(_electricoImagesPath, filename),
        Path.Combine(_generalImagesPath, filename),
        // También buscar en la raíz por si acaso
        Path.Combine(_uploadPathBase, filename)
    };

            var path = possiblePaths.FirstOrDefault(p => System.IO.File.Exists(p));

            if (path == null)
            {
                // Retornar imagen placeholder si no existe
                return NotFound(new { success = false, msg = "Imagen no encontrada" });
            }

            try
            {
                var fileStream = System.IO.File.OpenRead(path);
                string contentType = DetermineContentType(filename);

                // Headers para permitir caché y CORS
                Response.Headers.Append("Cache-Control", "public, max-age=86400");
                Response.Headers.Append("Access-Control-Allow-Origin", "*");

                return File(fileStream, contentType, enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, msg = $"Error al leer imagen: {ex.Message}" });
            }
        }


        [HttpGet("con-inventario")]
        public async Task<IActionResult> GetRepuestosConInventario([FromQuery] string? oficinaId = null, [FromQuery] string? bodegaId = null)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"SELECT 
                r.id_repuesto,
                r.codigo,
                r.descripcion,
                r.qty as cantidad_sistema,
                r.id_marca,
                m.nombre as marca_nombre,
                r.modelo,
                r.linea,
                r.ubicacion_vehiculo as categoria,
                r.id_estado,
                e.nombre as estado_nombre,
                -- Imagen principal
                img.url_imagen as imagen_principal,
                img.nombre_archivo as imagen_nombre,
                -- Datos del inventario_repuestosvhcr
                ir.oficina_id,
                ir.oficina,
                ir.bodega_id,
                ir.bodega,
                ir.stock,
                ir.stock_disponible,
                ir.stock_reservado
            FROM repuestos r
            LEFT JOIN inventario_repuestosvhcr ir ON r.codigo = ir.articulo
            LEFT JOIN marcas m ON r.id_marca = m.id_marca
            LEFT JOIN estados e ON r.id_estado = e.id_estado
            -- Trae solo la imagen principal activa; si hay varias principales toma la de menor id
            LEFT JOIN LATERAL (
                SELECT url_imagen, nombre_archivo
                FROM imagenes
                WHERE id_repuesto = r.id_repuesto
                  AND es_principal = TRUE
                  AND activo = TRUE
                ORDER BY id_imagen ASC
                LIMIT 1
            ) img ON TRUE
            WHERE r.activo = TRUE";

                if (!string.IsNullOrEmpty(oficinaId))
                    sql += " AND ir.oficina_id = @oficinaId";
                if (!string.IsNullOrEmpty(bodegaId))
                    sql += " AND ir.bodega_id = @bodegaId";

                sql += " ORDER BY r.codigo";

                var command = new NpgsqlCommand(sql, connection);
                if (!string.IsNullOrEmpty(oficinaId))
                    command.Parameters.AddWithValue("@oficinaId", oficinaId);
                if (!string.IsNullOrEmpty(bodegaId))
                    command.Parameters.AddWithValue("@bodegaId", bodegaId);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, object>();

                    // Datos del repuesto
                    row["id_repuesto"] = reader["id_repuesto"];
                    row["codigo"] = reader["codigo"];
                    row["descripcion"] = reader["descripcion"];
                    row["cantidad_sistema"] = reader["cantidad_sistema"];
                    row["marca_nombre"] = reader["marca_nombre"] is DBNull ? null : reader["marca_nombre"];
                    row["modelo"] = reader["modelo"] is DBNull ? null : reader["modelo"];
                    row["linea"] = reader["linea"] is DBNull ? null : reader["linea"];
                    row["categoria"] = reader["categoria"] is DBNull ? null : reader["categoria"];
                    row["estado_nombre"] = reader["estado_nombre"] is DBNull ? null : reader["estado_nombre"];

                    // Imagen principal
                    row["imagen_principal"] = reader["imagen_principal"] is DBNull ? null : reader["imagen_principal"];
                    row["imagen_nombre"] = reader["imagen_nombre"] is DBNull ? null : reader["imagen_nombre"];

                    // Datos del inventario
                    row["oficina_id"] = reader["oficina_id"] is DBNull ? null : reader["oficina_id"];
                    row["oficina"] = reader["oficina"] is DBNull ? null : reader["oficina"];
                    row["bodega_id"] = reader["bodega_id"] is DBNull ? null : reader["bodega_id"];
                    row["bodega"] = reader["bodega"] is DBNull ? null : reader["bodega"];
                    row["stock"] = reader["stock"] is DBNull ? 0 : reader["stock"];
                    row["stock_disponible"] = reader["stock_disponible"] is DBNull ? 0 : reader["stock_disponible"];
                    row["stock_reservado"] = reader["stock_reservado"] is DBNull ? 0 : reader["stock_reservado"];

                    result.Add(row);
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }



        // ============================================
        // ENDPOINT PARA INVENTARIO_REPUESTOSVHCR
        // ============================================

        /// <summary>
        /// Obtiene todos los datos de la tabla inventario_repuestosvhcr
        /// Con filtros opcionales por oficina y bodega
        /// </summary>
        [HttpGet("inventario-vhcr")]
        public async Task<IActionResult> GetInventarioVhcr(
            [FromQuery] string? oficinaId = null,
            [FromQuery] string? bodegaId = null,
            [FromQuery] string? articulo = null,
            [FromQuery] string? clase = null,
            [FromQuery] string? grupo = null)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"SELECT 
                        id,
                        oficina_id,
                        oficina,
                        bodega_id,
                        bodega,
                        clase_id,
                        clase,
                        grupo_id,
                        grupo,
                        articulo,
                        nombre,
                        ubicacion,
                        linea_comp_id,
                        linea_competencia,
                        stock,
                        stock_reservado,
                        stock_disponible,
                        fob,
                        costo_unitario,
                        costo_total,
                        costo_promedio,
                        precio_sin_iva,
                        descuento_maximo,
                        primera_fecha_compra,
                        ultima_fecha_compra,
                        ultima_fecha_venta,
                        cantidad_vendida_ult_mes,
                        numero_transferencias,
                        fecha_creacion,
                        fecha_actualizacion
                    FROM public.inventario_repuestosvhcr
                    WHERE 1=1 and stock_disponible > 0";

                // Filtros opcionales
                if (!string.IsNullOrEmpty(oficinaId))
                    sql += " AND oficina_id = @oficinaId";

                if (!string.IsNullOrEmpty(bodegaId))
                    sql += " AND bodega_id = @bodegaId";

                if (!string.IsNullOrEmpty(articulo))
                    sql += " AND articulo ILIKE @articulo";

                if (!string.IsNullOrEmpty(clase))
                    sql += " AND clase ILIKE @clase";

                if (!string.IsNullOrEmpty(grupo))
                    sql += " AND grupo ILIKE @grupo";

                sql += " ORDER BY oficina, bodega, articulo";

                var command = new NpgsqlCommand(sql, connection);

                if (!string.IsNullOrEmpty(oficinaId))
                    command.Parameters.AddWithValue("@oficinaId", oficinaId);

                if (!string.IsNullOrEmpty(bodegaId))
                    command.Parameters.AddWithValue("@bodegaId", bodegaId);

                if (!string.IsNullOrEmpty(articulo))
                    command.Parameters.AddWithValue("@articulo", $"%{articulo}%");

                if (!string.IsNullOrEmpty(clase))
                    command.Parameters.AddWithValue("@clase", $"%{clase}%");

                if (!string.IsNullOrEmpty(grupo))
                    command.Parameters.AddWithValue("@grupo", $"%{grupo}%");

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var row = new Dictionary<string, object>
            {
                // Identificadores
                { "id", reader["id"] },
                
                // Oficina
                { "oficina_id", reader["oficina_id"] },
                { "oficina", reader["oficina"] },
                
                // Bodega
                { "bodega_id", reader["bodega_id"] },
                { "bodega", reader["bodega"] },
                
                // Clasificación
                { "clase_id", reader["clase_id"] },
                { "clase", reader["clase"] },
                { "grupo_id", reader["grupo_id"] },
                { "grupo", reader["grupo"] },
                
                // Artículo
                { "articulo", reader["articulo"] },
                { "nombre", reader["nombre"] },
                { "ubicacion", reader["ubicacion"] is DBNull ? null : reader["ubicacion"] },
                
                // Línea competencia
                { "linea_comp_id", reader["linea_comp_id"] is DBNull ? null : reader["linea_comp_id"] },
                { "linea_competencia", reader["linea_competencia"] is DBNull ? null : reader["linea_competencia"] },
                
                // Stock
                { "stock", reader["stock"] is DBNull ? 0 : reader["stock"] },
                { "stock_reservado", reader["stock_reservado"] is DBNull ? 0 : reader["stock_reservado"] },
                { "stock_disponible", reader["stock_disponible"] is DBNull ? 0 : reader["stock_disponible"] },
                
                // Costos y precios
                { "fob", reader["fob"] is DBNull ? 0 : reader["fob"] },
                { "costo_unitario", reader["costo_unitario"] is DBNull ? 0 : reader["costo_unitario"] },
                { "costo_total", reader["costo_total"] is DBNull ? 0 : reader["costo_total"] },
                { "costo_promedio", reader["costo_promedio"] is DBNull ? 0 : reader["costo_promedio"] },
                { "precio_sin_iva", reader["precio_sin_iva"] is DBNull ? 0 : reader["precio_sin_iva"] },
                { "descuento_maximo", reader["descuento_maximo"] is DBNull ? 0 : reader["descuento_maximo"] },
                
                // Fechas
                { "primera_fecha_compra", reader["primera_fecha_compra"] is DBNull ? null : reader["primera_fecha_compra"] },
                { "ultima_fecha_compra", reader["ultima_fecha_compra"] is DBNull ? null : reader["ultima_fecha_compra"] },
                { "ultima_fecha_venta", reader["ultima_fecha_venta"] is DBNull ? null : reader["ultima_fecha_venta"] },
                
                // Movimiento
                { "cantidad_vendida_ult_mes", reader["cantidad_vendida_ult_mes"] is DBNull ? 0 : reader["cantidad_vendida_ult_mes"] },
                { "numero_transferencias", reader["numero_transferencias"] is DBNull ? 0 : reader["numero_transferencias"] },
                
                // Auditoría
                { "fecha_creacion", reader["fecha_creacion"] },
                { "fecha_actualizacion", reader["fecha_actualizacion"] }
            };

                    result.Add(row);
                }

                return Ok(new
                {
                    success = true,
                    data = result,
                    count = result.Count,
                    filtros = new
                    {
                        oficinaId,
                        bodegaId,
                        articulo,
                        clase,
                        grupo
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    msg = $"Error al obtener inventario: {ex.Message}"
                });
            }
        }


        [HttpGet("{id}/imagenes")]
        public async Task<IActionResult> GetImagenesRepuesto(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var sql = @"
            SELECT id_imagen, id_repuesto, url, ruta_local, principal, orden
            FROM imagenes_repuestos
            WHERE id_repuesto = @id
            ORDER BY principal DESC, orden ASC";

                var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("@id", id);

                var imagenes = new List<Dictionary<string, object>>();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    imagenes.Add(new Dictionary<string, object>
                    {
                        ["id_imagen"] = reader["id_imagen"],
                        ["id_repuesto"] = reader["id_repuesto"],
                        ["url"] = reader["url"] is DBNull ? null : reader["url"],
                        ["principal"] = reader["principal"] is DBNull ? false : reader["principal"]
                    });
                }

                return Ok(new { success = true, data = imagenes });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene un artículo específico del inventario por su ID
        /// </summary>
        [HttpGet("inventario-vhcr/{id}")]
        public async Task<IActionResult> GetInventarioVhcrById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT 
                id, oficina_id, oficina, bodega_id, bodega,
                clase_id, clase, grupo_id, grupo, articulo, nombre, ubicacion,
                linea_comp_id, linea_competencia, stock, stock_reservado, stock_disponible,
                fob, costo_unitario, costo_total, costo_promedio, precio_sin_iva, descuento_maximo,
                primera_fecha_compra, ultima_fecha_compra, ultima_fecha_venta,
                cantidad_vendida_ult_mes, numero_transferencias,
                fecha_creacion, fecha_actualizacion
            FROM public.inventario_repuestosvhcr
            WHERE id = @id", connection);

                command.Parameters.AddWithValue("@id", id);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var result = new Dictionary<string, object>
            {
                { "id", reader["id"] },
                { "oficina_id", reader["oficina_id"] },
                { "oficina", reader["oficina"] },
                { "bodega_id", reader["bodega_id"] },
                { "bodega", reader["bodega"] },
                { "clase_id", reader["clase_id"] },
                { "clase", reader["clase"] },
                { "grupo_id", reader["grupo_id"] },
                { "grupo", reader["grupo"] },
                { "articulo", reader["articulo"] },
                { "nombre", reader["nombre"] },
                { "ubicacion", reader["ubicacion"] is DBNull ? null : reader["ubicacion"] },
                { "linea_comp_id", reader["linea_comp_id"] is DBNull ? null : reader["linea_comp_id"] },
                { "linea_competencia", reader["linea_competencia"] is DBNull ? null : reader["linea_competencia"] },
                { "stock", reader["stock"] is DBNull ? 0 : reader["stock"] },
                { "stock_reservado", reader["stock_reservado"] is DBNull ? 0 : reader["stock_reservado"] },
                { "stock_disponible", reader["stock_disponible"] is DBNull ? 0 : reader["stock_disponible"] },
                { "fob", reader["fob"] is DBNull ? 0 : reader["fob"] },
                { "costo_unitario", reader["costo_unitario"] is DBNull ? 0 : reader["costo_unitario"] },
                { "costo_total", reader["costo_total"] is DBNull ? 0 : reader["costo_total"] },
                { "costo_promedio", reader["costo_promedio"] is DBNull ? 0 : reader["costo_promedio"] },
                { "precio_sin_iva", reader["precio_sin_iva"] is DBNull ? 0 : reader["precio_sin_iva"] },
                { "descuento_maximo", reader["descuento_maximo"] is DBNull ? 0 : reader["descuento_maximo"] },
                { "primera_fecha_compra", reader["primera_fecha_compra"] is DBNull ? null : reader["primera_fecha_compra"] },
                { "ultima_fecha_compra", reader["ultima_fecha_compra"] is DBNull ? null : reader["ultima_fecha_compra"] },
                { "ultima_fecha_venta", reader["ultima_fecha_venta"] is DBNull ? null : reader["ultima_fecha_venta"] },
                { "cantidad_vendida_ult_mes", reader["cantidad_vendida_ult_mes"] is DBNull ? 0 : reader["cantidad_vendida_ult_mes"] },
                { "numero_transferencias", reader["numero_transferencias"] is DBNull ? 0 : reader["numero_transferencias"] },
                { "fecha_creacion", reader["fecha_creacion"] },
                { "fecha_actualizacion", reader["fecha_actualizacion"] }
            };

                    return Ok(new { success = true, data = result });
                }

                return NotFound(new { success = false, msg = $"Artículo con ID {id} no encontrado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        /// <summary>
        /// Obtiene artículos del inventario por código de artículo
        /// </summary>
        [HttpGet("inventario-vhcr/articulo/{codigoArticulo}")]
        public async Task<IActionResult> GetInventarioVhcrByArticulo(string codigoArticulo)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"SELECT 
                id, oficina_id, oficina, bodega_id, bodega,
                clase_id, clase, grupo_id, grupo, articulo, nombre, ubicacion,
                linea_comp_id, linea_competencia, stock, stock_reservado, stock_disponible,
                fob, costo_unitario, costo_total, costo_promedio, precio_sin_iva, descuento_maximo,
                primera_fecha_compra, ultima_fecha_compra, ultima_fecha_venta,
                cantidad_vendida_ult_mes, numero_transferencias,
                fecha_creacion, fecha_actualizacion
            FROM public.inventario_repuestosvhcr
            WHERE articulo = @articulo
            ORDER BY oficina, bodega", connection);

                command.Parameters.AddWithValue("@articulo", codigoArticulo);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
            {
                { "id", reader["id"] },
                { "oficina_id", reader["oficina_id"] },
                { "oficina", reader["oficina"] },
                { "bodega_id", reader["bodega_id"] },
                { "bodega", reader["bodega"] },
                { "clase", reader["clase"] },
                { "grupo", reader["grupo"] },
                { "articulo", reader["articulo"] },
                { "nombre", reader["nombre"] },
                { "stock", reader["stock"] is DBNull ? 0 : reader["stock"] },
                { "stock_disponible", reader["stock_disponible"] is DBNull ? 0 : reader["stock_disponible"] },
                { "costo_unitario", reader["costo_unitario"] is DBNull ? 0 : reader["costo_unitario"] },
                { "precio_sin_iva", reader["precio_sin_iva"] is DBNull ? 0 : reader["precio_sin_iva"] }
            });
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ============================================
        // POST - CREAR UBICACIÓN
        // ============================================

        [HttpPost("catalogos/ubicaciones")]
        public async Task<IActionResult> CreateUbicacion([FromBody] UbicacionCreateRequest request)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand(
                    @"INSERT INTO ubicaciones (
                codigo_ubicacion, nombre, descripcion, direccion,
                seccion, estante, nivel, capacidad_maxima, activo, fecha_creacion
            ) VALUES (
                @codigo_ubicacion, @nombre, @descripcion, @direccion,
                @seccion, @estante, @nivel, @capacidad_maxima, TRUE, CURRENT_TIMESTAMP
            ) RETURNING id_ubicacion", connection);

                command.Parameters.AddWithValue("@codigo_ubicacion", request.CodigoUbicacion);
                command.Parameters.AddWithValue("@nombre", request.Nombre);
                command.Parameters.AddWithValue("@descripcion", request.Descripcion ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@direccion", request.Direccion ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@seccion", request.Seccion ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@estante", request.Estante ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@nivel", request.Nivel ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@capacidad_maxima", request.CapacidadMaxima ?? (object)DBNull.Value);

                var id = await command.ExecuteScalarAsync();
                return Ok(new { success = true, id_ubicacion = id, msg = "Ubicación creada exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }



        // ============================================
        // MÉTODOS AUXILIARES
        // ============================================

        private Dictionary<string, object> BuildRepuestoDictionary(NpgsqlDataReader reader)
        {
            var row = new Dictionary<string, object>();

            // Campos básicos
            row["id_repuesto"] = reader["id_repuesto"];
            row["codigo"] = reader["codigo"];
            row["descripcion"] = reader["descripcion"];
            row["marca"] = reader["marca_nombre"] is DBNull ? null : reader["marca_nombre"];
            row["modelo"] = reader["modelo"] is DBNull ? null : reader["modelo"];
            row["linea"] = reader["linea"] is DBNull ? null : reader["linea"];
            row["ano"] = reader["año"] is DBNull ? null : reader["año"];
            row["qty"] = reader["qty"];
            row["estado"] = reader["nombre"] is DBNull ? null : reader["nombre"];
            row["color"] = reader["nombre"] is DBNull ? null : reader["nombre"];
            row["material"] = reader["nombre"] is DBNull ? null : reader["nombre"];
            row["ubicacion"] = reader["nombre"] is DBNull ? null : reader["nombre"];

            // Medidas principales
            row["diametro"] = reader["diametro"] is DBNull ? null : reader["diametro"];
            row["altura"] = reader["altura"] is DBNull ? null : reader["altura"];
            row["ancho"] = reader["ancho"] is DBNull ? null : reader["ancho"];
            row["longitud"] = reader["longitud"] is DBNull ? null : reader["longitud"];
            row["espesor"] = reader["espesor"] is DBNull ? null : reader["espesor"];
            row["peso"] = reader["peso"] is DBNull ? null : reader["peso"];

            // Imágenes
            row["imagenes"] = reader["imagenes"] is DBNull
                ? new List<string>()
                : ((string[])reader["imagenes"]).ToList();

            return row;
        }

        private void AddRepuestoParameters(NpgsqlCommand command, RepuestoCreateRequest request)
        {
            // Campos obligatorios (siempre deben tener valor)
            command.Parameters.AddWithValue("@codigo", request.Codigo);
            command.Parameters.AddWithValue("@descripcion", request.Descripcion);
            command.Parameters.AddWithValue("@qty", request.Qty);
            command.Parameters.AddWithValue("@ubicacion_vehiculo",
                request.UbicacionVehiculo ?? "general");
            command.Parameters.AddWithValue("@usuario_registro",
                request.UsuarioRegistro ?? "sistema");

            // Campos opcionales - Usar DBNull.Value cuando sean null
            command.Parameters.AddWithValue("@id_marca",
                (object)request.IdMarca ?? DBNull.Value);
            command.Parameters.AddWithValue("@modelo",
                (object)request.Modelo ?? DBNull.Value);
            command.Parameters.AddWithValue("@linea",
                (object)request.Linea ?? DBNull.Value);
            command.Parameters.AddWithValue("@año",
                (object)request.Año ?? DBNull.Value);
            command.Parameters.AddWithValue("@año_inicio",
                (object)request.AñoInicio ?? DBNull.Value);
            command.Parameters.AddWithValue("@año_fin",
                (object)request.AñoFin ?? DBNull.Value);
            command.Parameters.AddWithValue("@codigo_motor",
                (object)request.CodigoMotor ?? DBNull.Value);
            command.Parameters.AddWithValue("@numero_parte_oem",
                (object)request.NumeroParteOem ?? DBNull.Value);
            command.Parameters.AddWithValue("@numero_parte_fabricante",
                (object)request.NumeroParteFabricante ?? DBNull.Value);
            command.Parameters.AddWithValue("@id_ubicacion",
                (object)request.IdUbicacion ?? DBNull.Value);
            command.Parameters.AddWithValue("@ubicacion_detalle",
                (object)request.UbicacionDetalle ?? DBNull.Value);
            command.Parameters.AddWithValue("@id_estado",
                (object)request.IdEstado ?? DBNull.Value);
            command.Parameters.AddWithValue("@lado",
                (object)request.Lado ?? DBNull.Value);
            command.Parameters.AddWithValue("@posicion",
                (object)request.Posicion ?? DBNull.Value);

            // Medidas (usar 0 o DBNull según prefieras)
            command.Parameters.AddWithValue("@diametro",
                (object)request.Diametro ?? DBNull.Value);
            command.Parameters.AddWithValue("@altura",
                (object)request.Altura ?? DBNull.Value);
            command.Parameters.AddWithValue("@ancho",
                (object)request.Ancho ?? DBNull.Value);
            command.Parameters.AddWithValue("@longitud",
                (object)request.Longitud ?? DBNull.Value);
            command.Parameters.AddWithValue("@espesor",
                (object)request.Espesor ?? DBNull.Value);
            command.Parameters.AddWithValue("@profundidad",
                (object)request.Profundidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@radio_curvatura",
                (object)request.RadioCurvatura ?? DBNull.Value);
            command.Parameters.AddWithValue("@area",
                (object)request.Area ?? DBNull.Value);
            command.Parameters.AddWithValue("@volumen",
                (object)request.Volumen ?? DBNull.Value);
            command.Parameters.AddWithValue("@recorrido",
                (object)request.Recorrido ?? DBNull.Value);
            command.Parameters.AddWithValue("@paso",
                (object)request.Paso ?? DBNull.Value);
            command.Parameters.AddWithValue("@gap_holgura",
                (object)request.GapHolgura ?? DBNull.Value);
            command.Parameters.AddWithValue("@distancia_centros",
                (object)request.DistanciaCentros ?? DBNull.Value);

            // Peso y capacidad
            command.Parameters.AddWithValue("@peso",
                (object)request.Peso ?? DBNull.Value);
            command.Parameters.AddWithValue("@gramaje",
                (object)request.Gramaje ?? DBNull.Value);
            command.Parameters.AddWithValue("@indice_carga",
                (object)request.IndiceCarga ?? DBNull.Value);
            command.Parameters.AddWithValue("@capacidad",
                (object)request.Capacidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@capacidad_unidad",
                (object)request.CapacidadUnidad ?? DBNull.Value);

            // Mecánicas
            command.Parameters.AddWithValue("@dureza_shore_a",
                (object)request.DurezaShoreA ?? DBNull.Value);
            command.Parameters.AddWithValue("@flexibilidad",
                (object)request.Flexibilidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@resistencia_traccion",
                (object)request.ResistenciaTraccion ?? DBNull.Value);
            command.Parameters.AddWithValue("@torque",
                (object)request.Torque ?? DBNull.Value);
            command.Parameters.AddWithValue("@fuerza_traccion",
                (object)request.FuerzaTraccion ?? DBNull.Value);
            command.Parameters.AddWithValue("@potencia",
                (object)request.Potencia ?? DBNull.Value);
            command.Parameters.AddWithValue("@rpm",
                (object)request.Rpm ?? DBNull.Value);
            command.Parameters.AddWithValue("@presion",
                (object)request.Presion ?? DBNull.Value);

            // Eléctricas
            command.Parameters.AddWithValue("@voltaje",
                (object)request.Voltaje ?? DBNull.Value);
            command.Parameters.AddWithValue("@amperaje",
                (object)request.Amperaje ?? DBNull.Value);
            command.Parameters.AddWithValue("@resistencia_ohm",
                (object)request.ResistenciaOhm ?? DBNull.Value);
            command.Parameters.AddWithValue("@capacidad_ah",
                (object)request.CapacidadAh ?? DBNull.Value);
            command.Parameters.AddWithValue("@num_pines",
                (object)request.NumPines ?? DBNull.Value);
            command.Parameters.AddWithValue("@potencia_salida",
                (object)request.PotenciaSalida ?? DBNull.Value);

            // Material
            command.Parameters.AddWithValue("@tipo_material",
                (object)request.TipoMaterial ?? DBNull.Value);
            command.Parameters.AddWithValue("@id_tipo_material",
                (object)request.IdTipoMaterial ?? DBNull.Value);
            command.Parameters.AddWithValue("@composicion",
                (object)request.Composicion ?? DBNull.Value);
            command.Parameters.AddWithValue("@densidad",
                (object)request.Densidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@porosidad",
                (object)request.Porosidad ?? DBNull.Value);

            // Diseño
            command.Parameters.AddWithValue("@forma_perfil",
                (object)request.FormaPerfil ?? DBNull.Value);
            command.Parameters.AddWithValue("@tipo_rosca",
                (object)request.TipoRosca ?? DBNull.Value);
            command.Parameters.AddWithValue("@num_dientes",
                (object)request.NumDientes ?? DBNull.Value);
            command.Parameters.AddWithValue("@num_espiras",
                (object)request.NumEspiras ?? DBNull.Value);
            command.Parameters.AddWithValue("@num_eslabones",
                (object)request.NumEslabones ?? DBNull.Value);
            command.Parameters.AddWithValue("@tipo_conexion",
                (object)request.TipoConexion ?? DBNull.Value);
            command.Parameters.AddWithValue("@sistema_fijacion",
                (object)request.SistemaFijacion ?? DBNull.Value);

            // Rendimiento
            command.Parameters.AddWithValue("@eficiencia_filtro",
                (object)request.EficienciaFiltro ?? DBNull.Value);
            command.Parameters.AddWithValue("@indice_velocidad",
                (object)request.IndiceVelocidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@capacidad_filtro",
                (object)request.CapacidadFiltro ?? DBNull.Value);
            command.Parameters.AddWithValue("@area_vision",
                (object)request.AreaVision ?? DBNull.Value);
            command.Parameters.AddWithValue("@angulo_ajuste",
                (object)request.AnguloAjuste ?? DBNull.Value);
            command.Parameters.AddWithValue("@graduacion",
                (object)request.Graduacion ?? DBNull.Value);

            // Especificaciones
            command.Parameters.AddWithValue("@version_equipamiento",
                (object)request.VersionEquipamiento ?? DBNull.Value);
            command.Parameters.AddWithValue("@tipo_carroceria",
                (object)request.TipoCarroceria ?? DBNull.Value);
            command.Parameters.AddWithValue("@normativa_seguridad",
                (object)request.NormativaSeguridad ?? DBNull.Value);
            command.Parameters.AddWithValue("@especif_airbag",
                request.EspecifAirbag);
            command.Parameters.AddWithValue("@tipo_paleta",
                (object)request.TipoPaleta ?? DBNull.Value);
            command.Parameters.AddWithValue("@calefaccion_integrada",
                request.CalefaccionIntegrada);

            // Color
            command.Parameters.AddWithValue("@id_color",
                (object)request.IdColor ?? DBNull.Value);
            command.Parameters.AddWithValue("@color_descripcion",
                (object)request.ColorDescripcion ?? DBNull.Value);

            // Notas
            command.Parameters.AddWithValue("@notas",
                (object)request.Notas ?? DBNull.Value);
            command.Parameters.AddWithValue("@etiquetas",
                (object)request.Etiquetas ?? DBNull.Value);
        }


        private void AddRepuestoUpdateParameters(NpgsqlCommand command, RepuestoUpdateRequest2 request)
        {
            command.Parameters.AddWithValue("@codigo", request.Codigo);
            command.Parameters.AddWithValue("@descripcion", request.Descripcion);
            command.Parameters.AddWithValue("@id_marca", request.IdMarca ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@modelo", request.Modelo ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@linea", request.Linea ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@año", request.Año ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@qty", request.Qty);
            command.Parameters.AddWithValue("@id_ubicacion", request.IdUbicacion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@id_estado", request.IdEstado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@lado", request.Lado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@posicion", request.Posicion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ubicacion_vehiculo", request.UbicacionVehiculo ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@diametro", request.Diametro ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@altura", request.Altura ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ancho", request.Ancho ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@longitud", request.Longitud ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@espesor", request.Espesor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@peso", request.Peso ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@voltaje", request.Voltaje ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@tipo_material", request.TipoMaterial ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@id_color", request.IdColor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@notas", request.Notas ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@etiquetas", request.Etiquetas ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@usuario_actualizacion", request.UsuarioActualizacion ?? "sistema");
        }

        private string GetCategoryFolderName(string categoria)
        {
            return categoria?.ToLower() switch
            {
                "motor" => "Motor",
                "cabina" => "Cabina",
                "transmision" => "Transmision",
                "frenos" => "Frenos",
                "suspension" => "Suspension",
                "electrico" => "Electrico",
                _ => "General"
            };
        }

        private string DetermineContentType(string filename)
        {
            var ext = Path.GetExtension(filename).ToLowerInvariant();
            return ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }
    }

    // ============================================
    // CLASES DE REQUEST
    // ============================================


    public class UbicacionCreateRequest
    {
        public string CodigoUbicacion { get; set; }
        public string Nombre { get; set; }
        public string? Descripcion { get; set; }
        public string? Direccion { get; set; }
        public string? Seccion { get; set; }
        public string? Estante { get; set; }
        public string? Nivel { get; set; }
        public int? CapacidadMaxima { get; set; }
    }


    public class RepuestoCreateRequest
    {
        // Identificación - OBLIGATORIOS (sin ?)
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;

        // Marca y modelo - OPCIONALES
        public int? IdMarca { get; set; }
        public string? Modelo { get; set; }
        public string? Linea { get; set; }
        public int? Año { get; set; }
        public int? AñoInicio { get; set; }
        public int? AñoFin { get; set; }

        // Códigos - OPCIONALES
        public string? CodigoMotor { get; set; }
        public string? NumeroParteOem { get; set; }
        public string? NumeroParteFabricante { get; set; }

        // Cantidad
        public int Qty { get; set; } = 0;

        // Ubicación
        public int? IdUbicacion { get; set; }
        public string? UbicacionDetalle { get; set; }

        // Estado
        public int? IdEstado { get; set; }

        // Posición - OPCIONALES
        public string? Lado { get; set; }
        public string? Posicion { get; set; }
        public string? UbicacionVehiculo { get; set; }

        // Medidas (ya son opcionales con ?)
        public decimal? Diametro { get; set; }
        public decimal? Altura { get; set; }
        public decimal? Ancho { get; set; }
        public decimal? Longitud { get; set; }
        public decimal? Espesor { get; set; }
        public decimal? Profundidad { get; set; }
        public decimal? RadioCurvatura { get; set; }
        public decimal? Area { get; set; }
        public decimal? Volumen { get; set; }
        public decimal? Recorrido { get; set; }
        public decimal? Paso { get; set; }
        public decimal? GapHolgura { get; set; }
        public decimal? DistanciaCentros { get; set; }

        // Peso
        public decimal? Peso { get; set; }
        public decimal? Gramaje { get; set; }
        public int? IndiceCarga { get; set; }
        public decimal? Capacidad { get; set; }
        public string? CapacidadUnidad { get; set; }

        // Mecánicas
        public int? DurezaShoreA { get; set; }
        public string? Flexibilidad { get; set; }
        public decimal? ResistenciaTraccion { get; set; }
        public decimal? Torque { get; set; }
        public decimal? FuerzaTraccion { get; set; }
        public decimal? Potencia { get; set; }
        public int? Rpm { get; set; }
        public decimal? Presion { get; set; }

        // Eléctricas (ya son opcionales con ?)
        public decimal? Voltaje { get; set; }
        public decimal? Amperaje { get; set; }
        public decimal? ResistenciaOhm { get; set; }
        public decimal? CapacidadAh { get; set; }
        public int? NumPines { get; set; }
        public decimal? PotenciaSalida { get; set; }

        // Material - OPCIONALES
        public string? TipoMaterial { get; set; }
        public int? IdTipoMaterial { get; set; }
        public string? Composicion { get; set; }
        public decimal? Densidad { get; set; }
        public decimal? Porosidad { get; set; }

        // Diseño - OPCIONALES
        public string? FormaPerfil { get; set; }
        public string? TipoRosca { get; set; }
        public int? NumDientes { get; set; }
        public int? NumEspiras { get; set; }
        public int? NumEslabones { get; set; }
        public string? TipoConexion { get; set; }
        public string? SistemaFijacion { get; set; }

        // Rendimiento
        public int? EficienciaFiltro { get; set; }
        public string? IndiceVelocidad { get; set; }
        public string? CapacidadFiltro { get; set; }
        public decimal? AreaVision { get; set; }
        public decimal? AnguloAjuste { get; set; }
        public string? Graduacion { get; set; }

        // Especificaciones - OPCIONALES
        public string? VersionEquipamiento { get; set; }
        public string? TipoCarroceria { get; set; }
        public string? NormativaSeguridad { get; set; }
        public bool EspecifAirbag { get; set; } = false;
        public string? TipoPaleta { get; set; }
        public bool CalefaccionIntegrada { get; set; } = false;

        // Color
        public int? IdColor { get; set; }
        public string? ColorDescripcion { get; set; }

        // Notas - OPCIONALES
        public string? Notas { get; set; }
        public string? Etiquetas { get; set; }

        public string? UsuarioRegistro { get; set; }
    }

    public class RepuestoUpdateRequest2
    {
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public int? IdMarca { get; set; }
        public string Modelo { get; set; }
        public string Linea { get; set; }
        public int? Año { get; set; }
        public int Qty { get; set; }
        public int? IdUbicacion { get; set; }
        public int? IdEstado { get; set; }
        public string Lado { get; set; }
        public string Posicion { get; set; }
        public string UbicacionVehiculo { get; set; }
        public decimal? Diametro { get; set; }
        public decimal? Altura { get; set; }
        public decimal? Ancho { get; set; }
        public decimal? Longitud { get; set; }
        public decimal? Espesor { get; set; }
        public decimal? Peso { get; set; }
        public decimal? Voltaje { get; set; }
        public string TipoMaterial { get; set; }
        public int? IdColor { get; set; }
        public string Notas { get; set; }
        public string Etiquetas { get; set; }
        public string UsuarioActualizacion { get; set; }
    }

    public class EstadoUpdateRequest2
    {
        public int IdEstado { get; set; }
        public string Usuario { get; set; }
    }

    public class CantidadUpdateRequest
    {
        public int Cantidad { get; set; }
        public string Usuario { get; set; }
    }

    public class OrdenUpdateRequest
    {
        public int Orden { get; set; }
    }

    public class MarcaRequest
    {
        public string Nombre { get; set; }
        public string PaisOrigen { get; set; }
        public string Descripcion { get; set; }
    }

    public class ModeloCreateRequest
    {
        public int IdMarca { get; set; }
        public string NombreModelo { get; set; }
        public string? TipoCarroceria { get; set; }
        public int? AñoInicio { get; set; }
        public int? AñoFin { get; set; }
        public string? Descripcion { get; set; }
    }
}