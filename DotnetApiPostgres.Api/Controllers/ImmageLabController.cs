using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;
using System;
using Microsoft.AspNetCore.Cors;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImmageLabController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";

        // ✅ Ruta física fija en el servidor IIS (como LiquidacionBlController)
        private readonly string _uploadPath = @"C:\inetpub\wwwroot\bodega\api\laboratorio\Images";

        // ============================================================
        // MÉTODO PRIVADO PARA GUARDAR IMAGEN - reutilizable
        // ============================================================
        private async Task<(string fileName, string rutaBD)> GuardarImagenAsync(IFormFile image, string uploadPath = null)
        {
            var path = uploadPath ?? _uploadPath;

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(image.FileName);
            string filePath = Path.Combine(path, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await image.CopyToAsync(stream);

            return (fileName, fileName); // rutaBD = solo el nombre
        }

        // ============================================================
        // MÉTODO PRIVADO PARA GUARDAR BYTES (para Base64)
        // ============================================================
        private async Task<(string fileName, string rutaBD)> GuardarImagenBytesAsync(byte[] imageBytes, string extension, string uploadPath = null)
        {
            var path = uploadPath ?? _uploadPath;

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            string fileName = Guid.NewGuid().ToString() + extension;
            string filePath = Path.Combine(path, fileName);

            await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);

            return (fileName, fileName);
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
            $"{Request.Scheme}://{Request.Host}/api/ImmageLab/file/{nombreImagen}";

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

                var command = new NpgsqlCommand("SELECT id, nombre, ruta, idrepuesto, ruta1 FROM imgrepuestos ORDER BY id", connection);
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var fileName = reader["ruta1"]?.ToString() ?? reader["nombre"]?.ToString();
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "nombre", reader["nombre"] },
                        { "ruta", reader["ruta"] },
                        { "idrepuesto", reader["idrepuesto"] },
                        { "ruta1", reader["ruta1"] },
                        // ✅ URL completa para acceso directo
                        { "url", !string.IsNullOrEmpty(fileName) ? BuildImageUrl(fileName) : null }
                    });
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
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

                var command = new NpgsqlCommand("SELECT id, nombre, ruta, idrepuesto, ruta1 FROM imgrepuestos WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var fileName = reader["ruta1"]?.ToString() ?? reader["nombre"]?.ToString();
                    return Ok(new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "nombre", reader["nombre"] },
                        { "ruta", reader["ruta"] },
                        { "idrepuesto", reader["idrepuesto"] },
                        { "ruta1", reader["ruta1"] },
                        // ✅ URL completa
                        { "url", !string.IsNullOrEmpty(fileName) ? BuildImageUrl(fileName) : null }
                    });
                }
                else
                {
                    return NotFound($"Imagen con ID {id} no encontrada");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================================
        // GET BY REPUESTO ID
        // ============================================================
        [HttpGet("repuesto/{repuestoId}")]
        public async Task<IActionResult> GetImagesByRepuestoId(int repuestoId)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand("SELECT id, nombre, ruta, idrepuesto, ruta1 FROM imgrepuestos WHERE idrepuesto = @repuestoId ORDER BY id", connection);
                command.Parameters.AddWithValue("@repuestoId", repuestoId);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var fileName = reader["ruta1"]?.ToString() ?? reader["nombre"]?.ToString();
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] },
                        { "nombre", reader["nombre"] },
                        { "ruta", reader["ruta"] },
                        { "idrepuesto", reader["idrepuesto"] },
                        { "ruta1", reader["ruta1"] },
                        // ✅ URL completa
                        { "url", !string.IsNullOrEmpty(fileName) ? BuildImageUrl(fileName) : null }
                    });
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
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
        // POST UPLOAD (mejorado con transacciones)
        // ============================================================
        [HttpPost("upload")]
        public async Task<IActionResult> UploadImage(IFormFile file, [FromForm] int idrepuesto)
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
                var (fileName, rutaBD) = await GuardarImagenAsync(file);

                var sql = @"INSERT INTO imgrepuestos(nombre, ruta, imagen, idrepuesto, ruta1) 
                           VALUES (@nombre_archivo, @ruta_archivo, @imagen_data, @id_repuesto, @ruta1) 
                           RETURNING id";

                var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("@id_repuesto", idrepuesto);
                command.Parameters.AddWithValue("@nombre_archivo", file.FileName);
                command.Parameters.AddWithValue("@ruta_archivo", fileName); // Solo nombre para consistencia
                command.Parameters.AddWithValue("@imagen_data", new byte[0]); // Mantener compatibilidad
                command.Parameters.AddWithValue("@ruta1", rutaBD);

                var imageId = await command.ExecuteScalarAsync();

                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetImageById), new { id = imageId }, new
                {
                    id_imagen = imageId,
                    id_repuesto = idrepuesto,
                    nombre_archivo = file.FileName,
                    ruta_archivo = fileName,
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
                Console.WriteLine($"Error detallado: {ex}");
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
        // POST UPLOAD BASE64 (mejorado con transacciones)
        // ============================================================
        [HttpPost("upload-base64")]
        public async Task<IActionResult> UploadImageBase64([FromBody] Base64ImageUploadModel model)
        {
            if (string.IsNullOrEmpty(model.Base64Image) || model.IdRepuesto <= 0)
                return BadRequest("No se ha proporcionado una imagen válida o el ID de repuesto es inválido");

            // Extraer la parte de datos del base64 (remover prefijo si existe)
            string base64Data = model.Base64Image;
            if (base64Data.Contains(","))
            {
                base64Data = base64Data.Split(',')[1];
            }

            // Decodificar el base64 a bytes
            byte[] imageBytes;
            try
            {
                imageBytes = Convert.FromBase64String(base64Data);
            }
            catch (FormatException)
            {
                return BadRequest("El formato de la imagen Base64 es inválido");
            }

            // Determinar el tipo de archivo basado en el contenido
            string fileExtension = DetermineFileExtension(model.ContentType, base64Data);

            NpgsqlConnection connection = null;
            NpgsqlTransaction transaction = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                transaction = await connection.BeginTransactionAsync();

                // ✅ Usar método reutilizable GuardarImagenBytesAsync
                var (fileName, rutaBD) = await GuardarImagenBytesAsync(imageBytes, fileExtension);

                var sql = @"INSERT INTO imgrepuestos(nombre, ruta, imagen, idrepuesto, ruta1) 
                           VALUES (@nombre_archivo, @ruta_archivo, @imagen_data, @id_repuesto, @ruta1) 
                           RETURNING id";

                var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("@id_repuesto", model.IdRepuesto);
                command.Parameters.AddWithValue("@nombre_archivo", model.FileName ?? fileName);
                command.Parameters.AddWithValue("@ruta_archivo", fileName);
                command.Parameters.AddWithValue("@imagen_data", new byte[0]);
                command.Parameters.AddWithValue("@ruta1", rutaBD);

                var imageId = await command.ExecuteScalarAsync();

                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetImageById), new { id = imageId }, new
                {
                    id_imagen = imageId,
                    id_repuesto = model.IdRepuesto,
                    nombre_archivo = model.FileName ?? fileName,
                    ruta_archivo = fileName,
                    tipo_archivo = model.ContentType ?? "image/jpeg",
                    tamaño_kb = imageBytes.Length / 1024,
                    fecha_carga = DateTime.Now,
                    // ✅ URL completa
                    url = BuildImageUrl(fileName)
                });
            }
            catch (Exception ex)
            {
                if (transaction != null)
                    await transaction.RollbackAsync();
                Console.WriteLine($"Error detallado: {ex}");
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

        // Método auxiliar para determinar la extensión del archivo
        private string DetermineFileExtension(string contentType, string base64Data)
        {
            if (!string.IsNullOrEmpty(contentType))
            {
                switch (contentType.ToLower())
                {
                    case "image/jpeg":
                    case "image/jpg":
                        return ".jpg";
                    case "image/png":
                        return ".png";
                    case "image/gif":
                        return ".gif";
                    case "image/bmp":
                        return ".bmp";
                    case "image/webp":
                        return ".webp";
                    default:
                        return ".jpg";
                }
            }

            if (base64Data.StartsWith("iVBORw0KGgo"))
                return ".png";
            if (base64Data.StartsWith("/9j/"))
                return ".jpg";
            if (base64Data.StartsWith("R0lGOD"))
                return ".gif";
            if (base64Data.StartsWith("Qk"))
                return ".bmp";

            return ".jpg";
        }

        // ============================================================
        // DELETE (mejorado con transacciones)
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

                // First get file path from ruta1 (nombre del archivo)
                var getCommand = new NpgsqlCommand("SELECT ruta1, nombre FROM imgrepuestos WHERE id = @id", connection, transaction);
                getCommand.Parameters.AddWithValue("@id", id);

                string fileName = null;
                string originalName = null;

                using (var reader = await getCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        fileName = reader["ruta1"] as string;
                        originalName = reader["nombre"] as string;
                    }
                }

                if (string.IsNullOrEmpty(fileName))
                {
                    await transaction.RollbackAsync();
                    return NotFound($"Imagen con ID {id} no encontrada");
                }

                // Delete from database
                var command = new NpgsqlCommand("DELETE FROM imgrepuestos WHERE id = @id", connection, transaction);
                command.Parameters.AddWithValue("@id", id);

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Delete file from disk if exists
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
        // GET DOWNLOAD (mejorado - ahora sirve desde archivo físico)
        // ============================================================
        [HttpGet("download/{id}")]
        public async Task<IActionResult> DownloadImage(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var command = new NpgsqlCommand("SELECT nombre, ruta1 FROM imgrepuestos WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    string fileName = reader["nombre"].ToString();
                    string ruta1 = reader["ruta1"]?.ToString();

                    // Primero intentar leer desde archivo físico (mejor rendimiento)
                    if (!string.IsNullOrEmpty(ruta1))
                    {
                        var filePath = Path.Combine(_uploadPath, ruta1);
                        if (System.IO.File.Exists(filePath))
                        {
                            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                            return File(fileBytes, DetermineContentType(fileName), fileName);
                        }
                    }

                    // Fallback: leer desde columna imagen (bytea) si existe
                    // Nota: Esto requiere modificar la query para incluir la columna imagen
                    return NotFound("Archivo físico no encontrado. Implementar fallback a base de datos si es necesario.");
                }
                else
                {
                    return NotFound($"Imagen con ID {id} no encontrada");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al descargar imagen: {ex.Message}");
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

    public class ImageUploadDto
    {
        public IFormFile File { get; set; }
        public int IdRepuesto { get; set; }
    }

    // Clase modelo para recibir la imagen en base64
    public class Base64ImageUploadModel
    {
        [Required]
        public string Base64Image { get; set; }

        [Required]
        public int IdRepuesto { get; set; }

        public string FileName { get; set; }

        public string ContentType { get; set; }
    }
}