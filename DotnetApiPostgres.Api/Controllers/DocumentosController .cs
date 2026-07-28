using DotnetApiPostgres.Api.Models.Cat;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace DotnetApiPostgres.Api.Models;

   [ApiController]
    [Route("api/[controller]")]
    public class DocumentosController : ControllerBase
    {
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";


    private readonly IDocumentService _documentService;
        private readonly ILogger<DocumentosController> _logger;

        public DocumentosController(IDocumentService documentService, ILogger<DocumentosController> logger)
        {
            _documentService = documentService;
            _logger = logger;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadDocument(IFormFile archivo, [FromForm] string tipoDocumento, int orden)
        {
            try
            {
                if (archivo == null)
                {
                    return BadRequest("No se ha seleccionado ningún archivo.");
                }

                var document = await _documentService.UploadDocumentAsync(archivo, tipoDocumento, orden);

                return Ok(new
                {
                    success = true,
                    message = "Documento subido correctamente.",
                    documentId = document.id
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al subir documento");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error al subir el documento: " + ex.Message
                });
            }
        }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetPersonByIdAsync(int id)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Ejecutar un SELECT y obtener los resultados
                var command = new NpgsqlCommand("SELECT * FROM documentos_relacionados where idorden=" + id, connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "documento", reader["documento"] },
                                { "fecha", reader["fecha"] },
                                { "estado", reader["estado"] },
                                { "ruta_archivo", reader["ruta_archivo"] },
                                { "fecha_creacion", reader["fecha_creacion"] },
                                { "fecha_actualizacion", reader["fecha_actualizacion"] },
                                { "nombre", reader["nombre"] },
                                { "tipodoc", reader["tipodoc"] },


                            };
                        result.Add(row);
                    }
                }
            }

            return Ok(result); // Devolver los resultados como JSON
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }
}

