using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System.Data;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DotnetApiPostgres.Api.Controllers
{
    /* ═══════════════════════════════════════════════════════════════════════════
     * CONTROLADOR: PaqtanaBodegasController
     * RUTA BASE  : api/paqtana-bodegas
     *
     * Organización Paqtana : bodegas-vehicentro
     * BaseUrl              : https://api.paqtana.com/v2/org
     *
     * Endpoints disponibles:
     *   POST  api/paqtana-bodegas/master-inventory/send-by-bodega
     *   POST  api/paqtana-bodegas/historical-demand/send-by-bodega
     *   GET   api/paqtana-bodegas/master-inventory/preview?bodegaCode=B001
     *   GET   api/paqtana-bodegas/info
     * ═══════════════════════════════════════════════════════════════════════════ */
    [Route("api/paqtana-bodegas")]
    [ApiController]
    public class PaqtanaBodegasController : ControllerBase
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _cfg;
        private readonly string _org;
        private readonly string _baseUrl;

        // ── Credenciales hardcodeadas para la org bodegas-vehicentro ──────────
        private const string JWT_BODEGAS =
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9." +
            "eyJpc3MiOiJwYXF0YW5hX2FwaV9zZXJ2aWNlIiwic3ViIjoiaW50ZWdyYXRpb25fYXBpX2NyZWRlbnRpYWxzIiwi" +
            "aWF0IjoxNzc2MTk3MTY3LCJ1c2VyX2lkX3JlZiI6Im5yYW1vc3ZlaGljZW50cm8xQGdtYWlsLmNvbSJ9." +
            "dT8N0At0RNITYXUltv_ioamwJa-VzCvIWuhr2RIfJMk";

        private const string ORG_BODEGAS = "bodegas-vehicentro";
        private const string BASE_URL = "https://api.paqtana.com/v2/org";

        public PaqtanaBodegasController(IHttpClientFactory http, IConfiguration cfg)
        {
            _cfg = cfg;
            _org = ORG_BODEGAS;
            _baseUrl = BASE_URL;

            _http = http.CreateClient("paqtana-bodegas");
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", JWT_BODEGAS);
            _http.Timeout = TimeSpan.FromMinutes(10);
        }

        // ───────────────────────────────────────────────────────────────────────
        // MAPEOS  Bodega ↔ Workspace de Paqtana  (org: bodegas-vehicentro)
        // ───────────────────────────────────────────────────────────────────────
        private static readonly Dictionary<string, string> BodegaWorkspaceMap =
            new(StringComparer.OrdinalIgnoreCase)
        {
            { "B001", "txbm" }, // MATRIZ
            { "B005", "ktrp" }, // RIOBAMBA
            { "B007", "oehj" }, // QUITO NORTE
            { "B008", "9c4u" }, // GUAYAQUIL SAMBORONDON
            { "B009", "7bt0" }, // MACHALA
            { "B010", "59dc" }, // CUENCA
            { "B012", "sa0d" }, // GUAYAQUIL SUR
            { "B013", "8n5c" }, // MANTA
            { "B015", "3al6" }, // QUITO COLIBRI
            { "B017", "noei" }, // IBARRA
            { "B021", "7pe2" }, // CUENCA TALLERES
            { "B022", "cxzw" }, // GUAYAQUIL JUAN TANCA
            { "B023", "mnyi" }, // YANTZAZA
            { "B024", "g6zj" }, // QUITO NACIONES UNIDAS
        };

        private static readonly Dictionary<string, string> BodegaNombres =
            new(StringComparer.OrdinalIgnoreCase)
        {
            { "B001", "MATRIZ" },
            { "B002", "FICOA" },
            { "B005", "RIOBAMBA" },
            { "B007", "QUITO NORTE" },
            { "B008", "GUAYAQUIL SAMBORONDON" },
            { "B009", "MACHALA" },
            { "B010", "CUENCA" },
            { "B011", "QUITO SUR" },
            { "B012", "GUAYAQUIL SUR" },
            { "B013", "MANTA" },
            { "B014", "QUITO PIFO" },
            { "B015", "QUITO COLIBRI" },
            { "B017", "IBARRA" },
            { "B018", "CUENCA HUAYNA CAPAC" },
            { "B019", "QUITO GRANADOS" },
            { "B021", "CUENCA TALLERES" },
            { "B022", "GUAYAQUIL JUAN TANCA" },
            { "B023", "YANTZAZA" },
            { "B024", "QUITO NACIONES UNIDAS" },
            { "B025", "FICOA LYNC & CO" },
        };

        // ── Lead time diferenciado: Yantzaza (B023) → 7 días | resto → 1 día
        // ──────────────────────────────────────────────────────────────────────
        private static readonly HashSet<string> BodegasLeadTime2 =
            new(StringComparer.OrdinalIgnoreCase)
        {
                
                "B023", // YANTZAZA
        };

        /// <summary>Convierte B001 → "001", B021 → "021" para vnta_oficina en Oracle.</summary>
        private static string BodegaToOficina(string bodegaCode)
            => bodegaCode.TrimStart('B', 'b').PadLeft(3, '0');


        /* ═══════════════════════════════════════════════════════════════════════
         * GET  api/paqtana-bodegas/info
         * Devuelve la configuración activa del controlador (sin exponer el JWT).
         * ═══════════════════════════════════════════════════════════════════════ */
        [HttpGet("info")]
        public IActionResult GetInfo()
        {
            return Ok(new
            {
                organizacion = _org,
                baseUrl = _baseUrl,
                jwt = $"{JWT_BODEGAS[..20]}…(oculto)",
                bodegasDisponibles = BodegaWorkspaceMap
                    .OrderBy(kvp => kvp.Key)
                    .Select(kvp => new
                    {
                        bodega = kvp.Key,
                        nombre = BodegaNombres.GetValueOrDefault(kvp.Key, kvp.Key),
                        workspace = kvp.Value,
                        oficina = BodegaToOficina(kvp.Key),
                        leadTimeDias = BodegasLeadTime2.Contains(kvp.Key) ? 7 : 1,
                        moqCalculo = "CEIL(avgDiario × 24) — promedio últimos 365 días incluyendo días sin venta"
                    })
            });
        }


        /* ═══════════════════════════════════════════════════════════════════════
         * GET  api/paqtana-bodegas/master-inventory/preview
         *   ?bodegaCode=B001   → vista previa sin enviar
         *   ?limit=10          → máx artículos a mostrar
         * ═══════════════════════════════════════════════════════════════════════ */
        [HttpGet("master-inventory/preview")]
        public async Task<IActionResult> PreviewInventoryBodega(
            [FromQuery] string bodegaCode = "B001",
            [FromQuery] int limit = 10)
        {
            try
            {
                if (!BodegaWorkspaceMap.TryGetValue(bodegaCode.ToUpper(), out var workspace))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Bodega '{bodegaCode}' no tiene workspace en Paqtana.",
                        disponibles = BodegaWorkspaceMap.Keys.OrderBy(b => b)
                    });
                }

                var oficina = BodegaToOficina(bodegaCode);

                // Calcular promedios diarios para esta bodega antes de leer inventario
                await using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));
                await conn.OpenAsync();

                var promedioDiario = await LeerPromedioDiarioAsync(oficina, conn);

                var items = await LeerInventarioPorBodegaAsync(bodegaCode, workspace, promedioDiario, conn);
                var muestra = items.Take(limit).ToList();
                var nombre = BodegaNombres.GetValueOrDefault(bodegaCode, bodegaCode);

                return Ok(new
                {
                    success = true,
                    organizacion = _org,
                    bodega = bodegaCode,
                    nombre,
                    workspace,
                    oficina,
                    leadTimeDias = BodegasLeadTime2.Contains(bodegaCode) ? 7 : 1,
                    moqCalculo = "CEIL(avgDiario × 24)",
                    articulosConPromedio = promedioDiario.Count,
                    totalArticulos = items.Count,
                    mostrando = muestra.Count,
                    endpointEnvio = $"PUT {BASE_URL}/{_org}/workspace/{workspace}/master_inventory?auto_calculate=true",
                    muestra
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }


        /* ═══════════════════════════════════════════════════════════════════════
         * POST  api/paqtana-bodegas/master-inventory/send-by-bodega
         *   ?bodegaCode=B001   → solo esa bodega
         *   (sin parámetro)    → TODAS las bodegas con workspace
         *
         * Lead time : Yantzaza (B023) → 7 días | resto → 1 día
         * MOQ       : CEIL(avgDiario × 24) — promedio de los últimos 365 días
         *             incluyendo días sin venta. Si sin historial → MOQ = 1.
         * Stock real: pkgeneral.f_articulo_existencia − pkgventas.f_articulo_reservado
         * ═══════════════════════════════════════════════════════════════════════ */
        [HttpPost("master-inventory/send-by-bodega")]
        public async Task<IActionResult> SendInventoryByBodega(
            [FromQuery] string? bodegaCode = null)
        {
            try
            {
                var bodegasAEnviar = string.IsNullOrEmpty(bodegaCode)
                    ? BodegaWorkspaceMap.Keys.OrderBy(b => b).ToList()
                    : new List<string> { bodegaCode.ToUpper() };

                if (!string.IsNullOrEmpty(bodegaCode)
                    && !BodegaWorkspaceMap.ContainsKey(bodegaCode))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Bodega '{bodegaCode}' no tiene workspace en Paqtana.",
                        disponibles = BodegaWorkspaceMap
                            .OrderBy(kvp => kvp.Key)
                            .Select(kvp => new
                            {
                                bodega = kvp.Key,
                                nombre = BodegaNombres.GetValueOrDefault(kvp.Key, kvp.Key),
                                workspace = kvp.Value
                            })
                    });
                }

                var totalEnviados = 0;
                var errores = new List<string>();
                var resumenEnvios = new List<object>();

                Console.WriteLine($"\n>>> ═══════════════════════════════════════════════");
                Console.WriteLine($">>> [bodegas-vehicentro] INVENTARIO — {bodegasAEnviar.Count} bodega(s)");
                Console.WriteLine($">>> MOQ = CEIL(avgDiario × 24) | período = últimos 365 días");
                Console.WriteLine($">>> ═══════════════════════════════════════════════");

                foreach (var bodega in bodegasAEnviar)
                {
                    if (!BodegaWorkspaceMap.TryGetValue(bodega, out var workspace))
                    {
                        Console.WriteLine($">>> ⚠️  {bodega}: sin workspace, omitida");
                        continue;
                    }

                    var nombre = BodegaNombres.GetValueOrDefault(bodega, bodega);
                    var leadTime = BodegasLeadTime2.Contains(bodega) ? 7 : 2;
                    var oficina = BodegaToOficina(bodega);

                    Console.WriteLine($"\n>>> 📦 {bodega} ({nombre}) → {workspace}");
                    Console.WriteLine($">>> ⏱️  Lead time: {leadTime} día(s)");

                    // ── UNA sola conexión Oracle por bodega (evita agotamiento del pool) ──
                    await using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));
                    await conn.OpenAsync();

                    // ── 1. Calcular promedio diario de ventas para esta oficina ──────
                    var promedioDiario = await LeerPromedioDiarioAsync(oficina, conn);

                    // ── 2. Leer inventario aplicando MOQ dinámico ───────────────────
                    var items = await LeerInventarioPorBodegaAsync(bodega, workspace, promedioDiario, conn);

                    if (!items.Any())
                    {
                        Console.WriteLine($">>> ℹ️  Sin stock para {bodega}");
                        resumenEnvios.Add(new
                        {
                            bodega,
                            nombre,
                            workspace,
                            leadTimeDias = leadTime,
                            articulosConPromedio = promedioDiario.Count,
                            articulosEnviados = 0,
                            exitoso = true,
                            mensaje = "Sin artículos con stock",
                            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                        });
                        continue;
                    }

                    Console.WriteLine($">>> ✅ {items.Count} artículos leídos");

                    // ── 3. Enviar al workspace específico de Paqtana ────────────────
                    var resultado = await EnviarAlWorkspaceAsync(workspace, items);
                    totalEnviados += resultado.enviados;
                    if (resultado.error != null)
                        errores.Add($"[{bodega}→{workspace}] {resultado.error}");

                    resumenEnvios.Add(new
                    {
                        bodega,
                        nombre,
                        workspace,
                        leadTimeDias = leadTime,
                        articulosConPromedio = promedioDiario.Count,
                        articulosLeidos = items.Count,
                        articulosEnviados = resultado.enviados,
                        tiempoSegundos = resultado.segundos,
                        exitoso = resultado.error == null,
                        error = resultado.error,
                        timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });

                    await Task.Delay(1500);
                }

                Console.WriteLine($"\n>>> ═══════════════════════════════════════════════");
                Console.WriteLine($">>> COMPLETADO: {totalEnviados} artículos | {errores.Count} error(es)");
                Console.WriteLine($">>> ═══════════════════════════════════════════════\n");

                return Ok(new
                {
                    success = errores.Count == 0,
                    organizacion = _org,
                    message = errores.Count == 0
                        ? $"✅ {totalEnviados} artículos enviados en {bodegasAEnviar.Count} bodega(s)"
                        : $"⚠️ {totalEnviados} artículos enviados con {errores.Count} error(es)",
                    bodegaFiltro = bodegaCode ?? "TODAS",
                    bodegasProcesadas = bodegasAEnviar.Count,
                    totalArticulosEnviados = totalEnviados,
                    resumenEnvios,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error interno: {ex.Message}",
                    details = ex.ToString()
                });
            }
        }


        /* ═══════════════════════════════════════════════════════════════════════
         * POST  api/paqtana-bodegas/historical-demand/send-by-bodega
         *   ?bodegaCode=B001   → solo esa bodega
         *   ?batchSize=500     → artículos por lote
         *   (sin parámetro)    → TODAS las bodegas con workspace
         *
         * Consulta directamente ven_ventas filtrado por vnta_oficina.
         * No requiere SP_CREAR_VISTA_PIVOT ni la vista pivot.
         * ═══════════════════════════════════════════════════════════════════════ */
        [HttpPost("historical-demand/send-by-bodega")]
        public async Task<IActionResult> SendDemandByBodega(
            [FromQuery] string? bodegaCode = null,
            [FromQuery] int batchSize = 500)
        {
            try
            {
                var bodegasAEnviar = string.IsNullOrEmpty(bodegaCode)
                    ? BodegaWorkspaceMap.Keys.OrderBy(b => b).ToList()
                    : new List<string> { bodegaCode.ToUpper() };

                if (!string.IsNullOrEmpty(bodegaCode)
                    && !BodegaWorkspaceMap.ContainsKey(bodegaCode))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = $"Bodega '{bodegaCode}' no tiene workspace en Paqtana."
                    });
                }

                var fechaInicio = new DateTime(2025, 1, 1);
                var fechaFin = DateTime.Today;
                var totalEnviados = 0;
                var errores = new List<string>();
                var resumenEnvios = new List<object>();

                Console.WriteLine($"\n>>> ═══════════════════════════════════════════════");
                Console.WriteLine($">>> [bodegas-vehicentro] DEMANDA — {bodegasAEnviar.Count} bodega(s)");
                Console.WriteLine($">>> Rango: {fechaInicio:dd/MM/yyyy} → {fechaFin:dd/MM/yyyy}");
                Console.WriteLine($">>> ═══════════════════════════════════════════════");

                foreach (var bodega in bodegasAEnviar)
                {
                    if (!BodegaWorkspaceMap.TryGetValue(bodega, out var workspace))
                    {
                        Console.WriteLine($">>> ⚠️  {bodega}: sin workspace, omitida");
                        continue;
                    }

                    var nombre = BodegaNombres.GetValueOrDefault(bodega, bodega);
                    var oficina = BodegaToOficina(bodega);
                    Console.WriteLine($"\n>>> 📊 {bodega} ({nombre}) oficina={oficina} → {workspace}");

                    var items = await LeerDemandaPorBodegaAsync(
                        oficina, workspace, nombre, fechaInicio, fechaFin);

                    if (!items.Any())
                    {
                        Console.WriteLine($">>> ℹ️  Sin demanda para {bodega}");
                        resumenEnvios.Add(new
                        {
                            bodega,
                            nombre,
                            workspace,
                            oficina,
                            articulosConDemanda = 0,
                            articulosEnviados = 0,
                            exitoso = true,
                            mensaje = "Sin ventas en el período",
                            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                        });
                        continue;
                    }

                    Console.WriteLine($">>> ✅ {items.Count} artículos con demanda");

                    // Enviar en lotes
                    var totalLotes = (int)Math.Ceiling((double)items.Count / batchSize);
                    var articulosEnviadosBodega = 0;
                    var erroresBodega = new List<string>();

                    for (int i = 0; i < items.Count; i += batchSize)
                    {
                        var lote = items.Skip(i).Take(batchSize).ToList();
                        var nLote = (i / batchSize) + 1;
                        var url = $"{_baseUrl}/{_org}/historical_demand?auto_calculate=true";

                        Console.WriteLine($">>> 📤 Lote {nLote}/{totalLotes}: {lote.Count} artículos");

                        try
                        {
                            var payload = new { data = lote };
                            var response = await _http.PostAsJsonAsync(url, payload);
                            var body = await response.Content.ReadAsStringAsync();

                            if (response.IsSuccessStatusCode)
                            {
                                articulosEnviadosBodega += lote.Count;
                                Console.WriteLine($">>> ✅ Lote {nLote}/{totalLotes} OK");
                            }
                            else
                            {
                                var err = $"Lote {nLote}: {response.StatusCode} — {body}";
                                erroresBodega.Add(err);
                                Console.WriteLine($">>> ❌ {err}");
                            }
                        }
                        catch (Exception ex)
                        {
                            erroresBodega.Add($"Lote {nLote}: {ex.Message}");
                            Console.WriteLine($">>> ❌ Excepción lote {nLote}: {ex.Message}");
                        }

                        if (i + batchSize < items.Count)
                            await Task.Delay(1000);
                    }

                    totalEnviados += articulosEnviadosBodega;
                    errores.AddRange(erroresBodega);
                    resumenEnvios.Add(new
                    {
                        bodega,
                        nombre,
                        workspace,
                        oficina,
                        articulosConDemanda = items.Count,
                        articulosEnviados = articulosEnviadosBodega,
                        lotes = totalLotes,
                        exitoso = !erroresBodega.Any(),
                        errores = erroresBodega.Any() ? erroresBodega : null,
                        timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });

                    await Task.Delay(1500);
                }

                Console.WriteLine($"\n>>> ═══════════════════════════════════════════════");
                Console.WriteLine($">>> COMPLETADO: {totalEnviados} artículos | {errores.Count} error(es)");
                Console.WriteLine($">>> ═══════════════════════════════════════════════\n");

                return Ok(new
                {
                    success = errores.Count == 0,
                    organizacion = _org,
                    message = errores.Count == 0
                        ? $"✅ {totalEnviados} artículos de demanda enviados en {bodegasAEnviar.Count} bodega(s)"
                        : $"⚠️ {totalEnviados} artículos enviados con {errores.Count} error(es)",
                    bodegaFiltro = bodegaCode ?? "TODAS",
                    bodegasProcesadas = bodegasAEnviar.Count,
                    rangoFechas = $"01/01/2025 — {fechaFin:dd/MM/yyyy}",
                    totalArticulosEnviados = totalEnviados,
                    resumenEnvios,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error interno: {ex.Message}",
                    details = ex.ToString()
                });
            }
        }


        // ═══════════════════════════════════════════════════════════════════════
        // HELPERS PRIVADOS
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Calcula la cantidad promedio diaria vendida por artículo para una oficina.
        ///
        /// Fórmula : avgDiario = totalVendido / totalDias
        /// Período  : exactamente 1 año hacia atrás desde hoy (365 días).
        /// El divisor incluye TODOS los días del período, incluyendo días sin venta,
        /// para reflejar la demanda real diaria y no sobreestimar artículos esporádicos.
        /// </summary>
        private async Task<Dictionary<string, decimal>> LeerPromedioDiarioAsync(
            string oficinaCod,
            OracleConnection conn)  // ← conexión compartida: evita agotamiento del pool
        {
            var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

            var fechaInicio = DateTime.Today.AddYears(-1); // exactamente 1 año atrás
            var fechaFin = DateTime.Today;
            var totalDias = (fechaFin - fechaInicio).Days; // 365 — incluye días sin venta

            const string sql = @"
SELECT
    dm.artl_articulo                         AS codigo,
    SUM(dm.cantidad)                         AS total_vendido,
    ROUND(SUM(dm.cantidad) / :total_dias, 4) AS avg_diario
FROM ven_ventas v
JOIN alm_detamovi dm
    ON  dm.vnta_compania  = v.ofcn_compania
    AND dm.vnta_oficina   = v.ofcn_oficina
    AND dm.vnta_serie     = v.serie
    AND dm.vnta_numero    = v.numero
    AND dm.vnta_tipocomp  = v.tpcm_tipocomp
WHERE v.egen_estado                IN ('VG', 'CA')
  AND dm.entrsali                   = 'S'
  AND dm.nccl_numero               IS NULL
  AND SUBSTR(dm.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
  AND v.ofcn_oficina                = :oficina
  AND v.fecha BETWEEN :fechaIni AND :fechaFin
GROUP BY dm.artl_articulo
HAVING SUM(dm.cantidad) > 0";

            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add("total_dias", totalDias);
            cmd.Parameters.Add("oficina", oficinaCod);
            cmd.Parameters.Add("fechaIni", OracleDbType.Date).Value = fechaInicio;
            cmd.Parameters.Add("fechaFin", OracleDbType.Date).Value = fechaFin;
            cmd.CommandTimeout = 180;

            Console.WriteLine(
                $"   📊 Promedio diario: oficina={oficinaCod} | " +
                $"{fechaInicio:dd/MM/yyyy}–{fechaFin:dd/MM/yyyy} | " +
                $"totalDias={totalDias}");

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                var codigo = OracleToString(rd, 0);
                var avgDiario = OracleToDecimal(rd, 2);
                if (!string.IsNullOrWhiteSpace(codigo))
                    result[codigo] = avgDiario;
            }

            Console.WriteLine($"   ✅ {result.Count} artículos con promedio calculado");
            return result;
        }

        /// <summary>
        /// MOQ dinámico = CEIL(avgDiario × 24).
        /// Si el artículo no tiene historial de ventas en el período → MOQ = 1.
        /// Mínimo absoluto: 1.
        /// </summary>
        private static int CalcularMoq(string code, Dictionary<string, decimal> promedioDiario)
        {
            if (!promedioDiario.TryGetValue(code, out var avg) || avg <= 0)
                return 1;

            return Math.Max(1, (int)Math.Ceiling(avg * 24));
        }

        /// <summary>
        /// Lee el inventario disponible (stock real) para una bodega específica.
        /// Usa pkgeneral.f_articulo_existencia y pkgventas.f_articulo_reservado
        /// para obtener el stock en tiempo real, igual que el reporte de inventario.
        ///
        /// Lead time : Yantzaza (B023) → 7 días | resto → 1 día
        /// MOQ       : CEIL(avgDiario × 24) calculado desde promedioDiario
        /// </summary>
        private async Task<List<BodegaInventoryItem>> LeerInventarioPorBodegaAsync(
     string bodegaCode,
     string workspaceCode,
     Dictionary<string, decimal> promedioDiario,
     OracleConnection conn)
        {
            var rows = new List<BodegaInventoryItem>();
            var bodegaNombre = BodegaNombres.GetValueOrDefault(bodegaCode, bodegaCode);

            var oficinaCod = BodegaToOficina(bodegaCode);
            var leadTime = BodegasLeadTime2.Contains(bodegaCode) ? 7 : 2;

            const string sql = @"
WITH costo_prom AS (
    SELECT
        artl_articulo,
        ROUND(
            NVL(CASE WHEN SUM(existencia) = 0 THEN 0
                     ELSE SUM(existencia * costo) / SUM(existencia)
                END, 0), 2
        ) AS costo_promedio
    FROM alm_ubicacion
    GROUP BY artl_articulo
),
primera_fech_compra AS (
    SELECT dc.artl_articulo, MIN(c.fechemis) AS fecha
    FROM alm_detamovi dc
    LEFT JOIN com_compras c
        ON  c.prov_compania = dc.cmpr_compania
        AND c.prov_ceduruc  = dc.cmpr_ceduruc
        AND c.serie         = dc.cmpr_serie
        AND c.numero        = dc.cmpr_numero
        AND c.alcance       = dc.cmpr_alcance
    WHERE dc.entrsali    = 'E'
      AND dc.cmpr_numero IS NOT NULL
      AND c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
ultima_fech_compra AS (
    SELECT dc.artl_articulo, MAX(c.fechemis) AS fecha
    FROM alm_detamovi dc
    LEFT JOIN com_compras c
        ON  c.prov_compania = dc.cmpr_compania
        AND c.prov_ceduruc  = dc.cmpr_ceduruc
        AND c.serie         = dc.cmpr_serie
        AND c.numero        = dc.cmpr_numero
        AND c.alcance       = dc.cmpr_alcance
    WHERE dc.entrsali    = 'E'
      AND dc.cmpr_numero IS NOT NULL
      AND c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
total_ventas AS (
    SELECT
        dc.artl_articulo,
        dc.vnta_oficina,
        COUNT(DISTINCT dc.vnta_numero)          AS num_facturas,
        SUM(dc.cantidad)                        AS cant_total_vendida,
        ROUND(SUM(dc.valor),    2)              AS monto_total_vendido,
        ROUND(SUM(dc.valdesc),  2)              AS descuento_total_aplicado,
        ROUND(SUM(dc.valoriva), 2)              AS iva_total_generado,
        MIN(v.fecha)                            AS primera_fecha_venta,
        MAX(v.fecha)                            AS ultima_fecha_venta
    FROM alm_detamovi dc
    LEFT JOIN ven_ventas v
        ON  v.ofcn_compania = dc.vnta_compania
        AND v.ofcn_oficina  = dc.vnta_oficina
        AND v.serie         = dc.vnta_serie
        AND v.numero        = dc.vnta_numero
        AND v.tpcm_tipocomp = dc.vnta_tipocomp
    WHERE dc.entrsali    = 'S'
      AND dc.vnta_numero IS NOT NULL
      AND dc.vnta_serie  IS NOT NULL
      AND dc.vnta_oficina = :oficina
      AND v.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo, dc.vnta_oficina
),
stock_real AS (
    SELECT
        ub.artl_compania,
        ub.artl_clase,
        ub.artl_codigrup,
        ub.artl_articulo,
        ub.secc_oficina,
        ub.secc_codibode,
        pkgeneral.f_articulo_existencia(
            ub.artl_compania, ub.artl_clase, ub.artl_codigrup,
            ub.artl_articulo, SYSDATE, ub.secc_oficina)            AS stock_total,
        pkgventas.f_articulo_reservado(
            ub.artl_compania, ub.artl_clase, ub.artl_codigrup,
            ub.artl_articulo, ub.secc_oficina, ub.secc_codibode)   AS stock_reservado
    FROM alm_ubicacion ub
    WHERE ub.secc_oficina                    = :oficina
      AND SUBSTR(ub.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
),
stock_agrupado AS (
    SELECT
        artl_compania,
        artl_clase,
        artl_codigrup,
        artl_articulo,
        secc_oficina,
        SUM(GREATEST(NVL(stock_total, 0) - NVL(stock_reservado, 0), 0)) AS onHandStock
    FROM stock_real
    GROUP BY artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina
),
cant_ventas_ult_mes AS (
    SELECT dc.artl_articulo,
           NVL(SUM(dc.cantidad), 0) AS cantidad
    FROM alm_detamovi dc
    LEFT JOIN ven_ventas v
        ON  v.ofcn_compania = dc.vnta_compania
        AND v.ofcn_oficina  = dc.vnta_oficina
        AND v.serie         = dc.vnta_serie
        AND v.numero        = dc.vnta_numero
        AND v.tpcm_tipocomp = dc.vnta_tipocomp
    WHERE dc.entrsali      = 'S'
      AND dc.vnta_numero   IS NOT NULL
      AND dc.vnta_serie    IS NOT NULL
      AND dc.vnta_oficina  = :oficina
      AND v.egen_estado NOT IN ('AN')
      AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE), -1)
      AND v.fecha <  TRUNC(SYSDATE) + 1
    GROUP BY dc.artl_articulo
),
num_transferencias AS (
    SELECT dc.artl_articulo, COUNT(*) AS total_transf
    FROM alm_detamovi dc
    LEFT JOIN alm_entrasali es
        ON  es.ofcn_compania = dc.ensa_compania
        AND es.ofcn_oficina  = dc.ensa_oficina
        AND es.tpdc_tipodocu = dc.ensa_tipodocu
        AND es.numero        = dc.ensa_numero
    WHERE dc.entrsali      = 'S'
      AND dc.ensa_tipodocu = 'TE'
      AND es.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
)
SELECT
    TRIM(sa.artl_articulo)                                                      AS code,                      -- 0
    TRIM(ar.nombre)                                                             AS description,               -- 1
    NVL(cp.costo_promedio, 0)                                                   AS unitCost,                  -- 2
    sa.onHandStock                                                              AS onHandStock,               -- 3
    TRIM(sa.artl_clase)                                                         AS clase_id,                  -- 4
    TRIM(sa.artl_codigrup)                                                      AS grupo_id,                  -- 5
    TRIM(ar.licp_codigo)                                                        AS linea_comp_id,             -- 6
    CASE
        WHEN sa.onHandStock > 0 AND NVL(tv.cant_total_vendida,0) > 0 THEN 'CON STOCK Y VENTAS'
        WHEN sa.onHandStock > 0 AND NVL(tv.cant_total_vendida,0) = 0 THEN 'CON STOCK SIN VENTAS'
        WHEN sa.onHandStock = 0 AND NVL(tv.cant_total_vendida,0) > 0 THEN 'SIN STOCK CON VENTAS'
        ELSE 'SIN MOVIMIENTO'
    END                                                                         AS estado_articulo,           -- 7
    NVL(tv.cant_total_vendida,       0)                                         AS cant_total_vendida,        -- 8
    NVL(tv.monto_total_vendido,      0)                                         AS monto_total_vendido,       -- 9
    NVL(tv.descuento_total_aplicado, 0)                                         AS descuento_total_aplicado,  -- 10
    NVL(tv.iva_total_generado,       0)                                         AS iva_total_generado,        -- 11
    NVL(tv.num_facturas,             0)                                         AS total_facturas,            -- 12
    tv.primera_fecha_venta                                                      AS primera_fecha_venta,       -- 13
    tv.ultima_fecha_venta                                                       AS ultima_fecha_venta,        -- 14
    pcom.fecha                                                                  AS primera_fecha_compra,      -- 15
    ucom.fecha                                                                  AS ultima_fecha_compra,       -- 16
    NVL(cvum.cantidad,               0)                                         AS cant_vendida_ult_mes,      -- 17
    NVL(nt.total_transf,             0)                                         AS num_transferencias         -- 18
FROM stock_agrupado sa
JOIN alm_articulos ar
    ON  ar.grar_compania = sa.artl_compania
    AND ar.grar_clase    = sa.artl_clase
    AND ar.grar_codigrup = sa.artl_codigrup
    AND ar.articulo      = sa.artl_articulo
LEFT JOIN costo_prom           cp   ON cp.artl_articulo  = sa.artl_articulo
LEFT JOIN total_ventas         tv   ON tv.artl_articulo  = sa.artl_articulo
                                    AND tv.vnta_oficina  = sa.secc_oficina
LEFT JOIN primera_fech_compra  pcom ON pcom.artl_articulo = sa.artl_articulo
LEFT JOIN ultima_fech_compra   ucom ON ucom.artl_articulo = sa.artl_articulo
LEFT JOIN cant_ventas_ult_mes  cvum ON cvum.artl_articulo = sa.artl_articulo
LEFT JOIN num_transferencias   nt   ON nt.artl_articulo  = sa.artl_articulo
WHERE sa.onHandStock > 0
   OR NVL(tv.cant_total_vendida, 0) > 0
ORDER BY sa.artl_articulo";

            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add("oficina", oficinaCod);
            cmd.CommandTimeout = 180;

            Console.WriteLine(
                $"   📋 Oracle: bodega={bodegaCode} | oficina={oficinaCod} | workspace={workspaceCode} | leadTime={leadTime}d");

            using var rd = await cmd.ExecuteReaderAsync();
            var leidos = 0;

            while (await rd.ReadAsync())
            {
                var code = OracleToString(rd, 0);
                if (string.IsNullOrWhiteSpace(code)) continue;

                leidos++;
                var description = OracleToString(rd, 1);
                var unitCost = OracleToDecimal(rd, 2);
                var onHandStock = OracleToInt(rd, 3);
                var claseId = OracleToString(rd, 4);
                var grupoId = OracleToString(rd, 5);
                var lineaComp = OracleToString(rd, 6);
                var estadoArticulo = OracleToString(rd, 7);
                var cantTotalVendida = OracleToDecimal(rd, 8);
                var montoTotalVendido = OracleToDecimal(rd, 9);
                var descuentoTotal = OracleToDecimal(rd, 10);
                var ivaTotal = OracleToDecimal(rd, 11);
                var totalFacturas = OracleToInt(rd, 12);
                var primeraFechaVenta = OracleToString(rd, 13);
                var ultimaFechaVenta = OracleToString(rd, 14);
                var primeraFechaCompra = OracleToString(rd, 15);
                var ultimaFechaCompra = OracleToString(rd, 16);
                var cantVendidaUltMes = OracleToDecimal(rd, 17);
                var numTransferencias = OracleToInt(rd, 18);

                var moq = CalcularMoq(code, promedioDiario);

                if (leidos <= 3)
                {
                    var avg = promedioDiario.GetValueOrDefault(code, 0m);
                    Console.WriteLine(
                        $"   🔎 [{leidos}] {code} | onHand={onHandStock} | costo={unitCost} " +
                        $"| avgDiario={avg:F4} | MOQ={moq} | estado={estadoArticulo} " +
                        $"| vendidoTotal={cantTotalVendida} | ultMes={cantVendidaUltMes}");
                }

                var addCols = new List<AdditionalCol>();
                if (!string.IsNullOrWhiteSpace(claseId))
                    addCols.Add(new AdditionalCol(claseId, "CLASE_ID"));
                if (!string.IsNullOrWhiteSpace(grupoId))
                    addCols.Add(new AdditionalCol(grupoId, "GRUPO_ID"));
                if (!string.IsNullOrWhiteSpace(lineaComp))
                    addCols.Add(new AdditionalCol(lineaComp, "LINEA_COMP_ID"));
                addCols.Add(new AdditionalCol(bodegaCode, "BODEGA_ID"));
                addCols.Add(new AdditionalCol(bodegaNombre, "BODEGA_NOMBRE"));
                addCols.Add(new AdditionalCol(estadoArticulo, "ESTADO_ARTICULO"));
                addCols.Add(new AdditionalCol(cantTotalVendida.ToString(), "CANT_TOTAL_VENDIDA"));
                addCols.Add(new AdditionalCol(montoTotalVendido.ToString(), "MONTO_TOTAL_VENDIDO"));
                addCols.Add(new AdditionalCol(descuentoTotal.ToString(), "DESCUENTO_TOTAL"));
                addCols.Add(new AdditionalCol(ivaTotal.ToString(), "IVA_TOTAL"));
                addCols.Add(new AdditionalCol(totalFacturas.ToString(), "TOTAL_FACTURAS"));
                addCols.Add(new AdditionalCol(cantVendidaUltMes.ToString(), "CANT_VENDIDA_ULT_MES"));
                addCols.Add(new AdditionalCol(numTransferencias.ToString(), "NUM_TRANSFERENCIAS"));
                if (!string.IsNullOrWhiteSpace(primeraFechaVenta))
                    addCols.Add(new AdditionalCol(primeraFechaVenta, "PRIMERA_FECHA_VENTA"));
                if (!string.IsNullOrWhiteSpace(ultimaFechaVenta))
                    addCols.Add(new AdditionalCol(ultimaFechaVenta, "ULTIMA_FECHA_VENTA"));
                if (!string.IsNullOrWhiteSpace(primeraFechaCompra))
                    addCols.Add(new AdditionalCol(primeraFechaCompra, "PRIMERA_FECHA_COMPRA"));
                if (!string.IsNullOrWhiteSpace(ultimaFechaCompra))
                    addCols.Add(new AdditionalCol(ultimaFechaCompra, "ULTIMA_FECHA_COMPRA"));

                rows.Add(new BodegaInventoryItem(
                    location: bodegaNombre,
                    code: code,
                    description: description,
                    materialType: "repuestos",
                    multipleOrderQuantity: 1,
                    currency: "USD",
                    unitCost: unitCost,
                    minimumOrderQuantity: moq,
                    unitOfMeasure: "UNIT",
                    supplyLeadTime: leadTime,
                    onHandStock: onHandStock,
                    transitStock: 0,
                    openDemandOrders: 0,
                    batchIdentifier: null,
                    batchExpiryDate: null,
                    workspaceCode: workspaceCode,
                    additionalColumns: addCols));
            }

            Console.WriteLine($"   ✅ {rows.Count} artículos (con stock o con ventas)");
            return rows;
        }


        /// <summary>
        /// Lee la demanda histórica de ven_ventas filtrada por vnta_oficina.
        /// Devuelve un HistoricalDemandItem por artículo con todas sus fechas/cantidades.
        /// </summary>
        private async Task<List<BodegaDemandItem>> LeerDemandaPorBodegaAsync(
     string oficinaCod,
     string workspaceCode,
     string bodegaNombre,
     DateTime fechaInicio,
     DateTime fechaFin)
        {
            var demandaDict =
                new Dictionary<string, (List<string> dates, List<int> quantities)>(
                    StringComparer.OrdinalIgnoreCase);

            using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));
            await conn.OpenAsync();

            /* ─────────────────────────────────────────────────────────────────────
             * MEJORAS vs versión anterior:
             *   1. UNION ALL con notas de crédito → cantidad NEGATIVA
             *   2. Normalización de código: S80300572-CL → S80300572
             *   3. Cantidad neta por día: ventas - devoluciones
             *   4. Negativos incluidos: si NC > ventas en un día, se envía negativo
             *   5. Solo se descartan días con neto exactamente cero
             * ───────────────────────────────────────────────────────────────────── */
            const string sql = @"
SELECT codigo, fecha, cantidad
FROM (
    SELECT
        REGEXP_REPLACE(
            codigo,
            '(\.CL|-CL|CLA|CL)$',
            '',
            1, 1, 'i'
        )               AS codigo,
        fecha,
        SUM(cantidad)   AS cantidad
    FROM (

        -- ── VENTAS NORMALES → cantidad POSITIVA ──────────────────────────
        SELECT
            dm.artl_articulo    AS codigo,
            TRUNC(v.fecha)      AS fecha,
            dm.cantidad         AS cantidad
        FROM ven_ventas v
        JOIN alm_detamovi dm
            ON  dm.vnta_compania  = v.ofcn_compania
            AND dm.vnta_oficina   = v.ofcn_oficina
            AND dm.vnta_serie     = v.serie
            AND dm.vnta_numero    = v.numero
            AND dm.vnta_tipocomp  = v.tpcm_tipocomp
        WHERE v.egen_estado                IN ('VG', 'CA')
          AND dm.entrsali                   = 'S'
          AND dm.nccl_numero               IS NULL
          AND SUBSTR(dm.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
          AND v.ofcn_oficina                = :oficina
          AND v.fecha BETWEEN :fechaIni AND :fechaFin

        UNION ALL

        -- ── NOTAS DE CRÉDITO → cantidad NEGATIVA (devoluciones) ─────────
        SELECT
            dm.artl_articulo    AS codigo,
            TRUNC(nc.fecha)     AS fecha,
            -dm.cantidad        AS cantidad
        FROM PRD.VEN_NOTACRED nc
        JOIN alm_detamovi dm
            ON  dm.nccl_compania  = nc.ofcn_compania
            AND dm.nccl_oficina   = nc.ofcn_oficina
            AND dm.nccl_serie     = nc.serie
            AND dm.nccl_numero    = nc.numero
        WHERE nc.egen_estado                IN ('VG', 'CA')
          AND SUBSTR(dm.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
          AND nc.ofcn_oficina               = :oficina
          AND nc.fecha BETWEEN :fechaIni AND :fechaFin

    )
    GROUP BY
        REGEXP_REPLACE(codigo, '(\.CL|-CL|CLA|CL)$', '', 1, 1, 'i'),
        fecha
)
WHERE cantidad <> 0         -- excluye solo días con neto exactamente cero
ORDER BY codigo, fecha";

            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add("oficina", oficinaCod);
            cmd.Parameters.Add("fechaIni", OracleDbType.Date).Value = fechaInicio;
            cmd.Parameters.Add("fechaFin", OracleDbType.Date).Value = fechaFin;
            cmd.CommandTimeout = 300;

            Console.WriteLine(
                $"   📋 Oracle demanda: oficina={oficinaCod} | " +
                $"{fechaInicio:dd/MM/yyyy}–{fechaFin:dd/MM/yyyy} " +
                $"(ventas netas + notas de crédito)");

            using var rd = await cmd.ExecuteReaderAsync();

            var totalFilas = 0;
            var totalNegativ = 0;

            while (await rd.ReadAsync())
            {
                var codigo = OracleToString(rd, 0);
                if (string.IsNullOrWhiteSpace(codigo)) continue;

                var fecha = rd.GetDateTime(1).ToString("yyyy-MM-dd");
                var cantidad = Convert.ToInt32(rd.GetValue(2));   // soporta negativos correctamente

                if (cantidad < 0) totalNegativ++;

                if (!demandaDict.TryGetValue(codigo, out var entry))
                {
                    entry = (new List<string>(), new List<int>());
                    demandaDict[codigo] = entry;
                }

                entry.dates.Add(fecha);
                entry.quantities.Add(cantidad);
                totalFilas++;
            }

            var items = demandaDict
                .Select(kvp => new BodegaDemandItem(
                    location: bodegaNombre,
                    code: kvp.Key,
                    workspaceCode: workspaceCode,
                    dates: kvp.Value.dates,
                    quantities: kvp.Value.quantities))
                .ToList();

            Console.WriteLine(
                $"   ✅ {items.Count} artículos | {totalFilas} registros | " +
                $"{totalNegativ} registros negativos (NC > ventas) | oficina {oficinaCod}");

            return items;
        }



        /// <summary>
        /// Envía todos los items al endpoint workspace-específico de Paqtana.
        /// URL: {baseUrl}/{org}/workspace/{workspace}/master_inventory?auto_calculate=true
        /// </summary>
        private async Task<(int enviados, double segundos, string? error)>
            EnviarAlWorkspaceAsync(string workspace, List<BodegaInventoryItem> items)
        {
            var url = $"{_baseUrl}/{_org}/workspace/{workspace}/master_inventory?auto_calculate=true";
            var inicio = DateTime.Now;

            Console.WriteLine($"   🚀 Enviando {items.Count} artículos → {url}");

            try
            {
                var payload = new { data = items };
                var response = await _http.PutAsJsonAsync(url, payload);
                var body = await response.Content.ReadAsStringAsync();
                var secs = (DateTime.Now - inicio).TotalSeconds;

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"   ✅ ÉXITO {items.Count} artículos | {secs:F2}s");
                    return (items.Count, Math.Round(secs, 2), null);
                }

                var err = $"{response.StatusCode} — {body}";
                Console.WriteLine($"   ❌ ERROR: {err}");

                // Mostrar errores de validación si los hay
                try
                {
                    var json = JsonSerializer.Deserialize<JsonElement>(body);
                    if (json.TryGetProperty("operation_info", out var opInfo) &&
                        opInfo.TryGetProperty("validation_error", out var valErr))
                    {
                        var count = 0;
                        foreach (var prop in valErr.EnumerateObject())
                        {
                            Console.WriteLine($"      • {prop.Name}: {prop.Value}");
                            if (++count >= 5) break;
                        }
                    }
                }
                catch { /* ignorar errores al parsear el error */ }

                return (0, Math.Round(secs, 2), err);
            }
            catch (Exception ex)
            {
                var secs = (DateTime.Now - inicio).TotalSeconds;
                Console.WriteLine($"   ❌ EXCEPCIÓN: {ex.Message}");
                return (0, Math.Round(secs, 2), ex.Message);
            }
        }


        // ═══════════════════════════════════════════════════════════════════════
        // DTOs  (propios del controlador para no mezclar con PaqtanaController)
        // ═══════════════════════════════════════════════════════════════════════

        public record BodegaInventoryItem(
            string location,
            string code,
            string description,
            string materialType,
            int multipleOrderQuantity,
            string currency,
            decimal unitCost,
            int minimumOrderQuantity,
            string unitOfMeasure,
            int supplyLeadTime,
            int onHandStock,
            int transitStock,
            int openDemandOrders,
            string? batchIdentifier,
            string? batchExpiryDate,
            string workspaceCode,
            List<AdditionalCol> additionalColumns);

        public record AdditionalCol(string content, string name);

        public record BodegaDemandItem(
            string location,
            string code,
            string workspaceCode,
            List<string> dates,
            List<int> quantities);


        // ═══════════════════════════════════════════════════════════════════════
        // HELPERS de conversión de tipos Oracle
        // ═══════════════════════════════════════════════════════════════════════

        private static int OracleToInt(IDataReader rd, int index, int def = 0)
        {
            try
            {
                if (rd.IsDBNull(index)) return def;
                return Convert.ToInt32(Math.Truncate(Convert.ToDecimal(rd.GetValue(index))));
            }
            catch { return def; }
        }

        private static decimal OracleToDecimal(IDataReader rd, int index, decimal def = 0m)
        {
            try
            {
                if (rd.IsDBNull(index)) return def;
                return Convert.ToDecimal(rd.GetValue(index));
            }
            catch { return def; }
        }

        private static string OracleToString(IDataReader rd, int index, string def = "")
        {
            try
            {
                if (rd.IsDBNull(index)) return def;
                return rd.GetString(index)?.Trim() ?? def;
            }
            catch { return def; }
        }
    }
}