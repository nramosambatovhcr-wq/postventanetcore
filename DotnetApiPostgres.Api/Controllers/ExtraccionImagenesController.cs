using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExtraccionImagenesController : ControllerBase
    {
        private readonly string _connectionString =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";

        private readonly IWebHostEnvironment _env;

        // Tipos y momentos válidos (deben coincidir con los CHECK de la tabla)
        private static readonly string[] TiposValidos = { "BOD", "REPUESTO" };
        private static readonly string[] MomentosValidos = { "RECEPCION", "ESTADO", "ENTREGA" };

        // Extensiones de imagen permitidas
        private static readonly string[] ExtensionesValidas = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        // Tamaño máximo por archivo: 10 MB
        private const long TamanoMaximoBytes = 10 * 1024 * 1024;

        public ExtraccionImagenesController(IWebHostEnvironment env)
        {
            _env = env;
        }

        // =================================================================
        // POST: api/ExtraccionImagenes/upload
        // Sube una o varias imágenes para un registro y momento dado.
        // form-data: tipoExtraccion, extraccionId, momento, archivos[], subidoPor
        // =================================================================
        [HttpPost("upload")]
        [RequestSizeLimit(60 * 1024 * 1024)] // 60 MB total por request (varios archivos)
        public async Task<IActionResult> Upload(
            [FromForm] string tipoExtraccion,
            [FromForm] int extraccionId,
            [FromForm] string momento,
            [FromForm] List<IFormFile> archivos,
            [FromForm] string subidoPor = null)
        {
            tipoExtraccion = (tipoExtraccion ?? "").Trim().ToUpperInvariant();
            momento = (momento ?? "").Trim().ToUpperInvariant();

            if (!TiposValidos.Contains(tipoExtraccion))
                return BadRequest($"tipoExtraccion inválido. Use: {string.Join(", ", TiposValidos)}");

            if (!MomentosValidos.Contains(momento))
                return BadRequest($"momento inválido. Use: {string.Join(", ", MomentosValidos)}");

            if (extraccionId <= 0)
                return BadRequest("extraccionId inválido");

            if (archivos == null || archivos.Count == 0)
                return BadRequest("No se proporcionaron imágenes");

            // Validar que el registro padre exista
            if (!await ExisteExtraccionAsync(tipoExtraccion, extraccionId))
                return NotFound($"No existe el registro {extraccionId} en {tipoExtraccion}");

            // Carpeta destino: <ContentRoot>/Uploads/Extracciones/<TIPO>/<id>/
            var carpeta = Path.Combine(
                _env.ContentRootPath, "Uploads", "Extracciones", tipoExtraccion, extraccionId.ToString());
            Directory.CreateDirectory(carpeta);

            var guardadas = new List<object>();

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            foreach (var archivo in archivos)
            {
                if (archivo.Length == 0) continue;

                var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
                if (!ExtensionesValidas.Contains(ext))
                {
                    await transaction.RollbackAsync();
                    return BadRequest(
                        $"Extensión no permitida: '{ext}'. Permitidas: {string.Join(", ", ExtensionesValidas)}");
                }

                if (archivo.Length > TamanoMaximoBytes)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(
                        $"El archivo '{archivo.FileName}' supera el máximo de {TamanoMaximoBytes / (1024 * 1024)} MB");
                }

                // Nombre físico único: MOMENTO_GUID.ext
                var nombreFisico = $"{momento}_{Guid.NewGuid():N}{ext}";
                var rutaCompleta = Path.Combine(carpeta, nombreFisico);

                await using (var fs = new FileStream(rutaCompleta, FileMode.Create))
                {
                    await archivo.CopyToAsync(fs);
                }

                await using var cmd = new NpgsqlCommand(@"
                    INSERT INTO extraccion_imagenes (
                        tipo_extraccion, extraccion_id, momento,
                        nombre_archivo, nombre_original, content_type, tamano_bytes, subido_por)
                    VALUES (
                        @tipo, @extId, @momento,
                        @nombre, @original, @ctype, @tam, @subido)
                    RETURNING id;", connection, transaction);

                cmd.Parameters.AddWithValue("@tipo", tipoExtraccion);
                cmd.Parameters.AddWithValue("@extId", extraccionId);
                cmd.Parameters.AddWithValue("@momento", momento);
                cmd.Parameters.AddWithValue("@nombre", nombreFisico);
                cmd.Parameters.AddWithValue("@original", archivo.FileName ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ctype", archivo.ContentType ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@tam", archivo.Length);
                cmd.Parameters.AddWithValue("@subido", subidoPor ?? (object)DBNull.Value);

                var nuevoId = (int)await cmd.ExecuteScalarAsync();

                guardadas.Add(new
                {
                    id = nuevoId,
                    momento,
                    nombreOriginal = archivo.FileName,
                    url = ConstruirUrl(nuevoId)
                });
            }

            await transaction.CommitAsync();

            return Ok(new
            {
                mensaje = $"{guardadas.Count} imagen(es) guardada(s) correctamente",
                imagenes = guardadas
            });
        }

        // =================================================================
        // GET: api/ExtraccionImagenes?tipoExtraccion=BOD&extraccionId=5
        // Devuelve las imágenes de un registro agrupadas por momento.
        // =================================================================
        [HttpGet]
        public async Task<IActionResult> GetByExtraccion(
            [FromQuery] string tipoExtraccion,
            [FromQuery] int extraccionId)
        {
            tipoExtraccion = (tipoExtraccion ?? "").Trim().ToUpperInvariant();

            if (!TiposValidos.Contains(tipoExtraccion))
                return BadRequest($"tipoExtraccion inválido. Use: {string.Join(", ", TiposValidos)}");

            var lista = new List<dynamic>();

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(@"
                SELECT id, momento, nombre_original, content_type, tamano_bytes, fecha_subida, subido_por
                FROM extraccion_imagenes
                WHERE tipo_extraccion = @tipo AND extraccion_id = @extId
                ORDER BY momento, fecha_subida;", connection);

            command.Parameters.AddWithValue("@tipo", tipoExtraccion);
            command.Parameters.AddWithValue("@extId", extraccionId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(0);
                lista.Add(new
                {
                    id,
                    momento = reader.GetString(1),
                    nombreOriginal = reader.IsDBNull(2) ? null : reader.GetString(2),
                    contentType = reader.IsDBNull(3) ? null : reader.GetString(3),
                    tamanoBytes = reader.IsDBNull(4) ? (long?)null : reader.GetInt64(4),
                    fechaSubida = reader.GetDateTime(5),
                    subidoPor = reader.IsDBNull(6) ? null : reader.GetString(6),
                    url = ConstruirUrl(id)
                });
            }

            // Agrupado por momento para que el front lo consuma directo
            var resultado = new
            {
                recepcion = lista.Where(x => x.momento == "RECEPCION").ToList(),
                estado = lista.Where(x => x.momento == "ESTADO").ToList(),
                entrega = lista.Where(x => x.momento == "ENTREGA").ToList()
            };

            return Ok(resultado);
        }

        // =================================================================
        // GET: api/ExtraccionImagenes/archivo/{id}
        // Sirve el binario de la imagen (para usar en <img src="...">).
        // =================================================================
        [HttpGet("archivo/{id}")]
        public async Task<IActionResult> GetArchivo(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(@"
                SELECT tipo_extraccion, extraccion_id, nombre_archivo, content_type
                FROM extraccion_imagenes WHERE id = @id;", connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound();

            var tipo = reader.GetString(0);
            var extId = reader.GetInt32(1);
            var nombreFisico = reader.GetString(2);
            var contentType = reader.IsDBNull(3) ? "application/octet-stream" : reader.GetString(3);

            var rutaCompleta = Path.Combine(
                _env.ContentRootPath, "Uploads", "Extracciones", tipo, extId.ToString(), nombreFisico);

            if (!System.IO.File.Exists(rutaCompleta))
                return NotFound("El archivo físico no existe");

            return PhysicalFile(rutaCompleta, contentType);
        }

        // =================================================================
        // DELETE: api/ExtraccionImagenes/{id}
        // Borra el registro y el archivo físico.
        // =================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // Primero obtenemos la ruta para borrar el archivo
            string tipo = null, nombreFisico = null;
            int extId = 0;

            await using (var sel = new NpgsqlCommand(@"
                SELECT tipo_extraccion, extraccion_id, nombre_archivo
                FROM extraccion_imagenes WHERE id = @id;", connection))
            {
                sel.Parameters.AddWithValue("@id", id);
                await using var reader = await sel.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound();

                tipo = reader.GetString(0);
                extId = reader.GetInt32(1);
                nombreFisico = reader.GetString(2);
            }

            await using (var del = new NpgsqlCommand(
                "DELETE FROM extraccion_imagenes WHERE id = @id;", connection))
            {
                del.Parameters.AddWithValue("@id", id);
                await del.ExecuteNonQueryAsync();
            }

            // Borrar archivo físico (sin romper si ya no existe)
            var rutaCompleta = Path.Combine(
                _env.ContentRootPath, "Uploads", "Extracciones", tipo, extId.ToString(), nombreFisico);
            if (System.IO.File.Exists(rutaCompleta))
                System.IO.File.Delete(rutaCompleta);

            return Ok(new { mensaje = "Imagen eliminada correctamente", id });
        }

        // =================================================================
        // Helpers
        // =================================================================
        private async Task<bool> ExisteExtraccionAsync(string tipo, int extraccionId)
        {
            var tabla = tipo == "BOD" ? "extraccion_bod" : "extraccion_repuestos";

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // El nombre de tabla no viene del usuario (es fijo según tipo), así que es seguro interpolarlo
            await using var cmd = new NpgsqlCommand(
                $"SELECT EXISTS(SELECT 1 FROM {tabla} WHERE id = @id);", connection);
            cmd.Parameters.AddWithValue("@id", extraccionId);

            return (bool)await cmd.ExecuteScalarAsync();
        }

        private string ConstruirUrl(int imagenId)
            => $"{Request.Scheme}://{Request.Host}/api/ExtraccionImagenes/archivo/{imagenId}";
    }
}