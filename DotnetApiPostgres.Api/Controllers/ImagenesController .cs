using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;
using System;
using System.Linq;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImagenesController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";

        // ✅ Ruta física fija en el servidor IIS (como LiquidacionBlController)
        private readonly string _uploadPath = @"C:\inetpub\wwwroot\bodega\api\pedidosvhcr\imagenes";
        private readonly string _uploadPathPdiImages = @"C:\inetpub\wwwroot\bodega\api\pedidosvhcr\imagenespdi";

        // ============================================================
        // MÉTODO PRIVADO PARA GUARDAR IMAGEN - reutilizable
        // ============================================================
        private async Task<(string fileName, string rutaBD)> GuardarImagenAsync(IFormFile image, string uploadPath)
        {
            if (!Directory.Exists(uploadPath))
                Directory.CreateDirectory(uploadPath);

            string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(image.FileName);
            string filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await image.CopyToAsync(stream);

            return (fileName, fileName); // rutaBD = solo el nombre
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private string DetermineContentType(string filename)
        {
            if (filename.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                filename.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) return "image/jpeg";
            if (filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return "image/png";
            if (filename.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return "image/gif";
            if (filename.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)) return "image/webp";
            if (filename.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)) return "image/bmp";
            return "application/octet-stream";
        }

        // URL helper para imágenes (como BuildImageUrl en LiquidacionBlController)
        private string BuildImageUrl(string nombreImagen) =>
            $"{Request.Scheme}://{Request.Host}/api/Imagenes/file/{nombreImagen}";

        // ============================================================
        // GET ALL
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetAllImages()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT * FROM imagenes ORDER BY id_imagen", connection);
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var fileName = reader["nombre_archivo"].ToString();
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_imagen", reader["id_imagen"] },
                        { "id_pedido", reader["id_pedido"] },
                        { "nombre_archivo", reader["nombre_archivo"] },
                        { "ruta_archivo", reader["ruta_archivo"] },
                        { "tipo_archivo", reader["tipo_archivo"] },
                        { "tamaño_kb", reader["tamaño_kb"] },
                        { "fecha_carga", reader["fecha_carga"] },
                        // ✅ URL completa para acceder a la imagen
                        { "url", BuildImageUrl(fileName) }
                    });
                }
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // GET BY ID
        // ============================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetImageById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT * FROM imagenes WHERE id_imagen = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var fileName = reader["nombre_archivo"].ToString();
                    return Ok(new Dictionary<string, object>
                    {
                        { "id_imagen", reader["id_imagen"] },
                        { "id_pedido", reader["id_pedido"] },
                        { "nombre_archivo", reader["nombre_archivo"] },
                        { "ruta_archivo", reader["ruta_archivo"] },
                        { "tipo_archivo", reader["tipo_archivo"] },
                        { "tamaño_kb", reader["tamaño_kb"] },
                        { "fecha_carga", reader["fecha_carga"] },
                        // ✅ URL completa
                        { "url", BuildImageUrl(fileName) }
                    });
                }
                return NotFound($"Imagen con ID {id} no encontrada");
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // GET BY PEDIDO ID
        // ============================================================
        [HttpGet("pedido/{pedidoId}")]
        public async Task<IActionResult> GetImagesByPedidoId(int pedidoId)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT * FROM imagenes WHERE id_pedido = @pedidoId ORDER BY id_imagen", connection);
                command.Parameters.AddWithValue("@pedidoId", pedidoId);
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var fileName = reader["nombre_archivo"].ToString();
                    result.Add(new Dictionary<string, object>
                    {
                        { "id_imagen", reader["id_imagen"] },
                        { "id_pedido", reader["id_pedido"] },
                        { "nombre_archivo", reader["nombre_archivo"] },
                        { "ruta_archivo", reader["ruta_archivo"] },
                        { "tipo_archivo", reader["tipo_archivo"] },
                        { "tamaño_kb", reader["tamaño_kb"] },
                        { "fecha_carga", reader["fecha_carga"] },
                        // ✅ URL completa
                        { "url", BuildImageUrl(fileName) }
                    });
                }
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // GET IMAGEN FILE (Endpoint para servir archivos físicos)
        // ============================================================
        [HttpGet("file/{nombreArchivo}")]
        public IActionResult GetImagenFile(string nombreArchivo)
        {
            // ✅ Sanitización de seguridad (como LiquidacionBlController)
            var nombreSanitizado = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombreSanitizado))
                return BadRequest("Nombre de archivo inválido.");

            var path = Path.Combine(_uploadPath, nombreSanitizado);

            if (!System.IO.File.Exists(path))
                return NotFound($"Archivo no encontrado: {nombreSanitizado}");

            // ✅ Headers para evitar warnings y caching (como LiquidacionBlController)
            Response.Headers["ngrok-skip-browser-warning"] = "true";
            Response.Headers["Cache-Control"] = "public, max-age=3600";

            return File(System.IO.File.OpenRead(path), DetermineContentType(nombreSanitizado));
        }

        // ============================================================
        // GET IMAGEN PDI FILE
        // ============================================================
        [HttpGet("filepdi/{nombreArchivo}")]
        public IActionResult GetImagenPdiFile(string nombreArchivo)
        {
            var nombreSanitizado = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombreSanitizado))
                return BadRequest("Nombre de archivo inválido.");

            var path = Path.Combine(_uploadPathPdiImages, nombreSanitizado);

            if (!System.IO.File.Exists(path))
                return NotFound($"Archivo no encontrado: {nombreSanitizado}");

            Response.Headers["ngrok-skip-browser-warning"] = "true";
            Response.Headers["Cache-Control"] = "public, max-age=3600";

            return File(System.IO.File.OpenRead(path), DetermineContentType(nombreSanitizado));
        }

        // ============================================================
        // POST UPLOAD (con transacciones como LiquidacionBlController)
        // ============================================================
        [HttpPost("upload")]
        public async Task<IActionResult> UploadImage([FromForm] IFormFile file, [FromForm] int pedidoId)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No se ha proporcionado un archivo");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                // ✅ Usar método reutilizable GuardarImagenAsync
                var (fileName, rutaBD) = await GuardarImagenAsync(file, _uploadPath);

                var sql = @"INSERT INTO imagenes (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                           VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP) 
                           RETURNING id_imagen";

                var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("@id_pedido", pedidoId);
                command.Parameters.AddWithValue("@nombre_archivo", fileName);
                command.Parameters.AddWithValue("@ruta_archivo", rutaBD);
                command.Parameters.AddWithValue("@tipo_archivo", file.ContentType);
                command.Parameters.AddWithValue("@tamaño_kb", file.Length / 1024);

                var imageId = await command.ExecuteScalarAsync();

                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetImageById), new { id = imageId }, new
                {
                    id_imagen = imageId,
                    id_pedido = pedidoId,
                    nombre_archivo = fileName,
                    ruta_archivo = rutaBD,
                    tipo_archivo = file.ContentType,
                    tamaño_kb = file.Length / 1024,
                    fecha_carga = DateTime.Now,
                    // ✅ URL completa para acceso directo
                    url = BuildImageUrl(fileName)
                });
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                return BadRequest($"Error al subir imagen: {ex.Message}");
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

        // ============================================================
        // POST UPLOAD PDI (mejorado con transacciones)
        // ============================================================
        [HttpPost("uploadpdi")]
        public async Task<IActionResult> UploadSinglePdiImage([FromForm] IFormFile file, [FromForm] int pedidoId)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No se ha proporcionado un archivo");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                // ✅ Usar método reutilizable
                var (fileName, rutaBD) = await GuardarImagenAsync(file, _uploadPathPdiImages);

                var sql = @"INSERT INTO imagenespdi (id_pedido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga)
                            VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP)
                            RETURNING id_imagen;";

                using var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("id_pedido", pedidoId);
                command.Parameters.AddWithValue("nombre_archivo", fileName);
                command.Parameters.AddWithValue("ruta_archivo", rutaBD);
                command.Parameters.AddWithValue("tipo_archivo", file.ContentType);
                command.Parameters.AddWithValue("tamaño_kb", file.Length / 1024);

                var imageId = await command.ExecuteScalarAsync();

                if (imageId == null)
                {
                    await transaction.RollbackAsync();
                    return StatusCode(500, "Error al obtener el ID de la imagen después de la inserción.");
                }

                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetImageById), new { id = (int)imageId }, new
                {
                    id_imagen = (int)imageId,
                    id_pedido = pedidoId,
                    nombre_archivo = fileName,
                    ruta_archivo = rutaBD,
                    tipo_archivo = file.ContentType,
                    tamaño_kb = file.Length / 1024,
                    fecha_carga = DateTime.UtcNow,
                    // ✅ URL completa
                    url = $"{Request.Scheme}://{Request.Host}/api/Imagenes/filepdi/{fileName}"
                });
            }
            catch (NpgsqlException dbEx)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                return StatusCode(500, $"Error de base de datos al subir imagen: {dbEx.Message}");
            }
            catch (IOException ioEx)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                return StatusCode(500, $"Error de E/S al guardar el archivo: {ioEx.Message}");
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                return StatusCode(500, $"Error interno del servidor al subir la imagen: {ex.Message}");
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

        // ============================================================
        // POST UPLOAD SUGERIDO (mejorado con transacciones)
        // ============================================================
        [HttpPost("uploadsugerido")]
        public async Task<IActionResult> UploadImageSuge([FromForm] IFormFile file, [FromForm] int pedidoId)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No se ha proporcionado un archivo");

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                var (fileName, rutaBD) = await GuardarImagenAsync(file, _uploadPath);

                var sql = @"INSERT INTO imagensuge (id_sugerido, nombre_archivo, ruta_archivo, tipo_archivo, tamaño_kb, fecha_carga) 
                    VALUES (@id_pedido, @nombre_archivo, @ruta_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP) 
                    RETURNING id_imagen";

                var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("@id_pedido", pedidoId);
                command.Parameters.AddWithValue("@nombre_archivo", fileName);
                command.Parameters.AddWithValue("@ruta_archivo", rutaBD);
                command.Parameters.AddWithValue("@tipo_archivo", file.ContentType);
                command.Parameters.AddWithValue("@tamaño_kb", file.Length / 1024);

                var imageId = await command.ExecuteScalarAsync();

                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetImageById), new { id = imageId }, new
                {
                    id_imagen = imageId,
                    id_pedido = pedidoId,
                    nombre_archivo = fileName,
                    ruta_archivo = rutaBD,
                    tipo_archivo = file.ContentType,
                    tamaño_kb = file.Length / 1024,
                    fecha_carga = DateTime.Now,
                    url = BuildImageUrl(fileName)
                });
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                return BadRequest($"Error al subir imagen: {ex.Message}");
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

        // ============================================================
        // DELETE (mejorado con transacciones y manejo de archivos)
        // ============================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteImage(int id)
        {
            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                // Primero obtener el nombre del archivo
                var getCommand = new NpgsqlCommand("SELECT nombre_archivo FROM imagenes WHERE id_imagen = @id", connection, transaction);
                getCommand.Parameters.AddWithValue("@id", id);
                var fileName = await getCommand.ExecuteScalarAsync() as string;

                if (string.IsNullOrEmpty(fileName))
                {
                    await transaction.RollbackAsync();
                    return NotFound($"Imagen con ID {id} no encontrada");
                }

                // Eliminar de la base de datos
                var command = new NpgsqlCommand("DELETE FROM imagenes WHERE id_imagen = @id", connection, transaction);
                command.Parameters.AddWithValue("@id", id);
                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Eliminar archivo físico si existe
                    var filePath = Path.Combine(_uploadPath, fileName);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }

                    await transaction.CommitAsync();
                    return Ok(new { message = $"Imagen con ID {id} eliminada exitosamente" });
                }
                else
                {
                    await transaction.RollbackAsync();
                    return NotFound($"Imagen con ID {id} no encontrada");
                }
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                return BadRequest($"Error al eliminar imagen: {ex.Message}");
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

        // ============================================================
        // GET LISTAR IMÁGENES DISPONIBLES (nuevo endpoint útil)
        // ============================================================
        [HttpGet("lista-archivos")]
        public IActionResult ListarImagenesDisponibles()
        {
            try
            {
                if (!Directory.Exists(_uploadPath))
                    return NotFound($"Directorio no encontrado: {_uploadPath}");

                var archivos = Directory.GetFiles(_uploadPath)
                    .Select(f => new
                    {
                        NombreArchivo = Path.GetFileName(f),
                        Tamaño = new FileInfo(f).Length,
                        Extension = Path.GetExtension(f),
                        FechaModificacion = System.IO.File.GetLastWriteTime(f),
                        Url = BuildImageUrl(Path.GetFileName(f))
                    }).ToList();

                return Ok(new
                {
                    DirectorioBase = _uploadPath,
                    TotalArchivos = archivos.Count,
                    Archivos = archivos
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al listar archivos: {ex.Message}");
            }
        }
    }
}