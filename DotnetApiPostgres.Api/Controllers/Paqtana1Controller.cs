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
    public class Paqtana1Controller : ControllerBase
    {
        private readonly HttpClient _http;
        private readonly string _org;
        private readonly string _jwt;
        private readonly string _baseUrl;
        private readonly IConfiguration _cfg;

        public Paqtana1Controller(IHttpClientFactory http, IConfiguration cfg)
        {
            _http = http.CreateClient("paqtana");
            _cfg = cfg;
            _org = cfg["Paqtana:OrgSlug"];
            _jwt = cfg["Paqtana:Jwt"];
            _baseUrl = cfg["Paqtana:BaseUrl"];
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _jwt);

            // 🔧 FIX 1: Reducir timeout a 2 minutos (en lugar de 10)
            // Esto evita que Swagger se quede esperando indefinidamente
            _http.Timeout = TimeSpan.FromMinutes(2);
        }

        /* ----------------------------------------------------------
         * 0) VISTA PREVIA DE DATOS (sin enviar)
         * ---------------------------------------------------------- */
        [HttpGet("master-inventory22/preview")]
        public async Task<IActionResult> PreviewInventoryData22(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] int limit = 5)
        {
            try
            {
                // 🔧 FIX 2: Agregar CancellationToken con timeout
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

                var lista = await LeerInventarioDesdeVistaConsolidadaAsync22(workspaceCode, cts.Token);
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
            catch (OperationCanceledException)
            {
                return StatusCode(408, new
                {
                    success = false,
                    message = "La operación excedió el tiempo límite de 30 segundos",
                    tip = "La consulta a Oracle está tardando demasiado. Considera usar un workspace específico."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error al obtener vista previa: {ex.Message}",
                    details = ex.ToString()
                });
            }
        }

        /* ----------------------------------------------------------
         * 1) ENVIAR MASTER-INVENTORY desde Vista Consolidada
         * ---------------------------------------------------------- */
        [HttpPost("master-inventory22/oracle")]
        public async Task<IActionResult> SendInventoryFromOracle22(
            [FromQuery] string? workspaceCode = null,
            [FromQuery] int batchSize = 500)
        {
            try
            {
                // 🔧 FIX 3: Timeout más largo para operaciones POST (5 minutos)
                using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

                var lista = await LeerInventarioDesdeVistaConsolidadaAsync22(workspaceCode, cts.Token);
                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay inventario para enviar." });

                Console.WriteLine($">>> Total artículos de inventario a enviar: {lista.Count}");

                if (lista.Any())
                {
                    Console.WriteLine(">>> Ejemplo del primer item:");
                    Console.WriteLine(JsonSerializer.Serialize(lista.First(), new JsonSerializerOptions { WriteIndented = true }));
                }

                var totalEnviados = 0;
                var totalLotes = (int)Math.Ceiling((double)lista.Count / batchSize);
                var errores = new List<string>();

                for (int i = 0; i < lista.Count; i += batchSize)
                {
                    var lote = lista.Skip(i).Take(batchSize).ToList();
                    var numeroLote = (i / batchSize) + 1;

                    Console.WriteLine($">>> Enviando lote {numeroLote}/{totalLotes} ({lote.Count} artículos)...");

                    var payload = new { data = lote };
                    var url = $"{_baseUrl}/{_org}/master_inventory?auto_calculate=true";

                    try
                    {
                        var response = await _http.PutAsJsonAsync(url, payload, cts.Token);
                        var responseBody = await response.Content.ReadAsStringAsync();

                        if (response.IsSuccessStatusCode)
                        {
                            totalEnviados += lote.Count;
                            Console.WriteLine($"✅ Lote {numeroLote}/{totalLotes} enviado correctamente");
                        }
                        else
                        {
                            var error = $"Lote {numeroLote}: {response.StatusCode} - {responseBody}";
                            errores.Add(error);
                            Console.WriteLine($"❌ {error}");
                        }

                        if (i + batchSize < lista.Count)
                        {
                            await Task.Delay(1000, cts.Token);
                        }
                    }
                    catch (Exception ex)
                    {
                        var error = $"Lote {numeroLote}: {ex.Message}";
                        errores.Add(error);
                        Console.WriteLine($"❌ Error en lote: {error}");
                    }
                }

                return Ok(new
                {
                    success = errores.Count == 0,
                    message = errores.Count == 0
                        ? $"✅ Inventario enviado exitosamente: {totalEnviados}/{lista.Count} artículos"
                        : $"⚠️ Proceso completado con errores: {totalEnviados}/{lista.Count} artículos enviados",
                    workspace = workspaceCode ?? "TODOS",
                    totalArticulos = lista.Count,
                    articulosEnviados = totalEnviados,
                    lotesTotales = totalLotes,
                    loteSize = batchSize,
                    errores = errores
                });
            }
            catch (OperationCanceledException)
            {
                return StatusCode(408, new
                {
                    success = false,
                    message = "La operación excedió el tiempo límite de 5 minutos"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error al enviar inventario: {ex.Message}",
                    details = ex.ToString()
                });
            }
        }

        /* ----------------------------------------------------------
         * 2) LEER INVENTARIO desde VISTA CONSOLIDADA con VENTAS
         * ---------------------------------------------------------- */
        private async Task<List<MasterInventoryItem>> LeerInventarioDesdeVistaConsolidadaAsync22(
            string? workspaceCode = null,
            CancellationToken cancellationToken = default)
        {
            var lista = new List<MasterInventoryItem>();

            // 🔧 FIX 4: Configurar timeout en la conexión de Oracle
            using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));

            // Configurar timeout de comando a 60 segundos
            conn.Open();

            var sql = @"
SELECT 
    c.WORKSPACE_CODE,
    c.ARTICULO,
    c.DESCRIPCION,
    c.PRECIO_UNITARIO,
    c.MULTIPLE_PEDIDO,
    c.UNIDAD_MEDIDA,
    c.TIEMPO_ENTREGA,
    c.STOCK_DISPONIBLE,
    c.STOCK_TRANSITO,
    c.PEDIDOS_ABIERTOS,
    c.CLASE_ID,
    c.GRUPO_ID,
    c.LINEA_COMP_ID,
    c.VENDIDO_ULTIMO_MES,
    c.VENDIDO_2025,
    c.VENDIDO_2026_ACTUAL
FROM VW_PAQTANA_INV_CONSOLIDADA c";

            if (!string.IsNullOrWhiteSpace(workspaceCode))
            {
                sql += " WHERE c.WORKSPACE_CODE = :wscode";
            }

            using var cmd = new OracleCommand(sql, conn);

            // 🔧 FIX 5: Establecer timeout del comando
            cmd.CommandTimeout = 60; // 60 segundos

            if (!string.IsNullOrWhiteSpace(workspaceCode))
            {
                cmd.Parameters.Add(new OracleParameter("wscode", workspaceCode));
            }

            // 🔧 FIX 6: Ejecutar con CancellationToken
            using var rd = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await rd.ReadAsync(cancellationToken))
            {
                var wsCode = rd.GetString(0);
                var codigo = rd.GetString(1);
                var descripcion = rd.GetString(2);
                var precio = rd.GetDecimal(3);
                var multiple = rd.GetInt32(4);
                var uMedida = rd.GetString(5);
                var leadTime = rd.GetInt32(6);
                var stockDisp = rd.GetInt32(7);
                var stockTran = rd.GetInt32(8);
                var pedAb = rd.GetInt32(9);
                var claseId = rd.IsDBNull(10) ? "" : rd.GetString(10);
                var grupoId = rd.IsDBNull(11) ? "" : rd.GetString(11);
                var lineaCompId = rd.IsDBNull(12) ? "" : rd.GetString(12);
                var vendidoUltimoMes = rd.IsDBNull(13) ? 0 : rd.GetInt32(13);
                var vendido2025 = rd.IsDBNull(14) ? 0 : rd.GetInt32(14);
                var vendido2026 = rd.IsDBNull(15) ? 0 : rd.GetInt32(15);

                lista.Add(new MasterInventoryItem(
                    location: "nacional",
                    code: codigo,
                    description: descripcion,
                    materialType: "Finished Product",
                    multipleOrderQuantity: multiple,
                    currency: "USD",
                    unitCost: precio,
                    minimumOrderQuantity: 1,
                    unitOfMeasure: uMedida,
                    supplyLeadTime: leadTime,
                    onHandStock: stockDisp,
                    transitStock: stockTran,
                    openDemandOrders: pedAb,
                    batchIdentifier: null,
                    batchExpiryDate: null,
                    workspaceCode: wsCode,
                    additionalColumns: new List<AdditionalColumn>
                    {
                        new AdditionalColumn("CLASE_ID", claseId),
                        new AdditionalColumn("GRUPO_ID", grupoId),
                        new AdditionalColumn("LINEA_COMP_ID", lineaCompId),
                        new AdditionalColumn("VENDIDO_ULTIMO_MES", vendidoUltimoMes.ToString()),
                        new AdditionalColumn("VENDIDO_2025", vendido2025.ToString()),
                        new AdditionalColumn("VENDIDO_2026_ACTUAL", vendido2026.ToString())
                    }));
            }

            Console.WriteLine($"✅ Leídos {lista.Count} artículos desde vista consolidada");
            return lista;
        }

        /* ----------------------------------------------------------
         * MÉTODO AUXILIAR: Obtener columnas dinámicas para pivote
         * ---------------------------------------------------------- */
        private async Task<List<string>> ObtenerColumnasVentasPivotAsync22(
            DateTime desde,
            DateTime hasta,
            CancellationToken cancellationToken = default)
        {
            var columnas = new List<string>();

            using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));
            conn.Open();

            var sql = @"
SELECT DISTINCT TO_CHAR(TRUNC(fecha),'DD/MM/YYYY') AS fecha_texto
FROM (
    SELECT v.fecha
    FROM alm_detamovi dm
    JOIN ven_ventas v ON v.ofcn_compania = dm.vnta_compania
                      AND v.ofcn_oficina = dm.vnta_oficina
                      AND v.serie = dm.vnta_serie
                      AND v.numero = dm.vnta_numero
                      AND v.tpcm_tipocomp = dm.vnta_tipocomp
    WHERE dm.entrsali = 'S'
      AND v.egen_estado IN ('VG','CA')
      AND v.fecha BETWEEN :ini AND :fin
)
ORDER BY fecha_texto";

            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add("ini", OracleDbType.Date).Value = desde;
            cmd.Parameters.Add("fin", OracleDbType.Date).Value = hasta;

            using var rd = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await rd.ReadAsync(cancellationToken))
            {
                columnas.Add(rd.GetString(0));
            }

            return columnas;
        }

        /* ----------------------------------------------------------
         * MÉTODO AUXILIAR: Leer demanda histórica con pivote
         * ---------------------------------------------------------- */
        private async Task<List<HistoricalDemandItem>> LeerDemandaPivotAsync(
            DateTime desde,
            DateTime hasta,
            string workspace,
            string workspaceCode,
            CancellationToken cancellationToken = default)
        {
            var dateColumns = await ObtenerColumnasVentasPivotAsync22(desde, hasta, cancellationToken);
            if (!dateColumns.Any())
            {
                Console.WriteLine("⚠️ No hay columnas de fechas");
                return new List<HistoricalDemandItem>();
            }

            var pivotSelect = string.Join(",\n    ",
                dateColumns.Select(d => $"SUM(CASE WHEN TO_CHAR(TRUNC(fecha),'DD/MM/YYYY') = '{d}' THEN cantidad ELSE 0 END) AS \"{d}\""));

            var sql = $@"
SELECT 
    'nacional' AS localidad,
    artl_articulo AS codigo,
    '{workspaceCode}' AS workspace_code,
    {pivotSelect}
FROM (
    SELECT
        dm.artl_articulo,
        v.fecha,
        dm.cantidad
    FROM alm_detamovi dm
    JOIN ven_ventas v ON v.ofcn_compania = dm.vnta_compania
                      AND v.ofcn_oficina = dm.vnta_oficina
                      AND v.serie = dm.vnta_serie
                      AND v.numero = dm.vnta_numero
                      AND v.tpcm_tipocomp = dm.vnta_tipocomp
    WHERE dm.entrsali = 'S'
      AND v.egen_estado IN ('VG','CA')
      AND v.fecha BETWEEN :ini AND :fin
)
GROUP BY artl_articulo
HAVING SUM(cantidad) > 0";

            var items = new List<HistoricalDemandItem>();

            using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));
            conn.Open();

            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 120; // 2 minutos para queries pivot más complejas
            cmd.Parameters.Add("ini", OracleDbType.Date).Value = desde;
            cmd.Parameters.Add("fin", OracleDbType.Date).Value = hasta;

            using var rd = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await rd.ReadAsync(cancellationToken))
            {
                var localidad = rd.GetString(0);
                var codigo = rd.GetString(1);
                var workspaceCode2 = rd.GetString(2);

                var dates = new List<string>();
                var quantities = new List<int>();

                for (int i = 0; i < dateColumns.Count; i++)
                {
                    var columnIndex = i + 3;

                    if (!rd.IsDBNull(columnIndex))
                    {
                        int quantity = 0;
                        try
                        {
                            var value = rd.GetValue(columnIndex);
                            quantity = Convert.ToInt32(value);
                        }
                        catch
                        {
                            quantity = Convert.ToInt32(rd.GetString(columnIndex));
                        }

                        if (quantity > 0)
                        {
                            var dateStr = dateColumns[i];
                            var dateParts = dateStr.Split('/');
                            if (dateParts.Length == 3)
                            {
                                var formattedDate = $"{dateParts[2]}-{dateParts[1]}-{dateParts[0]}";
                                dates.Add(formattedDate);
                                quantities.Add(quantity);
                            }
                        }
                    }
                }

                if (dates.Any())
                {
                    items.Add(new HistoricalDemandItem(
                        location: localidad.ToLower(),
                        code: codigo,
                        workspaceCode: workspaceCode2,
                        dates: dates,
                        quantities: quantities));
                }
            }

            Console.WriteLine($"✅ Leídos {items.Count} artículos con demanda desde vista pivot");
            return items;
        }

        /* ----------------------------------------------------------
         * 3) ENVIAR DEMANDA (MÉTODO ORIGINAL)
         * ---------------------------------------------------------- */
        [HttpPost("historical-demand22/oracle")]
        public async Task<IActionResult> SendDemandFromOracle22(
            [FromQuery] DateTime desde,
            [FromQuery] DateTime hasta,
            [FromQuery] string workspace = "vehicentro",
            [FromQuery] string workspaceCode = "zh66")
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));

                var lista = await LeerDemandaOracleAsync22(desde, hasta, workspace, workspaceCode, cts.Token);
                if (!lista.Any())
                    return Ok(new { success = true, message = "No hay demanda en el rango indicado." });

                var agrupado = lista
                    .GroupBy(r => (r.location, r.sku, r.workspaceCode))
                    .Select(g => new HistoricalDemandItem(
                        location: g.Key.location,
                        code: g.Key.sku,
                        workspaceCode: g.Key.workspaceCode,
                        dates: g.OrderBy(x => x.date).Select(x => x.date).ToList(),
                        quantities: g.OrderBy(x => x.date).Select(x => x.quantity).ToList()))
                    .ToList();

                var payload = new HistoricalDemandPayload(agrupado);

                Console.WriteLine(">>> Enviando a Paqtana:");
                Console.WriteLine(JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));

                var url = $"{_baseUrl}/{_org}/historical_demand";
                var response = await _http.PostAsJsonAsync(url, payload, cts.Token);

                return StatusCode((int)response.StatusCode, new
                {
                    success = response.IsSuccessStatusCode,
                    message = response.IsSuccessStatusCode
                        ? $"Demanda enviada: {agrupado.Count} artículos."
                        : $"Error Paqtana: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}"
                });
            }
            catch (OperationCanceledException)
            {
                return StatusCode(408, new
                {
                    success = false,
                    message = "La operación excedió el tiempo límite de 3 minutos"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Error al enviar demanda: {ex.Message}"
                });
            }
        }

        private async Task<List<HistoricalDemandFlat>> LeerDemandaOracleAsync22(
            DateTime desde,
            DateTime hasta,
            string location,
            string workspaceCode,
            CancellationToken cancellationToken = default)
        {
            var rows = new List<HistoricalDemandFlat>();

            using var conn = new OracleConnection(_cfg.GetConnectionString("Oracle"));
            await conn.OpenAsync(cancellationToken);

            const string sql = @"
SELECT
    artl_articulo,
    TRUNC(fecha) AS fecha,
    SUM(cantidad) AS quantity
FROM (
    SELECT
        dm.artl_articulo,
        v.fecha,
        dm.cantidad
    FROM alm_detamovi dm
    JOIN ven_ventas v ON v.ofcn_compania = dm.vnta_compania
                      AND v.ofcn_oficina = dm.vnta_oficina
                      AND v.serie = dm.vnta_serie
                      AND v.numero = dm.vnta_numero
                      AND v.tpcm_tipocomp = dm.vnta_tipocomp
    WHERE dm.entrsali = 'S'
      AND v.egen_estado IN ('VG','CA')
      AND v.fecha BETWEEN :ini AND :fin
) ventas
GROUP BY artl_articulo, TRUNC(fecha)
HAVING SUM(cantidad) >= 0
ORDER BY artl_articulo, fecha";

            using var cmd = new OracleCommand(sql, conn);
            cmd.CommandTimeout = 90;
            cmd.Parameters.Add("ini", OracleDbType.Date).Value = desde;
            cmd.Parameters.Add("fin", OracleDbType.Date).Value = hasta;

            using var rd = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await rd.ReadAsync(cancellationToken))
            {
                rows.Add(new HistoricalDemandFlat(
                    location: location,
                    workspaceCode: workspaceCode,
                    sku: rd.GetString(0),
                    date: rd.GetDateTime(1).ToString("yyyy-MM-dd"),
                    quantity: rd.GetInt32(2)));
            }
            return rows;
        }

        /* ---------- DTOs Paqtana ---------- */
        public record MasterInventoryItem(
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
            List<AdditionalColumn> additionalColumns);

        public record AdditionalColumn(
            string name,
            string content);

        public record HistoricalDemandFlat(
            string location,
            string workspaceCode,
            string sku,
            string date,
            int quantity);

        public record HistoricalDemandPayload(
            List<HistoricalDemandItem> data);

        public record HistoricalDemandItem(
            string location,
            string code,
            string workspaceCode,
            List<string> dates,
            List<int> quantities);
    }
}