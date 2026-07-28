using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.IO;
// No longer need OfficeOpenXml or FirebaseAdmin.Messaging for this specific controller
// using OfficeOpenXml;
// using FirebaseAdmin.Messaging;
using System.Data; // For DbNull

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PedidosPdiObservacionesController : ControllerBase
    {
        // Connection strings - ensure these are correctly configured for your environment
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";
        private readonly string _connectionString2 = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones"; // Still needed for user lookup

        // Path for observation image uploads, specific to PedidosPdi observations
        private readonly string _uploadPathPdiObservations = "PedidosPdi/Observaciones";

        // Constructor (if you need to inject services like IWebHostEnvironment)
        // public PedidosPdiObservacionesController(IWebHostEnvironment env)
        // {
        //     _uploadPathPdiObservations = Path.Combine(env.ContentRootPath, "Uploads", "PedidosPdi", "Observaciones");
        // }

        // GET: api/PedidosPdiObservaciones/{idPedido}
        // Retrieves all observations for a specific 'pedidospdi' entry, including their images
        [HttpGet("{idPedido}")]
        public async Task<IActionResult> GetObservacionesPdi(int idPedido)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();
                    var observacionesSql = @"
                        SELECT o.id_observacion, o.mensaje, o.fecha_creacion, o.usuario,
                               ARRAY_AGG(
                                   CASE WHEN i.ruta_imagen IS NOT NULL
                                   THEN json_build_object(
                                       'idImagen', i.id_imagen,
                                       'rutaImagen', i.ruta_imagen,
                                       'nombreArchivo', i.nombre_archivo,
                                       'tipoArchivo', i.tipo_archivo,
                                       'tamañoKb', i.""tamaño_kb""
                                   )::text
                                   ELSE NULL END
                               ) FILTER (WHERE i.ruta_imagen IS NOT NULL) AS imagenes
                        FROM pedidospdi_observaciones o
                        LEFT JOIN pedidospdi_observaciones_imagenes i ON o.id_observacion = i.id_observacion
                        WHERE o.id_pedido = @idPedido
                        GROUP BY o.id_observacion, o.mensaje, o.fecha_creacion, o.usuario
                        ORDER BY o.fecha_creacion DESC";

                    var cmd = new NpgsqlCommand(observacionesSql, connection);
                    cmd.Parameters.AddWithValue("@idPedido", idPedido);
                    var observaciones = new List<object>();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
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
                                                // If not valid JSON, add as simple string or handle as error
                                                imagenes.Add(new { RutaImagen = item.ToString(), Error = "Invalid JSON" });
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
                return BadRequest($"Error al obtener observaciones PDI: {ex.Message}");
            }
        }

        // POST: api/PedidosPdiObservaciones
        // Adds a new observation to a 'pedidospdi' entry, with optional image uploads
        [HttpPost]
        public async Task<IActionResult> AddObservacionPdi([FromForm] PedidoPdiObservacionRequest request)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Begin transaction
                    using (var transaction = await connection.BeginTransactionAsync())
                    {
                        try
                        {
                            // 1. Insert observation (always executed)
                            var sqlInsertObservation = @"
                                INSERT INTO pedidospdi_observaciones
                                (id_pedido, mensaje, fecha_creacion, usuario)
                                VALUES (@id_pedido, @mensaje, CURRENT_TIMESTAMP, @usuario)
                                RETURNING id_observacion";

                            var cmdInsertObservation = new NpgsqlCommand(sqlInsertObservation, connection, transaction);
                            cmdInsertObservation.Parameters.AddWithValue("@id_pedido", request.IdPedido);
                            cmdInsertObservation.Parameters.AddWithValue("@mensaje", request.Mensaje ?? string.Empty);
                            cmdInsertObservation.Parameters.AddWithValue("@usuario", request.Usuario ?? string.Empty);

                            int observationId = (int)await cmdInsertObservation.ExecuteScalarAsync();

                            // 2. Process images only if they exist
                            if (request.Imagenes != null && request.Imagenes.Count > 0)
                            {
                                foreach (var imagen in request.Imagenes)
                                {
                                    // Save the file to disk
                                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);
                                    string filePath = Path.Combine(_uploadPathPdiObservations, fileName);

                                    // Ensure directory exists
                                    if (!Directory.Exists(_uploadPathPdiObservations))
                                        Directory.CreateDirectory(_uploadPathPdiObservations);

                                    using (var stream = new FileStream(filePath, FileMode.Create))
                                    {
                                        await imagen.CopyToAsync(stream);
                                    }

                                    // Get file size in KB
                                    long fileSizeKb = imagen.Length / 1024;

                                    // Insert image record in database
                                    var sqlInsertImage = @"
                                        INSERT INTO pedidospdi_observaciones_imagenes
                                        (id_observacion, ruta_imagen, nombre_archivo, tipo_archivo, ""tamaño_kb"", fecha_subida)
                                        VALUES (@id_observacion, @ruta_imagen, @nombre_archivo, @tipo_archivo, @tamaño_kb, CURRENT_TIMESTAMP)";

                                    var cmdInsertImage = new NpgsqlCommand(sqlInsertImage, connection, transaction);
                                    cmdInsertImage.Parameters.AddWithValue("@id_observacion", observationId);
                                    cmdInsertImage.Parameters.AddWithValue("@ruta_imagen", filePath);
                                    cmdInsertImage.Parameters.AddWithValue("@nombre_archivo", imagen.FileName);
                                    cmdInsertImage.Parameters.AddWithValue("@tipo_archivo", imagen.ContentType);
                                    cmdInsertImage.Parameters.AddWithValue("@tamaño_kb", fileSizeKb);

                                    await cmdInsertImage.ExecuteNonQueryAsync();
                                }
                            }

                            // 3. Update parent pedido's fecha_modificacion (always executed)
                            var sqlUpdatePedido = @"
                                UPDATE pedidospdi
                                SET fecha_modificacion = CURRENT_TIMESTAMP
                                WHERE id_pedido = @id_pedido";

                            var cmdUpdatePedido = new NpgsqlCommand(sqlUpdatePedido, connection, transaction);
                            cmdUpdatePedido.Parameters.AddWithValue("@id_pedido", request.IdPedido);
                            await cmdUpdatePedido.ExecuteNonQueryAsync();

                            await transaction.CommitAsync();

                            // Return the created observation
                            return Ok(new
                            {
                                IdObservacion = observationId,
                                Mensaje = "Observación PDI agregada correctamente"
                            });
                        }
                        catch (Exception ex)
                        {
                            await transaction.RollbackAsync();
                            throw new Exception($"Error en la transacción al agregar observación PDI: {ex.Message}", ex);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al agregar observación PDI: {ex.Message}");
            }
        }

        // GET: api/PedidosPdiObservaciones/imagen/{nombreArchivo}
        // Retrieves an image file from the PDI observations images directory
        [HttpGet("imagen/{nombreArchivo}")]
        public IActionResult GetImagenObservacionPdi(string nombreArchivo)
        {
            try
            {
                // IMPORTANT: In a production environment, you should use IWebHostEnvironment
                // to get the content root path and combine it securely.
                // For demonstration, a hardcoded path is used.
                var rutaCompleta = Path.Combine(_uploadPathPdiObservations, nombreArchivo);

                if (!System.IO.File.Exists(rutaCompleta))
                {
                    return NotFound("Imagen de observación PDI no encontrada");
                }
                var bytes = System.IO.File.ReadAllBytes(rutaCompleta); // ReadAllBytesAsync if connection is async
                var contentType = GetContentType(nombreArchivo);
                return File(bytes, contentType);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener imagen de observación PDI: {ex.Message}");
            }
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

        // Model classes for PedidosPdiObservacionesController
        public class PedidoPdiObservacionRequest
        {
            [Required(ErrorMessage = "El ID del pedido PDI es requerido")]
            public int IdPedido { get; set; }

            [Required(ErrorMessage = "El mensaje es requerido")]
            [StringLength(1000, ErrorMessage = "El mensaje no puede exceder los 1000 caracteres")]
            public string Mensaje { get; set; }

            [Required(ErrorMessage = "El usuario es requerido")]
            public string Usuario { get; set; } // User's name or identifier

            public List<IFormFile>? Imagenes { get; set; } // Optional list of images
        }

        // You might want to define a response model for GetObservacionesPdi if needed
        // public class PedidoPdiObservacionResponse
        // {
        //     public int IdObservacion { get; set; }
        //     public string Mensaje { get; set; }
        //     public DateTime FechaCreacion { get; set; }
        //     public string Usuario { get; set; }
        //     public List<PedidoPdiObservacionImageResponse>? Imagenes { get; set; }
        // }

        // public class PedidoPdiObservacionImageResponse
        // {
        //     public int IdImagen { get; set; }
        //     public string RutaImagen { get; set; }
        //     public string NombreArchivo { get; set; }
        //     public string TipoArchivo { get; set; }
        //     public int TamañoKb { get; set; }
        // }
    }
}

