using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.ComponentModel.DataAnnotations;
using static DotnetApiPostgres.Api.Controllers.InventarioOracleController;

namespace DotnetApiPostgres.Api.Controllers
{
    // ═══════════════════════════════════════════════════════════════
    //  MODELOS  —  Talleres
    // ═══════════════════════════════════════════════════════════════

    public class FiltrosTalleresModel
    {
        [Required]
        public string FechaInicio { get; set; } = string.Empty;   // DD/MM/YYYY
        [Required]
        public string FechaFin { get; set; } = string.Empty;   // DD/MM/YYYY
    }

    // ── Resumen (una fila por factura) ───────────────────────────
    public class VentaTallerModel
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string TipoOtId { get; set; } = string.Empty;
        public string TipoOt { get; set; } = string.Empty;
        public string OrdenTrabajo { get; set; } = string.Empty;
        public DateTime? FechaOt { get; set; }
        public string CodCliente { get; set; } = string.Empty;
        public string IdCliente { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string NumDocumento { get; set; } = string.Empty;
        public DateTime? Fecha { get; set; }
        public decimal ValorTotalSinIva { get; set; }
        public string UsuarioCrearOt { get; set; } = string.Empty;
        public string UsuarioCrearFactura { get; set; } = string.Empty;
    }

    // ── Detalle (una fila por artículo / línea) ──────────────────
    public class VentaTallerDetalleModel
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string TipoOtId { get; set; } = string.Empty;
        public string TipoOt { get; set; } = string.Empty;
        public string OrdenTrabajo { get; set; } = string.Empty;
        public DateTime? FechaOt { get; set; }
        public string CodCliente { get; set; } = string.Empty;
        public string IdCliente { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string NumDocumento { get; set; } = string.Empty;
        public DateTime? Fecha { get; set; }
        public decimal ValorTotalSinIva { get; set; }
        public decimal ValorIva { get; set; }
        public decimal Total { get; set; }
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string CodArticulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal PrecioTotal { get; set; }
        public decimal PorcDescuento { get; set; }
        public decimal ValorDescuento { get; set; }
        public string UsuarioCrearOt { get; set; } = string.Empty;
        public string UsuarioCrearFactura { get; set; } = string.Empty;
    }

    // ── Detalle con stock actual por SKU ─────────────────────────
    public class VentaTallerDetalleConStockModel
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string TipoOtId { get; set; } = string.Empty;
        public string TipoOt { get; set; } = string.Empty;
        public string OrdenTrabajo { get; set; } = string.Empty;
        public DateTime? FechaOt { get; set; }
        public string CodCliente { get; set; } = string.Empty;
        public string IdCliente { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string NumDocumento { get; set; } = string.Empty;
        public DateTime? Fecha { get; set; }
        public decimal ValorTotalSinIva { get; set; }
        public decimal ValorIva { get; set; }
        public decimal Total { get; set; }
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string CodArticulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal PrecioTotal { get; set; }
        public decimal PorcDescuento { get; set; }
        public decimal ValorDescuento { get; set; }
        public decimal StockActual { get; set; }
        public string UsuarioCrearOt { get; set; } = string.Empty;
        public string UsuarioCrearFactura { get; set; } = string.Empty;
    }

    // ── SKU unificado: cantidad en garantía + stock actual ───────
    public class SkuGarantiaConStockModel
    {
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string CodArticulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public decimal TotalGarantia { get; set; }
        public decimal StockActual { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════
    //  TALLERES CONTROLLER
    //
    //  Endpoints:
    //    GET /api/talleres/ventas                      → rango libre  (GRT, AUT)
    //    GET /api/talleres/ventas/ano-actual            → 01/01/2025 – hoy (GRT, AUT)
    //    GET /api/talleres/ventas-detalle              → rango libre  (GRT, AUT, PDI)
    //    GET /api/talleres/ventas-detalle/ano-actual    → 01/01/2025 – hoy (GRT, AUT, PDI)
    //    GET /api/talleres/ventas-detalle-con-stock    → rango libre, todos los tipos OT + stock SKU
    //    GET /api/talleres/skus-garantia               → rango libre, SKUs agrupados (solo GRT) + stock SKU
    // ═══════════════════════════════════════════════════════════════

    [Route("api/[controller]")]
    [ApiController]
    public class TalleresController : ControllerBase
    {
        private readonly ILogger<TalleresController> _logger;
        private readonly string _connectionString;


        private const string FechaInicioAnoActual = "01/01/2025";

        public TalleresController(
            ILogger<TalleresController> logger,
            IConfiguration configuration)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            // FIX: connection string viene del appsettings.json ("OracleVHCR")
            _connectionString = configuration.GetConnectionString("OracleGarantias")
                ?? throw new InvalidOperationException("Falta 'OracleVHCR' en ConnectionStrings");
        }

        private OracleConnection CreateConnection() =>
         new OracleConnection(_connectionString);

        // ─────────────────────────────────────────────────────────
        //  HELPERS ORACLE
        //  FIX: AbrirConexionAsync/CerrarConexionAsync eliminados.
        //  Se usa "await using var conn = new OracleConnection(...)"
        //  que garantiza Dispose() automático incluso con excepciones.
        // ─────────────────────────────────────────────────────────

        private static decimal GetDecimal(OracleDataReader r, string col) =>
            r[col] is DBNull ? 0m : Convert.ToDecimal(r[col]);
        private static DateTime? GetDate(OracleDataReader r, string col) =>
            r[col] is DBNull ? null : Convert.ToDateTime(r[col]);

        // ─────────────────────────────────────────────────────────
        //  MÉTODOS PRIVADOS DE EJECUCIÓN
        // ─────────────────────────────────────────────────────────

        private async Task<IActionResult> EjecutarVentas(string fechaInicio, string fechaFin, CancellationToken ct = default)
        {
            _logger.LogInformation(
                "Talleres → ventas. Rango: {Inicio} – {Fin}", fechaInicio, fechaFin);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = new List<VentaTallerModel>();

            await using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync(ct);
            try
            {
                await using var cmd = new OracleCommand(TalleresQueries.VentasTalleres, conn)
                { CommandTimeout = 300 };

                cmd.Parameters.Add("P_FECHA_INICIO", fechaInicio);
                cmd.Parameters.Add("P_FECHA_FIN", fechaFin);

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearVenta(reader));

                sw.Stop();
                _logger.LogInformation(
                    "Talleres ventas OK: {Count} filas en {Seg:F2}s",
                    result.Count, sw.Elapsed.TotalSeconds);

                return Ok(new
                {
                    success = true,
                    totalRegistros = result.Count,
                    tiempoSegundos = sw.Elapsed.TotalSeconds,
                    filtros = new { fechaInicio, fechaFin },
                    totalSinIva = result.Sum(x => x.ValorTotalSinIva),
                    datos = result
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(
                    "OracleException talleres/ventas [{Code}]: {Msg}", ex.Number, ex.Message);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos.",
                    error = ex.Message,
                    errorCode = ex.Number
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception talleres/ventas: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        private async Task<IActionResult> EjecutarVentasDetalle(string fechaInicio, string fechaFin, CancellationToken ct = default)
        {
            _logger.LogInformation(
                "Talleres → ventas-detalle. Rango: {Inicio} – {Fin}", fechaInicio, fechaFin);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = new List<VentaTallerDetalleModel>();

            await using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync(ct);
            try
            {
                await using var cmd = new OracleCommand(TalleresQueries.VentasTalleresDetalle, conn)
                { CommandTimeout = 300 };

                cmd.Parameters.Add("P_FECHA_INICIO", fechaInicio);
                cmd.Parameters.Add("P_FECHA_FIN", fechaFin);

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearVentaDetalle(reader));

                sw.Stop();
                _logger.LogInformation(
                    "Talleres ventas-detalle OK: {Count} filas en {Seg:F2}s",
                    result.Count, sw.Elapsed.TotalSeconds);

                return Ok(new
                {
                    success = true,
                    totalRegistros = result.Count,
                    tiempoSegundos = sw.Elapsed.TotalSeconds,
                    filtros = new { fechaInicio, fechaFin },
                    totalSinIva = result.Sum(x => x.ValorTotalSinIva),
                    totalConIva = result
                                        .GroupBy(x => x.NumDocumento)
                                        .Sum(g => g.First().Total),
                    datos = result
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(
                    "OracleException talleres/ventas-detalle [{Code}]: {Msg}", ex.Number, ex.Message);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos.",
                    error = ex.Message,
                    errorCode = ex.Number
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception talleres/ventas-detalle: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        private async Task<IActionResult> EjecutarVentasDetalleConStock(string fechaInicio, string fechaFin, CancellationToken ct = default)
        {
            _logger.LogInformation(
                "Talleres → ventas-detalle-con-stock. Rango: {Inicio} – {Fin}", fechaInicio, fechaFin);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = new List<VentaTallerDetalleConStockModel>();

            await using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync(ct);
            try
            {
                await using var cmd = new OracleCommand(TalleresQueries.VentasTalleresDetalleConStock, conn)
                { CommandTimeout = 600 }; // subido a 600s por si la MV no está refrescada

                cmd.Parameters.Add("P_FECHA_INICIO", fechaInicio);
                cmd.Parameters.Add("P_FECHA_FIN", fechaFin);

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearVentaDetalleConStock(reader));

                sw.Stop();
                _logger.LogInformation(
                    "Talleres ventas-detalle-con-stock OK: {Count} filas en {Seg:F2}s",
                    result.Count, sw.Elapsed.TotalSeconds);

                return Ok(new
                {
                    success = true,
                    totalRegistros = result.Count,
                    tiempoSegundos = sw.Elapsed.TotalSeconds,
                    filtros = new { fechaInicio, fechaFin },
                    totalSinIva = result.Sum(x => x.ValorTotalSinIva),
                    totalConIva = result
                                        .GroupBy(x => x.NumDocumento)
                                        .Sum(g => g.First().Total),
                    datos = result
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(
                    "OracleException talleres/ventas-detalle-con-stock [{Code}]: {Msg}",
                    ex.Number, ex.Message);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos.",
                    error = ex.Message,
                    errorCode = ex.Number
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception talleres/ventas-detalle-con-stock: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        private async Task<IActionResult> EjecutarSkusGarantia(string fechaInicio, string fechaFin, CancellationToken ct = default)
        {
            _logger.LogInformation(
                "Talleres → skus-garantia. Rango: {Inicio} – {Fin}", fechaInicio, fechaFin);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = new List<SkuGarantiaConStockModel>();

            await using var conn = new OracleConnection(_connectionString);
            await conn.OpenAsync(ct);
            try
            {
                await using var cmd = new OracleCommand(TalleresQueries.SkusGarantiaConStock, conn)
                { CommandTimeout = 300 };

                cmd.Parameters.Add("P_FECHA_INICIO", fechaInicio);
                cmd.Parameters.Add("P_FECHA_FIN", fechaFin);

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearSkuGarantia(reader));

                sw.Stop();
                _logger.LogInformation(
                    "Talleres skus-garantia OK: {Count} SKUs en {Seg:F2}s",
                    result.Count, sw.Elapsed.TotalSeconds);

                return Ok(new
                {
                    success = true,
                    totalSkus = result.Count,
                    tiempoSegundos = sw.Elapsed.TotalSeconds,
                    filtros = new { fechaInicio, fechaFin },
                    totalUnidadesGarantia = result.Sum(x => x.TotalGarantia),
                    datos = result
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(
                    "OracleException talleres/skus-garantia [{Code}]: {Msg}",
                    ex.Number, ex.Message);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos.",
                    error = ex.Message,
                    errorCode = ex.Number
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception talleres/skus-garantia: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        //  ENDPOINT 1  —  GET /api/talleres/ventas
        //  Resumen por factura, rango libre  (OT: GRT, AUT)
        // ─────────────────────────────────────────────────────────
        [HttpGet("ventas")]
        public async Task<IActionResult> GetVentas([FromQuery] FiltrosTalleresModel filtros,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    success = false,
                    message = "Los parámetros fechaInicio y fechaFin son requeridos (formato DD/MM/YYYY)."
                });

            return await EjecutarVentas(filtros.FechaInicio, filtros.FechaFin, ct);
        }

        // ─────────────────────────────────────────────────────────
        //  ENDPOINT 2  —  GET /api/talleres/ventas/ano-actual
        //  Resumen por factura, 01/01/2025 – hoy  (OT: GRT, AUT)
        // ─────────────────────────────────────────────────────────
        [HttpGet("ventas/ano-actual")]
        public async Task<IActionResult> GetVentasAnoActual(CancellationToken ct = default)
        {
            var hoy = DateTime.Now.ToString("dd/MM/yyyy");
            return await EjecutarVentas(FechaInicioAnoActual, hoy, ct);
        }

        // ─────────────────────────────────────────────────────────
        //  ENDPOINT 3  —  GET /api/talleres/ventas-detalle
        //  Detalle por artículo, rango libre  (OT: GRT, AUT, PDI)
        // ─────────────────────────────────────────────────────────
        [HttpGet("ventas-detalle")]
        public async Task<IActionResult> GetVentasDetalle([FromQuery] FiltrosTalleresModel filtros,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    success = false,
                    message = "Los parámetros fechaInicio y fechaFin son requeridos (formato DD/MM/YYYY)."
                });

            return await EjecutarVentasDetalle(filtros.FechaInicio, filtros.FechaFin, ct);
        }

        // ─────────────────────────────────────────────────────────
        //  ENDPOINT 4  —  GET /api/talleres/ventas-detalle/ano-actual
        //  Detalle por artículo, 01/01/2025 – hoy  (OT: GRT, AUT, PDI)
        // ─────────────────────────────────────────────────────────
        [HttpGet("ventas-detalle/ano-actual")]
        public async Task<IActionResult> GetVentasDetalleAnoActual(CancellationToken ct = default)
        {
            var hoy = DateTime.Now.ToString("dd/MM/yyyy");
            return await EjecutarVentasDetalle(FechaInicioAnoActual, hoy, ct);
        }

        // ─────────────────────────────────────────────────────────
        //  ENDPOINT 5  —  GET /api/talleres/ventas-detalle-con-stock
        //  Detalle completo (todos los tipos OT) + stock actual
        //  consolidado de cada SKU.  Rango libre.
        // ─────────────────────────────────────────────────────────
        [HttpGet("ventas-detalle-con-stock")]
        public async Task<IActionResult> GetVentasDetalleConStock(
            [FromQuery] FiltrosTalleresModel filtros,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    success = false,
                    message = "Los parámetros fechaInicio y fechaFin son requeridos (formato DD/MM/YYYY)."
                });

            return await EjecutarVentasDetalleConStock(filtros.FechaInicio, filtros.FechaFin, ct);
        }

        // ─────────────────────────────────────────────────────────
        //  ENDPOINT 6  —  GET /api/talleres/skus-garantia
        //  SKUs con cantidad total entregada en garantía (OT=GRT)
        //  + stock actual consolidado.  Rango libre.
        // ─────────────────────────────────────────────────────────
        [HttpGet("skus-garantia")]
        public async Task<IActionResult> GetSkusGarantia(
            [FromQuery] FiltrosTalleresModel filtros,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return BadRequest(new
                {
                    success = false,
                    message = "Los parámetros fechaInicio y fechaFin son requeridos (formato DD/MM/YYYY)."
                });

            return await EjecutarSkusGarantia(filtros.FechaInicio, filtros.FechaFin, ct);
        }

        private static string? SafeNullableString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? null : reader.GetString(ord);
        }

        // -----------------------------------------------------------------------
        // GET /ordenes-trabajo
        // -----------------------------------------------------------------------
        [HttpGet("ordenes-trabajo")]
        public async Task<IActionResult> GetOrdenesTrabajo([FromQuery] FiltrosOrdenTrabajoModel filtros,
            CancellationToken ct = default)
        {
            var result = new List<OrdenTrabajoModel>();
            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                var sql = GenerarConsultaOrdenesTrabajo(filtros);
                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                AgregarParametrosOrdenesTrabajo(command, filtros);

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearOrdenTrabajo(reader));
                // reader → command → connection cerrados aquí

                return Ok(new { success = true, totalRegistros = result.Count, filtros, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetOrdenesTrabajo");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetOrdenesTrabajo");
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", error = ex.Message });
            }
        }


        // -----------------------------------------------------------------------
        // GET /ordenes-trabajo/por-numero
        // -----------------------------------------------------------------------
        [HttpGet("ordenes-trabajo/por-numero")]
        public async Task<IActionResult> GetOrdenTrabajoPorNumero([FromQuery, Required] decimal numero,
            CancellationToken ct = default)
        {
            try
            {
                if (numero <= 0)
                    return BadRequest("El número de orden debe ser mayor que 0.");

                var sql = ObtenerConsultaBaseOrdenesTrabajo() + " AND t.NUMERO = :P_NUMERO";
                var result = new List<OrdenTrabajoModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                command.Parameters.Add(new OracleParameter("P_NUMERO", OracleDbType.Decimal) { Value = numero });

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearOrdenTrabajo(reader));
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                    return NotFound(new { success = false, message = $"No se encontró la orden de trabajo '{numero}'." });

                return Ok(new { success = true, numeroBuscado = numero, datos = result[0] });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenTrabajoPorNumero");
                return StatusCode(500, "Error al obtener la orden de trabajo.");
            }
        }

        // -----------------------------------------------------------------------
        // GET /ordenes-trabajo/resumen
        // -----------------------------------------------------------------------
        [HttpGet("ordenes-trabajo/resumen")]
        public async Task<IActionResult> GetResumenOrdenesTrabajo(CancellationToken ct = default)
        {
            try
            {
                const string sql = @"
SELECT COUNT(*) TOTAL_ORDENES, SUM(t.TOTAL) MONTO_TOTAL, AVG(t.TOTAL) PROMEDIO_MONTO,
       COUNT(DISTINCT t.vndr_oficina) TOTAL_OFICINAS,
       COUNT(CASE WHEN t.FECHVCTO < SYSDATE THEN 1 END) ORDENES_VENCIDAS,
       COUNT(CASE WHEN t.FECHVCTO >= SYSDATE THEN 1 END) ORDENES_VIGENTES
FROM PRD.ORT_ORDETRAB t
WHERE t.egen_estado='OP' AND t.TPOT_TIPO='GRT'";

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                await using var reader = await command.ExecuteReaderAsync(ct);

                if (await reader.ReadAsync(ct))
                {
                    var datos = new
                    {
                        TotalOrdenes = SafeInt(reader, "TOTAL_ORDENES"),
                        MontoTotal = SafeDecimal(reader, "MONTO_TOTAL"),
                        PromedioMonto = SafeDecimal(reader, "PROMEDIO_MONTO"),
                        TotalOficinas = SafeInt(reader, "TOTAL_OFICINAS"),
                        OrdenesVencidas = SafeInt(reader, "ORDENES_VENCIDAS"),
                        OrdenesVigentes = SafeInt(reader, "ORDENES_VIGENTES")
                    };
                    // reader → command → connection cerrados al salir del await using
                    return Ok(new { success = true, datos });
                }

                return NotFound("No se pudo generar el resumen");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetResumenOrdenesTrabajo");
                return StatusCode(500, "Error al generar el resumen.");
            }
        }

        // -----------------------------------------------------------------------
        // GET /ot-grt  /  /ot-grt-pro  /  /ot-grt-resumen  /  /ot-grt-resumen-pro
        // -----------------------------------------------------------------------
        [HttpGet("ot-grt")]
        public Task<IActionResult> GetOrdenesAbiertas() =>
            GetOrdenesTrabajoInternal("OP");

        [HttpGet("ot-grt-pro")]
        public Task<IActionResult> GetOrdenesAbiertasPro() =>
            GetOrdenesTrabajoInternal("SD");

        [HttpGet("ot-grt-resumen")]
        public Task<IActionResult> GetOrdenesAbiertasresumen() =>
            GetOrdenesTrabajoResumenInternal("OP");

        [HttpGet("ot-grt-resumen-pro")]
        public Task<IActionResult> GetOrdenesAbiertasresumenPro() =>
            GetOrdenesTrabajoResumenInternal("SD");

        [HttpGet("ot-aut")]
        public Task<IActionResult> GetOrdenesAbiertasAut() =>
           GetOrdenesTrabajoInternalAut("OP");


        [HttpGet("ot-aut-resumen")]
        public Task<IActionResult> GetOrdenesAbiertasresumenAut() =>
            GetOrdenesTrabajoAutResumenInternal("OP");
        // -----------------------------------------------------------------------
        // Helpers internos para endpoints de OT (evitan duplicar código)
        // -----------------------------------------------------------------------
        private async Task<IActionResult> GetOrdenesTrabajoInternal(string estado, CancellationToken ct = default)
        {
            const string sql = @"
SELECT t1.ofcn_oficina, o.NOMBCORT, t1.numero, t1.TPOT_TIPO, t1.egen_estado,
       t1.fechsoli, TRUNC(SYSDATE-t1.fechsoli) AS dias_abierto,
       t3.ceduruc, t3.nombre, vehi.chasis, vehi.ormd_modelo,
       t2.artl_articulo, t2.artl_clase, t2.artl_codigrup,
       t4.nombre AS articulo_descripcion,
       t1.usuacrea, t1.usuactua, t2.cantidad, t2.precunit, t2.prectota,
       t1.motivo, t1.monto, t1.tasaiva, t1.total
FROM PRD.ORT_ORDETRAB t1
INNER JOIN PRD.ORT_VEHICULO vehi ON vehi.orvh_id=t1.orvh_orvh_id
INNER JOIN PRD.GEN_OFICINA o ON t1.vndr_oficina=o.oficina
LEFT JOIN PRD.ORT_DEORDTRA t2 ON t1.ortr_id=t2.ortr_ortr_id
LEFT JOIN PRD.CLI_CLIENTE t3 ON t1.grps_idcliente=t3.idcliente
LEFT JOIN PRD.ALM_ARTICULOS t4 ON t2.artl_articulo=t4.articulo
WHERE t1.egen_estado=:estado AND t1.TPOT_TIPO='GRT'
ORDER BY dias_abierto DESC";

            var ordenes = new List<OrdenTrabajo>();
            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("estado", OracleDbType.Varchar2) { Value = estado });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    ordenes.Add(new OrdenTrabajo
                    {
                        OficinaId = SafeNullableString(reader, "OFCN_OFICINA"),
                        OficinaNombre = SafeNullableString(reader, "NOMBCORT"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Tipo = SafeNullableString(reader, "TPOT_TIPO"),
                        Estado = SafeNullableString(reader, "EGEN_ESTADO"),
                        FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                        DiasAbierto = SafeNullableDecimal(reader, "DIAS_ABIERTO"),
                        ClienteCedula = SafeNullableString(reader, "CEDURUC"),
                        ClienteNombre = SafeNullableString(reader, "NOMBRE"),
                        Chasis = SafeNullableString(reader, "CHASIS"),
                        Modelo = SafeNullableString(reader, "ORMD_MODELO"),
                        ArticuloId = SafeNullableString(reader, "ARTL_ARTICULO"),
                        ArticuloClase = SafeNullableString(reader, "ARTL_CLASE"),
                        ArticuloGrupo = SafeNullableString(reader, "ARTL_CODIGRUP"),
                        ArticuloDescripcion = SafeNullableString(reader, "ARTICULO_DESCRIPCION"),
                        UsuarioCreacion = SafeNullableString(reader, "USUACREA"),
                        UsuarioActualizacion = SafeNullableString(reader, "USUACTUA"),
                        Cantidad = SafeNullableDecimal(reader, "CANTIDAD"),
                        PrecioUnitario = SafeNullableDecimal(reader, "PRECUNIT"),
                        PrecioTotal = SafeNullableDecimal(reader, "PRECTOTA"),
                        Motivo = SafeNullableString(reader, "MOTIVO"),
                        Monto = SafeNullableDecimal(reader, "MONTO"),
                        TasaIva = SafeNullableDecimal(reader, "TASAIVA"),
                        Total = SafeNullableDecimal(reader, "TOTAL")
                    });
                }
                // reader → cmd → conn cerrados aquí

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenesTrabajoInternal estado={Estado}", estado);
                return StatusCode(500, new { message = "Error al consultar órdenes de trabajo", error = ex.Message });
            }
        }

        private async Task<IActionResult> GetOrdenesTrabajoResumenInternal(string estado, CancellationToken ct = default)
        {
            const string sql = @"
SELECT t1.ofcn_oficina, o.NOMBCORT, t1.numero, t1.TPOT_TIPO, t1.egen_estado,
       t1.fechsoli, TRUNC(SYSDATE-t1.fechsoli) AS dias_abierto,
       t3.nombre, t3.ceduruc, vehi.chasis, vehi.ormd_modelo,
       t1.motivo, t1.monto, t1.tasaiva, t1.total, t1.usuacrea, t1.usuactua
FROM PRD.ORT_ORDETRAB t1
INNER JOIN PRD.ORT_VEHICULO vehi ON vehi.orvh_id=t1.orvh_orvh_id
INNER JOIN PRD.GEN_OFICINA o ON t1.vndr_oficina=o.oficina
LEFT JOIN PRD.CLI_CLIENTE t3 ON t1.grps_idcliente=t3.idcliente
WHERE t1.egen_estado=:estado AND t1.TPOT_TIPO='GRT'
ORDER BY dias_abierto DESC";

            var ordenes = new List<OrdenTrabajoResumen>();
            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("estado", OracleDbType.Varchar2) { Value = estado });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    ordenes.Add(new OrdenTrabajoResumen
                    {
                        OficinaId = SafeNullableString(reader, "OFCN_OFICINA"),
                        OficinaNombre = SafeNullableString(reader, "NOMBCORT"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Tipo = SafeNullableString(reader, "TPOT_TIPO"),
                        Estado = SafeNullableString(reader, "EGEN_ESTADO"),
                        FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                        DiasAbierto = SafeNullableDecimal(reader, "DIAS_ABIERTO"),
                        ClienteNombre = SafeNullableString(reader, "NOMBRE"),
                        ClienteCedula = SafeNullableString(reader, "CEDURUC"),
                        Chasis = SafeNullableString(reader, "CHASIS"),
                        Modelo = SafeNullableString(reader, "ORMD_MODELO"),
                        Motivo = SafeNullableString(reader, "MOTIVO"),
                        Monto = SafeNullableDecimal(reader, "MONTO"),
                        TasaIva = SafeNullableDecimal(reader, "TASAIVA"),
                        Total = SafeNullableDecimal(reader, "TOTAL"),
                        UsuarioCreacion = SafeNullableString(reader, "USUACREA"),
                        UsuarioActualizacion = SafeNullableString(reader, "USUACTUA")
                    });
                }
                // reader → cmd → conn cerrados aquí

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenesTrabajoResumenInternal estado={Estado}", estado);
                return StatusCode(500, new { message = "Error al consultar órdenes de trabajo", error = ex.Message });
            }
        }


        private async Task<IActionResult> GetOrdenesTrabajoInternalAut(string estado, CancellationToken ct = default)
        {
            const string sql = @"
SELECT t1.ofcn_oficina, o.NOMBCORT, t1.numero, t1.TPOT_TIPO, t1.egen_estado,
       t1.fechsoli, TRUNC(SYSDATE-t1.fechsoli) AS dias_abierto,
       t3.ceduruc, t3.nombre, vehi.chasis, vehi.ormd_modelo,
       t2.artl_articulo, t2.artl_clase, t2.artl_codigrup,
       t4.nombre AS articulo_descripcion,
       t1.usuacrea, t1.usuactua, t2.cantidad, t2.precunit, t2.prectota,
       t1.motivo, t1.monto, t1.tasaiva, t1.total
FROM PRD.ORT_ORDETRAB t1
INNER JOIN PRD.ORT_VEHICULO vehi ON vehi.orvh_id=t1.orvh_orvh_id
INNER JOIN PRD.GEN_OFICINA o ON t1.vndr_oficina=o.oficina
LEFT JOIN PRD.ORT_DEORDTRA t2 ON t1.ortr_id=t2.ortr_ortr_id
LEFT JOIN PRD.CLI_CLIENTE t3 ON t1.grps_idcliente=t3.idcliente
LEFT JOIN PRD.ALM_ARTICULOS t4 ON t2.artl_articulo=t4.articulo
WHERE t1.egen_estado=:estado AND t1.TPOT_TIPO='AUT'
ORDER BY dias_abierto DESC";

            var ordenes = new List<OrdenTrabajo>();
            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("estado", OracleDbType.Varchar2) { Value = estado });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    ordenes.Add(new OrdenTrabajo
                    {
                        OficinaId = SafeNullableString(reader, "OFCN_OFICINA"),
                        OficinaNombre = SafeNullableString(reader, "NOMBCORT"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Tipo = SafeNullableString(reader, "TPOT_TIPO"),
                        Estado = SafeNullableString(reader, "EGEN_ESTADO"),
                        FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                        DiasAbierto = SafeNullableDecimal(reader, "DIAS_ABIERTO"),
                        ClienteCedula = SafeNullableString(reader, "CEDURUC"),
                        ClienteNombre = SafeNullableString(reader, "NOMBRE"),
                        Chasis = SafeNullableString(reader, "CHASIS"),
                        Modelo = SafeNullableString(reader, "ORMD_MODELO"),
                        ArticuloId = SafeNullableString(reader, "ARTL_ARTICULO"),
                        ArticuloClase = SafeNullableString(reader, "ARTL_CLASE"),
                        ArticuloGrupo = SafeNullableString(reader, "ARTL_CODIGRUP"),
                        ArticuloDescripcion = SafeNullableString(reader, "ARTICULO_DESCRIPCION"),
                        UsuarioCreacion = SafeNullableString(reader, "USUACREA"),
                        UsuarioActualizacion = SafeNullableString(reader, "USUACTUA"),
                        Cantidad = SafeNullableDecimal(reader, "CANTIDAD"),
                        PrecioUnitario = SafeNullableDecimal(reader, "PRECUNIT"),
                        PrecioTotal = SafeNullableDecimal(reader, "PRECTOTA"),
                        Motivo = SafeNullableString(reader, "MOTIVO"),
                        Monto = SafeNullableDecimal(reader, "MONTO"),
                        TasaIva = SafeNullableDecimal(reader, "TASAIVA"),
                        Total = SafeNullableDecimal(reader, "TOTAL")
                    });
                }
                // reader → cmd → conn cerrados aquí

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenesTrabajoInternal estado={Estado}", estado);
                return StatusCode(500, new { message = "Error al consultar órdenes de trabajo", error = ex.Message });
            }
        }

        private async Task<IActionResult> GetOrdenesTrabajoAutResumenInternal(string estado, CancellationToken ct = default)
        {
            const string sql = @"
SELECT t1.ofcn_oficina, o.NOMBCORT, t1.numero, t1.TPOT_TIPO, t1.egen_estado,
       t1.fechsoli, TRUNC(SYSDATE-t1.fechsoli) AS dias_abierto,
       t3.nombre, t3.ceduruc, vehi.chasis, vehi.ormd_modelo,
       t1.motivo, t1.monto, t1.tasaiva, t1.total, t1.usuacrea, t1.usuactua
FROM PRD.ORT_ORDETRAB t1
INNER JOIN PRD.ORT_VEHICULO vehi ON vehi.orvh_id=t1.orvh_orvh_id
INNER JOIN PRD.GEN_OFICINA o ON t1.vndr_oficina=o.oficina
LEFT JOIN PRD.CLI_CLIENTE t3 ON t1.grps_idcliente=t3.idcliente
WHERE t1.egen_estado=:estado AND t1.TPOT_TIPO='AUT'
ORDER BY dias_abierto DESC";

            var ordenes = new List<OrdenTrabajoResumen>();
            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("estado", OracleDbType.Varchar2) { Value = estado });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    ordenes.Add(new OrdenTrabajoResumen
                    {
                        OficinaId = SafeNullableString(reader, "OFCN_OFICINA"),
                        OficinaNombre = SafeNullableString(reader, "NOMBCORT"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Tipo = SafeNullableString(reader, "TPOT_TIPO"),
                        Estado = SafeNullableString(reader, "EGEN_ESTADO"),
                        FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                        DiasAbierto = SafeNullableDecimal(reader, "DIAS_ABIERTO"),
                        ClienteNombre = SafeNullableString(reader, "NOMBRE"),
                        ClienteCedula = SafeNullableString(reader, "CEDURUC"),
                        Chasis = SafeNullableString(reader, "CHASIS"),
                        Modelo = SafeNullableString(reader, "ORMD_MODELO"),
                        Motivo = SafeNullableString(reader, "MOTIVO"),
                        Monto = SafeNullableDecimal(reader, "MONTO"),
                        TasaIva = SafeNullableDecimal(reader, "TASAIVA"),
                        Total = SafeNullableDecimal(reader, "TOTAL"),
                        UsuarioCreacion = SafeNullableString(reader, "USUACREA"),
                        UsuarioActualizacion = SafeNullableString(reader, "USUACTUA")
                    });
                }
                // reader → cmd → conn cerrados aquí

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenesTrabajoResumenInternal estado={Estado}", estado);
                return StatusCode(500, new { message = "Error al consultar órdenes de trabajo", error = ex.Message });
            }
        }





        // ─── Endpoints públicos ───────────────────────────────────────────────────────
        [HttpGet("ot-garantia")]
        public Task<IActionResult> GetOrdenesGarantia() =>
            GetOrdenesGarantiaInternal();

        // ─── Método interno ───────────────────────────────────────────────────────────
        private async Task<IActionResult> GetOrdenesGarantiaInternal(CancellationToken ct = default)
        {
            const string sql = @"
SELECT
    t1.ofcn_oficina,
    o.NOMBCORT,
    t1.numero,
    t1.TPOT_TIPO,
    t1.egen_estado,
    t1.fechsoli,
    CASE WHEN t1.fechsoli IS NOT NULL
         THEN TRUNC(SYSDATE - t1.fechsoli)
         ELSE NULL END AS dias_abierto,
    t3.nombre,
    t3.ceduruc,
    vehi.chasis,
    t1.motivo,
    t1.monto,
    t1.tasaiva,
    t1.total,
    t1.usuacrea,
    t1.usuactua
FROM PRD.ORT_ORDETRAB t1
LEFT JOIN PRD.ORT_VEHICULO vehi
    ON vehi.orvh_id = t1.orvh_orvh_id
LEFT JOIN PRD.GEN_OFICINA o
    ON t1.vndr_oficina = o.oficina
   AND t1.grps_compania = o.ofcn_compania
LEFT JOIN PRD.CLI_CLIENTE t3
    ON t1.grps_idcliente = t3.idcliente
WHERE t1.TPOT_TIPO = 'GRT'
  AND t1.egen_estado NOT IN ('AN')
ORDER BY dias_abierto DESC NULLS LAST";

            var ordenes = new List<OrdenTrabajoResumen>();
            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                await using var reader = await cmd.ExecuteReaderAsync(ct);

                while (await reader.ReadAsync(ct))
                {
                    ordenes.Add(new OrdenTrabajoResumen
                    {
                        OficinaId = SafeNullableString(reader, "OFCN_OFICINA"),
                        OficinaNombre = SafeNullableString(reader, "NOMBCORT"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Tipo = SafeNullableString(reader, "TPOT_TIPO"),
                        Estado = SafeNullableString(reader, "EGEN_ESTADO"),
                        FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                        DiasAbierto = SafeNullableDecimal(reader, "DIAS_ABIERTO"),
                        ClienteNombre = SafeNullableString(reader, "NOMBRE"),
                        ClienteCedula = SafeNullableString(reader, "CEDURUC"),
                        Chasis = SafeNullableString(reader, "CHASIS"),
                        Motivo = SafeNullableString(reader, "MOTIVO"),
                        Monto = SafeNullableDecimal(reader, "MONTO"),
                        TasaIva = SafeNullableDecimal(reader, "TASAIVA"),
                        Total = SafeNullableDecimal(reader, "TOTAL"),
                        UsuarioCreacion = SafeNullableString(reader, "USUACREA"),
                        UsuarioActualizacion = SafeNullableString(reader, "USUACTUA")
                    });
                }

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenesGarantiaInternal");
                return StatusCode(500, new { message = "Error al consultar órdenes de garantía", error = ex.Message });
            }
        }

        // ─── Endpoint público ─────────────────────────────────────────────────────────
        [HttpGet("ot-garantia/{oficinaId}")]
        public Task<IActionResult> GetOrdenesGarantiaPorOficina(string oficinaId) =>
            GetOrdenesGarantiaInteralPorOficina(oficinaId);

        // ─── Método interno ───────────────────────────────────────────────────────────
        private async Task<IActionResult> GetOrdenesGarantiaInteralPorOficina(string oficinaId, CancellationToken ct = default)
        {
            const string sql = @"
SELECT
    t1.ofcn_oficina,
    o.NOMBCORT,
    t1.numero,
    t1.TPOT_TIPO,
    t1.egen_estado,
    t1.fechsoli,
    CASE WHEN t1.fechsoli IS NOT NULL
         THEN TRUNC(SYSDATE - t1.fechsoli)
         ELSE NULL END AS dias_abierto,
    t3.nombre,
    t3.ceduruc,
    vehi.chasis,
    vehi.placa,
    t1.motivo,
    t1.monto,
    t1.tasaiva,
    t1.total,
    t1.usuacrea,
    t1.usuactua
FROM PRD.ORT_ORDETRAB t1
LEFT JOIN PRD.ORT_VEHICULO vehi
    ON vehi.orvh_id = t1.orvh_orvh_id
LEFT JOIN PRD.GEN_OFICINA o
    ON t1.vndr_oficina = o.oficina
   AND t1.grps_compania = o.ofcn_compania
LEFT JOIN PRD.CLI_CLIENTE t3
    ON t1.grps_idcliente = t3.idcliente
WHERE t1.TPOT_TIPO = 'GRT'
  AND t1.egen_estado NOT IN ('AN')
  AND t1.vndr_oficina = :oficinaId          -- <-- filtro por agencia
ORDER BY dias_abierto DESC NULLS LAST";

            var ordenes = new List<OrdenTrabajoResumen>();
            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("oficinaId", OracleDbType.Varchar2) { Value = oficinaId });
                await using var reader = await cmd.ExecuteReaderAsync(ct);

                while (await reader.ReadAsync(ct))
                {
                    ordenes.Add(new OrdenTrabajoResumen
                    {
                        OficinaId = SafeNullableString(reader, "OFCN_OFICINA"),
                        OficinaNombre = SafeNullableString(reader, "NOMBCORT"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Tipo = SafeNullableString(reader, "TPOT_TIPO"),
                        Estado = SafeNullableString(reader, "EGEN_ESTADO"),
                        FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                        DiasAbierto = SafeNullableDecimal(reader, "DIAS_ABIERTO"),
                        ClienteNombre = SafeNullableString(reader, "NOMBRE"),
                        ClienteCedula = SafeNullableString(reader, "CEDURUC"),
                        Chasis = SafeNullableString(reader, "CHASIS"),
                        Placa = SafeNullableString(reader, "PLACA"),
                        Motivo = SafeNullableString(reader, "MOTIVO"),
                        Monto = SafeNullableDecimal(reader, "MONTO"),
                        TasaIva = SafeNullableDecimal(reader, "TASAIVA"),
                        Total = SafeNullableDecimal(reader, "TOTAL"),
                        UsuarioCreacion = SafeNullableString(reader, "USUACREA"),
                        UsuarioActualizacion = SafeNullableString(reader, "USUACTUA")
                    });
                }

                return Ok(ordenes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdenesGarantiaInteralPorOficina oficinaId={OficinaId}", oficinaId);
                return StatusCode(500, new { message = "Error al consultar órdenes de garantía por oficina", error = ex.Message });
            }
        }

        private static string SafeString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? string.Empty : reader.GetString(ord);
        }

        /// <summary>Lee un decimal de forma segura. Devuelve 0 si es DBNull.</summary>
        private static decimal SafeDecimal(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? 0m : Convert.ToDecimal(reader.GetValue(ord));
        }

        /// <summary>Lee un decimal nullable de forma segura. Devuelve null si es DBNull.</summary>
        private static decimal? SafeNullableDecimal(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? (decimal?)null : Convert.ToDecimal(reader.GetValue(ord));
        }

        /// <summary>Lee un DateTime nullable de forma segura. Devuelve null si es DBNull.</summary>
        private static DateTime? SafeDateTime(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? (DateTime?)null : reader.GetDateTime(ord);
        }

        /// <summary>Lee un int de forma segura. Devuelve 0 si es DBNull.</summary>
        private static int SafeInt(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? 0 : Convert.ToInt32(reader.GetValue(ord));
        }

        /// <summary>Normaliza el código de agencia quitando la 'B' inicial si existe.</summary>
        private static string NormalizarAgencia(string agencia) =>
            agencia.ToUpper().StartsWith("B") ? agencia.Substring(1) : agencia;


        private void AgregarParametrosOrdenesTrabajo(OracleCommand command, FiltrosOrdenTrabajoModel filtros)
        {
            if (filtros.FechaDesde.HasValue) command.Parameters.Add(new OracleParameter("P_FECHA_DESDE", filtros.FechaDesde.Value));
            if (filtros.FechaHasta.HasValue) command.Parameters.Add(new OracleParameter("P_FECHA_HASTA", filtros.FechaHasta.Value));
            if (!string.IsNullOrEmpty(filtros.Oficina)) command.Parameters.Add(new OracleParameter("P_OFICINA", filtros.Oficina));
            if (!string.IsNullOrEmpty(filtros.TipoOrden)) command.Parameters.Add(new OracleParameter("P_TIPO_ORDEN", filtros.TipoOrden));
            if (!string.IsNullOrEmpty(filtros.Estado)) command.Parameters.Add(new OracleParameter("P_ESTADO", filtros.Estado));
            if (filtros.MontoMinimo.HasValue) command.Parameters.Add(new OracleParameter("P_MONTO_MINIMO", filtros.MontoMinimo.Value));
            if (filtros.MontoMaximo.HasValue) command.Parameters.Add(new OracleParameter("P_MONTO_MAXIMO", filtros.MontoMaximo.Value));
            command.Parameters.Add(new OracleParameter("P_LIMITE", filtros.Limite));
            command.Parameters.Add(new OracleParameter("P_OFFSET", filtros.Offset));
        }

        private string GenerarConsultaOrdenesTrabajo(FiltrosOrdenTrabajoModel filtros)
        {
            var sql = ObtenerConsultaBaseOrdenesTrabajo();
            if (filtros.FechaDesde.HasValue) sql += " AND t.FECHSOLI >= :P_FECHA_DESDE";
            if (filtros.FechaHasta.HasValue) sql += " AND t.FECHSOLI <= :P_FECHA_HASTA";
            if (!string.IsNullOrEmpty(filtros.Oficina)) sql += " AND t.vndr_oficina = :P_OFICINA";
            if (!string.IsNullOrEmpty(filtros.TipoOrden)) sql += " AND t.TPOT_TIPO = :P_TIPO_ORDEN";
            if (!string.IsNullOrEmpty(filtros.Estado)) sql += " AND t.egen_estado = :P_ESTADO";
            if (filtros.MontoMinimo.HasValue) sql += " AND t.TOTAL >= :P_MONTO_MINIMO";
            if (filtros.MontoMaximo.HasValue) sql += " AND t.TOTAL <= :P_MONTO_MAXIMO";

            sql += " ORDER BY " + (filtros.OrderBy?.ToLower() switch
            {
                "monto" => "t.TOTAL DESC",
                "vencimiento" => "t.FECHVCTO ASC",
                _ => "t.FECHSOLI DESC"
            });

            sql += " OFFSET :P_OFFSET ROWS FETCH NEXT :P_LIMITE ROWS ONLY";
            return sql;
        }

        private static OrdenTrabajoModel MapearOrdenTrabajo(OracleDataReader reader) =>
               new OrdenTrabajoModel
               {
                   FechaVencimiento = SafeDateTime(reader, "FECHVCTO"),
                   FechaSolicitud = SafeDateTime(reader, "FECHSOLI"),
                   Numero = SafeDecimal(reader, "NUMERO"),
                   Oficina = SafeString(reader, "NOMBCORT"),
                   TipoOrden = SafeString(reader, "TPOT_TIPO"),
                   Motivo = SafeString(reader, "MOTIVO"),
                   Monto = SafeDecimal(reader, "MONTO"),
                   BaseIva = SafeDecimal(reader, "BASEIVA"),
                   BaseIva0 = SafeDecimal(reader, "BASEIVA0"),
                   Total = SafeDecimal(reader, "TOTAL"),
                   TasaIva = SafeDecimal(reader, "TASAIVA"),
                   UsuarioCreacion = SafeString(reader, "USUACREA"),
                   UsuarioActualizacion = SafeString(reader, "USUACTUA"),
                   Compania = SafeString(reader, "GRPS_COMPANIA"),
                   Estado = SafeString(reader, "EGEN_ESTADO"),
                   RowId = SafeString(reader, "ROW_ID")
               };
        private string ObtenerConsultaBaseOrdenesTrabajo() => @"
SELECT t.FECHVCTO, t.FECHSOLI, t.NUMERO, o.NOMBCORT, t.TPOT_TIPO, t.MOTIVO,
       t.MONTO, t.BASEIVA, t.BASEIVA0, t.TOTAL, t.TASAIVA,
       t.USUACREA, t.USUACTUA, t.GRPS_COMPANIA, t.EGEN_ESTADO,
       ROWIDTOCHAR(t.rowid) ROW_ID
FROM PRD.ORT_ORDETRAB t
INNER JOIN PRD.GEN_OFICINA o ON t.grps_compania=o.ofcn_compania AND t.vndr_oficina=o.oficina
WHERE t.egen_estado='OP' AND t.TPOT_TIPO='GRT'";

        // ─────────────────────────────────────────────────────────
        //  MAPPERS
        // ─────────────────────────────────────────────────────────
        private static VentaTallerModel MapearVenta(OracleDataReader r) => new()
        {
            OficinaId = r["OFICINA_ID"]?.ToString() ?? string.Empty,
            Oficina = r["OFICINA"]?.ToString() ?? string.Empty,
            TipoOtId = r["TIPO_OT_ID"]?.ToString() ?? string.Empty,
            TipoOt = r["TIPO_OT"]?.ToString() ?? string.Empty,
            OrdenTrabajo = r["ORDEN_TRABAJO"]?.ToString() ?? string.Empty,
            FechaOt = GetDate(r, "FECHA_OT"),
            CodCliente = r["COD_CLIENTE"]?.ToString() ?? string.Empty,
            IdCliente = r["ID_CLIENTE"]?.ToString() ?? string.Empty,
            Cliente = r["CLIENTE"]?.ToString() ?? string.Empty,
            TipoDocumento = r["TIPO_DOCUMENTO"]?.ToString() ?? string.Empty,
            NumDocumento = r["NUM_DOCUMENTO"]?.ToString() ?? string.Empty,
            Fecha = GetDate(r, "FECHA"),
            ValorTotalSinIva = GetDecimal(r, "VALOR_TOTAL_SIN_IVA"),
            UsuarioCrearOt = r["USUARIO_CREA_OT"]?.ToString() ?? string.Empty,
            UsuarioCrearFactura = r["USUARIO_CREA_FACTURA"]?.ToString() ?? string.Empty,
        };

        private static VentaTallerDetalleModel MapearVentaDetalle(OracleDataReader r) => new()
        {
            OficinaId = r["OFICINA_ID"]?.ToString() ?? string.Empty,
            Oficina = r["OFICINA"]?.ToString() ?? string.Empty,
            TipoOtId = r["TIPO_OT_ID"]?.ToString() ?? string.Empty,
            TipoOt = r["TIPO_OT"]?.ToString() ?? string.Empty,
            OrdenTrabajo = r["ORDEN_TRABAJO"]?.ToString() ?? string.Empty,
            FechaOt = GetDate(r, "FECHA_OT"),
            CodCliente = r["COD_CLIENTE"]?.ToString() ?? string.Empty,
            IdCliente = r["ID_CLIENTE"]?.ToString() ?? string.Empty,
            Cliente = r["CLIENTE"]?.ToString() ?? string.Empty,
            TipoDocumento = r["TIPO_DOCUMENTO"]?.ToString() ?? string.Empty,
            NumDocumento = r["NUM_DOCUMENTO"]?.ToString() ?? string.Empty,
            Fecha = GetDate(r, "FECHA"),
            ValorTotalSinIva = GetDecimal(r, "VALOR_TOTAL_SIN_IVA"),
            ValorIva = GetDecimal(r, "VALOR_IVA"),
            Total = GetDecimal(r, "TOTAL"),
            Clase = r["CLASE"]?.ToString() ?? string.Empty,
            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
            CodArticulo = r["COD_ARTICULO"]?.ToString() ?? string.Empty,
            NombreArticulo = r["NOMBRE_ARTICULO"]?.ToString() ?? string.Empty,
            Cantidad = GetDecimal(r, "CANTIDAD"),
            CostoUnitario = GetDecimal(r, "COSTO_UNITARIO"),
            CostoTotal = GetDecimal(r, "COSTO_TOTAL"),
            PrecioUnitario = GetDecimal(r, "PRECIO_UNITARIO"),
            PrecioTotal = GetDecimal(r, "PRECIO_TOTAL"),
            PorcDescuento = GetDecimal(r, "PORC_DESCUENTO"),
            ValorDescuento = GetDecimal(r, "VALOR_DESCUENTO"),
            UsuarioCrearOt = r["USUARIO_CREA_OT"]?.ToString() ?? string.Empty,
            UsuarioCrearFactura = r["USUARIO_CREA_FACTURA"]?.ToString() ?? string.Empty,
        };

        private static VentaTallerDetalleConStockModel MapearVentaDetalleConStock(
            OracleDataReader r) => new()
            {
                OficinaId = r["OFICINA_ID"]?.ToString() ?? string.Empty,
                Oficina = r["OFICINA"]?.ToString() ?? string.Empty,
                TipoOtId = r["TIPO_OT_ID"]?.ToString() ?? string.Empty,
                TipoOt = r["TIPO_OT"]?.ToString() ?? string.Empty,
                OrdenTrabajo = r["ORDEN_TRABAJO"]?.ToString() ?? string.Empty,
                FechaOt = GetDate(r, "FECHA_OT"),
                CodCliente = r["COD_CLIENTE"]?.ToString() ?? string.Empty,
                IdCliente = r["ID_CLIENTE"]?.ToString() ?? string.Empty,
                Cliente = r["CLIENTE"]?.ToString() ?? string.Empty,
                TipoDocumento = r["TIPO_DOCUMENTO"]?.ToString() ?? string.Empty,
                NumDocumento = r["NUM_DOCUMENTO"]?.ToString() ?? string.Empty,
                Fecha = GetDate(r, "FECHA"),
                ValorTotalSinIva = GetDecimal(r, "VALOR_TOTAL_SIN_IVA"),
                ValorIva = GetDecimal(r, "VALOR_IVA"),
                Total = GetDecimal(r, "TOTAL"),
                Clase = r["CLASE"]?.ToString() ?? string.Empty,
                Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
                CodArticulo = r["COD_ARTICULO"]?.ToString() ?? string.Empty,
                NombreArticulo = r["NOMBRE_ARTICULO"]?.ToString() ?? string.Empty,
                Cantidad = GetDecimal(r, "CANTIDAD"),
                CostoUnitario = GetDecimal(r, "COSTO_UNITARIO"),
                CostoTotal = GetDecimal(r, "COSTO_TOTAL"),
                PrecioUnitario = GetDecimal(r, "PRECIO_UNITARIO"),
                PrecioTotal = GetDecimal(r, "PRECIO_TOTAL"),
                PorcDescuento = GetDecimal(r, "PORC_DESCUENTO"),
                ValorDescuento = GetDecimal(r, "VALOR_DESCUENTO"),
                StockActual = GetDecimal(r, "STOCK_ACTUAL"),
                UsuarioCrearOt = r["USUARIO_CREA_OT"]?.ToString() ?? string.Empty,
                UsuarioCrearFactura = r["USUARIO_CREA_FACTURA"]?.ToString() ?? string.Empty,
            };

        private static SkuGarantiaConStockModel MapearSkuGarantia(OracleDataReader r) => new()
        {
            Clase = r["CLASE"]?.ToString() ?? string.Empty,
            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
            CodArticulo = r["COD_ARTICULO"]?.ToString() ?? string.Empty,
            NombreArticulo = r["NOMBRE_ARTICULO"]?.ToString() ?? string.Empty,
            TotalGarantia = GetDecimal(r, "TOTAL_GARANTIA"),
            StockActual = GetDecimal(r, "STOCK_ACTUAL"),
        };
    }

    // ═══════════════════════════════════════════════════════════════
    //  QUERIES  —  Talleres
    // ═══════════════════════════════════════════════════════════════

    public static class TalleresQueries
    {
        // ── Endpoints 1 & 2 : una fila por factura ───────────────
        // Tipos OT: GRT, AUT
        public const string VentasTalleres = @"
SELECT vn.ofcn_oficina                                                     AS OFICINA_ID
     , ofi.nombcort                                                         AS OFICINA
     , ot.tpot_tipo                                                         AS TIPO_OT_ID
     , tot.descripc                                                         AS TIPO_OT
     , ot.numero                                                            AS ORDEN_TRABAJO
     , TRUNC(ot.fechemi)                                                    AS FECHA_OT
     , cl.idcliente                                                         AS COD_CLIENTE
     , cl.ceduruc                                                           AS ID_CLIENTE
     , cl.nombre                                                            AS CLIENTE
     , 'FACTURA'                                                            AS TIPO_DOCUMENTO
     , NVL(
         LPAD(vn.serie, 6, '0') || LPAD(vn.numero, 9, '0'),
         'SIN AUTORIZACION'
       )                                                                    AS NUM_DOCUMENTO
     , TRUNC(vn.fecha)                                                      AS FECHA
     , vn.baseiva                                                           AS VALOR_TOTAL_SIN_IVA
     , ot.usuacrea                                                          AS USUARIO_CREA_OT
     , vn.usuacrea                                                          AS USUARIO_CREA_FACTURA
FROM  ven_ventas vn
LEFT  JOIN cli_cliente  cl  ON  cl.cmpn_compania = vn.grps_compania
                            AND cl.idcliente      = vn.grps_idcliente
LEFT  JOIN gen_oficina  ofi ON  ofi.oficina       = vn.ofcn_oficina
LEFT  JOIN ort_ordetrab ot  ON  ot.ortr_id        = vn.ortr_ortr_id
LEFT  JOIN ort_tipoordn tot ON  tot.tipo          = ot.tpot_tipo
WHERE vn.egen_estado         IN ('VG', 'CA')
  AND SUBSTR(vn.serie, 4, 3)  = '203'
  AND ot.tpot_tipo            IN ('GRT', 'AUT')
  AND vn.fecha >= TO_DATE(:P_FECHA_INICIO, 'DD/MM/YYYY')
  AND vn.fecha <  TO_DATE(:P_FECHA_FIN,    'DD/MM/YYYY') + 1
ORDER BY NUM_DOCUMENTO";

        // ── Endpoints 3 & 4 : una fila por artículo / línea ─────
        // Tipos OT: GRT, AUT, PDI
        public const string VentasTalleresDetalle = @"
SELECT vn.ofcn_oficina                                                     AS OFICINA_ID
     , ofi.nombcort                                                         AS OFICINA
     , ot.tpot_tipo                                                         AS TIPO_OT_ID
     , tot.descripc                                                         AS TIPO_OT
     , ot.numero                                                            AS ORDEN_TRABAJO
     , TRUNC(ot.fechemi)                                                    AS FECHA_OT
     , cl.idcliente                                                         AS COD_CLIENTE
     , cl.ceduruc                                                           AS ID_CLIENTE
     , cl.nombre                                                            AS CLIENTE
     , 'FACTURA'                                                            AS TIPO_DOCUMENTO
     , NVL(
         LPAD(vn.serie, 6, '0') || LPAD(vn.numero, 9, '0'),
         'SIN AUTORIZACION'
       )                                                                    AS NUM_DOCUMENTO
     , TRUNC(vn.fecha)                                                      AS FECHA
     , vn.baseiva                                                           AS VALOR_TOTAL_SIN_IVA
     , vn.valoriva                                                          AS VALOR_IVA
     , vn.total                                                             AS TOTAL
     , ar.grar_clase                                                        AS CLASE
     , ar.grar_codigrup                                                     AS GRUPO
     , ar.articulo                                                          AS COD_ARTICULO
     , ar.nombre                                                            AS NOMBRE_ARTICULO
     , dm.cantidad                                                          AS CANTIDAD
     , ROUND(dm.costunit, 2)                                                AS COSTO_UNITARIO
     , (dm.cantidad * ROUND(dm.costunit, 2))                                AS COSTO_TOTAL
     , ROUND(dm.precunit, 2)                                                AS PRECIO_UNITARIO
     , (dm.cantidad * ROUND(dm.precunit, 2))                                AS PRECIO_TOTAL
     , dm.porcdesc                                                          AS PORC_DESCUENTO
     , dm.valdesc                                                           AS VALOR_DESCUENTO
     , ot.usuacrea                                                          AS USUARIO_CREA_OT
     , vn.usuacrea                                                          AS USUARIO_CREA_FACTURA
FROM  ven_ventas vn
LEFT  JOIN alm_detamovi  dm  ON  dm.vnta_compania = vn.ofcn_compania
                             AND dm.vnta_oficina   = vn.ofcn_oficina
                             AND dm.vnta_serie     = vn.serie
                             AND dm.vnta_numero    = vn.numero
                             AND dm.vnta_tipocomp  = vn.tpcm_tipocomp
LEFT  JOIN alm_articulos ar  ON  ar.grar_compania = dm.artl_compania
                             AND ar.grar_clase     = dm.artl_clase
                             AND ar.grar_codigrup  = dm.artl_codigrup
                             AND ar.articulo       = dm.artl_articulo
LEFT  JOIN cli_cliente   cl  ON  cl.cmpn_compania  = vn.grps_compania
                             AND cl.idcliente      = vn.grps_idcliente
LEFT  JOIN gen_oficina   ofi ON  ofi.oficina       = vn.ofcn_oficina
LEFT  JOIN ort_ordetrab  ot  ON  ot.ortr_id        = vn.ortr_ortr_id
LEFT  JOIN ort_tipoordn  tot ON  tot.tipo          = ot.tpot_tipo
LEFT  JOIN ven_vendcobr  ve  ON  ve.codigo         = vn.vndr_codigo
                             AND ve.ofcn_oficina   = vn.vndr_oficina
LEFT  JOIN rhh_empleado  em  ON  em.ceduruc        = ve.rhhs_ceduruc
WHERE vn.egen_estado         IN ('VG', 'CA')
  AND SUBSTR(vn.serie, 4, 3)  = '203'
  AND ot.tpot_tipo            IN ('GRT', 'AUT', 'PDI')
  AND vn.fecha >= TO_DATE(:P_FECHA_INICIO, 'DD/MM/YYYY')
  AND vn.fecha <  TO_DATE(:P_FECHA_FIN,    'DD/MM/YYYY') + 1
ORDER BY NUM_DOCUMENTO";

        // ── Endpoint 5 : detalle completo + stock actual por SKU ─
        // Todos los tipos de OT. Una fila por artículo/línea.
        // FIX RENDIMIENTO: se reemplazó pkgeneral.f_articulo_existencia()
        // (llamada PL/SQL por cada fila de alm_ubicacion = RBAR extremadamente lento)
        // por MV_INVENTARIO_CONSOLIDADO que ya tiene el stock precomputado.
        // Mejora estimada: de varios minutos a segundos.
        public const string VentasTalleresDetalleConStock = @"
WITH stock_consolidado AS (
  SELECT
    TRIM(CODIGO_ARTICULO)          AS artl_articulo,
    NVL(STOCK_DISPONIBLE_TOTAL, 0) AS stock_actual
  FROM MV_INVENTARIO_CONSOLIDADO
)
SELECT
    vn.ofcn_oficina                                                     AS OFICINA_ID
  , ofi.nombcort                                                         AS OFICINA
  , ot.tpot_tipo                                                         AS TIPO_OT_ID
  , tot.descripc                                                         AS TIPO_OT
  , ot.numero                                                            AS ORDEN_TRABAJO
  , TRUNC(ot.fechemi)                                                    AS FECHA_OT
  , cl.idcliente                                                         AS COD_CLIENTE
  , cl.ceduruc                                                           AS ID_CLIENTE
  , cl.nombre                                                            AS CLIENTE
  , 'FACTURA'                                                            AS TIPO_DOCUMENTO
  , NVL(
      LPAD(vn.serie, 6, '0') || LPAD(vn.numero, 9, '0'),
      'SIN AUTORIZACION'
    )                                                                    AS NUM_DOCUMENTO
  , TRUNC(vn.fecha)                                                      AS FECHA
  , vn.baseiva                                                           AS VALOR_TOTAL_SIN_IVA
  , vn.valoriva                                                          AS VALOR_IVA
  , vn.total                                                             AS TOTAL
  , ar.grar_clase                                                        AS CLASE
  , ar.grar_codigrup                                                     AS GRUPO
  , ar.articulo                                                          AS COD_ARTICULO
  , ar.nombre                                                            AS NOMBRE_ARTICULO
  , dm.cantidad                                                          AS CANTIDAD
  , ROUND(dm.costunit, 2)                                                AS COSTO_UNITARIO
  , (dm.cantidad * ROUND(dm.costunit, 2))                                AS COSTO_TOTAL
  , ROUND(dm.precunit, 2)                                                AS PRECIO_UNITARIO
  , (dm.cantidad * ROUND(dm.precunit, 2))                                AS PRECIO_TOTAL
  , dm.porcdesc                                                          AS PORC_DESCUENTO
  , dm.valdesc                                                           AS VALOR_DESCUENTO
  , NVL(sc.stock_actual, 0)                                              AS STOCK_ACTUAL
  , ot.usuacrea                                                          AS USUARIO_CREA_OT
  , vn.usuacrea                                                          AS USUARIO_CREA_FACTURA
FROM  ven_ventas     vn
LEFT  JOIN alm_detamovi  dm  ON  dm.vnta_compania = vn.ofcn_compania
                             AND dm.vnta_oficina   = vn.ofcn_oficina
                             AND dm.vnta_serie     = vn.serie
                             AND dm.vnta_numero    = vn.numero
                             AND dm.vnta_tipocomp  = vn.tpcm_tipocomp
LEFT  JOIN alm_articulos ar  ON  ar.grar_compania = dm.artl_compania
                             AND ar.grar_clase     = dm.artl_clase
                             AND ar.grar_codigrup  = dm.artl_codigrup
                             AND ar.articulo       = dm.artl_articulo
LEFT  JOIN stock_consolidado sc ON sc.artl_articulo = TRIM(ar.articulo)
LEFT  JOIN cli_cliente   cl  ON  cl.cmpn_compania  = vn.grps_compania
                             AND cl.idcliente      = vn.grps_idcliente
LEFT  JOIN gen_oficina   ofi ON  ofi.oficina       = vn.ofcn_oficina
LEFT  JOIN ort_ordetrab  ot  ON  ot.ortr_id        = vn.ortr_ortr_id
LEFT  JOIN ort_tipoordn  tot ON  tot.tipo          = ot.tpot_tipo
WHERE vn.egen_estado        IN ('VG', 'CA')
  AND SUBSTR(vn.serie, 4, 3) = '203'
  AND vn.fecha >= TO_DATE(:P_FECHA_INICIO, 'DD/MM/YYYY')
  AND vn.fecha <  TO_DATE(:P_FECHA_FIN,    'DD/MM/YYYY') + 1
ORDER BY NUM_DOCUMENTO, ar.articulo";

        // ── Endpoint 6 : SKUs en garantía + stock actual ─────────
        // Solo OT tipo GRT. Una fila por artículo con la cantidad
        // total entregada en garantía y el stock actual consolidado.
        // FIX RENDIMIENTO: misma mejora aplicada — MV en lugar de función PL/SQL.
        public const string SkusGarantiaConStock = @"
WITH stock_consolidado AS (
  SELECT
    TRIM(CODIGO_ARTICULO)          AS artl_articulo,
    NVL(STOCK_DISPONIBLE_TOTAL, 0) AS stock_actual
  FROM MV_INVENTARIO_CONSOLIDADO
)
SELECT
    ar.grar_clase                  AS CLASE
  , ar.grar_codigrup               AS GRUPO
  , ar.articulo                    AS COD_ARTICULO
  , ar.nombre                      AS NOMBRE_ARTICULO
  , SUM(dm.cantidad)               AS TOTAL_GARANTIA
  , NVL(MAX(sc.stock_actual), 0)   AS STOCK_ACTUAL
FROM  ven_ventas     vn
LEFT  JOIN alm_detamovi  dm  ON  dm.vnta_compania = vn.ofcn_compania
                             AND dm.vnta_oficina   = vn.ofcn_oficina
                             AND dm.vnta_serie     = vn.serie
                             AND dm.vnta_numero    = vn.numero
                             AND dm.vnta_tipocomp  = vn.tpcm_tipocomp
LEFT  JOIN alm_articulos ar  ON  ar.grar_compania = dm.artl_compania
                             AND ar.grar_clase     = dm.artl_clase
                             AND ar.grar_codigrup  = dm.artl_codigrup
                             AND ar.articulo       = dm.artl_articulo
LEFT  JOIN stock_consolidado sc ON sc.artl_articulo = TRIM(ar.articulo)
LEFT  JOIN ort_ordetrab  ot  ON  ot.ortr_id        = vn.ortr_ortr_id
WHERE vn.egen_estado        IN ('VG', 'CA')
  AND SUBSTR(vn.serie, 4, 3) = '203'
  AND ot.tpot_tipo           = 'GRT'
  AND vn.fecha >= TO_DATE(:P_FECHA_INICIO, 'DD/MM/YYYY')
  AND vn.fecha <  TO_DATE(:P_FECHA_FIN,    'DD/MM/YYYY') + 1
  AND ar.articulo IS NOT NULL
GROUP BY
    ar.grar_clase
  , ar.grar_codigrup
  , ar.articulo
  , ar.nombre
ORDER BY SUM(dm.cantidad) DESC, ar.articulo";

       

    }
}