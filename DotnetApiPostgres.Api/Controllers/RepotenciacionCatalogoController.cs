using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace DotnetApiPostgres.Api.Controllers
{
    /// <summary>
    /// Catálogo de repuestos por modelo de caja (PostgreSQL) + validación de
    /// códigos contra el maestro de partes de Oracle (VW_MAESTRO_PARTES).
    ///
    /// Comparte el prefijo /api/RepotenciacionCajas con el controlador principal;
    /// las rutas de acción son únicas, así que NO colisionan y el baseUrl del
    /// servicio móvil no cambia.
    /// </summary>
    [ApiController]
    [Route("api/RepotenciacionCajas")]
    public class RepotenciacionCatalogoController : ControllerBase
    {
        private readonly IConfiguration _config;

        // ─── Ajusta estos nombres si tus keys difieren en appsettings.json ───
        private const string PG_CONN_KEY = "PostgresConnection"; // catálogo
        private const string ORACLE_CONN_KEY = "OraclePedidos";      // VW_MAESTRO_PARTES

        public RepotenciacionCatalogoController(IConfiguration config)
        {
            _config = config;
        }

        // ==================================================================
        // GET  /api/RepotenciacionCajas/catalogo-repuestos?modelo=X&q=texto
        // Catálogo del modelo, con búsqueda multi-palabra (código + descripción).
        // ==================================================================
        [HttpGet("catalogo-repuestos")]
        public async Task<IActionResult> GetCatalogoRepuestos(
            [FromQuery] string modelo,
            [FromQuery] string? q = null,
            [FromQuery] int limit = 500)
        {
            if (string.IsNullOrWhiteSpace(modelo))
                return BadRequest(new { success = false, message = "El parámetro 'modelo' es obligatorio." });

            var connStr = _config.GetConnectionString(PG_CONN_KEY);
            if (string.IsNullOrWhiteSpace(connStr))
                return StatusCode(500, new { success = false, message = $"No se encontró la cadena de conexión '{PG_CONN_KEY}'." });

            var modeloSolicitado = modelo.Trim();

            // Búsqueda multi-palabra: cada token debe aparecer en codigo O descripción.
            var tokens = (q ?? string.Empty)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Take(6)
                .ToList();

            var parametros = new List<NpgsqlParameter>
            {
                new("@modelo", modeloSolicitado),
                new("@limit", limit <= 0 ? 500 : limit)
            };

            var filtroTokens = new List<string>();
            for (int i = 0; i < tokens.Count; i++)
            {
                filtroTokens.Add($"(c.codigo ILIKE @t{i} OR c.descripcion ILIKE @t{i})");
                parametros.Add(new NpgsqlParameter($"@t{i}", $"%{tokens[i]}%"));
            }
            var andTokens = filtroTokens.Count > 0 ? " AND " + string.Join(" AND ", filtroTokens) : "";

            // CTE 'base': resuelve el modelo del catálogo que es PREFIJO del
            // modelo solicitado (el más largo). Incluye el caso exacto.
            // Ej: "HW27716XSTCL249105" -> base "HW27716XSTCL".
            var sql = $@"
                WITH base AS (
                    SELECT modelo_caja
                    FROM   repotenciacion_catalogo_repuestos
                    WHERE  activo = true
                      AND  @modelo LIKE modelo_caja || '%'
                    GROUP BY modelo_caja
                    ORDER BY length(modelo_caja) DESC
                    LIMIT 1
                )
                SELECT c.id, c.modelo_caja, c.codigo, c.descripcion, c.cantidad_sugerida
                FROM   repotenciacion_catalogo_repuestos c
                JOIN   base b ON b.modelo_caja = c.modelo_caja
                WHERE  c.activo = true{andTokens}
                ORDER BY c.descripcion
                LIMIT  @limit;";

            var data = new List<object>();
            string? modeloResuelto = null;

            try
            {
                await using var conn = new NpgsqlConnection(connStr);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddRange(parametros.ToArray());

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    modeloResuelto ??= SafeString(reader, 1);
                    data.Add(new
                    {
                        id = reader.GetInt32(0),
                        modeloCaja = SafeString(reader, 1),
                        codigo = SafeString(reader, 2),
                        descripcion = SafeString(reader, 3),
                        cantidadSugerida = reader.IsDBNull(4) ? 1 : reader.GetInt32(4)
                    });
                }

                return Ok(new
                {
                    success = true,
                    total = data.Count,
                    modeloSolicitado = modeloSolicitado,
                    modeloResuelto = modeloResuelto,   // modelo base realmente usado (null si no hubo match)
                    data
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error al leer el catálogo.", detail = ex.Message });
            }
        }

        // ==================================================================
        // GET  /api/RepotenciacionCajas/catalogo-repuestos/modelos
        // Lista de modelos de caja disponibles en el catálogo (por si se
        // necesita un selector manual o para depurar).
        // ==================================================================
        [HttpGet("catalogo-repuestos/modelos")]
        public async Task<IActionResult> GetModelosCatalogo()
        {
            var connStr = _config.GetConnectionString(PG_CONN_KEY);
            if (string.IsNullOrWhiteSpace(connStr))
                return StatusCode(500, new { success = false, message = $"No se encontró la cadena de conexión '{PG_CONN_KEY}'." });

            var data = new List<object>();
            const string sql = @"
                SELECT modelo_caja, COUNT(*) AS total
                FROM   repotenciacion_catalogo_repuestos
                WHERE  activo = true
                GROUP BY modelo_caja
                ORDER BY modelo_caja;";

            try
            {
                await using var conn = new NpgsqlConnection(connStr);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(sql, conn);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    data.Add(new
                    {
                        modeloCaja = SafeString(reader, 0),
                        total = reader.GetInt64(1)
                    });
                }
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error al leer modelos.", detail = ex.Message });
            }
        }

        // ==================================================================
        // POST /api/RepotenciacionCajas/validar-repuestos
        // Body: { "codigos": ["ABC", "XYZ", ...] }
        // Valida los códigos contra VW_MAESTRO_PARTES (Oracle) y devuelve por
        // cada uno si existe y, si existe, la descripción oficial del maestro.
        // ==================================================================
        [HttpPost("validar-repuestos")]
        public async Task<IActionResult> ValidarRepuestos([FromBody] ValidarRepuestosRequest req)
        {
            if (req?.Codigos == null || req.Codigos.Count == 0)
                return BadRequest(new { success = false, message = "Envíe al menos un código." });

            var connStr = _config.GetConnectionString(ORACLE_CONN_KEY);
            if (string.IsNullOrWhiteSpace(connStr))
                return StatusCode(500, new { success = false, message = $"No se encontró la cadena de conexión '{ORACLE_CONN_KEY}'." });

            // Normalizar y quitar vacíos/duplicados conservando orden de entrada.
            var codigos = req.Codigos
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (codigos.Count == 0)
                return BadRequest(new { success = false, message = "No hay códigos válidos que validar." });

            // Mapa código(upper) -> descripción oficial (si existe en el maestro)
            var encontrados = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

            try
            {
                await using var conn = new OracleConnection(connStr);
                await conn.OpenAsync();

                // Oracle limita ~1000 elementos por IN → procesar en lotes de 900.
                const int chunkSize = 900;
                for (int offset = 0; offset < codigos.Count; offset += chunkSize)
                {
                    var lote = codigos.Skip(offset).Take(chunkSize).ToList();

                    var binds = lote.Select((_, i) => $":c{i}").ToList();
                    var sql = $@"
                        SELECT CODIGO, DESCRIPCION
                        FROM   VW_MAESTRO_PARTES
                        WHERE  UPPER(CODIGO) IN ({string.Join(",", binds)})";

                    await using var cmd = new OracleCommand(sql, conn) { BindByName = true };
                    for (int i = 0; i < lote.Count; i++)
                        cmd.Parameters.Add($"c{i}", lote[i].ToUpperInvariant());

                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var cod = reader.IsDBNull(0) ? "" : reader.GetString(0).Trim();
                        var desc = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
                        if (!string.IsNullOrEmpty(cod))
                            encontrados[cod] = desc;
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error al validar contra el maestro de partes.", detail = ex.Message });
            }

            var resultado = codigos.Select(c => new
            {
                codigo = c,
                existe = encontrados.ContainsKey(c),
                descripcionOficial = encontrados.TryGetValue(c, out var d) ? d : null
            }).ToList();

            return Ok(new
            {
                success = true,
                total = resultado.Count,
                validos = resultado.Count(r => r.existe),
                data = resultado
            });
        }

        // ─── Helpers ──────────────────────────────────────────────────────
        private static string SafeString(IDataRecord r, int i)
            => r.IsDBNull(i) ? string.Empty : r.GetValue(i)?.ToString() ?? string.Empty;
    }

    // ─── DTOs ─────────────────────────────────────────────────────────────
    public class ValidarRepuestosRequest
    {
        public List<string> Codigos { get; set; } = new();
    }
}