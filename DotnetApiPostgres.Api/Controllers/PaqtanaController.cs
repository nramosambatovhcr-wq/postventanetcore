using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Data;
using Npgsql;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaqtanaController : ControllerBase
    {
        private readonly HttpClient _http;
        private readonly string _org;
        private readonly string _jwt;
        private readonly string _baseUrl;
        private readonly IConfiguration _cfg;
        private readonly string _pgConn;
        private readonly string _oracleCs;

        public PaqtanaController(IHttpClientFactory http, IConfiguration cfg)
        {
            _http = http.CreateClient("paqtana");
            _cfg = cfg;
            _org = cfg["Paqtana:OrgSlug"];
            _jwt = cfg["Paqtana:Jwt"];
            _baseUrl = cfg["Paqtana:BaseUrl"];
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _jwt);
            _http.Timeout = TimeSpan.FromMinutes(10);
            _pgConn = cfg.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta 'DefaultConnection' en ConnectionStrings");
            _oracleCs = cfg.GetConnectionString("OracleVHCR")
                ?? throw new InvalidOperationException("Falta 'OracleVHCR' en ConnectionStrings");
        }

        [HttpGet("master-inventory/preview")]
        public async Task<IActionResult> PreviewInventoryData(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] int limit = 5,
            CancellationToken ct = default)
        {
            try
            {
                var lista = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay inventario para mostrar." });

                var muestra = lista.Take(limit).ToList();

                return Ok(new
                {
                    success = true,
                    message = $"Vista previa de {muestra.Count} de {lista.Count} artículos totales",
                    workspace = workspaceCode ?? "TODOS",
                    totalArticulosDisponibles = lista.Count,
                    muestraDeArticulos = muestra,
                    explicacion = new
                    {
                        formatoEnvio = new
                        {
                            endpoint = $"{_baseUrl}/{_org}/master_inventory?auto_calculate=true",
                            metodo = "PUT",
                            estructura = "{ data: [ array de items ] }"
                        },
                        camposPrincipales = new
                        {
                            location = "Ubicación del inventario (siempre 'nacional')",
                            code = "Código del artículo (SKU)",
                            description = "Descripción del artículo",
                            unitCost = "Costo unitario en USD",
                            onHandStock = "Stock disponible actual",
                            supplyLeadTime = "Tiempo de entrega en días",
                            workspaceCode = "Código del workspace asignado"
                        },
                        columnasAdicionales = new
                        {
                            CLASE_ID = "Clasificación de clase del artículo",
                            GRUPO_ID = "Clasificación de grupo del artículo",
                            LINEA_COMP_ID = "Línea de competencia del artículo",
                            VENDIDO_ULTIMO_MES = "🆕 Cantidad vendida en los últimos 30 días",
                            VENDIDO_2025 = "🆕 Total vendido durante todo el año 2025",
                            VENDIDO_2026_ACTUAL = "🆕 Total vendido en 2026 hasta la fecha actual (se actualiza diariamente)"
                        },
                        usoDatos = new
                        {
                            analisisDemanda = "Las columnas de ventas permiten análisis de tendencias",
                            ejemploAnalisis = muestra.Any() ? new
                            {
                                articulo = muestra.First().code,
                                ultimoMes = muestra.First().additionalColumns.FirstOrDefault(c => c.name == "VENDIDO_ULTIMO_MES")?.content ?? "0",
                                total2025 = muestra.First().additionalColumns.FirstOrDefault(c => c.name == "VENDIDO_2025")?.content ?? "0",
                                total2026 = muestra.First().additionalColumns.FirstOrDefault(c => c.name == "VENDIDO_2026_ACTUAL")?.content ?? "0",
                                interpretacion = "Compara la demanda del último mes vs promedio anual 2025 para detectar tendencias"
                            } : null
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error al obtener vista previa: {ex.Message}", details = ex.ToString() });
            }
        }

        [HttpGet("master-inventory/preview-payload")]
        public async Task<IActionResult> PreviewPayload(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] bool soloConStock = false,
            CancellationToken ct = default)
        {
            try
            {
                if (pageSize > 10000) pageSize = 10000;
                if (page < 1) page = 1;

                var lista = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay artículos para el filtro indicado." });

                if (soloConStock)
                    lista = lista.Where(x => x.onHandStock > 0).ToList();

                var resumenPorWorkspace = lista
                    .GroupBy(x => x.workspaceCode)
                    .OrderByDescending(g => g.Count())
                    .Select(g => new
                    {
                        workspace = g.Key,
                        totalArticulos = g.Count(),
                        conStock = g.Count(x => x.onHandStock > 0),
                        sinStock = g.Count(x => x.onHandStock == 0),
                        conTransit = g.Count(x => x.transitStock > 0),
                        stockTotalUnid = g.Sum(x => x.onHandStock),
                        transitTotalUnid = g.Sum(x => x.transitStock),
                        urlEnvio = $"{_baseUrl}/{_org}/master_inventory?auto_calculate=true"
                    })
                    .ToList();

                var totalArticulos = lista.Count;
                var totalPaginas = (int)Math.Ceiling((double)totalArticulos / pageSize);
                var paginaActual = Math.Min(page, totalPaginas);
                var itemsPagina = lista.Skip((paginaActual - 1) * pageSize).Take(pageSize).ToList();
                var payloadEjemplo = new { data = itemsPagina };

                return Ok(new
                {
                    success = true,
                    resumen = new
                    {
                        filtroWorkspace = workspaceCode ?? "TODOS",
                        soloConStock,
                        totalArticulos,
                        totalPaginas,
                        paginaActual,
                        articulosEnEstaPagina = itemsPagina.Count,
                        paginaSiguiente = paginaActual < totalPaginas
                            ? $"/api/paqtana/master-inventory/preview-payload?workspaceCode={workspaceCode}&page={paginaActual + 1}&pageSize={pageSize}"
                            : null
                    },
                    distribucionPorWorkspace = resumenPorWorkspace,
                    validaciones = new
                    {
                        articulosSinCodigo = lista.Count(x => string.IsNullOrWhiteSpace(x.code)),
                        articulosSinCosto = lista.Count(x => x.unitCost == 0),
                        articulosStockNeg = lista.Count(x => x.onHandStock < 0),
                        articulosSinWorkspace = lista.Count(x => x.workspaceCode == "otro"),
                        alertas = new List<string>()
                            .Concat(lista.Count(x => x.unitCost == 0) > 0 ? new[] { $"⚠️  {lista.Count(x => x.unitCost == 0)} artículos con costo = 0" } : Array.Empty<string>())
                            .Concat(lista.Count(x => x.workspaceCode == "otro") > 0 ? new[] { $"⚠️  {lista.Count(x => x.workspaceCode == "otro")} artículos caerán en workspace 'otro'" } : Array.Empty<string>())
                            .Concat(lista.Count(x => x.onHandStock < 0) > 0 ? new[] { $"🚨 {lista.Count(x => x.onHandStock < 0)} artículos con stock negativo" } : Array.Empty<string>())
                            .ToList()
                    },
                    payload = payloadEjemplo
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error al generar preview: {ex.Message}", details = ex.ToString() });
            }
        }

        [HttpGet("master-inventory/analyze-sinotruk")]
        public async Task<IActionResult> AnalyzeSinotrukPesados(CancellationToken ct = default)
        {
            try
            {
                var lista = await LeerInventarioDesdeVistaConsolidadaAsync(null, ct);
                var sinotrukItems = lista.Where(x => x.additionalColumns.Any(c => c.name == "CLASE_ID" && c.content == "IR02SNCA")).ToList();

                if (!sinotrukItems.Any())
                    return Ok(new { success = true, message = "No se encontraron artículos de Sinotruk Pesados (CLASE=IR02SNCA)" });

                var grupoE5p6 = sinotrukItems.Where(x => x.workspaceCode == "e5p6").ToList();
                var grupoClxl = sinotrukItems.Where(x => x.workspaceCode == "clxl").ToList();
                var grupoOtro = sinotrukItems.Where(x => x.workspaceCode == "otro").ToList();

                return Ok(new
                {
                    success = true,
                    message = $"Análisis de {sinotrukItems.Count} artículos Sinotruk Pesados",
                    resumen = new { totalSinotruk = sinotrukItems.Count, e5p6_grupo1 = grupoE5p6.Count, clxl_grupo2 = grupoClxl.Count, otro = grupoOtro.Count },
                    e5p6_detalles = new
                    {
                        workspace = "e5p6",
                        nombre = "Sinotruk Pesados - Grupo 1",
                        cantidad = grupoE5p6.Count,
                        gruposIncluidos = new[] { "ACC", "CBN", "CHS", "DFR", "FLT", "FRN", "HRR", "MTR+L03" },
                        distribucionPorGrupo = grupoE5p6.GroupBy(x => x.additionalColumns.FirstOrDefault(c => c.name == "GRUPO_ID")?.content ?? "SIN_GRUPO").Select(g => new { grupo = g.Key, cantidad = g.Count(), ejemplos = g.Take(2).Select(item => new { code = item.code, description = item.description, linea = item.additionalColumns.FirstOrDefault(c => c.name == "LINEA_COMP_ID")?.content, stock = item.onHandStock }).ToList() }).OrderByDescending(x => x.cantidad).ToList(),
                        muestraCompleta = grupoE5p6.Take(3).ToList()
                    },
                    clxl_detalles = new
                    {
                        workspace = "clxl",
                        nombre = "Sinotruk Pesados - Grupo 2",
                        cantidad = grupoClxl.Count,
                        gruposIncluidos = new[] { "SEL", "SUS", "TRN", "MTR+L01/L02/L04" },
                        distribucionPorGrupo = grupoClxl.GroupBy(x => x.additionalColumns.FirstOrDefault(c => c.name == "GRUPO_ID")?.content ?? "SIN_GRUPO").Select(g => new { grupo = g.Key, cantidad = g.Count(), ejemplos = g.Take(2).Select(item => new { code = item.code, description = item.description, linea = item.additionalColumns.FirstOrDefault(c => c.name == "LINEA_COMP_ID")?.content, stock = item.onHandStock }).ToList() }).OrderByDescending(x => x.cantidad).ToList(),
                        muestraCompleta = grupoClxl.Take(3).ToList()
                    },
                    otro_detalles = grupoOtro.Any() ? new { workspace = "otro", nombre = "Sin clasificación específica", cantidad = grupoOtro.Count, distribucionPorGrupo = grupoOtro.GroupBy(x => x.additionalColumns.FirstOrDefault(c => c.name == "GRUPO_ID")?.content ?? "SIN_GRUPO").Select(g => new { grupo = g.Key, cantidad = g.Count(), razon = "⚠️ Este grupo no está en ninguna de las reglas de e5p6 o clxl" }).ToList() } : null,
                    reglasAplicadas = new { e5p6 = new { regla1 = "CLASE=IR02SNCA AND GRUPO IN (ACC, CBN, CHS, DFR, FLT, FRN, HRR)", regla2 = "CLASE=IR02SNCA AND GRUPO=MTR AND LINEA_COMPETENCIA=L03" }, clxl = new { regla1 = "CLASE=IR02SNCA AND GRUPO IN (SEL, SUS, TRN)", regla2 = "CLASE=IR02SNCA AND GRUPO=MTR AND LINEA_COMPETENCIA IN (L01, L02, L04)" } }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error al analizar Sinotruk: {ex.Message}", details = ex.ToString() });
            }
        }

        [HttpPost("master-inventory/oracle")]
        public async Task<IActionResult> SendInventoryFromOracle(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] int batchSizePesados = 7000,
            CancellationToken ct = default)
        {
            try
            {
                var lista = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay inventario para enviar." });

                Console.WriteLine($">>> Total artículos de inventario a enviar: {lista.Count}");

                var workspacesSimples = new[] { "zh66", "fl27", "7xvc", "vogv", "c1x1", "wpkq", "qjaf", "rl6p" };
                var workspacePesados1 = "e5p6";
                var workspacePesados2 = "y08y";

                var articulosPorWorkspace = new Dictionary<string, List<MasterInventoryItem>>();
                foreach (var ws in workspacesSimples)
                {
                    var items = lista.Where(x => x.workspaceCode == ws).ToList();
                    if (items.Any()) articulosPorWorkspace[ws] = items;
                }

                var articulosPesados1 = lista.Where(x => x.workspaceCode == workspacePesados1).ToList();
                var articulosPesados2 = lista.Where(x => x.workspaceCode == workspacePesados2).ToList();
                var workspacesConocidos = workspacesSimples.Concat(new[] { workspacePesados1, workspacePesados2 }).ToArray();
                var articulosOtros = lista.Where(x => !workspacesConocidos.Contains(x.workspaceCode)).GroupBy(x => x.workspaceCode).ToDictionary(g => g.Key, g => g.ToList());

                var totalEnviados = 0;
                var errores = new List<string>();
                var resumenEnvios = new List<object>();

                foreach (var ws in workspacesSimples)
                {
                    if (!articulosPorWorkspace.ContainsKey(ws)) continue;
                    var resultado = await EnviarLoteCompleto(ws, articulosPorWorkspace[ws], 1, 1);
                    totalEnviados += resultado.articulosEnviados;
                    if (resultado.error != null) errores.Add(resultado.error);
                    resumenEnvios.Add(resultado.resumen);
                    await Task.Delay(1500);
                }

                if (articulosPesados1.Any())
                {
                    var r = await EnviarWorkspacePesado(workspacePesados1, articulosPesados1, batchSizePesados);
                    totalEnviados += r.totalEnviados; errores.AddRange(r.errores); resumenEnvios.AddRange(r.resumenes);
                    await Task.Delay(2000);
                }

                if (articulosPesados2.Any())
                {
                    var r = await EnviarWorkspacePesado(workspacePesados2, articulosPesados2, batchSizePesados);
                    totalEnviados += r.totalEnviados; errores.AddRange(r.errores); resumenEnvios.AddRange(r.resumenes);
                    await Task.Delay(2000);
                }

                foreach (var kvp in articulosOtros)
                {
                    var resultado = await EnviarLoteCompleto(kvp.Key, kvp.Value, 1, 1);
                    totalEnviados += resultado.articulosEnviados;
                    if (resultado.error != null) errores.Add(resultado.error);
                    resumenEnvios.Add(resultado.resumen);
                    await Task.Delay(1500);
                }

                return Ok(new
                {
                    success = errores.Count == 0,
                    message = errores.Count == 0 ? $"✅ Inventario enviado exitosamente: {totalEnviados}/{lista.Count} artículos" : $"⚠️ Proceso completado con errores: {totalEnviados}/{lista.Count} artículos enviados",
                    workspace = workspaceCode ?? "TODOS",
                    totalArticulos = lista.Count,
                    articulosEnviados = totalEnviados,
                    batchSizePesados,
                    resumenEnvios,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}", details = ex.ToString() });
            }
        }

        private async Task<(int articulosEnviados, string? error, object resumen)> EnviarLoteCompleto(string workspace, List<MasterInventoryItem> items, int numeroLote, int totalLotes, CancellationToken ct = default)
        {
            Console.WriteLine($">>> 📦 Workspace: {workspace} | Lote {numeroLote}/{totalLotes}: {items.Count} artículos");
            var payload = new { data = items };
            var url = $"{_baseUrl}/{_org}/master_inventory?auto_calculate=true";
            try
            {
                var response = await _http.PutAsJsonAsync(url, payload);
                var responseBody = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($">>> ✅ ÉXITO: {items.Count} artículos enviados\n");
                    return (items.Count, null, new { workspace, lote = $"{numeroLote}/{totalLotes}", articulosEnviados = items.Count, exitoso = true, timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") });
                }
                else
                {
                    var error = $"[{workspace}] Lote {numeroLote}/{totalLotes}: {response.StatusCode} - {responseBody}";
                    Console.WriteLine($">>> ❌ ERROR: {response.StatusCode}\n");
                    return (0, error, new { workspace, lote = $"{numeroLote}/{totalLotes}", articulosEnviados = 0, exitoso = false, error, timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") });
                }
            }
            catch (Exception ex)
            {
                var error = $"[{workspace}] Lote {numeroLote}/{totalLotes}: {ex.Message}";
                return (0, error, new { workspace, lote = $"{numeroLote}/{totalLotes}", articulosEnviados = 0, exitoso = false, error, timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") });
            }
        }

        private async Task<(int totalEnviados, List<string> errores, List<object> resumenes)> EnviarWorkspacePesado(string workspace, List<MasterInventoryItem> items, int batchSize)
        {
            var totalLotes = (int)Math.Ceiling((double)items.Count / batchSize);
            var totalEnviados = 0;
            var errores = new List<string>();
            var resumenes = new List<object>();

            for (int i = 0; i < items.Count; i += batchSize)
            {
                var lote = items.Skip(i).Take(batchSize).ToList();
                var numeroLote = (i / batchSize) + 1;
                var resultado = await EnviarLoteCompleto(workspace, lote, numeroLote, totalLotes);
                totalEnviados += resultado.articulosEnviados;
                if (resultado.error != null) errores.Add(resultado.error);
                resumenes.Add(resultado.resumen);
                if (i + batchSize < items.Count) await Task.Delay(2000);
            }
            return (totalEnviados, errores, resumenes);
        }

        [HttpPost("master-inventory2/oracle")]
        public async Task<IActionResult> SendInventoryFromOracle2([FromQuery] string? workspaceCode = null, [FromQuery] int batchSize = 500,
            CancellationToken ct = default)
        {
            try
            {
                var lista = await LeerInventarioDesdeVistaConsolidadaAsync2(workspaceCode, ct);
                if (!lista.Any()) return Ok(new { success = true, message = "No hay inventario para enviar." });

                var totalEnviados = 0;
                var totalLotes = (int)Math.Ceiling((double)lista.Count / batchSize);
                var errores = new List<string>();

                for (int i = 0; i < lista.Count; i += batchSize)
                {
                    var lote = lista.Skip(i).Take(batchSize).ToList();
                    var numeroLote = (i / batchSize) + 1;
                    var payload = new { data = lote };
                    var url = $"{_baseUrl}/{_org}/master_inventory?auto_calculate=true";
                    try
                    {
                        var response = await _http.PutAsJsonAsync(url, payload);
                        var responseBody = await response.Content.ReadAsStringAsync();
                        if (response.IsSuccessStatusCode) totalEnviados += lote.Count;
                        else errores.Add($"Lote {numeroLote}: {response.StatusCode} - {responseBody}");
                        if (i + batchSize < lista.Count) await Task.Delay(1000);
                    }
                    catch (Exception ex) { errores.Add($"Lote {numeroLote}: {ex.Message}"); }
                }

                return Ok(new { success = errores.Count == 0, message = errores.Count == 0 ? $"✅ Inventario enviado exitosamente: {totalEnviados}/{lista.Count} artículos" : $"⚠️ Proceso completado con errores: {totalEnviados}/{lista.Count} artículos enviados", workspace = workspaceCode ?? "TODOS", totalArticulos = lista.Count, articulosEnviados = totalEnviados, lotesTotales = totalLotes, loteSize = batchSize, errores = errores.Any() ? errores : null });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}", details = ex.ToString() });
            }
        }

        /* ═════════════════════════════════════════════════════════════════════
         * ENDPOINT ORIGINAL — NO MODIFICADO
         * ═════════════════════════════════════════════════════════════════════ */
        [HttpPost("master-inventory/send-by-workspace")]
        public async Task<IActionResult> SendInventoryByWorkspace(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] bool cleanNegatives = true,
            CancellationToken ct = default)
        {
            try
            {
                List<MasterInventoryItem> lista;

                if (!string.IsNullOrEmpty(workspaceCode))
                {
                    lista = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                }
                else
                {
                    var todosWorkspacesInv = new[] { "zh66", "fl27", "7xvc", "vogv", "c1x1", "wpkq", "qjaf", "rl6p", "e5p6", "y08y" };
                    lista = new List<MasterInventoryItem>();
                    foreach (var ws in todosWorkspacesInv)
                    {
                        Console.WriteLine($">>> 📖 Leyendo workspace {ws}...");
                        var itemsWs = await LeerInventarioDesdeVistaConsolidadaAsync(ws, ct);
                        Console.WriteLine($">>> ✅ {ws}: {itemsWs.Count} artículos leídos");
                        lista.AddRange(itemsWs);
                    }
                }

                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay inventario para enviar." });

                Console.WriteLine($">>> Total artículos de inventario leídos: {lista.Count}");

                if (cleanNegatives)
                    lista = LimpiarNegativos(lista);

                var antesDedup = lista.Count;
                var (listaDedup, fusiones) = DeduplicarInventario(lista);
                lista = listaDedup;
                var duplicadosFusionados = antesDedup - lista.Count;

                var (totalEnviados, errores, resumenEnvios, articulosOmitidos, articulosPorWorkspace) =
                    await EjecutarEnviosPorWorkspace(lista, workspaceCode);

                return Ok(new
                {
                    success = errores.Count == 0,
                    message = errores.Count == 0 ? $"✅ Inventario enviado exitosamente: {totalEnviados}/{lista.Count} artículos" : $"⚠️ Proceso completado con errores: {totalEnviados}/{lista.Count} artículos enviados",
                    workspace = workspaceCode ?? "TODOS",
                    totalArticulosOrigen = antesDedup,
                    duplicadosFusionados,
                    totalArticulosEnviados = lista.Count,
                    articulosEnviados = totalEnviados,
                    articulosOmitidos,
                    estrategiaEnvio = "workspace_completo_sin_lotes_con_dedup",
                    detalleFusiones = fusiones.Any() ? fusiones : null,
                    distribucion = articulosPorWorkspace.ToDictionary(k => k.Key, v => new { cantidad = v.Value.Count, enviadoEn = "1 petición completa" }),
                    resumenEnvios,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}", details = ex.ToString() });
            }
        }

        /* ═════════════════════════════════════════════════════════════════════
         * ✅ NUEVO ENDPOINT — CON FUSIÓN DE EQUIVALENTES
         * ═════════════════════════════════════════════════════════════════════ */
        [HttpPost("master-inventory/send-by-workspacenuevo")]
        public async Task<IActionResult> SendInventoryByWorkspaceNuevo(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] bool cleanNegatives = true,
            CancellationToken ct = default)
        {
            try
            {
                List<MasterInventoryItem> lista;

                if (!string.IsNullOrEmpty(workspaceCode))
                {
                    lista = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                }
                else
                {
                    var todosWorkspacesInv = new[] { "zh66", "fl27", "7xvc", "vogv", "c1x1", "wpkq", "qjaf", "rl6p", "e5p6", "y08y" };
                    lista = new List<MasterInventoryItem>();
                    foreach (var ws in todosWorkspacesInv)
                    {
                        Console.WriteLine($">>> 📖 Leyendo workspace {ws}...");
                        var itemsWs = await LeerInventarioDesdeVistaConsolidadaAsync(ws, ct);
                        Console.WriteLine($">>> ✅ {ws}: {itemsWs.Count} artículos leídos");
                        lista.AddRange(itemsWs);
                    }
                }

                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay inventario para enviar." });

                Console.WriteLine($"\n>>> Total artículos leídos: {lista.Count}");
                var totalOrigen = lista.Count;

                if (cleanNegatives)
                    lista = LimpiarNegativos(lista);

                Console.WriteLine("\n🔗 Cargando equivalentes desde PostgreSQL...");
                var gruposEquivalentes = await ObtenerEquivalentesAsync(ct);

                var (listaEquivFusionada, fusionesEquiv) = FusionarConEquivalentes(lista, gruposEquivalentes);
                lista = listaEquivFusionada;

                Console.WriteLine($"   Grupos de equivalentes encontrados : {gruposEquivalentes.Count}");
                Console.WriteLine($"   Fusiones aplicadas                 : {fusionesEquiv.Count}");
                Console.WriteLine($"   Items después de fusión equiv.     : {lista.Count}");

                var antesDedup = lista.Count;
                var (listaDedup, fusionesDedup) = DeduplicarInventario(lista);
                lista = listaDedup;
                var duplicadosFusionados = antesDedup - lista.Count;

                Console.WriteLine($"\n🔎 DEDUPLICACIÓN:");
                Console.WriteLine($"   Artículos antes  : {antesDedup}");
                Console.WriteLine($"   Artículos después: {lista.Count}");
                Console.WriteLine($"   Duplicados fusionados: {duplicadosFusionados}");

                var (totalEnviados, errores, resumenEnvios, articulosOmitidos, articulosPorWorkspace) =
                    await EjecutarEnviosPorWorkspace(lista, workspaceCode);

                Console.WriteLine($"\n>>> ═══════════════════════════════════════════════");
                Console.WriteLine($">>> PROCESO COMPLETADO (con equivalentes)");
                Console.WriteLine($">>> Origen               : {totalOrigen}");
                Console.WriteLine($">>> Fusiones equivalentes: {fusionesEquiv.Count}");
                Console.WriteLine($">>> Duplicados fusionados: {duplicadosFusionados}");
                Console.WriteLine($">>> Total enviado        : {totalEnviados}/{lista.Count}");
                Console.WriteLine($">>> Errores              : {errores.Count}");
                Console.WriteLine($">>> ═══════════════════════════════════════════════\n");

                return Ok(new
                {
                    success = errores.Count == 0,
                    message = errores.Count == 0
                        ? $"✅ Inventario enviado exitosamente: {totalEnviados}/{lista.Count} artículos"
                        : $"⚠️ Proceso completado con errores: {totalEnviados}/{lista.Count} artículos enviados",
                    workspace = workspaceCode ?? "TODOS",
                    estrategiaEnvio = "workspace_completo_con_equivalentes_y_dedup",
                    pipeline = new
                    {
                        paso1_lectura = totalOrigen,
                        paso2_limpieza = cleanNegatives ? "aplicada" : "omitida",
                        paso3_fusionEquivalentes = new
                        {
                            gruposCargados = gruposEquivalentes.Count,
                            fusionesAplicadas = fusionesEquiv.Count,
                            itemsDespues = listaEquivFusionada.Count,
                            detalle = fusionesEquiv.Take(20).ToList(),
                            hayMas = fusionesEquiv.Count > 20 ? $"... y {fusionesEquiv.Count - 20} más" : null
                        },
                        paso4_deduplicacion = new
                        {
                            fusionesAplicadas = duplicadosFusionados,
                            itemsDespues = lista.Count,
                            detalle = fusionesDedup.Take(20).ToList(),
                            hayMas = fusionesDedup.Count > 20 ? $"... y {fusionesDedup.Count - 20} más" : null
                        },
                        paso5_envio = new
                        {
                            totalArticulosEnviados = lista.Count,
                            articulosOmitidos,
                            articulosEnviados = totalEnviados
                        }
                    },
                    distribucion = articulosPorWorkspace.ToDictionary(k => k.Key, v => new
                    {
                        cantidad = v.Value.Count,
                        enviadoEn = "1 petición completa"
                    }),
                    resumenEnvios,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}", details = ex.ToString() });
            }
        }

        private async Task<List<(string codsistema, List<string> equivalentes)>> ObtenerEquivalentesAsync(CancellationToken ct = default)
        {
            var result = new List<(string, List<string>)>();
            try
            {
                var filas = new List<(string codsistema, string codoriginal,
                                      string c1, string c2, string c3, string c4, string c5)>();

                await using (var connection = new NpgsqlConnection(_pgConn))
                {
                    await connection.OpenAsync(ct);
                    await using (var cmd = new NpgsqlCommand(
                        "SELECT codsistema, codoriginal, codigo1, codigo2, codigo3, codigo4, codigo5 " +
                        "FROM equivalentes ORDER BY id", connection))
                    await using (var reader = await cmd.ExecuteReaderAsync(ct))
                    {
                        while (await reader.ReadAsync(ct))
                        {
                            filas.Add((
                                codsistema: reader["codsistema"]?.ToString()?.Trim() ?? "",
                                codoriginal: reader["codoriginal"]?.ToString()?.Trim() ?? "",
                                c1: reader["codigo1"]?.ToString()?.Trim() ?? "",
                                c2: reader["codigo2"]?.ToString()?.Trim() ?? "",
                                c3: reader["codigo3"]?.ToString()?.Trim() ?? "",
                                c4: reader["codigo4"]?.ToString()?.Trim() ?? "",
                                c5: reader["codigo5"]?.ToString()?.Trim() ?? ""
                            ));
                        }
                    }
                }

                var codigosUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var fila in filas)
                {
                    if (string.IsNullOrEmpty(fila.codsistema)) continue;
                    if (codigosUsados.Contains(fila.codsistema)) continue;
                    codigosUsados.Add(fila.codsistema);
                    var equivalentes = new[] { fila.codoriginal, fila.c1, fila.c2, fila.c3, fila.c4, fila.c5 }
                        .Where(c => !string.IsNullOrEmpty(c))
                        .Where(c => !c.Equals(fila.codsistema, StringComparison.OrdinalIgnoreCase))
                        .Where(c => !codigosUsados.Contains(c))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    equivalentes.ForEach(c => codigosUsados.Add(c));
                    if (equivalentes.Any())
                        result.Add((fila.codsistema, equivalentes));
                }
                Console.WriteLine($"✅ Equivalentes cargados desde PostgreSQL: {result.Count} grupos");
            }
            catch (Exception ex) { Console.WriteLine($"⚠️ Error cargando equivalentes: {ex.Message}"); }
            return result;
        }

        private (List<MasterInventoryItem> listaFusionada, List<string> fusiones)
            FusionarConEquivalentes(
                List<MasterInventoryItem> inventario,
                List<(string codsistema, List<string> equivalentes)> gruposEquivalentes)
        {
            var fusiones = new List<string>();
            var listaFinal = new List<MasterInventoryItem>();
            var columnasNumericas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "VENDIDO_ULTIMO_MES", "VENDIDO_2025", "VENDIDO_2026_ACTUAL", "TRANSIT_STOCK_QTY"
            };
            var inventarioIndex = inventario
                .GroupBy(x => x.code.Trim().ToUpper())
                .ToDictionary(g => g.Key, g => g.ToList());
            var codigosConsumidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (codsistema, equivalentes) in gruposEquivalentes)
            {
                if (string.IsNullOrEmpty(codsistema)) continue;
                var todosLosItems = new List<MasterInventoryItem>();
                var codigosDelGrupo = new List<string> { codsistema };
                codigosDelGrupo.AddRange(equivalentes);
                foreach (var codigo in codigosDelGrupo)
                {
                    var key = codigo.Trim().ToUpper();
                    if (inventarioIndex.TryGetValue(key, out var items))
                        todosLosItems.AddRange(items);
                }
                if (!todosLosItems.Any()) continue;
                codigosDelGrupo.ForEach(c => codigosConsumidos.Add(c));
                var itemConMasStock = todosLosItems.OrderByDescending(i => i.onHandStock).ThenByDescending(i => i.transitStock).First();
                var workspaceFinal = itemConMasStock.workspaceCode;
                var onHandTotal = todosLosItems.Sum(i => i.onHandStock);
                var transitTotal = todosLosItems.Sum(i => i.transitStock);
                var demandTotal = todosLosItems.Sum(i => i.openDemandOrders);
                var stockBase = todosLosItems.Sum(i => (decimal)i.onHandStock);
                decimal costoPonderado;
                if (stockBase == 0)
                {
                    var transitBase = todosLosItems.Sum(i => (decimal)i.transitStock);
                    costoPonderado = transitBase == 0
                        ? todosLosItems.Max(i => i.unitCost)
                        : Math.Round(todosLosItems.Sum(i => i.unitCost * i.transitStock) / transitBase, 4);
                }
                else
                {
                    costoPonderado = Math.Round(todosLosItems.Sum(i => i.unitCost * i.onHandStock) / stockBase, 4);
                }
                var nombresCol = todosLosItems.SelectMany(i => i.additionalColumns.Select(c => c.name)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var addColsFusionadas = nombresCol.Select(nombre =>
                {
                    if (columnasNumericas.Contains(nombre))
                    {
                        var suma = todosLosItems.Sum(i => { var col = i.additionalColumns.FirstOrDefault(c => c.name.Equals(nombre, StringComparison.OrdinalIgnoreCase)); return col != null && int.TryParse(col.content, out var v) ? v : 0; });
                        return new AdditionalColumn(suma.ToString(), nombre);
                    }
                    else
                    {
                        var col = todosLosItems.SelectMany(i => i.additionalColumns).FirstOrDefault(c => c.name.Equals(nombre, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.content));
                        return new AdditionalColumn(col?.content ?? "", nombre);
                    }
                }).ToList();
                var itemBase = inventarioIndex.TryGetValue(codsistema.Trim().ToUpper(), out var principalItems)
                    ? principalItems.First() : itemConMasStock;
                var ordenesTransitoFusionadas = todosLosItems
                    .Select(i => i.additionalColumns.FirstOrDefault(c => c.name == "TRANSIT_STOCK_ORDERS")?.content)
                    .Where(o => !string.IsNullOrWhiteSpace(o)).Distinct().ToList();
                if (ordenesTransitoFusionadas.Any())
                {
                    var idxOrden = addColsFusionadas.FindIndex(c => c.name == "TRANSIT_STOCK_ORDERS");
                    var ordenesStr = string.Join(" | ", ordenesTransitoFusionadas);
                    if (idxOrden >= 0) addColsFusionadas[idxOrden] = new AdditionalColumn(ordenesStr, "TRANSIT_STOCK_ORDERS");
                    else addColsFusionadas.Add(new AdditionalColumn(ordenesStr, "TRANSIT_STOCK_ORDERS"));
                }
                fusiones.Add($"[{workspaceFinal}] {itemBase.code} (codsistema: {codsistema}) ← {string.Join(", ", equivalentes.Where(c => todosLosItems.Any(i => i.code.Equals(c, StringComparison.OrdinalIgnoreCase))))} | onHand={onHandTotal} transit={transitTotal} workspace decidido por: {itemConMasStock.code}(h:{itemConMasStock.onHandStock}/t:{itemConMasStock.transitStock})");
                listaFinal.Add(itemBase with { code = itemBase.code, workspaceCode = workspaceFinal, onHandStock = onHandTotal, transitStock = transitTotal, openDemandOrders = demandTotal, unitCost = costoPonderado, additionalColumns = addColsFusionadas });
            }

            foreach (var item in inventario)
                if (!codigosConsumidos.Contains(item.code))
                    listaFinal.Add(item);

            Console.WriteLine($"\n🔗 FUSIÓN CON EQUIVALENTES:");
            Console.WriteLine($"   Items antes   : {inventario.Count}");
            Console.WriteLine($"   Items después : {listaFinal.Count}");
            Console.WriteLine($"   Grupos fusionados: {fusiones.Count}");
            if (fusiones.Any())
            {
                Console.WriteLine("   Detalle (primeros 10):");
                foreach (var f in fusiones.Take(10)) Console.WriteLine($"      • {f}");
                if (fusiones.Count > 10) Console.WriteLine($"      ... y {fusiones.Count - 10} más");
            }
            return (listaFinal, fusiones);
        }

        private List<MasterInventoryItem> LimpiarNegativos(List<MasterInventoryItem> lista)
        {
            var articulosConProblemas = new List<string>();
            var listaLimpia = new List<MasterInventoryItem>();
            foreach (var item in lista)
            {
                var problemas = new List<string>();
                var itemLimpio = item;
                if (itemLimpio.onHandStock < 0) { problemas.Add($"onHandStock: {itemLimpio.onHandStock} → 0"); itemLimpio = itemLimpio with { onHandStock = 0 }; }
                if (itemLimpio.transitStock < 0) { problemas.Add($"transitStock: {itemLimpio.transitStock} → 0"); itemLimpio = itemLimpio with { transitStock = 0 }; }
                if (itemLimpio.openDemandOrders < 0) { problemas.Add($"openDemandOrders: {itemLimpio.openDemandOrders} → 0"); itemLimpio = itemLimpio with { openDemandOrders = 0 }; }
                if (itemLimpio.unitCost < 0) { problemas.Add($"unitCost: {itemLimpio.unitCost} → 0"); itemLimpio = itemLimpio with { unitCost = 0 }; }
                if (itemLimpio.minimumOrderQuantity < 0) { problemas.Add($"minimumOrderQuantity: {itemLimpio.minimumOrderQuantity} → 0"); itemLimpio = itemLimpio with { minimumOrderQuantity = 0 }; }
                if (itemLimpio.multipleOrderQuantity < 0) { problemas.Add($"multipleOrderQuantity: {itemLimpio.multipleOrderQuantity} → 1"); itemLimpio = itemLimpio with { multipleOrderQuantity = 1 }; }
                if (itemLimpio.supplyLeadTime < 0) { problemas.Add($"supplyLeadTime: {itemLimpio.supplyLeadTime} → 0"); itemLimpio = itemLimpio with { supplyLeadTime = 0 }; }
                if (problemas.Any()) articulosConProblemas.Add($"[{itemLimpio.workspaceCode}] {itemLimpio.code}: {string.Join(", ", problemas)}");
                listaLimpia.Add(itemLimpio);
            }
            if (articulosConProblemas.Any())
            {
                Console.WriteLine($"\n⚠️  CORRECCIONES APLICADAS A {articulosConProblemas.Count} ARTÍCULOS:");
                foreach (var p in articulosConProblemas.Take(10)) Console.WriteLine($"   • {p}");
                if (articulosConProblemas.Count > 10) Console.WriteLine($"   ... y {articulosConProblemas.Count - 10} más");
                Console.WriteLine();
            }
            return listaLimpia;
        }

        private async Task<(int totalEnviados, List<string> errores, List<object> resumenEnvios, int articulosOmitidos, Dictionary<string, List<MasterInventoryItem>> articulosPorWorkspace)>
            EjecutarEnviosPorWorkspace(List<MasterInventoryItem> lista, string? workspaceCode)
        {
            var workspacesSimples = new[] { "zh66", "fl27", "7xvc", "vogv", "c1x1", "wpkq", "qjaf", "rl6p" };
            var workspacePesados1 = "e5p6";
            var workspacePesados2 = "y08y";
            var articulosPorWorkspace = lista.GroupBy(x => x.workspaceCode).ToDictionary(g => g.Key, g => g.ToList());
            var workspacesConocidos = new List<string>(workspacesSimples) { workspacePesados1, workspacePesados2 };
            var workspacesOtros = articulosPorWorkspace.Keys.Where(k => !workspacesConocidos.Contains(k) && k != "otro").ToList();
            var articulosOmitidos = articulosPorWorkspace.ContainsKey("otro") ? articulosPorWorkspace["otro"].Count : 0;
            if (articulosOmitidos > 0) Console.WriteLine($"\n⚠️  OMITIDOS: {articulosOmitidos} artículos con workspace='otro'");

            Console.WriteLine($"\n>>> DISTRIBUCIÓN POR WORKSPACE:");
            foreach (var ws in workspacesSimples)
                if (articulosPorWorkspace.ContainsKey(ws))
                    Console.WriteLine($"   • {ws}: {articulosPorWorkspace[ws].Count} artículos");
            if (articulosPorWorkspace.ContainsKey(workspacePesados1)) Console.WriteLine($"   • {workspacePesados1}: {articulosPorWorkspace[workspacePesados1].Count} artículos");
            if (articulosPorWorkspace.ContainsKey(workspacePesados2)) Console.WriteLine($"   • {workspacePesados2}: {articulosPorWorkspace[workspacePesados2].Count} artículos");

            var totalEnviados = 0;
            var errores = new List<string>();
            var resumenEnvios = new List<object>();

            Console.WriteLine($"\n🔷 FASE 1: ENVIANDO WORKSPACES SIMPLES\n");
            foreach (var ws in workspacesSimples)
            {
                if (!articulosPorWorkspace.ContainsKey(ws)) continue;
                var resultado = await EnviarAlWorkspaceCompleto(ws, articulosPorWorkspace[ws]);
                totalEnviados += resultado.articulosEnviados;
                if (resultado.error != null) errores.Add(resultado.error);
                resumenEnvios.Add(resultado.resumen);
                await Task.Delay(1500);
            }
            if (articulosPorWorkspace.ContainsKey(workspacePesados1))
            {
                Console.WriteLine($"\n🔶 FASE 2: ENVIANDO SINOTRUK PESADOS GRUPO 1 ({workspacePesados1})\n");
                var resultado = await EnviarAlWorkspaceCompleto(workspacePesados1, articulosPorWorkspace[workspacePesados1]);
                totalEnviados += resultado.articulosEnviados;
                if (resultado.error != null) errores.Add(resultado.error);
                resumenEnvios.Add(resultado.resumen);
                await Task.Delay(2000);
            }
            if (articulosPorWorkspace.ContainsKey(workspacePesados2))
            {
                Console.WriteLine($"\n🔶 FASE 3: ENVIANDO SINOTRUK PESADOS GRUPO 2 ({workspacePesados2})\n");
                var resultado = await EnviarAlWorkspaceCompleto(workspacePesados2, articulosPorWorkspace[workspacePesados2]);
                totalEnviados += resultado.articulosEnviados;
                if (resultado.error != null) errores.Add(resultado.error);
                resumenEnvios.Add(resultado.resumen);
                await Task.Delay(2000);
            }
            if (workspacesOtros.Any())
            {
                Console.WriteLine($"\n🔷 FASE EXTRA: ENVIANDO OTROS WORKSPACES\n");
                foreach (var ws in workspacesOtros)
                {
                    var resultado = await EnviarAlWorkspaceCompleto(ws, articulosPorWorkspace[ws]);
                    totalEnviados += resultado.articulosEnviados;
                    if (resultado.error != null) errores.Add(resultado.error);
                    resumenEnvios.Add(resultado.resumen);
                    await Task.Delay(1500);
                }
            }
            return (totalEnviados, errores, resumenEnvios, articulosOmitidos, articulosPorWorkspace);
        }

        private (List<MasterInventoryItem> listaDedup, List<string> fusiones)
            DeduplicarInventario(List<MasterInventoryItem> lista)
        {
            var columnasNumericas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "VENDIDO_ULTIMO_MES", "VENDIDO_2025", "VENDIDO_2026_ACTUAL", "TRANSIT_STOCK_QTY"
            };
            var fusiones = new List<string>();
            var grupos = lista.GroupBy(x => $"{x.workspaceCode}|{x.code}|{x.location}".ToLower()).ToList();
            var listaFinal = new List<MasterInventoryItem>(grupos.Count);
            foreach (var g in grupos)
            {
                var items = g.ToList();
                if (items.Count == 1) { listaFinal.Add(items[0]); continue; }
                var primero = items[0];
                var onHandTotal = items.Sum(i => i.onHandStock);
                var transitTotal = items.Sum(i => i.transitStock);
                var demandTotal = items.Sum(i => i.openDemandOrders);
                var stockBase = items.Sum(i => (decimal)i.onHandStock);
                var costoPonderado = stockBase == 0 ? primero.unitCost : Math.Round(items.Sum(i => i.unitCost * i.onHandStock) / stockBase, 4);
                var nombresCol = items.SelectMany(i => i.additionalColumns.Select(c => c.name)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var addColsFusionadas = nombresCol.Select(nombre =>
                {
                    if (columnasNumericas.Contains(nombre))
                    {
                        var suma = items.Sum(i => { var col = i.additionalColumns.FirstOrDefault(c => c.name.Equals(nombre, StringComparison.OrdinalIgnoreCase)); return col != null && int.TryParse(col.content, out var v) ? v : 0; });
                        return new AdditionalColumn(suma.ToString(), nombre);
                    }
                    else
                    {
                        var col = items.SelectMany(i => i.additionalColumns).FirstOrDefault(c => c.name.Equals(nombre, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.content));
                        return new AdditionalColumn(col?.content ?? "", nombre);
                    }
                }).ToList();
                fusiones.Add($"[{primero.workspaceCode}] {primero.code}: {items.Count} duplicados → onHand={onHandTotal} ({string.Join("+", items.Select(i => i.onHandStock))})");
                listaFinal.Add(primero with { onHandStock = onHandTotal, transitStock = transitTotal, openDemandOrders = demandTotal, unitCost = costoPonderado, additionalColumns = addColsFusionadas });
            }
            return (listaFinal, fusiones);
        }

        private async Task<(int articulosEnviados, string? error, object resumen)> EnviarAlWorkspaceCompleto(string workspace, List<MasterInventoryItem> items, CancellationToken ct = default)
        {
            Console.WriteLine($">>> 📦 Workspace: {workspace} | Total: {items.Count} artículos");
            var url = $"{_baseUrl}/{_org}/workspace/{workspace}/master_inventory?auto_calculate=true";
            var payload = new { data = items };
            var inicio = DateTime.Now;
            try
            {
                var response = await _http.PutAsJsonAsync(url, payload);
                var responseBody = await response.Content.ReadAsStringAsync();
                var duracion = (DateTime.Now - inicio).TotalSeconds;
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($">>> ✅ ÉXITO: {items.Count} artículos | ⏱️ {duracion:F2}s\n");
                    return (items.Count, null, new { workspace, metodo = "workspace-specific-completo", url, articulosEnviados = items.Count, tiempoSegundos = Math.Round(duracion, 2), exitoso = true, timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") });
                }
                else
                {
                    var error = $"[{workspace}] Error: {response.StatusCode} - {responseBody}";
                    Console.WriteLine($">>> ❌ ERROR: {response.StatusCode} | ⏱️ {duracion:F2}s");
                    try
                    {
                        var errorObj = JsonSerializer.Deserialize<JsonElement>(responseBody);
                        if (errorObj.TryGetProperty("operation_info", out var opInfo) && opInfo.TryGetProperty("validation_error", out var valError))
                        {
                            var errorCount = 0;
                            foreach (var prop in valError.EnumerateObject())
                            {
                                Console.WriteLine($">>>    • {prop.Name}: {prop.Value}");
                                if (++errorCount >= 10) { Console.WriteLine($">>>    ... (mostrando solo los primeros 10 errores)"); break; }
                            }
                        }
                    }
                    catch { }
                    Console.WriteLine();
                    return (0, error, new { workspace, metodo = "workspace-specific-completo", url, articulosEnviados = 0, tiempoSegundos = Math.Round(duracion, 2), exitoso = false, error, timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") });
                }
            }
            catch (Exception ex)
            {
                var duracion = (DateTime.Now - inicio).TotalSeconds;
                var error = $"[{workspace}] Excepción: {ex.Message}";
                Console.WriteLine($">>> ❌ EXCEPCIÓN: {ex.Message} | ⏱️ {duracion:F2}s\n");
                return (0, error, new { workspace, metodo = "workspace-specific-completo", url, articulosEnviados = 0, tiempoSegundos = Math.Round(duracion, 2), exitoso = false, error, timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") });
            }
        }

        [HttpGet("master-inventory/analyze-transit")]
        public async Task<IActionResult> AnalyzeTransitStock([FromQuery] string? workspaceCode = null, [FromQuery] int limit = 50, CancellationToken ct = default)
        {
            try
            {
                var lista = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                if (!lista.Any()) return Ok(new { success = true, message = "No hay inventario para analizar." });
                var articulosConTransit = lista.Where(x => x.transitStock > 0).ToList();
                var articulosSinTransit = lista.Where(x => x.transitStock == 0).ToList();
                var detallesConTransit = articulosConTransit.OrderByDescending(x => x.transitStock).Take(limit).Select(x => new { workspace = x.workspaceCode, codigo = x.code, descripcion = x.description, onHandStock = x.onHandStock, transitStock = x.transitStock, stockTotal = x.onHandStock + x.transitStock, ordenesTransito = x.additionalColumns.FirstOrDefault(c => c.name == "TRANSIT_STOCK_ORDERS")?.content ?? "N/A", tieneColumnasTransit = new { cantidadTransit = x.additionalColumns.Any(c => c.name == "TRANSIT_STOCK_QTY"), ordenesTransit = x.additionalColumns.Any(c => c.name == "TRANSIT_STOCK_ORDERS") } }).ToList();
                var estadisticasPorWorkspace = lista.GroupBy(x => x.workspaceCode).Select(g => new { workspace = g.Key, totalArticulos = g.Count(), articulosConTransit = g.Count(x => x.transitStock > 0), articulosSinTransit = g.Count(x => x.transitStock == 0), totalUnidadesTransit = g.Sum(x => x.transitStock), totalUnidadesStock = g.Sum(x => x.onHandStock), porcentajeConTransit = Math.Round((double)g.Count(x => x.transitStock > 0) / g.Count() * 100, 2) }).OrderByDescending(x => x.totalUnidadesTransit).ToList();
                return Ok(new { success = true, message = "Análisis de transit stock completado", workspace = workspaceCode ?? "TODOS", resumen = new { totalArticulos = lista.Count, articulosConTransit = articulosConTransit.Count, articulosSinTransit = articulosSinTransit.Count, porcentajeConTransit = Math.Round((double)articulosConTransit.Count / lista.Count * 100, 2), totalUnidadesEnTransito = lista.Sum(x => x.transitStock), totalUnidadesEnStock = lista.Sum(x => x.onHandStock), totalUnidadesCombinadas = lista.Sum(x => x.onHandStock + x.transitStock) }, estadisticasPorWorkspace, topArticulosConMasTransit = articulosConTransit.OrderByDescending(x => x.transitStock).Take(10).Select(x => new { workspace = x.workspaceCode, codigo = x.code, descripcion = x.description, transitStock = x.transitStock, onHandStock = x.onHandStock, ordenes = x.additionalColumns.FirstOrDefault(c => c.name == "TRANSIT_STOCK_ORDERS")?.content ?? "N/A" }).ToList(), muestraArticulosConTransit = detallesConTransit });
            }
            catch (Exception ex) { return StatusCode(500, new { success = false, message = $"Error al analizar transit stock: {ex.Message}", details = ex.ToString() }); }
        }

        [HttpGet("master-inventory/verify-transit-source")]
        public async Task<IActionResult> VerifyTransitStockSource([FromQuery] string? workspaceCode = null, [FromQuery] int limit = 20, CancellationToken ct = default)
        {
            try
            {
                var transitStockDB = await ObtenerTransitStockAsync(workspaceCode, ct);
                var inventario = await LeerInventarioDesdeVistaConsolidadaAsync(workspaceCode, ct);
                var comparaciones = new List<object>();
                foreach (var item in inventario.Where(x => x.transitStock > 0).Take(limit))
                {
                    var key = (item.code, "Nacional");
                    var enDB = transitStockDB.ContainsKey(key);
                    comparaciones.Add(new { codigo = item.code, workspace = item.workspaceCode, transitStockEnInventario = item.transitStock, transitStockEnDB = enDB ? transitStockDB[key].Item1 : 0, coincide = enDB && transitStockDB[key].Item1 == item.transitStock, ordenesEnInventario = item.additionalColumns.FirstOrDefault(c => c.name == "TRANSIT_STOCK_ORDERS")?.content ?? "N/A", ordenesEnDB = enDB ? transitStockDB[key].Item2 : "N/A" });
                }
                var codigosEnInventario = inventario.Select(x => x.code).ToHashSet();
                var soloEnDB = transitStockDB.Where(kvp => !codigosEnInventario.Contains(kvp.Key.codigo)).Take(limit).Select(kvp => new { codigo = kvp.Key.codigo, localidad = kvp.Key.localidad, cantidadTransit = kvp.Value.Item1, ordenes = kvp.Value.Item2, razon = "Artículo no está en el inventario actual (posiblemente sin stock)" }).ToList();
                return Ok(new { success = true, message = "Verificación de fuente de transit stock completada", workspace = workspaceCode ?? "TODOS", resumen = new { totalEnDB = transitStockDB.Count, totalEnInventario = inventario.Count(x => x.transitStock > 0), totalComparaciones = comparaciones.Count }, comparaciones, articulosSoloEnDB = soloEnDB, estadisticasDB = new { totalCombinacionesCodigoLocalidad = transitStockDB.Count, totalUnidadesEnTransito = transitStockDB.Values.Sum(x => x.Item1), ejemplos = transitStockDB.OrderByDescending(kvp => kvp.Value.Item1).Take(5).Select(kvp => new { codigo = kvp.Key.codigo, localidad = kvp.Key.localidad, cantidad = kvp.Value.Item1, ordenes = kvp.Value.Item2 }).ToList() } });
            }
            catch (Exception ex) { return StatusCode(500, new { success = false, message = $"Error al verificar transit stock: {ex.Message}", details = ex.ToString() }); }
        }

        public class TransitItem
        {
            public int DetalleId { get; set; }
            public int OrdenId { get; set; }
            public string? OrdenNombre { get; set; }
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public string Chino { get; set; }
            public int CantidadOrdenada { get; set; }
            public int CantidadFacturada { get; set; }
            public int CantidadPendiente { get; set; }
            public string Localidad { get; set; }
        }

        [HttpGet("master-inventory/raw-transit-from-db")]
        public async Task<IActionResult> GetRawTransitFromDB([FromQuery] string? codigoArticulo = null, [FromQuery] int limit = 50, CancellationToken ct = default)
        {
            try
            {
                var resultados = new List<TransitItem>();
                var sql = @"
WITH facturado AS (
    SELECT ib.ordenid AS orden_id, dibl.codigo, SUM(dibl.cantidad) AS cantidad_facturada
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    GROUP BY ib.ordenid, dibl.codigo
)
SELECT doc.detalle_id, doc.orden_id, oc.invoicen AS orden_nombre, doc.codigo, doc.descripcion, doc.chino,
       doc.cantidad AS cantidad_ordenada, COALESCE(f.cantidad_facturada, 0) AS cantidad_facturada,
       GREATEST(doc.cantidad - COALESCE(f.cantidad_facturada, 0), 0) AS cantidad_pendiente
FROM detalleordencompra doc
JOIN ordenescompra oc ON oc.orden_id = doc.orden_id
JOIN cotizaciones cot ON cot.cotizacionid = oc.idcotizacion
LEFT JOIN facturado f ON f.orden_id = doc.orden_id AND f.codigo = doc.codigo
WHERE cot.proveedorid <> 1 AND doc.cantidad > COALESCE(f.cantidad_facturada, 0)";
                if (!string.IsNullOrEmpty(codigoArticulo)) sql += " AND doc.codigo = @codigo";
                sql += " ORDER BY doc.codigo LIMIT @limit";

                await using (var connection = new NpgsqlConnection(_pgConn))
                {
                    await connection.OpenAsync(ct);
                    await using (var cmd = new NpgsqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@limit", limit);
                        if (!string.IsNullOrEmpty(codigoArticulo)) cmd.Parameters.AddWithValue("@codigo", codigoArticulo);
                        await using (var reader = await cmd.ExecuteReaderAsync(ct))
                        {
                            while (await reader.ReadAsync(ct))
                                resultados.Add(new TransitItem { DetalleId = reader.GetInt32(0), OrdenId = reader.GetInt32(1), OrdenNombre = reader.GetString(2), Codigo = reader.GetString(3), Descripcion = reader.IsDBNull(4) ? null : reader.GetString(4), Chino = reader.IsDBNull(5) ? null : reader.GetString(5), CantidadOrdenada = reader.GetInt32(6), CantidadFacturada = reader.GetInt32(7), CantidadPendiente = reader.GetInt32(8), Localidad = "Nacional" });
                        }
                    }
                }
                var agrupado = resultados.GroupBy(r => r.Codigo).Select(g => new { codigo = g.Key, descripcion = g.First().Descripcion, totalPendiente = g.Sum(x => x.CantidadPendiente), ordenes = g.Select(x => new { orden = x.OrdenNombre, cantidad = x.CantidadPendiente, localidad = x.Localidad }).ToList() }).ToList();
                return Ok(new { success = true, message = "Datos raw de PostgreSQL obtenidos", filtro = codigoArticulo ?? "TODOS", totalRegistros = resultados.Count, registrosDetallados = resultados, agrupado });
            }
            catch (Exception ex) { return StatusCode(500, new { success = false, message = $"Error al consultar PostgreSQL: {ex.Message}", details = ex.ToString() }); }
        }

        [HttpPost("master-inventory/oracle-old")]
        public async Task<IActionResult> SendInventoryFromOracleOld([FromQuery] string oficina = "001", [FromQuery] string workspace = "vehicentro", CancellationToken ct = default)
        {
            var lista = await LeerInventarioOracleAsync(oficina, workspace, ct);
            if (!lista.Any()) return Ok(new { success = true, message = "No hay inventario para enviar." });
            var payload = new { data = lista };
            var url = $"{_baseUrl}/{_org}/master_inventory";
            var response = await _http.PutAsJsonAsync(url, payload);
            return StatusCode((int)response.StatusCode, new { success = response.IsSuccessStatusCode, message = response.IsSuccessStatusCode ? $"Inventario enviado: {lista.Count} artículos." : $"Error Paqtana: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}" });
        }

        /* ═══════════════════════════════════════════════════════════════════════
         * ✅ CAMBIO: SendDemandFromPivotView
         *    - El SP ahora normaliza CL en la subconsulta ventas (REGEXP_REPLACE)
         *    - FusionarVariantesCL actúa como red de seguridad (esperado: 0 fusiones)
         *    - FusionarDemandaConEquivalentes sigue activo para equivalentes PG
         * ═══════════════════════════════════════════════════════════════════════ */
        [HttpPost("historical-demand/oracle-pivot")]
        public async Task<IActionResult> SendDemandFromPivotView(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] int batchSize = 500,
            [FromQuery] bool logPayload = false,
            [FromQuery] bool includePayloadInResponse = false,
            CancellationToken ct = default)
        {
            try
            {
                Console.WriteLine(">>> Actualizando vista pivot antes de enviar...");
                await ActualizarVistaPivotAsync(ct);

                List<HistoricalDemandItem> lista;
                if (!string.IsNullOrEmpty(workspaceCode))
                {
                    lista = await LeerDemandaDesdeVistaPivotAsync(workspaceCode, ct);
                }
                else
                {
                    var todosWorkspaces = new[] { "zh66", "fl27", "7xvc", "vogv", "c1x1", "wpkq", "qjaf", "rl6p", "e5p6", "y08y" };
                    lista = new List<HistoricalDemandItem>();
                    foreach (var ws in todosWorkspaces)
                    {
                        Console.WriteLine($">>> 📖 Leyendo demanda workspace {ws}...");
                        var queryCode = ws == "fl27" ? "f127" : ws;
                        var itemsWs = await LeerDemandaDesdeVistaPivotAsync(queryCode, ct);
                        if (!itemsWs.Any() && ws == "fl27") itemsWs = await LeerDemandaDesdeVistaPivotAsync(ws, ct);
                        Console.WriteLine($">>> ✅ {ws}: {itemsWs.Count} artículos con demanda");
                        lista.AddRange(itemsWs);
                    }
                }

                if (!lista.Any()) return Ok(new { success = true, message = "No hay demanda en la vista." });

                var totalOrigenBruto = lista.Count;

                // ── PASO 1: Red de seguridad para variantes .CL residuales ───────────
                // El SP ya normaliza CL en la subconsulta ventas (REGEXP_REPLACE).
                // Este paso captura cualquier variante que haya escapado.
                // Si el SP está actualizado, fusionesVariantes.Count debería ser 0.
                Console.WriteLine("\n🔗 Verificando variantes .CL residuales (SP ya las normaliza)...");
                var (listaConVariantes, fusionesVariantes) = FusionarVariantesCL(lista);
                lista = listaConVariantes;
                Console.WriteLine($"   Items antes  : {totalOrigenBruto}");
                Console.WriteLine($"   Items después: {lista.Count}");
                Console.WriteLine($"   Fusiones .CL : {fusionesVariantes.Count}" +
                                  (fusionesVariantes.Count > 0 ? " ⚠️ Revisar SP" : " ✅ OK"));

                var totalOrigenSinEquiv = lista.Count;

                // ── PASO 2: Fusión de equivalentes de PostgreSQL ──────────────────────
                Console.WriteLine("\n🔗 Cargando equivalentes desde PostgreSQL...");
                var gruposEquivalentes = await ObtenerEquivalentesAsync(ct);
                var (listaDemandaFusionada, fusionesEquiv) = FusionarDemandaConEquivalentes(lista, gruposEquivalentes);
                lista = listaDemandaFusionada;

                Console.WriteLine($"   Grupos cargados     : {gruposEquivalentes.Count}");
                Console.WriteLine($"   Fusiones aplicadas  : {fusionesEquiv.Count}");
                Console.WriteLine($"   Items antes fusión  : {totalOrigenSinEquiv}");
                Console.WriteLine($"   Items tras fusión   : {lista.Count}");

                var totalEnviados = 0;
                var totalLotes = (int)Math.Ceiling((double)lista.Count / batchSize);
                var errores = new List<string>();
                var lotesDetalle = new List<object>();

                for (int i = 0; i < lista.Count; i += batchSize)
                {
                    var lote = lista.Skip(i).Take(batchSize).ToList();
                    var numeroLote = (i / batchSize) + 1;
                    var payload = new HistoricalDemandPayload(lote);
                    var url = $"{_baseUrl}/{_org}/historical_demand?auto_calculate=true";
                    var jsonPayload = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
                    if (logPayload) { Console.WriteLine($"    📄 Payload lote {numeroLote}:"); Console.WriteLine(jsonPayload.Substring(0, Math.Min(jsonPayload.Length, 2000))); }
                    try
                    {
                        var response = await _http.PostAsJsonAsync(url, payload);
                        var responseBody = await response.Content.ReadAsStringAsync();
                        if (response.IsSuccessStatusCode)
                        {
                            totalEnviados += lote.Count;
                            lotesDetalle.Add(new { numeroLote, estado = "EXITOSO", itemsEnviados = lote.Count, primerCodigo = lote.First().code, ultimoCodigo = lote.Last().code, totalFechasEnLote = lote.Sum(x => x.dates.Count), respuestaApi = responseBody.Length > 500 ? responseBody.Substring(0, 500) + "..." : responseBody, payloadJson = includePayloadInResponse ? jsonPayload : null });
                        }
                        else
                        {
                            errores.Add($"Lote {numeroLote}: {response.StatusCode} - {responseBody}");
                            lotesDetalle.Add(new { numeroLote, estado = "ERROR", itemsEnviados = 0, primerCodigo = lote.First().code, ultimoCodigo = lote.Last().code, error = responseBody, statusCode = (int)response.StatusCode, payloadJson = includePayloadInResponse ? jsonPayload : null });
                        }
                        if (i + batchSize < lista.Count) await Task.Delay(1000);
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Lote {numeroLote}: {ex.Message}");
                        lotesDetalle.Add(new { numeroLote, estado = "EXCEPCION", itemsEnviados = 0, primerCodigo = lote.First().code, error = ex.Message, payloadJson = includePayloadInResponse ? jsonPayload : null });
                    }
                }

                var lotesExitosos = lotesDetalle.Count(l => GetEstado(l) == "EXITOSO");
                Console.WriteLine($"Lotes exitosos: {lotesExitosos} / {totalLotes}");

                return Ok(new
                {
                    success = errores.Count == 0,
                    message = errores.Count == 0
                        ? $"✅ Demanda enviada exitosamente: {totalEnviados}/{lista.Count} artículos"
                        : $"⚠️ Proceso completado con errores: {totalEnviados}/{lista.Count} artículos enviados",
                    dateRange = $"01/01/2025 - {DateTime.Now:dd/MM/yyyy}",
                    workspace = workspaceCode ?? "TODOS",
                    pipeline = new
                    {
                        paso1_lecturaOracle = totalOrigenBruto,
                        paso2_fusionVariantesCL = new
                        {
                            nota = "SP normaliza CL vía REGEXP_REPLACE — fusiones esperadas: 0",
                            fusionesAplicadas = fusionesVariantes.Count,
                            itemsAntes = totalOrigenBruto,
                            itemsDespues = totalOrigenSinEquiv,
                            articulosColapsados = totalOrigenBruto - totalOrigenSinEquiv,
                            detalle = fusionesVariantes.Take(20).ToList(),
                            hayMas = fusionesVariantes.Count > 20 ? $"... y {fusionesVariantes.Count - 20} más" : null
                        },
                        paso3_fusionEquivalentes = new
                        {
                            gruposCargados = gruposEquivalentes.Count,
                            fusionesAplicadas = fusionesEquiv.Count,
                            itemsAntes = totalOrigenSinEquiv,
                            itemsDespues = lista.Count,
                            articulosColapsados = totalOrigenSinEquiv - lista.Count,
                            detalle = fusionesEquiv.Take(20).ToList(),
                            hayMas = fusionesEquiv.Count > 20 ? $"... y {fusionesEquiv.Count - 20} más" : null
                        },
                        paso4_envio = new
                        {
                            totalArticulos = lista.Count,
                            articulosEnviados = totalEnviados,
                            lotesTotal = totalLotes,
                            loteSize = batchSize
                        }
                    },
                    totalArticulos = lista.Count,
                    articulosEnviados = totalEnviados,
                    lotesTotales = totalLotes,
                    loteSize = batchSize,
                    detalleLotes = lotesDetalle,
                    errores = errores.Any() ? errores : null,
                    estadisticas = new
                    {
                        totalFechasProcesadas = lista.Sum(x => x.dates.Count),
                        promedioFechasPorArticulo = lista.Any() ? lista.Average(x => x.dates.Count) : 0,
                        articulosSinDemanda = 0
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}", details = ex.ToString() });
            }
        }

        private (List<HistoricalDemandItem> listaFusionada, List<string> fusiones)
            FusionarDemandaConEquivalentes(
                List<HistoricalDemandItem> demanda,
                List<(string codsistema, List<string> equivalentes)> gruposEquivalentes)
        {
            var fusiones = new List<string>();
            var listaFinal = new List<HistoricalDemandItem>();

            // ✅ Índice por código exacto
            var demandaIndex = demanda.GroupBy(x => x.code.Trim().ToUpper()).ToDictionary(g => g.Key, g => g.ToList());

            // ✅ Índice por código normalizado (sin sufijo CL)
            // Necesario cuando FusionarVariantesCL ya fusionó ABC123-CL → ABC123
            // y la tabla equivalentes tiene ABC123-CL como codsistema o equivalente
            var patronCL = new System.Text.RegularExpressions.Regex(
                @"(\.CL|-CL|CLA|CL)$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var demandaIndexNorm = demanda
                .GroupBy(x => patronCL.Replace(x.code.Trim(), "").ToUpper())
                .ToDictionary(g => g.Key, g => g.ToList());

            var codigosConsumidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (codsistema, equivalentes) in gruposEquivalentes)
            {
                if (string.IsNullOrEmpty(codsistema)) continue;
                var codigosDelGrupo = new List<string> { codsistema };
                codigosDelGrupo.AddRange(equivalentes);
                var todosLosItems = new List<HistoricalDemandItem>();
                // ✅ FIX: evitar agregar el mismo código dos veces vía fallback CL
                // Ejemplo: S80300572 se agrega directamente (exacto), luego S80300572-CL
                // no está en el índice → normaliza a S80300572 → sin este guard lo agregaría de nuevo → -8 en vez de -4
                var codigosYaAgregados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var codigo in codigosDelGrupo)
                {
                    var key = codigo.Trim().ToUpper();
                    var keyNorm = patronCL.Replace(codigo.Trim(), "").ToUpper();
                    if (demandaIndex.TryGetValue(key, out var items))
                    {
                        todosLosItems.AddRange(items);
                        codigosYaAgregados.Add(key);
                    }
                    else if (keyNorm != key
                             && !codigosYaAgregados.Contains(keyNorm)
                             && demandaIndex.TryGetValue(keyNorm, out var itemsNorm))
                    {
                        todosLosItems.AddRange(itemsNorm);
                        codigosYaAgregados.Add(keyNorm);
                    }
                }
                if (!todosLosItems.Any()) continue;
                codigosDelGrupo.ForEach(c => codigosConsumidos.Add(c));
                var demandaAgregada = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in todosLosItems)
                    for (int i = 0; i < item.dates.Count; i++)
                        demandaAgregada[item.dates[i]] = demandaAgregada.TryGetValue(item.dates[i], out var prev) ? prev + item.quantities[i] : item.quantities[i];
                // ✅ FIX: incluir negativos (devoluciones), excluir solo cero
                var fechasFiltradas = demandaAgregada
                    .Where(kv => kv.Value != 0)
                    .OrderBy(kv => kv.Key)
                    .ToList();
                // Solo omitir si la demanda neta total es negativa o cero
                var totalNetoEquiv = demandaAgregada.Values.Sum();
                if (!fechasFiltradas.Any() || totalNetoEquiv <= 0) continue;
                var itemBase = demandaIndex.TryGetValue(codsistema.Trim().ToUpper(), out var principalItems)
                    ? principalItems.First()
                    : todosLosItems.OrderByDescending(i => i.quantities.Sum()).First();
                fusiones.Add($"[{itemBase.workspaceCode}] {itemBase.code} ← {string.Join(", ", equivalentes.Where(c => demandaIndex.ContainsKey(c.Trim().ToUpper())))} | fechas={fechasFiltradas.Count} qty_neto={totalNetoEquiv}");
                listaFinal.Add(new HistoricalDemandItem(location: itemBase.location, code: itemBase.code, workspaceCode: itemBase.workspaceCode, dates: fechasFiltradas.Select(kv => kv.Key).ToList(), quantities: fechasFiltradas.Select(kv => kv.Value).ToList()));
            }

            foreach (var item in demanda)
                if (!codigosConsumidos.Contains(item.code))
                    listaFinal.Add(item);

            Console.WriteLine($"\n🔗 FUSIÓN DEMANDA CON EQUIVALENTES:");
            Console.WriteLine($"   Items antes   : {demanda.Count}");
            Console.WriteLine($"   Items después : {listaFinal.Count}");
            Console.WriteLine($"   Grupos fusionados: {fusiones.Count}");
            if (fusiones.Any()) { Console.WriteLine("   Detalle (primeros 10):"); foreach (var f in fusiones.Take(10)) Console.WriteLine($"      • {f}"); if (fusiones.Count > 10) Console.WriteLine($"      ... y {fusiones.Count - 10} más"); }
            return (listaFinal, fusiones);
        }

        /* ═══════════════════════════════════════════════════════════════════════
         * ✅ FIX: FusionarVariantesCL — dos pasadas para evitar duplicados
         *    Pasada 1: procesa SOLO variantes CL, marca bases como consumidas
         *    Pasada 2: agrega items no consumidos (bases sin CL y CL sin base)
         * ═══════════════════════════════════════════════════════════════════════ */
        private (List<HistoricalDemandItem> listaFusionada, List<string> fusiones)
            FusionarVariantesCL(List<HistoricalDemandItem> demanda)
        {
            var patron = new System.Text.RegularExpressions.Regex(
                @"(\.CL|-CL|CLA|CL)$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            var fusiones = new List<string>();
            var listaFinal = new List<HistoricalDemandItem>();

            var indice = demanda
                .GroupBy(x => x.code.Trim().ToUpper())
                .ToDictionary(g => g.Key, g => g.ToList());

            var codigosConsumidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // ── PASADA 1: procesar SOLO variantes CL y marcar sus bases ──────────
            foreach (var item in demanda)
            {
                var codigo = item.code.Trim();
                if (codigosConsumidos.Contains(codigo)) continue;
                if (!patron.IsMatch(codigo)) continue; // no es CL → pasada 2

                var codigoBase = patron.Replace(codigo, "");
                var codigoZF = patron.Replace(codigo, "ZF");

                var claveBase = indice.ContainsKey(codigoZF.ToUpper()) ? codigoZF
                              : indice.ContainsKey(codigoBase.ToUpper()) ? codigoBase
                              : null;

                if (claveBase == null) continue; // CL sin base → pasada 2 la agrega

                if (codigosConsumidos.Contains(claveBase))
                {
                    codigosConsumidos.Add(codigo);
                    continue;
                }

                var itemsBase = indice[claveBase.ToUpper()];
                var itemBase = itemsBase.First();
                var todosLosItems = new List<HistoricalDemandItem>(itemsBase);
                todosLosItems.AddRange(indice[codigo.ToUpper()]);

                var demandaAgregada = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var it in todosLosItems)
                    for (int i = 0; i < it.dates.Count; i++)
                        demandaAgregada[it.dates[i]] = demandaAgregada.TryGetValue(it.dates[i], out var prev)
                            ? prev + it.quantities[i] : it.quantities[i];

                var fechasFiltradas = demandaAgregada
                    .Where(kv => kv.Value > 0)
                    .OrderBy(kv => kv.Key)
                    .ToList();

                // ✅ Marcar AMBOS como consumidos ANTES de agregar el item fusionado
                codigosConsumidos.Add(codigo);
                codigosConsumidos.Add(claveBase);

                if (!fechasFiltradas.Any()) continue;

                fusiones.Add(
                    $"[{itemBase.workspaceCode}] {claveBase} <- {codigo} | " +
                    $"fechas={fechasFiltradas.Count} " +
                    $"qty={fechasFiltradas.Sum(kv => kv.Value)} " +
                    $"(base:{itemsBase.Sum(x => x.quantities.Sum())} + cl:{indice[codigo.ToUpper()].Sum(x => x.quantities.Sum())})");

                listaFinal.Add(new HistoricalDemandItem(
                    location: itemBase.location,
                    code: claveBase,
                    workspaceCode: itemBase.workspaceCode,
                    dates: fechasFiltradas.Select(kv => kv.Key).ToList(),
                    quantities: fechasFiltradas.Select(kv => kv.Value).ToList()));
            }

            // ── PASADA 2: agregar todos los items NO consumidos ───────────────────
            foreach (var item in demanda)
                if (!codigosConsumidos.Contains(item.code))
                    listaFinal.Add(item);

            Console.WriteLine($"\n🔗 FUSION VARIANTES .CL:");
            Console.WriteLine($"   Items antes   : {demanda.Count}");
            Console.WriteLine($"   Items despues : {listaFinal.Count}");
            Console.WriteLine($"   Fusiones .CL  : {fusiones.Count}");
            if (fusiones.Any())
                foreach (var f in fusiones.Take(10))
                    Console.WriteLine($"      * {f}");

            return (listaFinal, fusiones);
        }

        private string GetEstado(object lote)
        {
            if (lote is System.Dynamic.ExpandoObject expando) { var dict = (IDictionary<string, object>)expando; return dict.TryGetValue("estado", out var val) ? val?.ToString() : null; }
            return lote.GetType().GetProperty("estado")?.GetValue(lote)?.ToString();
        }

        [HttpPost("historical-demand/oracle")]
        public async Task<IActionResult> SendDemandFromOracle([FromQuery] DateTime desde, [FromQuery] DateTime hasta, [FromQuery] string workspace = "vehicentro", [FromQuery] string workspaceCode = "zh66", CancellationToken ct = default)
        {
            var lista = await LeerDemandaOracleAsync(desde, hasta, workspace, workspaceCode, ct);
            if (!lista.Any()) return Ok(new { success = true, message = "No hay demanda en el rango indicado." });
            var agrupado = lista.GroupBy(r => (r.location, r.sku, r.workspaceCode)).Select(g => new HistoricalDemandItem(location: g.Key.location, code: g.Key.sku, workspaceCode: g.Key.workspaceCode, dates: g.OrderBy(x => x.date).Select(x => x.date).ToList(), quantities: g.OrderBy(x => x.date).Select(x => x.quantity).ToList())).ToList();
            var payload = new HistoricalDemandPayload(agrupado);
            var url = $"{_baseUrl}/{_org}/historical_demand";
            var response = await _http.PostAsJsonAsync(url, payload);
            return StatusCode((int)response.StatusCode, new { success = response.IsSuccessStatusCode, message = response.IsSuccessStatusCode ? $"Demanda enviada: {agrupado.Count} artículos." : $"Error Paqtana: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}" });
        }

        /* ══════════════════════════════════════════════════════════
         * MÉTODOS PRIVADOS DE LECTURA Y AUXILIARES
         * ══════════════════════════════════════════════════════════ */
        private async Task<List<MasterInventoryItem>> LeerInventarioDesdeVistaConsolidadaAsync(string? workspaceFilter, CancellationToken ct = default)
        {
            var rows = new List<MasterInventoryItem>();
            var tiemposEntrega = await ObtenerTiemposEntregaAsync(ct);
            var cantidadesMinimas = await ObtenerCantidadesMinimasAsync(ct);
            var transitStockData = await ObtenerTransitStockAsync(workspaceFilter, ct);

            Console.WriteLine($"✅ Tiempos de entrega: {tiemposEntrega.Count} | Cantidades mínimas: {cantidadesMinimas.Count} | Transit: {transitStockData.Count}");

            var whereClause = string.IsNullOrEmpty(workspaceFilter) ? "WHERE 1=1" : ObtenerWhereClausePorWorkspace(workspaceFilter);
            var sql = $@"
SELECT 
    'Nacional'                                              AS location,
    TRIM(CODIGO_ARTICULO)                                   AS code,
    TRIM(DESCRIPCION)                                       AS description,
    'repuestos'                                             AS materialType,
    1                                                       AS multipleOrderQty,
    'USD'                                                   AS currency,
    NVL(COSTO_PROMEDIO, 0)                                  AS unitCost,
    1                                                       AS minimumOrderQty,
    'UNIT'                                                  AS unitOfMeasure,
    NVL(TIEMPO_ENTREGA, 180)                                AS supplyLeadTime,
    GREATEST(NVL(STOCK_DISPONIBLE_TOTAL, 0), 0)             AS onHandStock,
    0                                                       AS transitStock,
    0                                                       AS openDemandOrders,
    {ObtenerCondicionWorkspace()}                           AS workspace_codigo,
    TRIM(CLASE_ID)                                          AS clase_id,
    TRIM(GRUPO_ID)                                          AS grupo_id,
    TRIM(LINEA_COMP_ID)                                     AS linea_comp_id,
    NVL(VENDIDO_ULTIMO_MES, 0)                              AS vendido_ult_mes,
    NVL(VENDIDO_2025, 0)                                    AS vendido_2025,
    NVL(VENDIDO_2026_ACTUAL, 0)                             AS vendido_2026
FROM MV_INVENTARIO_CONSOLIDADO
{whereClause}
ORDER BY CODIGO_ARTICULO";

            var articulosLeidos = 0;
            var articulosConStock = 0;
            var articulosStockNegClamp = 0;

            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmd = new OracleCommand(sql, conn))
                await using (var rd = await cmd.ExecuteReaderAsync(ct))
                {
                    while (await rd.ReadAsync(ct))
                    {
                        var location = "Nacional";
                        var code = OracleToString(rd, 1);
                        var description = OracleToString(rd, 2);
                        var unitCost = OracleToDecimal(rd, 6);
                        var supplyLeadTimeOracle = OracleToInt(rd, 9, 180);
                        var onHandStock = OracleToInt(rd, 10);
                        var workspaceCode = OracleToString(rd, 13, "otro");
                        var claseId = OracleToString(rd, 14);
                        var grupoId = OracleToString(rd, 15);
                        var lineaCompId = OracleToString(rd, 16);
                        var vendidoUltimoMes = OracleToInt(rd, 17);
                        var vendido2025 = OracleToInt(rd, 18);
                        var vendido2026Actual = OracleToInt(rd, 19);

                        if (string.IsNullOrWhiteSpace(code)) continue;
                        articulosLeidos++;
                        if (articulosLeidos <= 3) Console.WriteLine($"🔎 [{articulosLeidos}] {code}: onHand={onHandStock} cost={unitCost} ws={workspaceCode}");
                        if (onHandStock > 0) articulosConStock++;
                        if (onHandStock < 0) { articulosStockNegClamp++; onHandStock = 0; }

                        var supplyLeadTime = tiemposEntrega.TryGetValue(code, out var tPersonalizado) ? tPersonalizado : supplyLeadTimeOracle;
                        var minimumOrderQuantity = cantidadesMinimas.TryGetValue(code, out var cMinima) ? cMinima : 1;

                        var transitStock = 0;
                        var ordenesTransito = "";
                        var codeNorm = NormalizarCodigo(code);

                        if (transitStockData.TryGetValue((code, location), out var ti))
                        { transitStock = ti.Cantidad; ordenesTransito = ti.Ordenes; }
                        else if (codeNorm != code && transitStockData.TryGetValue((codeNorm, location), out ti))
                        { transitStock = ti.Cantidad; ordenesTransito = ti.Ordenes; }
                        else
                        {
                            var match = transitStockData.FirstOrDefault(kvp => kvp.Key.Item2 == location && kvp.Key.Item1.Length >= 5 && NormalizarCodigo(kvp.Key.Item1) == codeNorm);
                            if (match.Key != default) { transitStock = match.Value.Cantidad; ordenesTransito = match.Value.Ordenes; }
                            else
                            {
                                var fallback = transitStockData.FirstOrDefault(kvp => kvp.Key.Item2 == location && kvp.Key.Item1.Length >= 5 && (codeNorm.Contains(NormalizarCodigo(kvp.Key.Item1)) || NormalizarCodigo(kvp.Key.Item1).Contains(codeNorm)));
                                if (fallback.Key != default) { transitStock = fallback.Value.Cantidad; ordenesTransito = fallback.Value.Ordenes; }
                            }
                        }

                        var additionalColumns = new List<AdditionalColumn>();
                        if (!string.IsNullOrWhiteSpace(claseId)) additionalColumns.Add(new AdditionalColumn(claseId, "CLASE_ID"));
                        if (!string.IsNullOrWhiteSpace(grupoId)) additionalColumns.Add(new AdditionalColumn(grupoId, "GRUPO_ID"));
                        if (!string.IsNullOrWhiteSpace(lineaCompId)) additionalColumns.Add(new AdditionalColumn(lineaCompId, "LINEA_COMP_ID"));
                        additionalColumns.Add(new AdditionalColumn(vendidoUltimoMes.ToString(), "VENDIDO_ULTIMO_MES"));
                        additionalColumns.Add(new AdditionalColumn(vendido2025.ToString(), "VENDIDO_2025"));
                        additionalColumns.Add(new AdditionalColumn(vendido2026Actual.ToString(), "VENDIDO_2026_ACTUAL"));
                        if (transitStock > 0)
                        {
                            additionalColumns.Add(new AdditionalColumn(transitStock.ToString(), "TRANSIT_STOCK_QTY"));
                            additionalColumns.Add(new AdditionalColumn(ordenesTransito, "TRANSIT_STOCK_ORDERS"));
                        }

                        rows.Add(new MasterInventoryItem(
                            location: location, code: code, description: description,
                            materialType: "repuestos", multipleOrderQuantity: 1, currency: "USD",
                            unitCost: unitCost, minimumOrderQuantity: minimumOrderQuantity,
                            unitOfMeasure: "UNIT", supplyLeadTime: supplyLeadTime,
                            onHandStock: onHandStock, transitStock: transitStock,
                            openDemandOrders: 0, batchIdentifier: null, batchExpiryDate: null,
                            workspaceCode: workspaceCode, additionalColumns: additionalColumns));
                    }
                }
            }

            Console.WriteLine($"\n✅ Lectura: {rows.Count} artículos | Con stock: {articulosConStock} | Sin stock: {rows.Count - articulosConStock}");
            if (articulosStockNegClamp > 0) Console.WriteLine($"   ⚠️  Stock negativo → 0: {articulosStockNegClamp}");
            return rows;
        }

        private async Task<List<MasterInventoryItem>> LeerInventarioDesdeVistaConsolidadaAsync2(string? workspaceFilter, CancellationToken ct = default)
        {
            var rows = new List<MasterInventoryItem>();
            var tiemposEntrega = await ObtenerTiemposEntregaAsync(ct);
            var cantidadesMinimas = await ObtenerCantidadesMinimasAsync(ct);
            var whereClause = string.IsNullOrEmpty(workspaceFilter) ? "WHERE 1=1" : ObtenerWhereClausePorWorkspace(workspaceFilter);
            var sql = $@"SELECT 'nacional' AS location, TRIM(CODIGO_ARTICULO) AS code, TRIM(DESCRIPCION) AS description, 'repuestos' AS materialType, 1 AS multipleOrderQuantity, 'USD' AS currency, NVL(COSTO_PROMEDIO, 0) AS unitCost, 1 AS minimumOrderQuantity, 'UNIT' AS unitOfMeasure, NVL(TIEMPO_ENTREGA, 180) AS supplyLeadTime, NVL(STOCK_DISPONIBLE_TOTAL, 0) AS onHandStock, 0 AS transitStock, 0 AS openDemandOrders, {ObtenerCondicionWorkspace()} AS workspace_codigo, TRIM(CLASE_ID) AS clase_id, TRIM(GRUPO_ID) AS grupo_id, TRIM(LINEA_COMP_ID) AS linea_comp_id FROM MV_INVENTARIO_CONSOLIDADO {whereClause} ORDER BY CODIGO_ARTICULO";
            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmd = new OracleCommand(sql, conn))
                await using (var rd = await cmd.ExecuteReaderAsync(ct))
                {
                    while (await rd.ReadAsync(ct))
                    {
                        var code = OracleToString(rd, 1);
                        if (string.IsNullOrWhiteSpace(code)) continue;
                        var supplyLeadTime = tiemposEntrega.TryGetValue(code, out var t) ? t : OracleToInt(rd, 9, 180);
                        var minimumOrderQuantity = cantidadesMinimas.TryGetValue(code, out var c) ? c : 1;
                        var additionalColumns = new List<AdditionalColumn>();
                        var claseId = OracleToString(rd, 14); var grupoId = OracleToString(rd, 15); var lineaCompId = OracleToString(rd, 16);
                        if (!string.IsNullOrWhiteSpace(claseId)) additionalColumns.Add(new AdditionalColumn(claseId, "CLASE_ID"));
                        if (!string.IsNullOrWhiteSpace(grupoId)) additionalColumns.Add(new AdditionalColumn(grupoId, "GRUPO_ID"));
                        if (!string.IsNullOrWhiteSpace(lineaCompId)) additionalColumns.Add(new AdditionalColumn(lineaCompId, "LINEA_COMP_ID"));
                        rows.Add(new MasterInventoryItem(location: "Nacional", code: code, description: OracleToString(rd, 2), materialType: "repuestos", multipleOrderQuantity: 1, currency: "USD", unitCost: OracleToDecimal(rd, 6), minimumOrderQuantity: minimumOrderQuantity, unitOfMeasure: "UNIT", supplyLeadTime: supplyLeadTime, onHandStock: OracleToInt(rd, 10), transitStock: 0, openDemandOrders: 0, batchIdentifier: null, batchExpiryDate: null, workspaceCode: OracleToString(rd, 13, "otro"), additionalColumns: additionalColumns));
                    }
                }
            }
            Console.WriteLine($"✅ Leídos {rows.Count} artículos (async2)");
            return rows;
        }

        private async Task<List<MasterInventoryItem>> LeerInventarioOracleAsync(string oficina, string workspace, CancellationToken ct = default)
        {
            var rows = new List<MasterInventoryItem>();
            const string sql = @"SELECT :oficina AS location, TRIM(ar.articulo) AS code, TRIM(ar.nombre) AS description, TRIM(gr.descripc) AS materialType, 0 AS multipleOrderQuantity, 'USD' AS currency, ub.costo AS unitCost, 0 AS minimumOrderQuantity, 'UN' AS unitOfMeasure, 0 AS supplyLeadTime, 0 AS onHandStock, 0 AS transitStock, 0 AS openDemandOrders, 'DEFAULT_BATCH' AS batchIdentifier, TRUNC(SYSDATE + 365) AS batchExpiryDate, :workspace AS workspaceCode FROM alm_ubicacion ub JOIN alm_articulos ar ON ar.articulo = ub.artl_articulo JOIN alm_gruparti gr ON gr.cinv_clase = ub.artl_clase AND gr.codigrup = ub.artl_codigrup WHERE ub.secc_oficina = :oficina AND ub.existencia > 0";
            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmd = new OracleCommand(sql, conn))
                {
                    cmd.Parameters.Add("oficina", oficina);
                    cmd.Parameters.Add("workspace", workspace);
                    await using (var rd = await cmd.ExecuteReaderAsync(ct))
                    {
                        while (await rd.ReadAsync(ct))
                            rows.Add(new MasterInventoryItem(location: rd.GetString(0), code: rd.GetString(1), description: rd.GetString(2), materialType: rd.GetString(3), multipleOrderQuantity: rd.GetInt32(4), currency: rd.GetString(5), unitCost: rd.GetDecimal(6), minimumOrderQuantity: rd.GetInt32(7), unitOfMeasure: rd.GetString(8), supplyLeadTime: rd.GetInt32(9), onHandStock: rd.GetInt32(10), transitStock: rd.GetInt32(11), openDemandOrders: rd.GetInt32(12), batchIdentifier: rd.GetString(13), batchExpiryDate: rd.GetDateTime(14).ToString("yyyy-MM-dd"), workspaceCode: rd.GetString(15), additionalColumns: new List<AdditionalColumn>()));
                    }
                }
            }
            return rows;
        }

        /* ═══════════════════════════════════════════════════════════════════════
         * RESPALDO ANTIGUO — NO ELIMINAR
         * ═══════════════════════════════════════════════════════════════════════ */
        private async Task<Dictionary<(string codigo, string localidad), (int Cantidad, string Ordenes)>> ObtenerTransitStockAsync1(string? workspaceFilter, CancellationToken ct = default)
        {
            var transitStock = new Dictionary<(string, string), (int, string)>();
            try
            {
                const string sql = @"
WITH facturado AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) WHEN dibl.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 3) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_facturada
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    GROUP BY ib.ordenid, CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) WHEN dibl.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 3) ELSE dibl.codigo END
),
pendiente_por_orden AS (
    SELECT
        CASE WHEN doc.codigo ~ '^S[0-9]+$' THEN SUBSTRING(doc.codigo FROM 2) WHEN doc.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(doc.codigo FROM 3) ELSE doc.codigo END AS codigo,
        oc.invoicen AS orden_nombre, doc.cantidad AS cantidad_solicitada,
        COALESCE(f.cantidad_facturada, 0) AS cantidad_enviada,
        GREATEST(doc.cantidad - COALESCE(f.cantidad_facturada, 0), 0) AS cantidad_pendiente
    FROM detalleordencompra doc JOIN ordenescompra oc ON oc.orden_id = doc.orden_id JOIN cotizaciones cot ON cot.cotizacionid = oc.idcotizacion
    LEFT JOIN facturado f ON f.orden_id = doc.orden_id AND f.codigo = CASE WHEN doc.codigo ~ '^S[0-9]+$' THEN SUBSTRING(doc.codigo FROM 2) WHEN doc.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(doc.codigo FROM 3) ELSE doc.codigo END
    WHERE cot.proveedorid <> 1 AND doc.cantidad > COALESCE(f.cantidad_facturada, 0)
)
SELECT codigo, 'Nacional' AS localidad, SUM(cantidad_pendiente)::INT AS cantidad_pendiente,
    STRING_AGG(orden_nombre || '(sol:' || cantidad_solicitada || '|env:' || cantidad_enviada || '|pen:' || cantidad_pendiente || ')', ' | ' ORDER BY orden_nombre) AS ordenes
FROM pendiente_por_orden GROUP BY codigo ORDER BY codigo";
                await using (var connection = new NpgsqlConnection(_pgConn))
                {
                    await connection.OpenAsync(ct);
                    await using (var cmd = new NpgsqlCommand(sql, connection))
                    await using (var reader = await cmd.ExecuteReaderAsync(ct))
                    {
                        while (await reader.ReadAsync(ct))
                        {
                            var codigo = reader.GetString(0); var localidad = reader.GetString(1);
                            var cantidad = reader.GetInt32(2); var ordenes = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
                            transitStock[(codigo, localidad)] = (cantidad, ordenes);
                        }
                    }
                }
                Console.WriteLine($"📊 Transit Stock: {transitStock.Count} combinaciones | {transitStock.Values.Sum(x => x.Item1):N0} unidades totales");
            }
            catch (Exception ex) { Console.WriteLine($"⚠️ Error cargando transit stock: {ex.Message}"); }
            return transitStock;
        }

        /* ═══════════════════════════════════════════════════════════════════════
         * ✅ VERSIÓN ACTIVA: Transit Stock desde BL (no liquidados) + OC pendientes
         * ═══════════════════════════════════════════════════════════════════════ */
        private async Task<Dictionary<(string codigo, string localidad), (int Cantidad, string Ordenes)>>
            ObtenerTransitStockAsync(string? workspaceFilter, CancellationToken ct = default)
        {
            var transitStock = new Dictionary<(string, string), (int, string)>();
            try
            {
                const string sql = @"
WITH
total_embarcado AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$'  THEN SUBSTRING(dibl.codigo FROM 2)
             WHEN dibl.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 3)
             ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_embarcada
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    GROUP BY ib.ordenid, 2
),
bl_transito AS (
    SELECT
        CASE WHEN dibl.codigo ~ '^S[0-9]+$'  THEN SUBSTRING(dibl.codigo FROM 2)
             WHEN dibl.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 3)
             ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad)::INT AS cantidad,
        STRING_AGG(
            ib.invoicebl || '/BL:' || b.nombre ||
            '(qty:' || dibl.cantidad::text || '/' || b.estado || ')',
            ' | ' ORDER BY ib.invoicebl
        ) AS detalle
    FROM detalleinvoicebl dibl
    JOIN invoicebl ib ON ib.id = dibl.invoiceblid
    JOIN bl b ON b.id = ib.idbl
    WHERE ib.id = (SELECT MIN(ib2.id) FROM invoicebl ib2 WHERE ib2.idbl = ib.idbl)
    AND b.estado != 'liquidado'
    AND dibl.cantidad > 0
    GROUP BY 1
),
oc_pendiente AS (
    SELECT
        CASE WHEN doc.codigo ~ '^S[0-9]+$'  THEN SUBSTRING(doc.codigo FROM 2)
             WHEN doc.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(doc.codigo FROM 3)
             ELSE doc.codigo END AS codigo,
        SUM(GREATEST(doc.cantidad - COALESCE(te.cantidad_embarcada, 0), 0))::INT AS cantidad,
        STRING_AGG(
            oc.invoicen ||
            '(oc:' || doc.cantidad::text ||
            '|emb:' || COALESCE(te.cantidad_embarcada, 0)::text ||
            '|pen:' || GREATEST(doc.cantidad - COALESCE(te.cantidad_embarcada, 0), 0)::text || ')',
            ' | ' ORDER BY oc.invoicen
        ) AS detalle
    FROM detalleordencompra doc
    JOIN ordenescompra  oc  ON oc.orden_id      = doc.orden_id
    JOIN cotizaciones   cot ON cot.cotizacionid = oc.idcotizacion
    LEFT JOIN total_embarcado te
           ON te.orden_id = doc.orden_id
          AND te.codigo   = CASE WHEN doc.codigo ~ '^S[0-9]+$'  THEN SUBSTRING(doc.codigo FROM 2)
                                 WHEN doc.codigo ~ '^LC[0-9]+$' THEN SUBSTRING(doc.codigo FROM 3)
                                 ELSE doc.codigo END
    WHERE cot.proveedorid <> 1
    GROUP BY 1
    HAVING SUM(GREATEST(doc.cantidad - COALESCE(te.cantidad_embarcada, 0), 0)) > 0
),
todo AS (
    SELECT codigo, cantidad, detalle FROM bl_transito
    UNION ALL
    SELECT codigo, cantidad, detalle FROM oc_pendiente
)
SELECT
    codigo,
    'Nacional'                 AS localidad,
    SUM(cantidad)::INT         AS cantidad_total,
    STRING_AGG(detalle, ' | ') AS ordenes
FROM todo
GROUP BY codigo
HAVING SUM(cantidad) > 0
ORDER BY codigo";

                await using (var connection = new NpgsqlConnection(_pgConn))
                {
                    await connection.OpenAsync(ct);
                    await using (var cmd = new NpgsqlCommand(sql, connection))
                    await using (var reader = await cmd.ExecuteReaderAsync(ct))
                    {
                        while (await reader.ReadAsync(ct))
                        {
                            var codigo = reader.GetString(0);
                            var localidad = reader.GetString(1);
                            var cantidad = reader.GetInt32(2);
                            var ordenes = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
                            transitStock[(codigo, localidad)] = (cantidad, ordenes);
                        }
                    }
                }
                Console.WriteLine($"📊 Transit Stock: {transitStock.Count} artículos | {transitStock.Values.Sum(x => x.Item1):N0} unidades totales");
            }
            catch (Exception ex) { Console.WriteLine($"⚠️ Error cargando transit stock: {ex.Message}"); }
            return transitStock;
        }

        private static string NormalizarCodigo(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return codigo;
            if (System.Text.RegularExpressions.Regex.IsMatch(codigo, @"^S\d+$")) return codigo.Substring(1);
            if (System.Text.RegularExpressions.Regex.IsMatch(codigo, @"^LC\d+$")) return codigo.Substring(2);
            return codigo;
        }

        private string ObtenerWhereClausePorWorkspace(string workspaceCode) => workspaceCode switch
        {
            "zh66" => "WHERE TRIM(CLASE_ID) = 'IR07KYTN'",
            "fl27" => "WHERE TRIM(CLASE_ID) = 'IR01LYNK'",
            "7xvc" => "WHERE TRIM(CLASE_ID) = 'IL01LUBR'",
            "vogv" => "WHERE TRIM(CLASE_ID) = 'IR05SNWD'",
            "c1x1" => "WHERE TRIM(CLASE_ID) = 'IR06CASE'",
            "wpkq" => "WHERE TRIM(CLASE_ID) = 'IR03SNSV'",
            "qjaf" => "WHERE TRIM(CLASE_ID) = 'IR04SNPK'",
            "rl6p" => "WHERE TRIM(CLASE_ID) = 'IR10MULT'",
            "e5p6" => "WHERE TRIM(CLASE_ID) = 'IR02SNCA' AND (TRIM(GRUPO_ID) IN ('ACC', 'CBN', 'CHS', 'DFR', 'FLT', 'FRN', 'HRR') OR (TRIM(GRUPO_ID) = 'MTR' AND TRIM(LINEA_COMP_ID) = 'L03'))",
            "y08y" => "WHERE TRIM(CLASE_ID) = 'IR02SNCA' AND (TRIM(GRUPO_ID) IN ('SEL', 'SUS', 'TRN') OR (TRIM(GRUPO_ID) = 'MTR' AND TRIM(LINEA_COMP_ID) IN ('L01', 'L02', 'L04')))",
            _ => "WHERE 1=1"
        };

        private string ObtenerCondicionWorkspace() => @"CASE
        WHEN TRIM(CLASE_ID) = 'IR07KYTN' THEN 'zh66'
        WHEN TRIM(CLASE_ID) = 'IR01LYNK' THEN 'fl27'
        WHEN TRIM(CLASE_ID) = 'IL01LUBR' THEN '7xvc'
        WHEN TRIM(CLASE_ID) = 'IR05SNWD' THEN 'vogv'
        WHEN TRIM(CLASE_ID) = 'IR06CASE' THEN 'c1x1'
        WHEN TRIM(CLASE_ID) = 'IR03SNSV' THEN 'wpkq'
        WHEN TRIM(CLASE_ID) = 'IR04SNPK' THEN 'qjaf'
        WHEN TRIM(CLASE_ID) = 'IR10MULT' THEN 'rl6p'
        WHEN TRIM(CLASE_ID) = 'IR02SNCA' AND TRIM(GRUPO_ID) IN ('ACC', 'CBN', 'CHS', 'DFR', 'FLT', 'FRN', 'HRR') THEN 'e5p6'
        WHEN TRIM(CLASE_ID) = 'IR02SNCA' AND TRIM(GRUPO_ID) = 'MTR' AND TRIM(LINEA_COMP_ID) = 'L03' THEN 'e5p6'
        WHEN TRIM(CLASE_ID) = 'IR02SNCA' AND TRIM(GRUPO_ID) IN ('SEL', 'SUS', 'TRN') THEN 'y08y'
        WHEN TRIM(CLASE_ID) = 'IR02SNCA' AND TRIM(GRUPO_ID) = 'MTR' AND TRIM(LINEA_COMP_ID) IN ('L01', 'L02', 'L04') THEN 'y08y'
        WHEN TRIM(CLASE_ID) = 'IR02SNCA' THEN 'otro'
        ELSE 'otro'
    END";

        private async Task<Dictionary<string, int>> ObtenerTiemposEntregaAsync(CancellationToken ct = default)
        {
            var tiempos = new Dictionary<string, int>();
            try
            {
                await using (var connection = new NpgsqlConnection(_pgConn))
                {
                    await connection.OpenAsync(ct);
                    await using (var cmd = new NpgsqlCommand("SELECT codigo_articulo, tiempo_entrega FROM alm_tiempo_entrega ORDER BY codigo_articulo", connection))
                    await using (var reader = await cmd.ExecuteReaderAsync(ct))
                    { while (await reader.ReadAsync(ct)) tiempos[reader.GetString(0)] = reader.GetInt32(1); }
                }
                Console.WriteLine($"📊 Tiempos de entrega: {tiempos.Count}");
            }
            catch (Exception ex) { Console.WriteLine($"⚠️ Error cargando tiempos de entrega: {ex.Message}"); }
            return tiempos;
        }

        private async Task<Dictionary<string, int>> ObtenerCantidadesMinimasAsync(CancellationToken ct = default)
        {
            var cantidades = new Dictionary<string, int>();
            try
            {
                await using (var connection = new NpgsqlConnection(_pgConn))
                {
                    await connection.OpenAsync(ct);
                    await using (var cmd = new NpgsqlCommand("SELECT codigo_articulo, cantidad_minima FROM alm_cantidad_minima ORDER BY codigo_articulo", connection))
                    await using (var reader = await cmd.ExecuteReaderAsync(ct))
                    { while (await reader.ReadAsync(ct)) cantidades[reader.GetString(0)] = reader.GetInt32(1); }
                }
                Console.WriteLine($"📊 Cantidades mínimas: {cantidades.Count}");
            }
            catch (Exception ex) { Console.WriteLine($"⚠️ Error cargando cantidades mínimas: {ex.Message}"); }
            return cantidades;
        }

        private async Task ActualizarVistaPivotAsync(CancellationToken ct = default)
        {
            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmd = new OracleCommand("BEGIN SP_CREAR_VISTA_PIVOT('01/01/2025', NULL); END;", conn))
                {
                    cmd.CommandTimeout = 300;
                    await cmd.ExecuteNonQueryAsync(ct);
                }
            }
            Console.WriteLine($"✅ Vista pivot actualizada: 01/01/2025 - {DateTime.Now:dd/MM/yyyy}");
        }

        private async Task<List<HistoricalDemandItem>> LeerDemandaDesdeVistaPivotAsync(string? workspaceFilter, CancellationToken ct = default)
        {
            var items = new List<HistoricalDemandItem>();
            var dateColumns = new List<string>();
            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmdMeta = new OracleCommand(@"SELECT column_name FROM user_tab_columns WHERE table_name = 'VW_VENTAS_PIVOT_PLUS' AND column_name NOT IN ('TIPO_MATERIAL', 'LOCALIDAD', 'CODIGO', 'DESCRIPCION', 'UNIDAD_MEDIDA', 'CLASE_ID', 'CLASE', 'GRUPO_ID', 'GRUPO', 'LINEA_COMPETENCIA_ID', 'LINEA_COMPETENCIA', 'WORKSPACE_CODIGO', 'VENDEDOR') ORDER BY column_name", conn))
                await using (var rdMeta = await cmdMeta.ExecuteReaderAsync(ct))
                { while (await rdMeta.ReadAsync(ct)) dateColumns.Add(rdMeta.GetString(0)); }

                if (!dateColumns.Any()) { Console.WriteLine("⚠️ No se encontraron columnas de fecha en la vista pivot"); return items; }

                var columnList = string.Join(", ", dateColumns.Select(c => $"\"{c}\""));
                var whereClause = string.IsNullOrEmpty(workspaceFilter) ? "" : "WHERE workspace_codigo = :workspaceCode";
                var sql = $"SELECT codigo, workspace_codigo, {columnList} FROM VW_VENTAS_PIVOT_PLUS {whereClause} ORDER BY codigo";

                await using (var cmd = new OracleCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(workspaceFilter)) cmd.Parameters.Add("workspaceCode", workspaceFilter);
                    await using (var rd = await cmd.ExecuteReaderAsync(ct))
                    {
                        var articulosProcesados = 0;
                        while (await rd.ReadAsync(ct))
                        {
                            var codigo = rd.GetString(0);
                            var workspaceCode = rd.GetString(1) switch { "f127" => "fl27", var x => x };
                            var dates = new List<string>(); var quantities = new List<int>(); var totalNeto = 0;
                            for (int i = 0; i < dateColumns.Count; i++)
                            {
                                if (!rd.IsDBNull(i + 2))
                                {
                                    var quantity = Convert.ToInt32(rd.GetDecimal(i + 2));
                                    totalNeto += quantity;
                                    if (quantity != 0)
                                    {
                                        var dateParts = dateColumns[i].Split('/');
                                        if (dateParts.Length == 3) { dates.Add($"{dateParts[2]}-{dateParts[1]}-{dateParts[0]}"); quantities.Add(quantity); }
                                    }
                                }
                            }
                            if (dates.Any() && totalNeto > 0)
                                items.Add(new HistoricalDemandItem(location: "Nacional", code: codigo, workspaceCode: workspaceCode, dates: dates, quantities: quantities));
                            if (++articulosProcesados % 1000 == 0) Console.WriteLine($"    Procesados {articulosProcesados} artículos...");
                        }
                    }
                }
            }
            Console.WriteLine($"✅ Leídos {items.Count} artículos con demanda");
            return items;
        }

        private async Task<List<HistoricalDemandItem>> LeerDemandaDesdeVistaPivotAsync2(string? workspaceFilter, CancellationToken ct = default)
        {
            var items = new List<HistoricalDemandItem>();
            var dateColumns = new List<string>();
            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmdMeta = new OracleCommand(@"SELECT column_name FROM user_tab_columns WHERE table_name = 'VW_VENTAS_PIVOT_PLUS' AND column_name NOT IN ('TIPO_MATERIAL', 'LOCALIDAD', 'CODIGO', 'DESCRIPCION', 'UNIDAD_MEDIDA', 'CLASE_ID', 'CLASE', 'GRUPO_ID', 'GRUPO', 'LINEA_COMPETENCIA_ID', 'LINEA_COMPETENCIA', 'WORKSPACE_CODIGO', 'VENDEDOR') ORDER BY column_name", conn))
                await using (var rdMeta = await cmdMeta.ExecuteReaderAsync(ct))
                { while (await rdMeta.ReadAsync(ct)) dateColumns.Add(rdMeta.GetString(0)); }

                if (!dateColumns.Any()) { Console.WriteLine("⚠️ No se encontraron columnas de fecha en la vista pivot"); return items; }

                var columnList = string.Join(", ", dateColumns.Select(c => $"\"{c}\""));
                var whereClause = string.IsNullOrEmpty(workspaceFilter) ? "" : "WHERE workspace_codigo = :workspaceCode";
                var sql = $"SELECT codigo, workspace_codigo, {columnList} FROM VW_VENTAS_PIVOT_PLUS {whereClause} ORDER BY codigo";

                await using (var cmd = new OracleCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(workspaceFilter)) cmd.Parameters.Add("workspaceCode", workspaceFilter);
                    await using (var rd = await cmd.ExecuteReaderAsync(ct))
                    {
                        var articulosProcesados = 0;
                        while (await rd.ReadAsync(ct))
                        {
                            var codigo = rd.GetString(0);
                            var workspaceCode = rd.GetString(1) switch { "f127" => "fl27", var x => x };
                            var dates = new List<string>(); var quantities = new List<int>();
                            for (int i = 0; i < dateColumns.Count; i++)
                            {
                                if (!rd.IsDBNull(i + 2))
                                {
                                    var quantity = Convert.ToInt32(rd.GetDecimal(i + 2));
                                    if (quantity > 0)
                                    {
                                        var dateParts = dateColumns[i].Split('/');
                                        if (dateParts.Length == 3) { dates.Add($"{dateParts[2]}-{dateParts[1]}-{dateParts[0]}"); quantities.Add(quantity); }
                                    }
                                }
                            }
                            if (dates.Any()) items.Add(new HistoricalDemandItem(location: "Nacional", code: codigo, workspaceCode: workspaceCode, dates: dates, quantities: quantities));
                            if (++articulosProcesados % 1000 == 0) Console.WriteLine($"    Procesados {articulosProcesados} artículos...");
                        }
                    }
                }
            }
            Console.WriteLine($"✅ Leídos {items.Count} artículos con demanda");
            return items;
        }

        private async Task<List<HistoricalDemandFlat>> LeerDemandaOracleAsync(DateTime desde, DateTime hasta, string location, string workspaceCode, CancellationToken ct = default)
        {
            var rows = new List<HistoricalDemandFlat>();
            const string sql = @"SELECT artl_articulo, TRUNC(fecha) AS fecha, SUM(cantidad) AS quantity FROM (SELECT dm.artl_articulo, v.fecha, dm.cantidad FROM alm_detamovi dm JOIN ven_ventas v ON v.ofcn_compania = dm.vnta_compania AND v.ofcn_oficina = dm.vnta_oficina AND v.serie = dm.vnta_serie AND v.numero = dm.vnta_numero AND v.tpcm_tipocomp = dm.vnta_tipocomp WHERE dm.entrsali = 'S' AND v.egen_estado IN ('VG','CA') AND v.fecha BETWEEN :ini AND :fin) ventas GROUP BY artl_articulo, TRUNC(fecha) HAVING SUM(cantidad) >= 0 ORDER BY artl_articulo, fecha";
            await using (var conn = new OracleConnection(_oracleCs))
            {
                await conn.OpenAsync(ct);
                await using (var cmd = new OracleCommand(sql, conn))
                {
                    cmd.Parameters.Add("ini", OracleDbType.Date).Value = desde;
                    cmd.Parameters.Add("fin", OracleDbType.Date).Value = hasta;
                    await using (var rd = await cmd.ExecuteReaderAsync(ct))
                    { while (await rd.ReadAsync(ct)) rows.Add(new HistoricalDemandFlat(location: location, workspaceCode: workspaceCode, sku: rd.GetString(0), date: rd.GetDateTime(1).ToString("yyyy-MM-dd"), quantity: rd.GetInt32(2))); }
                }
            }
            return rows;
        }

        /* ---------- DTOs Paqtana ---------- */
        public record MasterInventoryItem(
            string location, string code, string description, string materialType,
            int multipleOrderQuantity, string currency, decimal unitCost, int minimumOrderQuantity,
            string unitOfMeasure, int supplyLeadTime, int onHandStock, int transitStock,
            int openDemandOrders, string? batchIdentifier, string? batchExpiryDate,
            string workspaceCode, List<AdditionalColumn> additionalColumns);

        public record AdditionalColumn(string content, string name);
        public record HistoricalDemandFlat(string location, string workspaceCode, string sku, string date, int quantity);
        public record HistoricalDemandPayload(List<HistoricalDemandItem> data);
        public record HistoricalDemandItem(string location, string code, string workspaceCode, List<string> dates, List<int> quantities);

        private static int OracleToInt(IDataReader rd, int index, int defaultValue = 0) { try { if (rd.IsDBNull(index)) return defaultValue; return Convert.ToInt32(Math.Truncate(Convert.ToDecimal(rd.GetValue(index)))); } catch { return defaultValue; } }
        private static decimal OracleToDecimal(IDataReader rd, int index, decimal defaultValue = 0m) { try { if (rd.IsDBNull(index)) return defaultValue; return Convert.ToDecimal(rd.GetValue(index)); } catch { return defaultValue; } }
        private static string OracleToString(IDataReader rd, int index, string defaultValue = "") { try { if (rd.IsDBNull(index)) return defaultValue; return rd.GetString(index)?.Trim() ?? defaultValue; } catch { return defaultValue; } }
    }
}