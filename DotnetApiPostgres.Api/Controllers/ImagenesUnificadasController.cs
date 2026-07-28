using System.Data;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ImagenesUnificadasController : ControllerBase
    {
        // ── Connection strings ────────────────────────────────────────────────
        // "DefaultConnection" → BD importaciones (imgrepbl / detalleinvoicebl)
        // "BitacoraConnection"→ BD laboratorio   (imgrepuestos / repuestoslab)
        //   ↑ ambos nombres ya existen en tu appsettings.json, no hay que agregar nada
        private readonly string _connImportaciones;
        private readonly string _connLaboratorio;

        public ImagenesUnificadasController(IConfiguration configuration)
        {
            // Intenta "DefaultConnection"; si no existe (segundo appsettings) usa "default"
            _connImportaciones =
                configuration.GetConnectionString("DefaultConnection")
                ?? configuration.GetConnectionString("default")
                ?? throw new InvalidOperationException(
                    "Falta 'DefaultConnection' o 'default' en ConnectionStrings");

            // En ambos appsettings la BD laboratorio se llama "BitacoraConnection"
            _connLaboratorio =
                configuration.GetConnectionString("BitacoraConnection")
                ?? throw new InvalidOperationException(
                    "Falta 'BitacoraConnection' en ConnectionStrings");
        }

        // ═════════════════════════════════════════════════════════════════════
        // DTO
        // ═════════════════════════════════════════════════════════════════════
        public class ImagenUnificadaDto
        {
            public long Id { get; set; }
            /// <summary>"importaciones" | "laboratorio"</summary>
            public string Fuente { get; set; } = string.Empty;
            /// <summary>URL pública lista para usar en &lt;img src="..."&gt;</summary>
            public string Url { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            /// <summary>true cuando la imagen viene de un BYTEA en BD (solo laboratorio)</summary>
            public bool EsBytea { get; set; }
        }

        // ═════════════════════════════════════════════════════════════════════
        // GET /api/ImagenesUnificadas/{codigo}
        //
        // Devuelve, sin duplicados, todas las imágenes asociadas a un código
        // de artículo consultando ambas bases de datos en paralelo.
        // ═════════════════════════════════════════════════════════════════════
        [HttpGet("{codigo}")]
        public async Task<IActionResult> GetImagenesPorCodigo(
            string codigo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return BadRequest("El parámetro 'codigo' es requerido.");

            var imagenes = new List<ImagenUnificadaDto>();
            var errores = new List<string>();

            // ── Consultas en paralelo ─────────────────────────────────────────
            var taskImportaciones = ConsultarImportacionesAsync(codigo, ct);
            var taskLaboratorio = ConsultarLaboratorioAsync(codigo, ct);

            await Task.WhenAll(taskImportaciones, taskLaboratorio);

            if (taskImportaciones.Exception != null)
                errores.Add($"importaciones: {taskImportaciones.Exception.InnerException?.Message}");
            else
                imagenes.AddRange(taskImportaciones.Result);

            if (taskLaboratorio.Exception != null)
                errores.Add($"laboratorio: {taskLaboratorio.Exception.InnerException?.Message}");
            else
                imagenes.AddRange(taskLaboratorio.Result);

            // ── Eliminar duplicados por URL ───────────────────────────────────
            var imagenesUnicas = imagenes
                .GroupBy(i => i.Url)
                .Select(g => g.First())
                .ToList();

            if (!imagenesUnicas.Any())
                return NotFound(new
                {
                    codigo,
                    mensaje = "No se encontraron imágenes para este código.",
                    errores
                });

            return Ok(new
            {
                codigo,
                totalImagenes = imagenesUnicas.Count,
                fuentes = new
                {
                    importaciones = imagenesUnicas.Count(i => i.Fuente == "importaciones"),
                    laboratorio = imagenesUnicas.Count(i => i.Fuente == "laboratorio")
                },
                imagenes = imagenesUnicas,
                errores = errores.Any() ? errores : null
            });
        }

        // ═════════════════════════════════════════════════════════════════════
        // GET /api/ImagenesUnificadas/imagen-bytea/{id}
        //
        // Sirve imágenes almacenadas como BYTEA en la tabla imgrepuestos
        // de la BD laboratorio. (Las imágenes en disco ya las sirve
        // GET /api/Laboratorio/imagen/{nombreArchivo}.)
        // ═════════════════════════════════════════════════════════════════════
        [HttpGet("imagen-bytea/{id:long}")]
        public async Task<IActionResult> GetImagenBytea(long id, CancellationToken ct = default)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connLaboratorio);
                await conn.OpenAsync(ct);

                await using var cmd = new NpgsqlCommand(
                    @"SELECT imagen, nombre
                      FROM   imgrepuestos
                      WHERE  id = @id
                        AND  imagen IS NOT NULL
                        AND  length(imagen) > 0",
                    conn);
                cmd.Parameters.AddWithValue("@id", id);

                await using var reader = await cmd.ExecuteReaderAsync(ct);

                if (!await reader.ReadAsync(ct))
                    return NotFound($"Imagen bytea con ID {id} no encontrada o vacía.");

                var imageBytes = (byte[])reader["imagen"];
                var nombre = reader.IsDBNull("nombre") ? "imagen.jpg" : reader.GetString("nombre");

                Response.Headers["Cache-Control"] = "public, max-age=3600";
                Response.Headers["ngrok-skip-browser-warning"] = "true";

                return File(imageBytes, DetermineContentType(nombre));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al obtener imagen bytea: {ex.Message}");
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // MÉTODOS PRIVADOS
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Consulta imgrepbl → detalleinvoicebl en la BD importaciones.
        /// Las imágenes se sirven vía /api/LiquidacionBl/imagen/{nombre}
        /// </summary>
        private async Task<List<ImagenUnificadaDto>> ConsultarImportacionesAsync(
            string codigo, CancellationToken ct)
        {
            var lista = new List<ImagenUnificadaDto>();

            await using var conn = new NpgsqlConnection(_connImportaciones);
            await conn.OpenAsync(ct);

            // Extraemos el código base (parte antes del '/') para poder hacer
            // matching flexible entre variantes del mismo artículo.
            // Ej: Oracle envía "WG9925720019/4" → codigoBase = "WG9925720019"
            var codigoBase = codigo.Contains('/')
                ? codigo.Substring(0, codigo.IndexOf('/')).Trim()
                : codigo.Trim();

            // ── 4 estrategias de matching ────────────────────────────────────
            // 1. Exacto:           d.codigo = "WG9925720019/4"  → match exacto
            // 2. Oracle→BD prefix: d.codigo = "WG9925720019"    → Oracle contiene al BD
            //                      LIKE "WG9925720019%"
            // 3. BD→Oracle prefix: d.codigo = "WG9925720019/4X" → BD comienza con Oracle
            // 4. Base code match:  compara solo la parte antes del '/'
            //                      "WG9925720019/4" y "WG9925720019" → base = "WG9925720019"
            const string sql = @"
                SELECT DISTINCT ON (i.nombre)
                    i.id,
                    i.nombre,
                    i.ruta
                FROM imgrepbl i
                INNER JOIN detalleinvoicebl d ON d.id = i.idinvdetail
                WHERE i.nombre IS NOT NULL
                  AND i.nombre <> ''
                  AND (
                      -- 1. Coincidencia exacta (trim + upper)
                      UPPER(TRIM(d.codigo)) = UPPER(TRIM(@codigo))

                      OR

                      -- 2. El código Oracle contiene el código guardado en BD como prefijo
                      --    BD: 'WG9925720019'  Oracle: 'WG9925720019/4'
                      UPPER(TRIM(@codigo)) LIKE UPPER(TRIM(d.codigo)) || '%'

                      OR

                      -- 3. El código BD contiene el código Oracle como prefijo
                      --    BD: 'WG9925720019/4X'  Oracle: 'WG9925720019/4'
                      UPPER(TRIM(d.codigo)) LIKE UPPER(TRIM(@codigo)) || '%'

                      OR

                      -- 4. Mismo código base (parte antes del '/')
                      --    Cubre: BD='WG9925720019' vs Oracle='WG9925720019/4'
                      --    SPLIT_PART devuelve el texto completo si no hay '/'
                      (
                          LENGTH(SPLIT_PART(UPPER(TRIM(d.codigo)), '/', 1)) >= 6
                          AND SPLIT_PART(UPPER(TRIM(d.codigo)), '/', 1)
                              = UPPER(TRIM(@codigoBase))
                      )
                  )
                ORDER BY i.nombre, i.id";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@codigo", codigo);
            cmd.Parameters.AddWithValue("@codigoBase", codigoBase);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var nombre = reader.IsDBNull("nombre") ? null : reader.GetString("nombre");
                if (string.IsNullOrWhiteSpace(nombre)) continue;

                lista.Add(new ImagenUnificadaDto
                {
                    Id = reader.GetInt32("id"),
                    Fuente = "importaciones",
                    Nombre = nombre,
                    // La API tiene el prefijo doble /api/api (IIS + route prefix)
                    Url = $"{Request.Scheme}://{Request.Host}/api/api/LiquidacionBl/imagen/{nombre}",
                    EsBytea = false
                });
            }

            return lista;
        }

        /// <summary>
        /// Consulta imgrepuestos → repuestoslab en la BD laboratorio.
        ///  • Si ruta1 tiene valor  → imagen en disco, se sirve vía /api/Laboratorio/imagen/{ruta1}
        ///  • Si imagen (bytea) tiene datos → se sirve vía /api/ImagenesUnificadas/imagen-bytea/{id}
        /// </summary>
        private async Task<List<ImagenUnificadaDto>> ConsultarLaboratorioAsync(
            string codigo, CancellationToken ct)
        {
            var lista = new List<ImagenUnificadaDto>();

            await using var conn = new NpgsqlConnection(_connLaboratorio);
            await conn.OpenAsync(ct);

            // Mismo código base que en importaciones
            var codigoBase = codigo.Contains('/')
                ? codigo.Substring(0, codigo.IndexOf('/')).Trim()
                : codigo.Trim();

            const string sql = @"
                SELECT DISTINCT ON (i.id)
                    i.id,
                    i.nombre,
                    i.ruta,
                    i.ruta1,
                    CASE
                        WHEN i.imagen IS NOT NULL AND length(i.imagen) > 0 THEN true
                        ELSE false
                    END AS tiene_bytea
                FROM imgrepuestos i
                INNER JOIN repuestoslab r ON r.id = i.idrepuesto
                WHERE (
                    -- 1. Exacto
                    UPPER(TRIM(r.codigo)) = UPPER(TRIM(@codigo))

                    OR

                    -- 2. Oracle contiene el código del laboratorio como prefijo
                    UPPER(TRIM(@codigo)) LIKE UPPER(TRIM(r.codigo)) || '%'

                    OR

                    -- 3. Laboratorio contiene el código Oracle como prefijo
                    UPPER(TRIM(r.codigo)) LIKE UPPER(TRIM(@codigo)) || '%'

                    OR

                    -- 4. Mismo código base (parte antes del '/')
                    (
                        LENGTH(SPLIT_PART(UPPER(TRIM(r.codigo)), '/', 1)) >= 6
                        AND SPLIT_PART(UPPER(TRIM(r.codigo)), '/', 1)
                            = UPPER(TRIM(@codigoBase))
                    )
                )
                ORDER BY i.id";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@codigo", codigo);
            cmd.Parameters.AddWithValue("@codigoBase", codigoBase);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var id = reader.GetInt64("id");
                var nombre = reader.IsDBNull("nombre") ? $"imagen_{id}" : reader.GetString("nombre");
                var ruta1 = reader.IsDBNull("ruta1") ? null : reader.GetString("ruta1");
                var tieneBytea = reader.GetBoolean("tiene_bytea");

                // Prioridad: archivo en disco (ruta1) > bytea en BD
                if (!string.IsNullOrWhiteSpace(ruta1))
                {
                    // ruta1 puede contener una ruta relativa como "Laboratorio/Images/guid.jpg"
                    // → extraemos solo el nombre del archivo para construir la URL correcta
                    var soloNombre = Path.GetFileName(ruta1);

                    lista.Add(new ImagenUnificadaDto
                    {
                        Id = id,
                        Fuente = "laboratorio",
                        Nombre = soloNombre,
                        // /api/api porque IIS añade un /api extra al route prefix del controller
                        Url = $"{Request.Scheme}://{Request.Host}/api/api/Laboratorio/imagen/{soloNombre}",
                        EsBytea = false
                    });
                }
                else if (tieneBytea)
                {
                    // Bytea en BD → usa el endpoint propio de este controller
                    lista.Add(new ImagenUnificadaDto
                    {
                        Id = id,
                        Fuente = "laboratorio",
                        Nombre = nombre,
                        Url = $"{Request.Scheme}://{Request.Host}/api/api/ImagenesUnificadas/imagen-bytea/{id}",
                        EsBytea = true
                    });
                }
                // Si no tiene ni ruta1 ni bytea → sin imagen válida, se omite
            }

            return lista;
        }


        // ═════════════════════════════════════════════════════════════════════
        // GET /api/ImagenesUnificadas/diagnostico/{codigo}
        //
        // Endpoint de diagnóstico: muestra TODOS los registros que matchean
        // en ambas BDs para un código dado, útil para depurar.
        // ═════════════════════════════════════════════════════════════════════
        [HttpGet("diagnostico/{codigo}")]
        public async Task<IActionResult> DiagnosticarCodigo(
            string codigo,
            CancellationToken ct = default)
        {
            var codigoBase = codigo.Contains('/')
                ? codigo.Substring(0, codigo.IndexOf('/')).Trim()
                : codigo.Trim();

            var resultado = new
            {
                codigoRecibido = codigo,
                codigoBase = codigoBase,
                importaciones = new List<object>(),
                laboratorio = new List<object>()
            };

            // Diagnóstico importaciones
            try
            {
                await using var conn = new NpgsqlConnection(_connImportaciones);
                await conn.OpenAsync(ct);
                var sql = @"
                    SELECT d.codigo as codigo_bd,
                           COUNT(i.id) as total_imagenes,
                           ARRAY_AGG(i.nombre) FILTER (WHERE i.nombre IS NOT NULL) as nombres
                    FROM detalleinvoicebl d
                    LEFT JOIN imgrepbl i ON i.idinvdetail = d.id
                    WHERE (
                        UPPER(TRIM(d.codigo)) = UPPER(TRIM(@codigo))
                        OR UPPER(TRIM(@codigo)) LIKE UPPER(TRIM(d.codigo)) || '%'
                        OR UPPER(TRIM(d.codigo)) LIKE UPPER(TRIM(@codigo)) || '%'
                        OR (LENGTH(SPLIT_PART(UPPER(TRIM(d.codigo)), '/', 1)) >= 6
                            AND SPLIT_PART(UPPER(TRIM(d.codigo)), '/', 1) = UPPER(TRIM(@codigoBase)))
                    )
                    GROUP BY d.codigo
                    LIMIT 20";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                cmd.Parameters.AddWithValue("@codigoBase", codigoBase);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    resultado.importaciones.Add(new
                    {
                        codigoBd = reader.IsDBNull("codigo_bd") ? null : reader.GetString("codigo_bd"),
                        totalImagenes = reader.GetInt64("total_imagenes"),
                        nombres = reader.IsDBNull("nombres") ? null : reader["nombres"]
                    });
            }
            catch (Exception ex) { resultado.importaciones.Add(new { error = ex.Message }); }

            // Diagnóstico laboratorio
            try
            {
                await using var conn = new NpgsqlConnection(_connLaboratorio);
                await conn.OpenAsync(ct);
                var sql = @"
                    SELECT r.codigo as codigo_bd,
                           COUNT(i.id) as total_imagenes
                    FROM repuestoslab r
                    LEFT JOIN imgrepuestos i ON i.idrepuesto = r.id
                    WHERE (
                        UPPER(TRIM(r.codigo)) = UPPER(TRIM(@codigo))
                        OR UPPER(TRIM(@codigo)) LIKE UPPER(TRIM(r.codigo)) || '%'
                        OR UPPER(TRIM(r.codigo)) LIKE UPPER(TRIM(@codigo)) || '%'
                        OR (LENGTH(SPLIT_PART(UPPER(TRIM(r.codigo)), '/', 1)) >= 6
                            AND SPLIT_PART(UPPER(TRIM(r.codigo)), '/', 1) = UPPER(TRIM(@codigoBase)))
                    )
                    GROUP BY r.codigo
                    LIMIT 20";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                cmd.Parameters.AddWithValue("@codigoBase", codigoBase);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    resultado.laboratorio.Add(new
                    {
                        codigoBd = reader.IsDBNull("codigo_bd") ? null : reader.GetString("codigo_bd"),
                        totalImagenes = reader.GetInt64("total_imagenes")
                    });
            }
            catch (Exception ex) { resultado.laboratorio.Add(new { error = ex.Message }); }

            return Ok(resultado);
        }

        // ─── Helper ──────────────────────────────────────────────────────────
        private static string DetermineContentType(string filename)
        {
            if (string.IsNullOrWhiteSpace(filename)) return "image/jpeg";
            return Path.GetExtension(filename).ToLowerInvariant() switch
            {
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".bmp" => "image/bmp",
                _ => "image/jpeg"
            };
        }
    }
}