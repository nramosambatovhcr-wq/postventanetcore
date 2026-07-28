using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.ComponentModel.DataAnnotations;
using Npgsql;

namespace DotnetApiPostgres.Api.Controllers
{
    // ═══════════════════════════════════════════════════════════════
    //  MODELOS  —  compartidos por Abastecimiento y Forecast
    // ═══════════════════════════════════════════════════════════════

    public class InventarioConsolidadoModel
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal StockTotal { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal Fob { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal ValorInventarioTotal { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraCompra { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public DateTime? UltimaVenta { get; set; }
        public decimal? DiasRendimiento { get; set; }
        public decimal VendidoUltimoMes { get; set; }
        public decimal UndVendidasTotal { get; set; }
        public decimal CostoTotalVendido { get; set; }
        public decimal PrecioTotalVendido { get; set; }
        public decimal MargenUtilidad { get; set; }
        public int NumTransferencias { get; set; }
        public string AgenciasUbicaciones { get; set; } = string.Empty;
    }

    public class FiltrosAbastecimientoModel
    {
        public string? Clase { get; set; }
        public string? Grupo { get; set; }
        public string? Articulo { get; set; }
        public decimal? StockMinimo { get; set; }
        public int? MesesSinVenta { get; set; }
        public int Limite { get; set; } = 5000;
        public int Offset { get; set; } = 0;
    }

    // ── Modelos Forecast ────────────────────────────────────────
    public class VentaMensualModel
    {
        public string CodEmpresa { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Fob { get; set; }
        public int Anio { get; set; }
        public int Mes { get; set; }
        public decimal CantVendida { get; set; }
    }

    public class InventarioForecastModel
    {
        public string CodEmpresa { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Fob { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal StockTotal { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal ValorInventario { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMax { get; set; }
        public DateTime? FechaUc { get; set; }
        public decimal QtyUc { get; set; }
        public DateTime? UltimaVenta { get; set; }
        public decimal VendidoUltMes { get; set; }
    }

    public class OrdenCompraForecastModel
    {
        public string OrdenCompra { get; set; } = string.Empty;
        public string FechaOrden { get; set; } = string.Empty;
        public object? DiasTranscurridos { get; set; }
        public string Proveedor { get; set; } = string.Empty;
        public string Cotizacion { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public object? CantidadSolicitada { get; set; }
        public object? CantidadEnviada { get; set; }
        public object? CantidadPendiente { get; set; }
        public object? CantidadTransito { get; set; }
        public string InvoiceBls { get; set; } = string.Empty;
        public string InvoiceBlPorArribar { get; set; } = string.Empty;
        public string BlsEnTransito { get; set; } = string.Empty;
        public string BlsArribados { get; set; } = string.Empty;
    }

    public class FiltrosVentasMensualesModel
    {
        public int AnioDesde { get; set; } = 2023;
        public string? Clase { get; set; }
        public string? Grupo { get; set; }
        public string? Articulo { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════
    //  ABASTECIMIENTO CONTROLLER
    // ═══════════════════════════════════════════════════════════════

    [Route("api/[controller]")]
    [ApiController]
    public class AbastecimientoController : ControllerBase
    {
        private readonly ILogger<AbastecimientoController> _logger;
        private readonly string _connectionString;   // OracleVHCR
        private readonly string _connectionString1;   // DefaultConnection (importaciones)

        public AbastecimientoController(
            ILogger<AbastecimientoController> logger,
            IConfiguration configuration)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            // FIX: ambos connection strings vienen del appsettings.json
            _connectionString = configuration.GetConnectionString("OracleVHCR")
                ?? throw new InvalidOperationException("Falta 'OracleVHCR' en ConnectionStrings");
            _connectionString1 = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta 'DefaultConnection' en ConnectionStrings");
        }

        // ─────────────────────────────────────────────────────────
        //  HELPERS ORACLE
        //  FIX: se eliminaron AbrirConexionAsync/CerrarConexionAsync.
        //  Todos los métodos usan "await using var conn = new OracleConnection(_connectionString)"
        //  que garantiza Dispose() incluso si hay excepción, sin necesidad de finally manual.
        // ─────────────────────────────────────────────────────────

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/pendientes
        // ─────────────────────────────────────────────────────────

        [HttpGet("pendientes")]
        public async Task<IActionResult> GetPendientes(CancellationToken ct = default)
        {
            const string sql = @"
WITH ordenes_codigos AS (
    -- ═══════════════════════════════════════════════════════════════
    -- Unpivot de los 3 códigos de la orden: cada renglón de
    -- detalleordencompra aporta hasta 3 filas (codigo, equivalent_code,
    -- codigovhcr), todas apuntando al codigo 'oficial' de la orden.
    -- ═══════════════════════════════════════════════════════════════
    SELECT orden_id, UPPER(TRIM(codigo)) AS codigo_norm, codigo AS codigo_orden, detalle_id
    FROM detalleordencompra
    WHERE codigo IS NOT NULL AND TRIM(codigo) <> ''
    UNION ALL
    SELECT orden_id, UPPER(TRIM(equivalent_code)), codigo, detalle_id
    FROM detalleordencompra
    WHERE equivalent_code IS NOT NULL AND TRIM(equivalent_code) <> ''
    UNION ALL
    SELECT orden_id, UPPER(TRIM(codigovhcr)), codigo, detalle_id
    FROM detalleordencompra
    WHERE codigovhcr IS NOT NULL AND TRIM(codigovhcr) <> ''
),
dibl_base AS (
    SELECT dibl.id AS dibl_id, ib.ordenid, ib.idbl, ib.invoicebl, dibl.cantidad,
           dibl.codigo, dibl.code_new, dibl.codigovhcr
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
),
dibl_codigos AS (
    -- Unpivot de los 3 códigos del invoicebl
    SELECT dibl_id, ordenid, UPPER(TRIM(codigo)) AS codigo_norm
    FROM dibl_base WHERE codigo IS NOT NULL AND TRIM(codigo) <> ''
    UNION
    SELECT dibl_id, ordenid, UPPER(TRIM(code_new))
    FROM dibl_base WHERE code_new IS NOT NULL AND TRIM(code_new) <> ''
    UNION
    SELECT dibl_id, ordenid, UPPER(TRIM(codigovhcr))
    FROM dibl_base WHERE codigovhcr IS NOT NULL AND TRIM(codigovhcr) <> ''
),
match AS (
    -- ═══════════════════════════════════════════════════════════════
    -- Cruce 3×3 en UN solo join: cualquier código del invoice contra
    -- cualquier código de la orden. DISTINCT ON deja un solo match
    -- por detalle de invoice (el de menor detalle_id, determinista).
    -- ═══════════════════════════════════════════════════════════════
    SELECT DISTINCT ON (dc.dibl_id) dc.dibl_id, ocod.codigo_orden
    FROM dibl_codigos dc
    JOIN ordenes_codigos ocod
      ON ocod.orden_id = dc.ordenid
     AND ocod.codigo_norm = dc.codigo_norm
    ORDER BY dc.dibl_id, ocod.detalle_id
),
dibl_norm AS (
    -- Código efectivo (el de la orden si hubo match, el propio si no)
    -- + normalización S-prefijo (Sinotruk).
    SELECT db.ordenid, db.idbl, db.invoicebl, db.cantidad,
        CASE WHEN COALESCE(m.codigo_orden, db.codigo) ~ '^S[0-9]'
             THEN SUBSTRING(COALESCE(m.codigo_orden, db.codigo) FROM 2)
             ELSE COALESCE(m.codigo_orden, db.codigo) END AS codigo
    FROM dibl_base db
    LEFT JOIN match m ON m.dibl_id = db.dibl_id
),
facturado AS (
    SELECT dn.ordenid AS orden_id,
        dn.codigo,
        SUM(dn.cantidad) AS cantidad_facturada,
        STRING_AGG(dn.invoicebl || '(' || dn.cantidad || ')', ' | ' ORDER BY dn.invoicebl) AS invoicebls
    FROM dibl_norm dn
    GROUP BY dn.ordenid, dn.codigo
),
en_transito AS (
    SELECT dn.ordenid AS orden_id,
        dn.codigo,
        SUM(dn.cantidad) AS cantidad_transito
    FROM dibl_norm dn
    JOIN bl ON bl.id = dn.idbl AND LOWER(bl.estado) IN ('transito', 'activo', 'aduana')
    GROUP BY dn.ordenid, dn.codigo
),
bls_transito_nombres AS (
    SELECT dn.ordenid AS orden_id,
        dn.codigo,
        STRING_AGG(DISTINCT bl.nombre, ' | ' ORDER BY bl.nombre) AS bls_transito
    FROM dibl_norm dn
    JOIN bl ON bl.id = dn.idbl AND LOWER(bl.estado) IN ('transito', 'activo', 'aduana')
    GROUP BY dn.ordenid, dn.codigo
),
arribados AS (
    SELECT dn.ordenid AS orden_id,
        dn.codigo,
        STRING_AGG(DISTINCT bl.nombre, ' | ' ORDER BY bl.nombre) AS bls_arribados
    FROM dibl_norm dn
    JOIN bl ON bl.id = dn.idbl AND LOWER(bl.estado) NOT IN ('transito', 'activo', 'aduana')
    GROUP BY dn.ordenid, dn.codigo
),
por_arribar AS (
    SELECT dn.ordenid AS orden_id,
        dn.codigo,
        STRING_AGG(dn.invoicebl || '(' || dn.cantidad || ')', ' | ' ORDER BY dn.invoicebl) AS invoicebl_por_arribar
    FROM dibl_norm dn
    JOIN bl ON bl.id = dn.idbl AND LOWER(bl.estado) IN ('transito', 'activo', 'aduana')
    GROUP BY dn.ordenid, dn.codigo
),
detalle_agrupado AS (
    SELECT doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END AS codigo,
        MAX(doc.descripcion) AS descripcion,
        SUM(doc.cantidad) AS cantidad_solicitada
    FROM detalleordencompra doc
    GROUP BY doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END
)
SELECT
    oc.invoicen                                                                     AS orden,
    cot.codigocot                                                                   AS cotizacion,
    oc.invoicen                                                                     AS invoice_con_anticipo,
    p.nombre                                                                        AS proveedor,
    cot.fechasolicitud::DATE                                                        AS date_invoice,
    NOW()::DATE - cot.fechasolicitud::DATE                                          AS dias_pasados,
    da.codigo,
    da.descripcion,
    da.cantidad_solicitada                                                          AS solicitado,
    COALESCE(f.cantidad_facturada, 0)                                               AS enviado,
    GREATEST(da.cantidad_solicitada - COALESCE(f.cantidad_facturada, 0), 0)         AS cantidad_activa,
    COALESCE(t.cantidad_transito, 0)                                                AS cantidad_transito,
    COALESCE(f.invoicebls, '—')                                                     AS invoice_bls,
    COALESCE(pa.invoicebl_por_arribar, '—')                                         AS invoicebl_por_arribar,
    COALESCE(bn.bls_transito, '—')                                                  AS bls_en_transito,
    COALESCE(a.bls_arribados, '—')                                                  AS bls_arribados
FROM detalle_agrupado da
JOIN ordenescompra oc         ON oc.orden_id      = da.orden_id
JOIN cotizaciones cot         ON cot.cotizacionid = oc.idcotizacion
JOIN proveedores p            ON p.proveedor_id   = cot.proveedorid
LEFT JOIN facturado f             ON f.orden_id  = da.orden_id AND f.codigo = da.codigo
LEFT JOIN en_transito t           ON t.orden_id  = da.orden_id AND t.codigo = da.codigo
LEFT JOIN bls_transito_nombres bn ON bn.orden_id = da.orden_id AND bn.codigo = da.codigo
LEFT JOIN arribados a             ON a.orden_id  = da.orden_id AND a.codigo  = da.codigo
LEFT JOIN por_arribar pa          ON pa.orden_id = da.orden_id AND pa.codigo = da.codigo
WHERE cot.proveedorid <> 1
  AND cot.usuario = 5
  AND (
    da.cantidad_solicitada > COALESCE(f.cantidad_facturada, 0)  -- pendiente normal
    OR COALESCE(t.cantidad_transito, 0) > 0                     -- sobreinvoiceado pero aún en tránsito
  )
ORDER BY dias_pasados DESC, oc.invoicen, da.codigo";

            try
            {
                await using var connection = new NpgsqlConnection(_connectionString1);
                await connection.OpenAsync(ct);
                await using var command = new NpgsqlCommand(sql, connection);
                command.CommandTimeout = 120;   // margen extra, la query es global
                await using var reader = await command.ExecuteReaderAsync(ct);

                var result = new List<Dictionary<string, object?>>();
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object?>
                    {
                        ["orden"] = reader["orden"] == DBNull.Value ? null : reader["orden"],
                        ["cotizacion"] = reader["cotizacion"] == DBNull.Value ? null : reader["cotizacion"],
                        ["invoice_con_anticipo"] = reader["invoice_con_anticipo"] == DBNull.Value ? null : reader["invoice_con_anticipo"],
                        ["proveedor"] = reader["proveedor"] == DBNull.Value ? null : reader["proveedor"],
                        ["date_invoice"] = reader["date_invoice"] == DBNull.Value ? null : Convert.ToDateTime(reader["date_invoice"]).ToString("yyyy-MM-dd"),
                        ["dias_pasados"] = reader["dias_pasados"] == DBNull.Value ? null : reader["dias_pasados"],
                        ["codigo"] = reader["codigo"] == DBNull.Value ? null : reader["codigo"],
                        ["descripcion"] = reader["descripcion"] == DBNull.Value ? null : reader["descripcion"],
                        ["solicitado"] = reader["solicitado"] == DBNull.Value ? null : reader["solicitado"],
                        ["enviado"] = reader["enviado"] == DBNull.Value ? null : reader["enviado"],
                        ["cantidad_activa"] = reader["cantidad_activa"] == DBNull.Value ? null : reader["cantidad_activa"],
                        ["cantidad_transito"] = reader["cantidad_transito"] == DBNull.Value ? null : reader["cantidad_transito"],
                        ["invoice_bls"] = reader["invoice_bls"] == DBNull.Value ? null : reader["invoice_bls"],
                        ["invoicebl_por_arribar"] = reader["invoicebl_por_arribar"] == DBNull.Value ? null : reader["invoicebl_por_arribar"],
                        ["bls_en_transito"] = reader["bls_en_transito"] == DBNull.Value ? null : reader["bls_en_transito"],
                        ["bls_arribados"] = reader["bls_arribados"] == DBNull.Value ? null : reader["bls_arribados"],
                    });

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }



        [HttpGet("pendientes3")]
        public async Task<IActionResult> GetPendientes3(CancellationToken ct = default)
        {
            const string sql = @"
WITH facturado AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_facturada,
        STRING_AGG(ib.invoicebl || '(' || dibl.cantidad || ')', ' | ' ORDER BY ib.invoicebl) AS invoicebls
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    GROUP BY ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
en_transito AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_transito
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado IN ('transito', 'Activo', 'aduana')
    GROUP BY
        ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
bls_transito_nombres AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(DISTINCT bl.nombre, ' | ' ORDER BY bl.nombre) AS bls_transito
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado IN ('transito', 'Activo', 'aduana')
    GROUP BY
        ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
arribados AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(DISTINCT bl.nombre, ' | ' ORDER BY bl.nombre) AS bls_arribados
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado NOT IN ('transito', 'Activo', 'aduana')
    GROUP BY
        ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
por_arribar AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(ib.invoicebl || '(' || dibl.cantidad || ')', ' | ' ORDER BY ib.invoicebl) AS invoicebl_por_arribar
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado IN ('transito', 'Activo', 'aduana')
    GROUP BY ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
detalle_agrupado AS (
    SELECT doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END AS codigo,
        MAX(doc.descripcion) AS descripcion,
        SUM(doc.cantidad) AS cantidad_solicitada
    FROM detalleordencompra doc
    GROUP BY doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END
)
SELECT
    oc.invoicen                                                                     AS orden,
    cot.codigocot                                                                   AS cotizacion,
    oc.invoicen                                                                     AS invoice_con_anticipo,
    p.nombre                                                                        AS proveedor,
    cot.fechasolicitud::DATE                                                        AS date_invoice,
    NOW()::DATE - cot.fechasolicitud::DATE                                          AS dias_pasados,
    da.codigo,
    da.descripcion,
    da.cantidad_solicitada                                                          AS solicitado,
    COALESCE(f.cantidad_facturada, 0)                                               AS enviado,
    GREATEST(da.cantidad_solicitada - COALESCE(f.cantidad_facturada, 0), 0)         AS cantidad_activa,
    COALESCE(t.cantidad_transito, 0)                                                AS cantidad_transito,
    COALESCE(f.invoicebls, '—')                                                     AS invoice_bls,
    COALESCE(pa.invoicebl_por_arribar, '—')                                         AS invoicebl_por_arribar,
    COALESCE(bn.bls_transito, '—')                                                  AS bls_en_transito,
    COALESCE(a.bls_arribados, '—')                                                  AS bls_arribados
FROM detalle_agrupado da
JOIN ordenescompra oc         ON oc.orden_id      = da.orden_id
JOIN cotizaciones cot         ON cot.cotizacionid = oc.idcotizacion
JOIN proveedores p            ON p.proveedor_id   = cot.proveedorid
LEFT JOIN facturado f             ON f.orden_id  = da.orden_id AND f.codigo = da.codigo
LEFT JOIN en_transito t           ON t.orden_id  = da.orden_id AND t.codigo = da.codigo
LEFT JOIN bls_transito_nombres bn ON bn.orden_id = da.orden_id AND bn.codigo = da.codigo
LEFT JOIN arribados a             ON a.orden_id  = da.orden_id AND a.codigo  = da.codigo
LEFT JOIN por_arribar pa          ON pa.orden_id = da.orden_id AND pa.codigo = da.codigo
WHERE cot.proveedorid <> 1
  AND cot.usuario = 5
  AND (
    da.cantidad_solicitada > COALESCE(f.cantidad_facturada, 0)  -- pendiente normal
    OR COALESCE(t.cantidad_transito, 0) > 0                     -- sobreinvoiceado pero aún en tránsito
  )
ORDER BY dias_pasados DESC, oc.invoicen, da.codigo";

            try
            {
                await using var connection = new NpgsqlConnection(_connectionString1);
                await connection.OpenAsync(ct);
                await using var command = new NpgsqlCommand(sql, connection);
                await using var reader = await command.ExecuteReaderAsync(ct);

                var result = new List<Dictionary<string, object?>>();
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object?>
                    {
                        ["orden"] = reader["orden"] == DBNull.Value ? null : reader["orden"],
                        ["cotizacion"] = reader["cotizacion"] == DBNull.Value ? null : reader["cotizacion"],
                        ["invoice_con_anticipo"] = reader["invoice_con_anticipo"] == DBNull.Value ? null : reader["invoice_con_anticipo"],
                        ["proveedor"] = reader["proveedor"] == DBNull.Value ? null : reader["proveedor"],
                        ["date_invoice"] = reader["date_invoice"] == DBNull.Value ? null : Convert.ToDateTime(reader["date_invoice"]).ToString("yyyy-MM-dd"),
                        ["dias_pasados"] = reader["dias_pasados"] == DBNull.Value ? null : reader["dias_pasados"],
                        ["codigo"] = reader["codigo"] == DBNull.Value ? null : reader["codigo"],
                        ["descripcion"] = reader["descripcion"] == DBNull.Value ? null : reader["descripcion"],
                        ["solicitado"] = reader["solicitado"] == DBNull.Value ? null : reader["solicitado"],
                        ["enviado"] = reader["enviado"] == DBNull.Value ? null : reader["enviado"],
                        ["cantidad_activa"] = reader["cantidad_activa"] == DBNull.Value ? null : reader["cantidad_activa"],
                        ["cantidad_transito"] = reader["cantidad_transito"] == DBNull.Value ? null : reader["cantidad_transito"],
                        ["invoice_bls"] = reader["invoice_bls"] == DBNull.Value ? null : reader["invoice_bls"],
                        ["invoicebl_por_arribar"] = reader["invoicebl_por_arribar"] == DBNull.Value ? null : reader["invoicebl_por_arribar"],
                        ["bls_en_transito"] = reader["bls_en_transito"] == DBNull.Value ? null : reader["bls_en_transito"],
                        ["bls_arribados"] = reader["bls_arribados"] == DBNull.Value ? null : reader["bls_arribados"],
                    });

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }


        [HttpGet("pendientes2")]
        public async Task<IActionResult> GetPendientes2(CancellationToken ct = default)
        {
            const string sql = @"
WITH facturado AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_facturada,
        STRING_AGG(ib.invoicebl || '(' || dibl.cantidad || ')', ' | ' ORDER BY ib.invoicebl) AS invoicebls
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    GROUP BY ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
en_transito AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_transito
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado IN ('transito', 'Activo', 'aduana')
    GROUP BY
        ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
bls_transito_nombres AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(DISTINCT bl.nombre, ' | ' ORDER BY bl.nombre) AS bls_transito
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado IN ('transito', 'Activo', 'aduana')
    GROUP BY
        ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
arribados AS (
    SELECT
        ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(DISTINCT bl.nombre, ' | ' ORDER BY bl.nombre) AS bls_arribados
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado NOT IN ('transito', 'Activo', 'aduana')
    GROUP BY
        ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
por_arribar AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(ib.invoicebl || '(' || dibl.cantidad || ')', ' | ' ORDER BY ib.invoicebl) AS invoicebl_por_arribar
    FROM invoicebl ib
    JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado IN ('transito', 'Activo', 'aduana')
    GROUP BY ib.ordenid,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
detalle_agrupado AS (
    SELECT doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]+$' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END AS codigo,
        MAX(doc.descripcion) AS descripcion,
        SUM(doc.cantidad) AS cantidad_solicitada
    FROM detalleordencompra doc
    GROUP BY doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]+$' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END
)
SELECT
    oc.invoicen                                                                     AS orden,
    cot.codigocot                                                                   AS cotizacion,
    oc.invoicen                                                                     AS invoice_con_anticipo,
    p.nombre                                                                        AS proveedor,
    cot.fechasolicitud::DATE                                                        AS date_invoice,
    NOW()::DATE - cot.fechasolicitud::DATE                                          AS dias_pasados,
    da.codigo,
    da.descripcion,
    da.cantidad_solicitada                                                          AS solicitado,
    COALESCE(f.cantidad_facturada, 0)                                               AS enviado,
    GREATEST(da.cantidad_solicitada - COALESCE(f.cantidad_facturada, 0), 0)         AS cantidad_activa,
    COALESCE(t.cantidad_transito, 0)                                                AS cantidad_transito,
    COALESCE(f.invoicebls, '—')                                                     AS invoice_bls,
    COALESCE(pa.invoicebl_por_arribar, '—')                                         AS invoicebl_por_arribar,
    COALESCE(bn.bls_transito, '—')                                                  AS bls_en_transito,
    COALESCE(a.bls_arribados, '—')                                                  AS bls_arribados
FROM detalle_agrupado da
JOIN ordenescompra oc         ON oc.orden_id      = da.orden_id
JOIN cotizaciones cot         ON cot.cotizacionid = oc.idcotizacion
JOIN proveedores p            ON p.proveedor_id   = cot.proveedorid
LEFT JOIN facturado f             ON f.orden_id  = da.orden_id AND f.codigo = da.codigo
LEFT JOIN en_transito t           ON t.orden_id  = da.orden_id AND t.codigo = da.codigo
LEFT JOIN bls_transito_nombres bn ON bn.orden_id = da.orden_id AND bn.codigo = da.codigo
LEFT JOIN arribados a             ON a.orden_id  = da.orden_id AND a.codigo  = da.codigo
LEFT JOIN por_arribar pa          ON pa.orden_id = da.orden_id AND pa.codigo = da.codigo
WHERE cot.proveedorid <> 1
  AND cot.usuario = 5
  AND (
    da.cantidad_solicitada > COALESCE(f.cantidad_facturada, 0)  -- pendiente normal
    OR COALESCE(t.cantidad_transito, 0) > 0                     -- sobreinvoiceado pero aún en tránsito
  )
ORDER BY dias_pasados DESC, oc.invoicen, da.codigo";

            try
            {
                await using var connection = new NpgsqlConnection(_connectionString1);
                await connection.OpenAsync(ct);
                await using var command = new NpgsqlCommand(sql, connection);
                await using var reader = await command.ExecuteReaderAsync(ct);

                var result = new List<Dictionary<string, object?>>();
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object?>
                    {
                        ["orden"] = reader["orden"] == DBNull.Value ? null : reader["orden"],
                        ["cotizacion"] = reader["cotizacion"] == DBNull.Value ? null : reader["cotizacion"],
                        ["invoice_con_anticipo"] = reader["invoice_con_anticipo"] == DBNull.Value ? null : reader["invoice_con_anticipo"],
                        ["proveedor"] = reader["proveedor"] == DBNull.Value ? null : reader["proveedor"],
                        ["date_invoice"] = reader["date_invoice"] == DBNull.Value ? null : Convert.ToDateTime(reader["date_invoice"]).ToString("yyyy-MM-dd"),
                        ["dias_pasados"] = reader["dias_pasados"] == DBNull.Value ? null : reader["dias_pasados"],
                        ["codigo"] = reader["codigo"] == DBNull.Value ? null : reader["codigo"],
                        ["descripcion"] = reader["descripcion"] == DBNull.Value ? null : reader["descripcion"],
                        ["solicitado"] = reader["solicitado"] == DBNull.Value ? null : reader["solicitado"],
                        ["enviado"] = reader["enviado"] == DBNull.Value ? null : reader["enviado"],
                        ["cantidad_activa"] = reader["cantidad_activa"] == DBNull.Value ? null : reader["cantidad_activa"],
                        ["cantidad_transito"] = reader["cantidad_transito"] == DBNull.Value ? null : reader["cantidad_transito"],
                        ["invoice_bls"] = reader["invoice_bls"] == DBNull.Value ? null : reader["invoice_bls"],
                        ["invoicebl_por_arribar"] = reader["invoicebl_por_arribar"] == DBNull.Value ? null : reader["invoicebl_por_arribar"],
                        ["bls_en_transito"] = reader["bls_en_transito"] == DBNull.Value ? null : reader["bls_en_transito"],
                        ["bls_arribados"] = reader["bls_arribados"] == DBNull.Value ? null : reader["bls_arribados"],
                    });

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

      
        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/consolidado
        // ─────────────────────────────────────────────────────────
        [HttpGet("consolidado")]
        public async Task<IActionResult> GetConsolidado([FromQuery] FiltrosAbastecimientoModel filtros,
            CancellationToken ct = default)
        {
            _logger.LogInformation("Iniciando consulta consolidada de abastecimiento...");
            var startTime = DateTime.Now;
            var result = new List<InventarioConsolidadoModel>();
            var sql = AbastecimientoQueries.ConsolidadoBase;
            if (!string.IsNullOrEmpty(filtros.Clase)) sql += " AND ar.grar_clase = :P_CLASE";
            if (!string.IsNullOrEmpty(filtros.Grupo)) sql += " AND ar.grar_codigrup = :P_GRUPO";
            if (!string.IsNullOrEmpty(filtros.Articulo)) sql += " AND ar.articulo = :P_ARTICULO";
            if (filtros.StockMinimo.HasValue) sql += " AND sc.stock_total >= :P_STOCK_MIN";
            if (filtros.MesesSinVenta.HasValue) sql += " AND (vd.ultima_venta IS NULL OR vd.ultima_venta < ADD_MONTHS(TRUNC(SYSDATE),-:P_MESES_SIN_VENTA))";
            sql += " ORDER BY ar.articulo OFFSET :P_OFFSET ROWS FETCH NEXT :P_LIMITE ROWS ONLY";

            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 600 };
                if (!string.IsNullOrEmpty(filtros.Clase)) cmd.Parameters.Add("P_CLASE", filtros.Clase);
                if (!string.IsNullOrEmpty(filtros.Grupo)) cmd.Parameters.Add("P_GRUPO", filtros.Grupo);
                if (!string.IsNullOrEmpty(filtros.Articulo)) cmd.Parameters.Add("P_ARTICULO", filtros.Articulo);
                if (filtros.StockMinimo.HasValue) cmd.Parameters.Add("P_STOCK_MIN", filtros.StockMinimo.Value);
                if (filtros.MesesSinVenta.HasValue) cmd.Parameters.Add("P_MESES_SIN_VENTA", filtros.MesesSinVenta.Value);
                cmd.Parameters.Add("P_OFFSET", filtros.Offset);
                cmd.Parameters.Add("P_LIMITE", filtros.Limite);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct)) result.Add(MapearConsolidado(reader));
                var dur = DateTime.Now - startTime;
                _logger.LogInformation($"Consolidado OK: {result.Count} filas en {dur.TotalSeconds:F2}s");
                return Ok(new { success = true, totalRegistros = result.Count, tiempoSegundos = dur.TotalSeconds, filtros, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException consolidado [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception consolidado: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/articulo/{codigo}
        // ─────────────────────────────────────────────────────────
        [HttpGet("articulo/{codigo}")]
        public async Task<IActionResult> GetArticuloDetalle([FromRoute, Required] string codigo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return BadRequest(new { success = false, message = "El parámetro 'codigo' es requerido." });

            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                ArticuloAbastecimientoDto? maestro = null;
                await using (var cmd = new OracleCommand(AbastecimientoQueries.MaestroArticulo, conn) { CommandTimeout = 60 })
                {
                    cmd.Parameters.Add("P_ARTICULO", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    if (await r.ReadAsync(ct)) maestro = MapearMaestro(r);
                }
                if (maestro == null)
                    return NotFound(new { success = false, message = $"Artículo '{codigo}' no encontrado." });

                var stockAgencias = new List<StockAgenciaAbastDto>();
                await using (var cmd = new OracleCommand(AbastecimientoQueries.StockPorAgencia, conn) { CommandTimeout = 120 })
                {
                    cmd.Parameters.Add("P_ARTICULO", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    while (await r.ReadAsync(ct)) stockAgencias.Add(MapearStockAgencia(r));
                }

                var ventasHistoricas = new List<VentasHistoricasDto>();
                await using (var cmd = new OracleCommand(AbastecimientoQueries.VentasHistoricas, conn) { CommandTimeout = 120 })
                {
                    cmd.Parameters.Add("P_ARTICULO", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    while (await r.ReadAsync(ct)) ventasHistoricas.Add(MapearVentasHistoricas(r));
                }

                var metricas = new List<MetricasAbastDto>();
                await using (var cmd = new OracleCommand(AbastecimientoQueries.MetricasAbastecimiento, conn) { CommandTimeout = 120 })
                {
                    cmd.Parameters.Add("P_ARTICULO", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    while (await r.ReadAsync(ct)) metricas.Add(MapearMetricas(r));
                }

                return Ok(new
                {
                    success = true,
                    maestro,
                    stockTotalConsolidado = stockAgencias.Sum(s => s.StockDisponible),
                    agenciasConStock = stockAgencias.Count(s => s.StockDisponible > 0),
                    stockPorAgencia = stockAgencias,
                    ventasHistoricas,
                    metricasAbastecimiento = metricas
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException detalle artículo [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception detalle artículo: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/sin-movimiento
        // ─────────────────────────────────────────────────────────
        [HttpGet("sin-movimiento")]
        public async Task<IActionResult> GetSinMovimiento([FromQuery] int meses = 6, [FromQuery] int limite = 1000,
            CancellationToken ct = default)
        {
            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(AbastecimientoQueries.SinMovimiento, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add("P_MESES", meses);
                cmd.Parameters.Add("P_LIMITE", limite);
                var result = new List<SinMovimientoDto>();
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct)) result.Add(MapearSinMovimiento(reader));
                return Ok(new { success = true, mesesSinVenta = meses, totalRegistros = result.Count, valorTotal = result.Sum(x => x.ValorInventario), datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException sin-movimiento [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception sin-movimiento: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/quiebre-stock
        // ─────────────────────────────────────────────────────────
        [HttpGet("quiebre-stock")]
        public async Task<IActionResult> GetQuiebreStock([FromQuery] int mesesReferencia = 3,
            CancellationToken ct = default)
        {
            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(AbastecimientoQueries.QuiebreStock, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add("P_MESES", mesesReferencia);
                var result = new List<QuiebreStockDto>();
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new QuiebreStockDto
                    {
                        Articulo = reader["ARTICULO"]?.ToString() ?? string.Empty,
                        Descripcion = reader["DESCRIPCION"]?.ToString() ?? string.Empty,
                        Clase = reader["CLASE"]?.ToString() ?? string.Empty,
                        Grupo = reader["GRUPO"]?.ToString() ?? string.Empty,
                        UltimaVenta = GetDate(reader, "ULTIMA_VENTA"),
                        UltimaCompra = GetDate(reader, "ULTIMA_COMPRA"),
                        VendidoEnPeriodo = GetDecimal(reader, "VENDIDO_EN_PERIODO"),
                        PrecioSinIva = GetDecimal(reader, "PRECIO_SIN_IVA"),
                        VentaPotencialPerdida = GetDecimal(reader, "VENTA_POTENCIAL_PERDIDA")
                    });
                return Ok(new { success = true, mesesReferencia, totalArticulos = result.Count, ventaPotencialPerdida = result.Sum(x => x.VentaPotencialPerdida), datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException quiebre-stock [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception quiebre-stock: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/resumen
        // ─────────────────────────────────────────────────────────
        [HttpGet("resumen")]
        public async Task<IActionResult> GetResumen(CancellationToken ct = default)
        {
            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(AbastecimientoQueries.ResumenKPIs, conn) { CommandTimeout = 300 };
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct))
                    return NotFound(new { success = false, message = "No se pudo generar el resumen." });
                return Ok(new
                {
                    success = true,
                    datos = new
                    {
                        totalArticulosConStock = Convert.ToInt32(reader["TOTAL_ART_CON_STOCK"]),
                        totalArticulosSinStock = Convert.ToInt32(reader["TOTAL_ART_SIN_STOCK"]),
                        valorTotalInventario = GetDecimal(reader, "VALOR_TOTAL_INV"),
                        articulosSinVenta6Meses = Convert.ToInt32(reader["ART_SIN_VENTA_6M"]),
                        articulosSinVenta12Meses = Convert.ToInt32(reader["ART_SIN_VENTA_12M"]),
                        articulosConVentaUltMes = Convert.ToInt32(reader["ART_CON_VENTA_ULT_MES"]),
                        costoPromedioInventario = GetDecimal(reader, "COSTO_PROM_INV"),
                        totalAgencias = Convert.ToInt32(reader["TOTAL_AGENCIAS"])
                    }
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException resumen [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception resumen: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/top-rotacion
        // ─────────────────────────────────────────────────────────
        [HttpGet("top-rotacion")]
        public async Task<IActionResult> GetTopRotacion(
            [FromQuery] int top = 50,
            [FromQuery] int meses = 12,
            [FromQuery] string? clase = null,
            [FromQuery] string? grupo = null,
            CancellationToken ct = default)
        {
            var sql = AbastecimientoQueries.TopRotacion;
            if (!string.IsNullOrEmpty(clase)) sql += " AND dc.artl_clase     = :P_CLASE";
            if (!string.IsNullOrEmpty(grupo)) sql += " AND dc.artl_codigrup  = :P_GRUPO";
            sql += " ORDER BY TOTAL_VENDIDO DESC FETCH FIRST :P_TOP ROWS ONLY";

            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add("P_MESES", meses);
                if (!string.IsNullOrEmpty(clase)) cmd.Parameters.Add("P_CLASE", clase);
                if (!string.IsNullOrEmpty(grupo)) cmd.Parameters.Add("P_GRUPO", grupo);
                cmd.Parameters.Add("P_TOP", top);
                var result = new List<TopRotacionDto>();
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new TopRotacionDto
                    {
                        Articulo = reader["ARTICULO"]?.ToString() ?? string.Empty,
                        Descripcion = reader["DESCRIPCION"]?.ToString() ?? string.Empty,
                        Clase = reader["CLASE"]?.ToString() ?? string.Empty,
                        Grupo = reader["GRUPO"]?.ToString() ?? string.Empty,
                        TotalVendido = GetDecimal(reader, "TOTAL_VENDIDO"),
                        IngresoTotal = GetDecimal(reader, "INGRESO_TOTAL"),
                        CostoTotal = GetDecimal(reader, "COSTO_TOTAL_VENDIDO"),
                        MargenTotal = GetDecimal(reader, "MARGEN_TOTAL"),
                        StockActual = GetDecimal(reader, "STOCK_ACTUAL"),
                        UltimaVenta = GetDate(reader, "ULTIMA_VENTA"),
                        PromMensual = GetDecimal(reader, "PROM_MENSUAL")
                    });
                return Ok(new { success = true, meses, totalArticulos = result.Count, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException top-rotacion [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception top-rotacion: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/abastecimiento/inventario-snca-mult-lubr
        // ─────────────────────────────────────────────────────────
        [HttpGet("inventario-snca-mult-lubr")]
        public async Task<IActionResult> GetInventarioSncaMultLubr(CancellationToken ct = default)
        {
            _logger.LogInformation("Iniciando consulta inventario SNCA/MULT/LUBR...");
            var startTime = DateTime.Now;
            try
            {
                await using var conn = new OracleConnection(_connectionString);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(AbastecimientoQueries.InventarioSncaMultLubr, conn) { CommandTimeout = 600 };
                var result = new List<InventarioSncaMultLubrDto>();
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new InventarioSncaMultLubrDto
                    {
                        CodigoArticulo = reader["CODIGO_ARTICULO"]?.ToString() ?? string.Empty,
                        Descripcion = reader["DESCRIPCION"]?.ToString() ?? string.Empty,
                        ClaseId = reader["CLASE_ID"]?.ToString() ?? string.Empty,
                        Clase = reader["CLASE"]?.ToString() ?? string.Empty,
                        Grupo = reader["GRUPO"]?.ToString() ?? string.Empty,
                        LineaCompetencia = reader["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                        UltimaCompra = GetDate(reader, "ULTIMA_COMPRA"),
                        UltimaVenta = GetDate(reader, "ULTIMA_VENTA"),
                        DiasRendimiento = reader["DIAS_RENDIMIENTO"] is DBNull ? null : Convert.ToDecimal(reader["DIAS_RENDIMIENTO"]),
                        Fob = GetDecimal(reader, "FOB"),
                        StockDisponibleTotal = GetDecimal(reader, "STOCK_DISPONIBLE_TOTAL"),
                        CostoPromedio = GetDecimal(reader, "COSTO_PROMEDIO"),
                        ValorInventarioTotal = GetDecimal(reader, "VALOR_INVENTARIO_TOTAL"),
                        PrecioSinIva = GetDecimal(reader, "PRECIO_SIN_IVA"),
                        VendidoUltimoMes = GetDecimal(reader, "VENDIDO_ULTIMO_MES"),
                        UndVendidasTotal = GetDecimal(reader, "UND_VENDIDAS_TOTAL"),
                        CostoTotalVendido = GetDecimal(reader, "COSTO_TOTAL_VENDIDO"),
                        PrecioTotalVendido = GetDecimal(reader, "PRECIO_TOTAL_VENDIDO"),
                        MargenUtilidad = GetDecimal(reader, "MARGEN_UTILIDAD")
                    });
                var dur = DateTime.Now - startTime;
                _logger.LogInformation($"SNCA/MULT/LUBR OK: {result.Count} filas en {dur.TotalSeconds:F2}s");
                return Ok(new { success = true, totalRegistros = result.Count, tiempoSegundos = dur.TotalSeconds, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError($"OracleException SNCA/MULT/LUBR [{ex.Number}]: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception SNCA/MULT/LUBR: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }

        }

        // ═══════════════════════════════════════════════════════
        //  MAPPERS / HELPERS  (Abastecimiento)
        // ═══════════════════════════════════════════════════════
        private static decimal GetDecimal(OracleDataReader r, string col) => r[col] is DBNull ? 0m : Convert.ToDecimal(r[col]);
        private static DateTime? GetDate(OracleDataReader r, string col) => r[col] is DBNull ? null : Convert.ToDateTime(r[col]);

        private static InventarioConsolidadoModel MapearConsolidado(OracleDataReader r) => new()
        {
            CodigoArticulo = r["CODIGO_ARTICULO"]?.ToString() ?? string.Empty,
            Descripcion = r["DESCRIPCION"]?.ToString() ?? string.Empty,
            ClaseId = r["CLASE_ID"]?.ToString() ?? string.Empty,
            Clase = r["CLASE"]?.ToString() ?? string.Empty,
            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
            LineaCompetencia = r["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
            StockTotal = GetDecimal(r, "STOCK_TOTAL_CONSOLIDADO"),
            StockReservado = GetDecimal(r, "STOCK_RESERVADO_TOTAL"),
            StockDisponible = GetDecimal(r, "STOCK_DISPONIBLE_TOTAL"),
            Fob = GetDecimal(r, "FOB"),
            CostoPromedio = GetDecimal(r, "COSTO_PROMEDIO"),
            ValorInventarioTotal = GetDecimal(r, "VALOR_INVENTARIO_TOTAL"),
            PrecioSinIva = GetDecimal(r, "PRECIO_SIN_IVA"),
            DescuentoMaximo = GetDecimal(r, "DESCUENTO_MAXIMO"),
            PrimeraCompra = GetDate(r, "PRIMERA_COMPRA"),
            UltimaCompra = GetDate(r, "ULTIMA_COMPRA"),
            UltimaVenta = GetDate(r, "ULTIMA_VENTA"),
            DiasRendimiento = r["DIAS_RENDIMIENTO"] is DBNull ? null : Convert.ToDecimal(r["DIAS_RENDIMIENTO"]),
            VendidoUltimoMes = GetDecimal(r, "VENDIDO_ULTIMO_MES"),
            UndVendidasTotal = GetDecimal(r, "UND_VENDIDAS_TOTAL"),
            CostoTotalVendido = GetDecimal(r, "COSTO_TOTAL_VENDIDO"),
            PrecioTotalVendido = GetDecimal(r, "PRECIO_TOTAL_VENDIDO"),
            MargenUtilidad = GetDecimal(r, "MARGEN_UTILIDAD"),
            NumTransferencias = Convert.ToInt32(r["NUM_TRANSFERENCIAS"] ?? 0),
            AgenciasUbicaciones = r["AGENCIAS_Y_UBICACIONES"]?.ToString() ?? string.Empty
        };

        private static ArticuloAbastecimientoDto MapearMaestro(OracleDataReader r) => new()
        {
            Articulo = r["ARTICULO"]?.ToString() ?? string.Empty,
            Nombre = r["NOMBRE"]?.ToString() ?? string.Empty,
            ClaseId = r["CLASE_ID"]?.ToString() ?? string.Empty,
            Clase = r["CLASE"]?.ToString() ?? string.Empty,
            GrupoId = r["GRUPO_ID"]?.ToString() ?? string.Empty,
            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
            LineaCompetencia = r["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
            Fob = GetDecimal(r, "FOB"),
            CostoPromedio = GetDecimal(r, "COSTO_PROMEDIO"),
            PrecioSinIva = GetDecimal(r, "PRECIO_SIN_IVA"),
            DescuentoMaximo = GetDecimal(r, "DESCUENTO_MAXIMO"),
            PrimeraCompra = GetDate(r, "PRIMERA_COMPRA"),
            UltimaCompra = GetDate(r, "ULTIMA_COMPRA"),
            UltimaVenta = GetDate(r, "ULTIMA_VENTA")
        };

        private static StockAgenciaAbastDto MapearStockAgencia(OracleDataReader r) => new()
        {
            OficinaId = r["OFICINA_ID"]?.ToString() ?? string.Empty,
            Oficina = r["OFICINA"]?.ToString() ?? string.Empty,
            BodegaId = r["BODEGA_ID"]?.ToString() ?? string.Empty,
            Bodega = r["BODEGA"]?.ToString() ?? string.Empty,
            Ubicacion = r["UBICACION"]?.ToString() ?? string.Empty,
            Stock = GetDecimal(r, "STOCK"),
            StockReservado = GetDecimal(r, "STOCK_RESERVADO"),
            StockDisponible = GetDecimal(r, "STOCK_DISPONIBLE"),
            CostoUni = GetDecimal(r, "COSTO_UNI"),
            ValorTotal = GetDecimal(r, "VALOR_TOTAL")
        };

        private static VentasHistoricasDto MapearVentasHistoricas(OracleDataReader r) => new()
        {
            OficinaId = r["OFICINA_ID"]?.ToString() ?? string.Empty,
            Oficina = r["OFICINA"]?.ToString() ?? string.Empty,
            Cant1Mes = GetDecimal(r, "CANT_1_MES"),
            Cant3Meses = GetDecimal(r, "CANT_3_MESES"),
            Cant6Meses = GetDecimal(r, "CANT_6_MESES"),
            Cant12Meses = GetDecimal(r, "CANT_12_MESES"),
            PromMensual3M = GetDecimal(r, "PROM_MENSUAL_3M"),
            PromMensual6M = GetDecimal(r, "PROM_MENSUAL_6M"),
            PromMensual12M = GetDecimal(r, "PROM_MENSUAL_12M"),
            IngresoTotal = GetDecimal(r, "INGRESO_TOTAL"),
            CostoTotal = GetDecimal(r, "COSTO_TOTAL"),
            MargenTotal = GetDecimal(r, "MARGEN_TOTAL")
        };

        private static MetricasAbastDto MapearMetricas(OracleDataReader r) => new()
        {
            OficinaId = r["OFICINA_ID"]?.ToString() ?? string.Empty,
            Oficina = r["OFICINA"]?.ToString() ?? string.Empty,
            StockMinimoSugerido = GetDecimal(r, "STOCK_MINIMO_SUGERIDO"),
            StockMaximoSugerido = GetDecimal(r, "STOCK_MAXIMO_SUGERIDO"),
            PuntoReorden = GetDecimal(r, "PUNTO_REORDEN"),
            EstadoStock = r["ESTADO_STOCK"]?.ToString() ?? string.Empty,
            MesesInventario = r["MESES_INVENTARIO"] is DBNull ? null : Convert.ToDecimal(r["MESES_INVENTARIO"]),
            CantidadAPedir = GetDecimal(r, "CANTIDAD_A_PEDIR")
        };

        private static SinMovimientoDto MapearSinMovimiento(OracleDataReader r) => new()
        {
            Articulo = r["ARTICULO"]?.ToString() ?? string.Empty,
            Descripcion = r["DESCRIPCION"]?.ToString() ?? string.Empty,
            Clase = r["CLASE"]?.ToString() ?? string.Empty,
            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
            StockTotal = GetDecimal(r, "STOCK_TOTAL"),
            CostoPromedio = GetDecimal(r, "COSTO_PROMEDIO"),
            ValorInventario = GetDecimal(r, "VALOR_INVENTARIO"),
            UltimaVenta = GetDate(r, "ULTIMA_VENTA"),
            UltimaCompra = GetDate(r, "ULTIMA_COMPRA"),
            DiasUltimaVenta = r["DIAS_ULTIMA_VENTA"] is DBNull ? null : Convert.ToInt32(r["DIAS_ULTIMA_VENTA"]),
            Ubicaciones = r["UBICACIONES"]?.ToString() ?? string.Empty
        };
    }

    // ═══════════════════════════════════════════════════════════════
    //  FORECAST CONTROLLER
    // ═══════════════════════════════════════════════════════════════

    [Route("api/[controller]")]
    [ApiController]
    public class ForecastController : ControllerBase
    {
        private readonly ILogger<ForecastController> _logger;
        private readonly string _oracleCs;   // OracleVHCR
        private readonly string _pgCs;       // DefaultConnection (importaciones)

        // FIX: se agrega IConfiguration para leer connection strings del appsettings.json
        public ForecastController(
            ILogger<ForecastController> logger,
            IConfiguration configuration)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _oracleCs = configuration.GetConnectionString("OracleVHCR")
                ?? throw new InvalidOperationException("Falta 'OracleVHCR' en ConnectionStrings");
            _pgCs = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta 'DefaultConnection' en ConnectionStrings");
        }

        // ─────────────────────────────────────────────────────────
        //  HELPERS ORACLE
        //  FIX: se eliminaron AbrirOracleAsync/CerrarOracleAsync.
        //  Todos los métodos usan "await using var conn = new OracleConnection(_oracleCs)"
        // ─────────────────────────────────────────────────────────

        private static decimal GetDec(OracleDataReader r, string col) => r[col] is DBNull ? 0m : Convert.ToDecimal(r[col]);
        private static DateTime? GetDt(OracleDataReader r, string col) => r[col] is DBNull ? null : Convert.ToDateTime(r[col]);

        // ─────────────────────────────────────────────────────────
        //  GET /api/forecast/ventas-mensuales
        //
        //  Ventas agrupadas por artículo/año/mes desde 2023.
        //  Alimenta CANT_M1…CANT_M12 de METO WINTEL.
        //
        //  Query params: anioDesde, clase, grupo, articulo
        // ─────────────────────────────────────────────────────────
        [HttpGet("ventas-mensuales")]
        public async Task<IActionResult> GetVentasMensuales([FromQuery] FiltrosVentasMensualesModel filtros,
            CancellationToken ct = default)
        {
            _logger.LogInformation("Forecast → ventas-mensuales iniciado");
            var sw = System.Diagnostics.Stopwatch.StartNew();

            var sql = ForecastQueries.VentasMensualesBase;
            if (filtros.AnioDesde != 2023)
                sql = sql.Replace("TO_DATE('01/01/2023','DD/MM/YYYY')",
                                  $"TO_DATE('01/01/{filtros.AnioDesde}','DD/MM/YYYY')");
            if (!string.IsNullOrEmpty(filtros.Clase)) sql += " AND ar.grar_clase    = :P_CLASE";
            if (!string.IsNullOrEmpty(filtros.Grupo)) sql += " AND ar.grar_codigrup = :P_GRUPO";
            if (!string.IsNullOrEmpty(filtros.Articulo)) sql += " AND dm.artl_articulo = :P_ARTICULO";
            sql += @"
GROUP BY
    dm.artl_articulo, ar.nombre, ar.grar_clase, cla.descripc,
    ar.grar_codigrup, gr.descripc, lc.descrip, ar.valorfob,
    EXTRACT(YEAR  FROM vn.fecha),
    EXTRACT(MONTH FROM vn.fecha)
ORDER BY dm.artl_articulo, EXTRACT(YEAR FROM vn.fecha), EXTRACT(MONTH FROM vn.fecha)";

            var result = new List<VentaMensualModel>();
            try
            {
                await using var conn = new OracleConnection(_oracleCs);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 600 };
                if (!string.IsNullOrEmpty(filtros.Clase)) cmd.Parameters.Add("P_CLASE", filtros.Clase);
                if (!string.IsNullOrEmpty(filtros.Grupo)) cmd.Parameters.Add("P_GRUPO", filtros.Grupo);
                if (!string.IsNullOrEmpty(filtros.Articulo)) cmd.Parameters.Add("P_ARTICULO", filtros.Articulo);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new VentaMensualModel
                    {
                        CodEmpresa = reader["COD_EMPRESA"]?.ToString() ?? string.Empty,
                        Descripcion = reader["DESCRIPCION"]?.ToString() ?? string.Empty,
                        ClaseId = reader["CLASE_ID"]?.ToString() ?? string.Empty,
                        Clase = reader["CLASE"]?.ToString() ?? string.Empty,
                        GrupoId = reader["GRUPO_ID"]?.ToString() ?? string.Empty,
                        Grupo = reader["GRUPO"]?.ToString() ?? string.Empty,
                        LineaCompetencia = reader["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                        Fob = GetDec(reader, "FOB"),
                        Anio = Convert.ToInt32(reader["ANIO"]),
                        Mes = Convert.ToInt32(reader["MES"]),
                        CantVendida = GetDec(reader, "CANT_VENDIDA"),
                    });
                sw.Stop();
                _logger.LogInformation("Forecast ventas-mensuales OK: {Count} filas en {Seg:F2}s", result.Count, sw.Elapsed.TotalSeconds);
                return Ok(new { success = true, totalRegistros = result.Count, tiempoSegundos = sw.Elapsed.TotalSeconds, filtros, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError("OracleException ventas-mensuales [{Code}]: {Msg}", ex.Number, ex.Message);
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception ventas-mensuales: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/forecast/inventario
        //
        //  Stock + QTY_UC + FECHA_UC para poblar CERTEZA.
        //  Query params: clase, grupo, articulo
        // ─────────────────────────────────────────────────────────
        [HttpGet("inventario")]
        public async Task<IActionResult> GetInventario(
            [FromQuery] string? clase = null,
            [FromQuery] string? grupo = null,
            [FromQuery] string? articulo = null,
            CancellationToken ct = default)
        {
            _logger.LogInformation("Forecast → inventario iniciado");
            var sw = System.Diagnostics.Stopwatch.StartNew();

            var sql = ForecastQueries.InventarioBase;
            if (!string.IsNullOrEmpty(clase)) sql += " AND ar.grar_clase    = :P_CLASE";
            if (!string.IsNullOrEmpty(grupo)) sql += " AND ar.grar_codigrup = :P_GRUPO";
            if (!string.IsNullOrEmpty(articulo)) sql += " AND ar.articulo      = :P_ARTICULO";
            sql += " ORDER BY ar.articulo";

            var result = new List<InventarioForecastModel>();
            try
            {
                await using var conn = new OracleConnection(_oracleCs);
                await conn.OpenAsync(ct);
                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 600 };
                if (!string.IsNullOrEmpty(clase)) cmd.Parameters.Add("P_CLASE", clase);
                if (!string.IsNullOrEmpty(grupo)) cmd.Parameters.Add("P_GRUPO", grupo);
                if (!string.IsNullOrEmpty(articulo)) cmd.Parameters.Add("P_ARTICULO", articulo);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new InventarioForecastModel
                    {
                        CodEmpresa = reader["COD_EMPRESA"]?.ToString() ?? string.Empty,
                        Descripcion = reader["DESCRIPCION"]?.ToString() ?? string.Empty,
                        ClaseId = reader["CLASE_ID"]?.ToString() ?? string.Empty,
                        Clase = reader["CLASE"]?.ToString() ?? string.Empty,
                        GrupoId = reader["GRUPO_ID"]?.ToString() ?? string.Empty,
                        Grupo = reader["GRUPO"]?.ToString() ?? string.Empty,
                        LineaCompetencia = reader["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                        Fob = GetDec(reader, "FOB"),
                        CostoPromedio = GetDec(reader, "COSTO_PROMEDIO"),
                        StockTotal = GetDec(reader, "STOCK_TOTAL"),
                        StockReservado = GetDec(reader, "STOCK_RESERVADO"),
                        StockDisponible = GetDec(reader, "STOCK_DISPONIBLE"),
                        ValorInventario = GetDec(reader, "VALOR_INVENTARIO"),
                        PrecioSinIva = GetDec(reader, "PRECIO_SIN_IVA"),
                        DescuentoMax = GetDec(reader, "DESCUENTO_MAX"),
                        FechaUc = GetDt(reader, "FECHA_UC"),
                        QtyUc = GetDec(reader, "QTY_UC"),
                        UltimaVenta = GetDt(reader, "ULTIMA_VENTA"),
                        VendidoUltMes = GetDec(reader, "VENDIDO_ULT_MES"),
                    });
                sw.Stop();
                _logger.LogInformation("Forecast inventario OK: {Count} filas en {Seg:F2}s", result.Count, sw.Elapsed.TotalSeconds);
                return Ok(new { success = true, totalRegistros = result.Count, tiempoSegundos = sw.Elapsed.TotalSeconds, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError("OracleException inventario [{Code}]: {Msg}", ex.Number, ex.Message);
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception inventario: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/forecast/ordenes-compra
        //
        //  Órdenes pendientes desde Postgres.
        //  Query param opcional: codigo (filtra por artículo)
        // ─────────────────────────────────────────────────────────
        [HttpGet("ordenes-compra")]
        public async Task<IActionResult> GetOrdenesCompra([FromQuery] string? codigo = null,
            CancellationToken ct = default)
        {
            _logger.LogInformation("Forecast → ordenes-compra iniciado");
            var sql = ForecastQueries.OrdenesCompraPendientes;
            if (!string.IsNullOrEmpty(codigo)) sql += " AND da.codigo = @p_codigo";
            sql += " ORDER BY dias_transcurridos DESC, oc.invoicen, da.codigo";

            var result = new List<OrdenCompraForecastModel>();
            try
            {
                await using var conn = new NpgsqlConnection(_pgCs);
                await conn.OpenAsync(ct);
                await using var cmd = new NpgsqlCommand(sql, conn);
                if (!string.IsNullOrEmpty(codigo)) cmd.Parameters.AddWithValue("p_codigo", codigo);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearOrdenCompra(reader));
                return Ok(new { success = true, totalRegistros = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception ordenes-compra: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        //  GET /api/forecast/articulo/{codigo}
        //
        //  Todo lo necesario para una ficha CERTEZA en una sola llamada:
        //    inventario + ventas 2023-hoy + ventasPorAnio (para WINTEL)
        //    + órdenes pendientes Postgres
        // ─────────────────────────────────────────────────────────
        [HttpGet("articulo/{codigo}")]
        public async Task<IActionResult> GetArticuloForecast([FromRoute] string codigo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return BadRequest(new { success = false, message = "El parámetro 'codigo' es requerido." });

            _logger.LogInformation("Forecast → articulo/{Codigo}", codigo);
            var sw = System.Diagnostics.Stopwatch.StartNew();

            OracleConnection? oraConn = null;
            NpgsqlConnection? pgConn = null;
            try
            {
                // ── 1. VENTAS MENSUALES (Oracle) ──────────────────
                var ventasSql = ForecastQueries.VentasMensualesBase
                    + " AND dm.artl_articulo = :P_ARTICULO"
                    + @"
GROUP BY
    dm.artl_articulo, ar.nombre, ar.grar_clase, cla.descripc,
    ar.grar_codigrup, gr.descripc, lc.descrip, ar.valorfob,
    EXTRACT(YEAR  FROM vn.fecha),
    EXTRACT(MONTH FROM vn.fecha)
ORDER BY EXTRACT(YEAR FROM vn.fecha), EXTRACT(MONTH FROM vn.fecha)";

                var ventas = new List<VentaMensualModel>();
                // FIX: await using garantiza Dispose() automático
                oraConn = new OracleConnection(_oracleCs);
                await oraConn.OpenAsync(ct);
                await using (var cmd = new OracleCommand(ventasSql, oraConn) { CommandTimeout = 120 })
                {
                    cmd.Parameters.Add("P_ARTICULO", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    while (await r.ReadAsync(ct))
                        ventas.Add(new VentaMensualModel
                        {
                            CodEmpresa = r["COD_EMPRESA"]?.ToString() ?? string.Empty,
                            Descripcion = r["DESCRIPCION"]?.ToString() ?? string.Empty,
                            ClaseId = r["CLASE_ID"]?.ToString() ?? string.Empty,
                            Clase = r["CLASE"]?.ToString() ?? string.Empty,
                            GrupoId = r["GRUPO_ID"]?.ToString() ?? string.Empty,
                            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
                            LineaCompetencia = r["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                            Fob = GetDec(r, "FOB"),
                            Anio = Convert.ToInt32(r["ANIO"]),
                            Mes = Convert.ToInt32(r["MES"]),
                            CantVendida = GetDec(r, "CANT_VENDIDA"),
                        });
                }

                // ── 2. INVENTARIO + QTY_UC (Oracle) ──────────────
                InventarioForecastModel? inventario = null;
                var invSql = ForecastQueries.InventarioBase + " AND ar.articulo = :P_ARTICULO ORDER BY ar.articulo";
                await using (var cmd = new OracleCommand(invSql, oraConn) { CommandTimeout = 120 })
                {
                    cmd.Parameters.Add("P_ARTICULO", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    if (await r.ReadAsync(ct))
                        inventario = new InventarioForecastModel
                        {
                            CodEmpresa = r["COD_EMPRESA"]?.ToString() ?? string.Empty,
                            Descripcion = r["DESCRIPCION"]?.ToString() ?? string.Empty,
                            ClaseId = r["CLASE_ID"]?.ToString() ?? string.Empty,
                            Clase = r["CLASE"]?.ToString() ?? string.Empty,
                            GrupoId = r["GRUPO_ID"]?.ToString() ?? string.Empty,
                            Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
                            LineaCompetencia = r["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                            Fob = GetDec(r, "FOB"),
                            CostoPromedio = GetDec(r, "COSTO_PROMEDIO"),
                            StockTotal = GetDec(r, "STOCK_TOTAL"),
                            StockReservado = GetDec(r, "STOCK_RESERVADO"),
                            StockDisponible = GetDec(r, "STOCK_DISPONIBLE"),
                            ValorInventario = GetDec(r, "VALOR_INVENTARIO"),
                            PrecioSinIva = GetDec(r, "PRECIO_SIN_IVA"),
                            DescuentoMax = GetDec(r, "DESCUENTO_MAX"),
                            FechaUc = GetDt(r, "FECHA_UC"),
                            QtyUc = GetDec(r, "QTY_UC"),
                            UltimaVenta = GetDt(r, "ULTIMA_VENTA"),
                            VendidoUltMes = GetDec(r, "VENDIDO_ULT_MES"),
                        };
                }

                // ── 3. ÓRDENES PENDIENTES (Postgres) ─────────────
                var ordenesSql = ForecastQueries.OrdenesCompraPendientes
                    + " AND da.codigo = @p_codigo ORDER BY dias_transcurridos DESC, oc.invoicen";
                var ordenes = new List<OrdenCompraForecastModel>();
                pgConn = new NpgsqlConnection(_pgCs);
                await pgConn.OpenAsync(ct);
                await using (var cmd = new NpgsqlCommand(ordenesSql, pgConn))
                {
                    cmd.Parameters.AddWithValue("p_codigo", codigo);
                    await using var r = await cmd.ExecuteReaderAsync(ct);
                    while (await r.ReadAsync(ct)) ordenes.Add(MapearOrdenCompra(r));
                }

                sw.Stop();

                // ── 4. ventasPorAnio — formato listo para METO WINTEL ──
                var ventasPorAnio = ventas
                    .GroupBy(v => v.Anio)
                    .OrderBy(g => g.Key)
                    .Select(g => new
                    {
                        anio = g.Key,
                        meses = Enumerable.Range(1, 12).Select(m => new
                        {
                            mes = m,
                            cantVendida = g.FirstOrDefault(v => v.Mes == m)?.CantVendida ?? 0m
                        }).ToList(),
                        totalAnio = g.Sum(v => v.CantVendida)
                    }).ToList();

                return Ok(new
                {
                    success = true,
                    tiempoSegundos = sw.Elapsed.TotalSeconds,
                    inventario,
                    ventasPorAnio,                // ← directo a METO WINTEL
                    ventasDetalle = ventas,
                    ordenesPendientes = ordenes,
                    totalPendiente = ordenes.Sum(o => o.CantidadPendiente == null ? 0m : Convert.ToDecimal(o.CantidadPendiente)),
                    totalTransito = ordenes.Sum(o => o.CantidadTransito == null ? 0m : Convert.ToDecimal(o.CantidadTransito))
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError("OracleException articulo [{Code}]: {Msg}", ex.Number, ex.Message);
                return StatusCode(500, new { success = false, message = "Error Oracle.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception articulo: {Msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
            }
            // FIX: oraConn y pgConn se liberan automáticamente
        }

        // ─────────────────────────────────────────────────────────
        //  MAPPER compartido para órdenes Postgres
        // ─────────────────────────────────────────────────────────
        private static OrdenCompraForecastModel MapearOrdenCompra(Npgsql.NpgsqlDataReader r) => new()
        {
            OrdenCompra = r["orden_compra"] == DBNull.Value ? string.Empty : r["orden_compra"]!.ToString()!,
            FechaOrden = r["fecha_orden"] == DBNull.Value ? string.Empty : Convert.ToDateTime(r["fecha_orden"]).ToString("yyyy-MM-dd"),
            DiasTranscurridos = r["dias_transcurridos"] == DBNull.Value ? null : r["dias_transcurridos"],
            Proveedor = r["proveedor"] == DBNull.Value ? string.Empty : r["proveedor"]!.ToString()!,
            Cotizacion = r["cotizacion"] == DBNull.Value ? string.Empty : r["cotizacion"]!.ToString()!,
            Codigo = r["codigo"] == DBNull.Value ? string.Empty : r["codigo"]!.ToString()!,
            Descripcion = r["descripcion"] == DBNull.Value ? string.Empty : r["descripcion"]!.ToString()!,
            CantidadSolicitada = r["cantidad_solicitada"] == DBNull.Value ? null : r["cantidad_solicitada"],
            CantidadEnviada = r["cantidad_enviada"] == DBNull.Value ? null : r["cantidad_enviada"],
            CantidadPendiente = r["cantidad_pendiente"] == DBNull.Value ? null : r["cantidad_pendiente"],
            CantidadTransito = r["cantidad_transito"] == DBNull.Value ? null : r["cantidad_transito"],
            InvoiceBls = r["invoice_bls"] == DBNull.Value ? string.Empty : r["invoice_bls"]!.ToString()!,
            InvoiceBlPorArribar = r["invoicebl_por_arribar"] == DBNull.Value ? string.Empty : r["invoicebl_por_arribar"]!.ToString()!,
            BlsEnTransito = r["bls_en_transito"] == DBNull.Value ? string.Empty : r["bls_en_transito"]!.ToString()!,
            BlsArribados = r["bls_arribados"] == DBNull.Value ? string.Empty : r["bls_arribados"]!.ToString()!,
        };
    }

    // ═══════════════════════════════════════════════════════════════
    //  DTOs  (Abastecimiento)
    // ═══════════════════════════════════════════════════════════════

    public class ArticuloAbastecimientoDto
    {
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Fob { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraCompra { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public DateTime? UltimaVenta { get; set; }
    }

    public class StockAgenciaAbastDto
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal CostoUni { get; set; }
        public decimal ValorTotal { get; set; }
    }

    public class VentasHistoricasDto
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public decimal Cant1Mes { get; set; }
        public decimal Cant3Meses { get; set; }
        public decimal Cant6Meses { get; set; }
        public decimal Cant12Meses { get; set; }
        public decimal PromMensual3M { get; set; }
        public decimal PromMensual6M { get; set; }
        public decimal PromMensual12M { get; set; }
        public decimal IngresoTotal { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal MargenTotal { get; set; }
    }

    public class MetricasAbastDto
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public decimal StockMinimoSugerido { get; set; }
        public decimal StockMaximoSugerido { get; set; }
        public decimal PuntoReorden { get; set; }
        public string EstadoStock { get; set; } = string.Empty;
        public decimal? MesesInventario { get; set; }
        public decimal CantidadAPedir { get; set; }
    }

    public class SinMovimientoDto
    {
        public string Articulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public decimal StockTotal { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal ValorInventario { get; set; }
        public DateTime? UltimaVenta { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public int? DiasUltimaVenta { get; set; }
        public string Ubicaciones { get; set; } = string.Empty;
    }

    public class QuiebreStockDto
    {
        public string Articulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public DateTime? UltimaVenta { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public decimal VendidoEnPeriodo { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal VentaPotencialPerdida { get; set; }
    }

    public class TopRotacionDto
    {
        public string Articulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public decimal TotalVendido { get; set; }
        public decimal IngresoTotal { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal MargenTotal { get; set; }
        public decimal StockActual { get; set; }
        public DateTime? UltimaVenta { get; set; }
        public decimal PromMensual { get; set; }
    }

    public class InventarioSncaMultLubrDto
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public DateTime? UltimaCompra { get; set; }
        public DateTime? UltimaVenta { get; set; }
        public decimal? DiasRendimiento { get; set; }
        public decimal Fob { get; set; }
        public decimal StockDisponibleTotal { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal ValorInventarioTotal { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal VendidoUltimoMes { get; set; }
        public decimal UndVendidasTotal { get; set; }
        public decimal CostoTotalVendido { get; set; }
        public decimal PrecioTotalVendido { get; set; }
        public decimal MargenUtilidad { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════
    //  QUERIES  —  Abastecimiento
    // ═══════════════════════════════════════════════════════════════

    public static class AbastecimientoQueries
    {
        public const string ConsolidadoBase = @"
WITH movimientos_resumen AS (
  SELECT dc.artl_articulo, dc.entrsali, dc.cantidad, dc.costunit, dc.precunit,
         dc.vnta_numero, dc.vnta_serie, dc.vnta_tipocomp, dc.vnta_compania, dc.vnta_oficina,
         dc.cmpr_numero, dc.cmpr_compania, dc.cmpr_ceduruc, dc.cmpr_serie, dc.cmpr_alcance,
         dc.ensa_tipodocu, dc.ensa_numero, dc.ensa_compania, dc.ensa_oficina
  FROM alm_detamovi dc
  WHERE dc.artl_clase IS NOT NULL AND SUBSTR(dc.artl_clase,1,2) NOT IN ('IV','S0','S9')
),
compras_data AS (
  SELECT dc.artl_articulo, MIN(c.fechemis) AS primera_compra, MAX(c.fechemis) AS ultima_compra
  FROM movimientos_resumen dc
  JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                     AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
ventas_data AS (
  SELECT dc.artl_articulo,
         MAX(v.fecha)                                                            AS ultima_venta,
         SUM(dc.cantidad)                                                        AS und_vendidas_total,
         SUM(dc.cantidad * dc.costunit)                                          AS costo_total_vendido,
         SUM(dc.cantidad * dc.precunit)                                          AS precio_total_vendido,
         SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-1)
                   AND v.fecha <  TRUNC(SYSDATE)+1 THEN dc.cantidad ELSE 0 END) AS vendido_ult_mes
  FROM movimientos_resumen dc
  JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                    AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
    AND v.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
transferencias_data AS (
  SELECT dc.artl_articulo, COUNT(*) AS total_transf
  FROM movimientos_resumen dc
  JOIN alm_entrasali es ON (es.ofcn_compania=dc.ensa_compania AND es.ofcn_oficina=dc.ensa_oficina
                        AND es.tpdc_tipodocu=dc.ensa_tipodocu AND es.numero=dc.ensa_numero)
  WHERE dc.entrsali='S' AND dc.ensa_tipodocu='TE' AND es.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
promedio_costo AS (
  SELECT artl_articulo,
         ROUND(NVL(CASE WHEN SUM(existencia)=0 THEN 0 ELSE SUM(existencia*costo)/SUM(existencia) END,0),2) AS costo_promedio
  FROM alm_ubicacion WHERE SUBSTR(artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY artl_articulo
),
stock_consolidado AS (
  SELECT artl_compania, artl_clase, artl_codigrup, artl_articulo,
         SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) AS stock_total,
         SUM(pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode)) AS reservado_total
  FROM alm_ubicacion WHERE SUBSTR(artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY artl_compania, artl_clase, artl_codigrup, artl_articulo
),
ubicaciones_concatenadas AS (
  SELECT ub.artl_articulo,
         LISTAGG(ofi.nombcort||'/'||bo.descripc||' ('||ub.codiperc||')',', ')
           WITHIN GROUP (ORDER BY ub.secc_oficina,ub.secc_codibode) AS ubicaciones_y_stock
  FROM alm_ubicacion ub
  LEFT JOIN gen_oficina ofi ON ofi.oficina = ub.secc_oficina
  LEFT JOIN alm_bodegas bo  ON bo.codibode  = ub.secc_codibode
  WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY ub.artl_articulo
)
SELECT
  ar.articulo AS CODIGO_ARTICULO, ar.nombre AS DESCRIPCION,
  ar.grar_clase AS CLASE_ID, cl.descripc AS CLASE, gr.descripc AS GRUPO, lc.descrip AS LINEA_COMPETENCIA,
  sc.stock_total AS STOCK_TOTAL_CONSOLIDADO, sc.reservado_total AS STOCK_RESERVADO_TOTAL,
  (sc.stock_total - sc.reservado_total) AS STOCK_DISPONIBLE_TOTAL,
  ar.valorfob AS FOB, pc.costo_promedio AS COSTO_PROMEDIO,
  (sc.stock_total * pc.costo_promedio) AS VALOR_INVENTARIO_TOTAL,
  pr.precvent AS PRECIO_SIN_IVA, pr.porcdesc AS DESCUENTO_MAXIMO,
  cd.primera_compra AS PRIMERA_COMPRA, cd.ultima_compra AS ULTIMA_COMPRA,
  vd.ultima_venta AS ULTIMA_VENTA,
  CASE WHEN cd.ultima_compra IS NOT NULL AND vd.ultima_venta IS NOT NULL
       THEN ROUND(vd.ultima_venta - cd.ultima_compra,6) ELSE NULL END AS DIAS_RENDIMIENTO,
  NVL(vd.vendido_ult_mes,0) AS VENDIDO_ULTIMO_MES,
  NVL(vd.und_vendidas_total,0) AS UND_VENDIDAS_TOTAL,
  NVL(vd.costo_total_vendido,0) AS COSTO_TOTAL_VENDIDO,
  NVL(vd.precio_total_vendido,0) AS PRECIO_TOTAL_VENDIDO,
  NVL(vd.precio_total_vendido,0) - NVL(vd.costo_total_vendido,0) AS MARGEN_UTILIDAD,
  NVL(td.total_transf,0) AS NUM_TRANSFERENCIAS,
  uc.ubicaciones_y_stock AS AGENCIAS_Y_UBICACIONES
FROM alm_articulos ar
LEFT JOIN alm_clasinve        cl  ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti        gr  ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
LEFT JOIN alm_linecomp        lc  ON lc.codigo = ar.licp_codigo
LEFT JOIN promedio_costo      pc  ON pc.artl_articulo = ar.articulo
LEFT JOIN ven_precdesc        pr  ON pr.artl_articulo = ar.articulo AND pr.artl_clase = ar.grar_clase
                                 AND pr.artl_codigrup = ar.grar_codigrup AND pr.artl_compania = ar.grar_compania
                                 AND pr.lspr_lspr_id = 1
LEFT JOIN stock_consolidado   sc  ON sc.artl_articulo = ar.articulo AND sc.artl_clase = ar.grar_clase
                                 AND sc.artl_codigrup = ar.grar_codigrup AND sc.artl_compania = ar.grar_compania
LEFT JOIN compras_data        cd  ON cd.artl_articulo = ar.articulo
LEFT JOIN ventas_data         vd  ON vd.artl_articulo = ar.articulo
LEFT JOIN transferencias_data td  ON td.artl_articulo = ar.articulo
LEFT JOIN ubicaciones_concatenadas uc ON uc.artl_articulo = ar.articulo
WHERE SUBSTR(ar.grar_clase,1,2) NOT IN ('IV','S0','S9')";

        public const string MaestroArticulo = @"
SELECT ar.articulo ARTICULO, ar.nombre NOMBRE, ar.grar_clase CLASE_ID, cl.descripc CLASE,
       ar.grar_codigrup GRUPO_ID, gr.descripc GRUPO, lc.descrip LINEA_COMPETENCIA,
       NVL(ar.valorfob,0) FOB,
       ROUND(NVL(CASE WHEN SUM(ub.existencia)=0 THEN 0
                      ELSE SUM(ub.existencia*ub.costo)/SUM(ub.existencia) END,0),2) COSTO_PROMEDIO,
       NVL(pr.precvent,0) PRECIO_SIN_IVA, NVL(pr.porcdesc,0) DESCUENTO_MAXIMO,
       MIN(c.fechemis) PRIMERA_COMPRA, MAX(c.fechemis) ULTIMA_COMPRA, MAX(v.fecha) ULTIMA_VENTA
FROM alm_articulos ar
LEFT JOIN alm_clasinve cl ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti gr ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
LEFT JOIN alm_linecomp lc ON lc.codigo = ar.licp_codigo
LEFT JOIN alm_ubicacion ub ON ub.artl_articulo = ar.articulo
LEFT JOIN ven_precdesc  pr ON pr.artl_articulo = ar.articulo AND pr.artl_clase = ar.grar_clase
                          AND pr.artl_codigrup = ar.grar_codigrup AND pr.artl_compania = ar.grar_compania
                          AND pr.lspr_lspr_id = 1
LEFT JOIN alm_detamovi dc ON dc.artl_articulo = ar.articulo AND dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL
LEFT JOIN com_compras   c  ON c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                          AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance
                          AND c.egen_estado NOT IN ('AN')
LEFT JOIN alm_detamovi dv ON dv.artl_articulo = ar.articulo AND dv.entrsali='S' AND dv.vnta_numero IS NOT NULL
LEFT JOIN ven_ventas    v  ON v.ofcn_compania=dv.vnta_compania AND v.ofcn_oficina=dv.vnta_oficina
                          AND v.serie=dv.vnta_serie AND v.numero=dv.vnta_numero AND v.tpcm_tipocomp=dv.vnta_tipocomp
                          AND v.egen_estado NOT IN ('AN')
WHERE ar.articulo = :P_ARTICULO
GROUP BY ar.articulo,ar.nombre,ar.grar_clase,cl.descripc,ar.grar_codigrup,gr.descripc,
         lc.descrip,ar.valorfob,pr.precvent,pr.porcdesc";

        public const string StockPorAgencia = @"
SELECT ub.secc_oficina OFICINA_ID, ofi.nombcort OFICINA,
       ub.secc_codibode BODEGA_ID, bo.descripc BODEGA, ub.codiperc UBICACION,
       NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0) STOCK,
       NVL(pkgventas.f_articulo_reservado(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,ub.secc_oficina,ub.secc_codibode),0) STOCK_RESERVADO,
       (NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0)
      - NVL(pkgventas.f_articulo_reservado(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,ub.secc_oficina,ub.secc_codibode),0)) STOCK_DISPONIBLE,
       ub.costo COSTO_UNI,
       (NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0) * ub.costo) VALOR_TOTAL
FROM alm_ubicacion ub
LEFT JOIN gen_oficina ofi ON ofi.oficina = ub.secc_oficina
LEFT JOIN alm_bodegas bo  ON bo.codibode  = ub.secc_codibode
WHERE ub.artl_articulo = :P_ARTICULO
ORDER BY ofi.nombcort, bo.descripc";

        public const string VentasHistoricas = @"
SELECT dc.vnta_oficina OFICINA_ID, ofi.nombcort OFICINA,
  NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-1)  THEN dc.cantidad ELSE 0 END),0) CANT_1_MES,
  NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-3)  THEN dc.cantidad ELSE 0 END),0) CANT_3_MESES,
  NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-6)  THEN dc.cantidad ELSE 0 END),0) CANT_6_MESES,
  NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-12) THEN dc.cantidad ELSE 0 END),0) CANT_12_MESES,
  ROUND(NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-3)  THEN dc.cantidad ELSE 0 END),0)/3, 2) PROM_MENSUAL_3M,
  ROUND(NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-6)  THEN dc.cantidad ELSE 0 END),0)/6, 2) PROM_MENSUAL_6M,
  ROUND(NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-12) THEN dc.cantidad ELSE 0 END),0)/12,2) PROM_MENSUAL_12M,
  NVL(SUM(dc.cantidad * dc.precunit),0) INGRESO_TOTAL,
  NVL(SUM(dc.cantidad * dc.costunit),0) COSTO_TOTAL,
  NVL(SUM(dc.cantidad * dc.precunit),0) - NVL(SUM(dc.cantidad * dc.costunit),0) MARGEN_TOTAL
FROM alm_detamovi dc
LEFT JOIN ven_ventas  v   ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                          AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
LEFT JOIN gen_oficina ofi ON ofi.oficina = dc.vnta_oficina
WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
  AND v.egen_estado NOT IN ('AN') AND dc.artl_articulo = :P_ARTICULO
  AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-12)
GROUP BY dc.vnta_oficina, ofi.nombcort ORDER BY ofi.nombcort";

        public const string MetricasAbastecimiento = @"
WITH stock_actual AS (
  SELECT secc_oficina OFICINA_ID,
         NVL(SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)),0)
         - NVL(SUM(pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode)),0) stock_disp
  FROM alm_ubicacion WHERE artl_articulo = :P_ARTICULO GROUP BY secc_oficina
),
ventas_prom AS (
  SELECT dc.vnta_oficina OFICINA_ID,
         ROUND(NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-3) THEN dc.cantidad ELSE 0 END),0)/3,2) p3m,
         ROUND(NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-6) THEN dc.cantidad ELSE 0 END),0)/6,2) p6m
  FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                         AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND dc.artl_articulo = :P_ARTICULO AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-6)
  GROUP BY dc.vnta_oficina
)
SELECT s.OFICINA_ID, ofi.nombcort OFICINA,
  CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*0.5) STOCK_MINIMO_SUGERIDO,
  CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*3)   STOCK_MAXIMO_SUGERIDO,
  CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*1)   PUNTO_REORDEN,
  CASE WHEN s.stock_disp <= CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*0.5) THEN 'CRÍTICO'
       WHEN s.stock_disp <= CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*1)   THEN 'REORDEN'
       WHEN s.stock_disp >= CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*3)   THEN 'SOBRESTOCK'
       ELSE 'NORMAL' END ESTADO_STOCK,
  CASE WHEN GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))>0
       THEN ROUND(s.stock_disp/GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0)),1) ELSE NULL END MESES_INVENTARIO,
  GREATEST(0, CEIL(GREATEST(NVL(vp.p3m,0),NVL(vp.p6m,0))*3) - s.stock_disp) CANTIDAD_A_PEDIR
FROM stock_actual s
LEFT JOIN ventas_prom   vp  ON vp.OFICINA_ID = s.OFICINA_ID
LEFT JOIN gen_oficina   ofi ON ofi.oficina   = s.OFICINA_ID
ORDER BY ofi.nombcort";

        public const string SinMovimiento = @"
WITH stock_cons AS (
  SELECT artl_articulo,
         SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) stock_total,
         ROUND(NVL(CASE WHEN SUM(existencia)=0 THEN 0 ELSE SUM(existencia*costo)/SUM(existencia) END,0),2) costo_prom
  FROM alm_ubicacion WHERE SUBSTR(artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY artl_articulo
  HAVING SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) > 0
),
ultima_venta AS (
  SELECT dc.artl_articulo, MAX(v.fecha) ultima_v
  FROM alm_detamovi dc
  JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                    AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
ultima_compra AS (
  SELECT dc.artl_articulo, MAX(c.fechemis) ultima_c
  FROM alm_detamovi dc
  JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                     AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
ubicaciones AS (
  SELECT ub.artl_articulo, LISTAGG(ofi.nombcort,', ') WITHIN GROUP (ORDER BY ub.secc_oficina) AS ubicaciones
  FROM alm_ubicacion ub JOIN gen_oficina ofi ON ofi.oficina = ub.secc_oficina
  WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY ub.artl_articulo
)
SELECT ar.articulo ARTICULO, ar.nombre DESCRIPCION, cl.descripc CLASE, gr.descripc GRUPO,
       sc.stock_total STOCK_TOTAL, sc.costo_prom COSTO_PROMEDIO,
       (sc.stock_total * sc.costo_prom) VALOR_INVENTARIO,
       uv.ultima_v ULTIMA_VENTA, uc2.ultima_c ULTIMA_COMPRA,
       TRUNC(SYSDATE - uv.ultima_v) DIAS_ULTIMA_VENTA, ub2.ubicaciones UBICACIONES
FROM alm_articulos ar
JOIN  stock_cons  sc  ON sc.artl_articulo  = ar.articulo
LEFT JOIN ultima_venta  uv  ON uv.artl_articulo  = ar.articulo
LEFT JOIN ultima_compra uc2 ON uc2.artl_articulo = ar.articulo
LEFT JOIN ubicaciones   ub2 ON ub2.artl_articulo = ar.articulo
LEFT JOIN alm_clasinve  cl  ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti  gr  ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
WHERE SUBSTR(ar.grar_clase,1,2) NOT IN ('IV','S0','S9')
  AND (uv.ultima_v IS NULL OR uv.ultima_v < ADD_MONTHS(TRUNC(SYSDATE),-:P_MESES))
ORDER BY VALOR_INVENTARIO DESC FETCH FIRST :P_LIMITE ROWS ONLY";

        public const string QuiebreStock = @"
WITH ventas_recientes AS (
  SELECT dc.artl_articulo, MAX(v.fecha) ultima_venta,
         SUM(dc.cantidad) vendido_periodo, SUM(dc.cantidad*dc.precunit) ingreso_periodo
  FROM alm_detamovi dc
  JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                    AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-:P_MESES)
  GROUP BY dc.artl_articulo
),
stock_cero AS (
  SELECT artl_articulo FROM alm_ubicacion
  WHERE SUBSTR(artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY artl_articulo
  HAVING SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) = 0
),
ultima_compra AS (
  SELECT dc.artl_articulo, MAX(c.fechemis) ultima_c
  FROM alm_detamovi dc
  JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                     AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND c.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
)
SELECT ar.articulo ARTICULO, ar.nombre DESCRIPCION, cl.descripc CLASE, gr.descripc GRUPO,
       vr.ultima_venta ULTIMA_VENTA, uc.ultima_c ULTIMA_COMPRA,
       NVL(vr.vendido_periodo,0) VENDIDO_EN_PERIODO, NVL(pr.precvent,0) PRECIO_SIN_IVA,
       ROUND(NVL(vr.vendido_periodo,0)*NVL(pr.precvent,0),2) VENTA_POTENCIAL_PERDIDA
FROM alm_articulos ar
JOIN  stock_cero       sc  ON sc.artl_articulo  = ar.articulo
JOIN  ventas_recientes vr  ON vr.artl_articulo  = ar.articulo
LEFT JOIN ultima_compra uc ON uc.artl_articulo  = ar.articulo
LEFT JOIN alm_clasinve  cl ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti  gr ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
LEFT JOIN ven_precdesc  pr ON pr.artl_articulo = ar.articulo AND pr.artl_clase = ar.grar_clase
                          AND pr.artl_codigrup = ar.grar_codigrup AND pr.artl_compania = ar.grar_compania
                          AND pr.lspr_lspr_id = 1
WHERE SUBSTR(ar.grar_clase,1,2) NOT IN ('IV','S0','S9')
ORDER BY VENTA_POTENCIAL_PERDIDA DESC";

        public const string ResumenKPIs = @"
WITH stock_base AS (
  SELECT artl_articulo,
         SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) stock,
         ROUND(NVL(CASE WHEN SUM(existencia)=0 THEN 0 ELSE SUM(existencia*costo)/SUM(existencia) END,0),2) costo_prom
  FROM alm_ubicacion WHERE SUBSTR(artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY artl_articulo
),
ultima_venta AS (
  SELECT dc.artl_articulo, MAX(v.fecha) ultima_v
  FROM alm_detamovi dc
  JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                    AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
)
SELECT
  SUM(CASE WHEN NVL(s.stock,0)  > 0 THEN 1 ELSE 0 END) AS TOTAL_ART_CON_STOCK,
  SUM(CASE WHEN NVL(s.stock,0) = 0 THEN 1 ELSE 0 END)  AS TOTAL_ART_SIN_STOCK,
  SUM(NVL(s.stock,0)*NVL(s.costo_prom,0))               AS VALOR_TOTAL_INV,
  SUM(CASE WHEN uv.ultima_v < ADD_MONTHS(SYSDATE,-6)  OR uv.ultima_v IS NULL THEN 1 ELSE 0 END) AS ART_SIN_VENTA_6M,
  SUM(CASE WHEN uv.ultima_v < ADD_MONTHS(SYSDATE,-12) OR uv.ultima_v IS NULL THEN 1 ELSE 0 END) AS ART_SIN_VENTA_12M,
  SUM(CASE WHEN uv.ultima_v >= ADD_MONTHS(SYSDATE,-1)  THEN 1 ELSE 0 END)                       AS ART_CON_VENTA_ULT_MES,
  AVG(NVL(s.stock,0)*NVL(s.costo_prom,0))               AS COSTO_PROM_INV,
  (SELECT COUNT(DISTINCT secc_oficina) FROM alm_ubicacion
   WHERE SUBSTR(artl_clase,1,2) NOT IN ('IV','S0','S9')) AS TOTAL_AGENCIAS
FROM stock_base s
LEFT JOIN ultima_venta uv ON uv.artl_articulo = s.artl_articulo";

        public const string TopRotacion = @"
WITH ventas AS (
  SELECT dc.artl_articulo, dc.artl_clase, dc.artl_codigrup,
         SUM(dc.cantidad) AS total_vendido, SUM(dc.cantidad * dc.precunit) AS ingreso_total,
         SUM(dc.cantidad * dc.costunit) AS costo_total_vendido,
         MAX(v.fecha) AS ultima_venta, ROUND(SUM(dc.cantidad)/:P_MESES, 2) AS prom_mensual
  FROM alm_detamovi dc
  JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                    AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-:P_MESES)
    AND SUBSTR(dc.artl_clase,1,2) NOT IN ('IV','S0','S9')
  GROUP BY dc.artl_articulo, dc.artl_clase, dc.artl_codigrup
),
stock_cons AS (
  SELECT artl_articulo,
         SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) stock_total
  FROM alm_ubicacion GROUP BY artl_articulo
)
SELECT ar.articulo ARTICULO, ar.nombre DESCRIPCION, cl.descripc CLASE, gr.descripc GRUPO,
       v.total_vendido TOTAL_VENDIDO, v.ingreso_total INGRESO_TOTAL,
       v.costo_total_vendido COSTO_TOTAL_VENDIDO,
       (v.ingreso_total - v.costo_total_vendido) MARGEN_TOTAL,
       NVL(sc.stock_total,0) STOCK_ACTUAL, v.ultima_venta ULTIMA_VENTA, v.prom_mensual PROM_MENSUAL
FROM ventas v
JOIN alm_articulos ar ON ar.articulo = v.artl_articulo AND ar.grar_clase = v.artl_clase
                     AND ar.grar_codigrup = v.artl_codigrup
LEFT JOIN alm_clasinve cl ON cl.clase = v.artl_clase
LEFT JOIN alm_gruparti gr ON gr.cinv_clase = v.artl_clase AND gr.codigrup = v.artl_codigrup
LEFT JOIN stock_cons   sc ON sc.artl_articulo = v.artl_articulo
WHERE 1=1";

        public const string InventarioSncaMultLubr = @"
WITH promedio_costo AS (
  SELECT artl_articulo,
         ROUND(NVL(CASE WHEN SUM(existencia) = 0 THEN 0 ELSE SUM(existencia * costo) / SUM(existencia) END, 0), 2) AS costo_promedio
  FROM alm_ubicacion GROUP BY artl_articulo
),
primera_fech_compra AS (
  SELECT dc.artl_articulo, MIN(c.fechemis) AS fecha
  FROM alm_detamovi dc
  LEFT JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                          AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
ultima_fech_compra AS (
  SELECT dc.artl_articulo, MAX(c.fechemis) AS fecha
  FROM alm_detamovi dc
  LEFT JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                          AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
ultima_fech_venta AS (
  SELECT dc.artl_articulo, MAX(v.fecha) AS fecha
  FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                         AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
    AND v.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
),
stock_consolidado AS (
  SELECT artl_compania, artl_clase, artl_codigrup, artl_articulo,
         SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) AS stock_total,
         SUM(pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode)) AS reservado_total
  FROM alm_ubicacion WHERE artl_clase IN ('IR02SNCA','IR10MULT','IL01LUBR')
  GROUP BY artl_compania, artl_clase, artl_codigrup, artl_articulo
),
cant_ventas_ult_mes AS (
  SELECT dc.artl_articulo, NVL(SUM(dc.cantidad), 0) AS cantidad
  FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                         AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-1) AND v.fecha < TRUNC(SYSDATE)+1
  GROUP BY dc.artl_articulo
),
totales_ventas AS (
  SELECT dc.artl_articulo,
         SUM(dc.cantidad) AS und_vendidas_total, SUM(dc.cantidad * dc.costunit) AS costo_total_vendido,
         SUM(dc.cantidad * dc.precunit) AS precio_total_vendido
  FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                         AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
    AND v.egen_estado NOT IN ('AN')
  GROUP BY dc.artl_articulo
)
SELECT ar.articulo AS CODIGO_ARTICULO, ar.nombre AS DESCRIPCION,
  ar.grar_clase AS CLASE_ID, cl.descripc AS CLASE, gr.descripc AS GRUPO, lc.descrip AS LINEA_COMPETENCIA,
  ucom.fecha AS ULTIMA_COMPRA, uven.fecha AS ULTIMA_VENTA,
  CASE WHEN ucom.fecha IS NOT NULL AND uven.fecha IS NOT NULL THEN ROUND(uven.fecha - ucom.fecha,6) ELSE NULL END AS DIAS_RENDIMIENTO,
  ar.valorfob AS FOB, (sc.stock_total - sc.reservado_total) AS STOCK_DISPONIBLE_TOTAL,
  pc.costo_promedio AS COSTO_PROMEDIO,
  ((sc.stock_total - sc.reservado_total) * pc.costo_promedio) AS VALOR_INVENTARIO_TOTAL,
  pr.precvent AS PRECIO_SIN_IVA,
  NVL(cvum.cantidad,0) AS VENDIDO_ULTIMO_MES,
  NVL(tv.und_vendidas_total,0) AS UND_VENDIDAS_TOTAL,
  NVL(tv.costo_total_vendido,0) AS COSTO_TOTAL_VENDIDO,
  NVL(tv.precio_total_vendido,0) AS PRECIO_TOTAL_VENDIDO,
  NVL(tv.precio_total_vendido,0) - NVL(tv.costo_total_vendido,0) AS MARGEN_UTILIDAD
FROM alm_articulos ar
LEFT JOIN alm_clasinve       cl   ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti       gr   ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
LEFT JOIN alm_linecomp       lc   ON lc.codigo = ar.licp_codigo
LEFT JOIN promedio_costo     pc   ON pc.artl_articulo = ar.articulo
LEFT JOIN ven_precdesc       pr   ON pr.artl_articulo = ar.articulo AND pr.artl_clase = ar.grar_clase
                                 AND pr.artl_codigrup = ar.grar_codigrup AND pr.artl_compania = ar.grar_compania
                                 AND pr.lspr_lspr_id = 1
LEFT JOIN primera_fech_compra pcom ON pcom.artl_articulo = ar.articulo
LEFT JOIN ultima_fech_compra  ucom ON ucom.artl_articulo = ar.articulo
LEFT JOIN ultima_fech_venta   uven ON uven.artl_articulo = ar.articulo
LEFT JOIN stock_consolidado   sc   ON sc.artl_articulo = ar.articulo AND sc.artl_clase = ar.grar_clase
                                 AND sc.artl_codigrup = ar.grar_codigrup AND sc.artl_compania = ar.grar_compania
LEFT JOIN cant_ventas_ult_mes cvum ON cvum.artl_articulo = ar.articulo
LEFT JOIN totales_ventas      tv   ON tv.artl_articulo  = ar.articulo
WHERE ar.grar_clase IN ('IR02SNCA','IR10MULT','IL01LUBR')
  AND (sc.stock_total IS NOT NULL OR ar.articulo IS NOT NULL)
ORDER BY ar.articulo";
    }

    // ═══════════════════════════════════════════════════════════════
    //  QUERIES  —  Forecast
    // ═══════════════════════════════════════════════════════════════

    public static class ForecastQueries
    {
        // El llamador añade filtros opcionales + GROUP BY / ORDER BY
        public const string VentasMensualesBase = @"
SELECT
    dm.artl_articulo                      AS COD_EMPRESA,
    UPPER(TRIM(ar.nombre))                AS DESCRIPCION,
    ar.grar_clase                         AS CLASE_ID,
    UPPER(TRIM(cla.descripc))             AS CLASE,
    ar.grar_codigrup                      AS GRUPO_ID,
    UPPER(TRIM(gr.descripc))              AS GRUPO,
    UPPER(TRIM(lc.descrip))               AS LINEA_COMPETENCIA,
    ar.valorfob                           AS FOB,
    EXTRACT(YEAR  FROM vn.fecha)          AS ANIO,
    EXTRACT(MONTH FROM vn.fecha)          AS MES,
    SUM(dm.cantidad)                      AS CANT_VENDIDA
FROM ven_ventas vn
JOIN alm_detamovi dm
    ON  dm.vnta_compania = vn.ofcn_compania AND dm.vnta_oficina  = vn.ofcn_oficina
    AND dm.vnta_serie    = vn.serie         AND dm.vnta_numero   = vn.numero
    AND dm.vnta_tipocomp = vn.tpcm_tipocomp
JOIN alm_articulos ar
    ON  ar.grar_compania = dm.artl_compania AND ar.grar_clase    = dm.artl_clase
    AND ar.grar_codigrup = dm.artl_codigrup AND ar.articulo      = dm.artl_articulo
LEFT JOIN alm_clasinve cla ON cla.clase = ar.grar_clase
LEFT JOIN alm_gruparti gr
    ON  gr.cinv_compania = ar.grar_compania AND gr.cinv_clase = ar.grar_clase
    AND gr.codigrup      = ar.grar_codigrup
LEFT JOIN alm_linecomp lc ON lc.codigo = ar.licp_codigo
WHERE vn.egen_estado IN ('VG', 'CA')
  AND dm.nccl_numero IS NULL
  AND SUBSTR(dm.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
  AND vn.fecha >= TO_DATE('01/01/2023', 'DD/MM/YYYY')
  AND vn.fecha <  TRUNC(SYSDATE) + 1";

        // El llamador añade filtros opcionales + ORDER BY
        public const string InventarioBase = @"
WITH promedio_costo AS (
    SELECT artl_articulo,
           ROUND(NVL(CASE WHEN SUM(existencia) = 0 THEN 0
                          ELSE SUM(existencia * costo) / SUM(existencia) END, 0), 2) AS costo_promedio
    FROM alm_ubicacion GROUP BY artl_articulo
),
stock_consolidado AS (
    SELECT artl_compania, artl_clase, artl_codigrup, artl_articulo,
           SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) AS stock_total,
           SUM(pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode)) AS reservado_total
    FROM alm_ubicacion GROUP BY artl_compania, artl_clase, artl_codigrup, artl_articulo
),
ultima_compra AS (
    SELECT dc.artl_articulo,
           MAX(c.fechemis)                                                AS fecha_ult_compra,
           MAX(dc.cantidad) KEEP (DENSE_RANK LAST ORDER BY c.fechemis)   AS qty_ult_compra
    FROM alm_detamovi dc
    JOIN com_compras c ON c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
                      AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance
    WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
ultima_venta AS (
    SELECT dc.artl_articulo, MAX(v.fecha) AS fecha_ult_venta
    FROM alm_detamovi dc
    JOIN ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                     AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
    WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
      AND v.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
vendido_ult_mes AS (
    SELECT dc.artl_articulo, NVL(SUM(dc.cantidad), 0) AS cantidad
    FROM alm_detamovi dc
    JOIN ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
                     AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
    WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN ('AN')
      AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE, 'MM'), -1)
      AND v.fecha <  TRUNC(SYSDATE, 'MM')
    GROUP BY dc.artl_articulo
)
SELECT
    ar.articulo                              AS COD_EMPRESA,
    ar.nombre                                AS DESCRIPCION,
    ar.grar_clase                            AS CLASE_ID,
    cla.descripc                             AS CLASE,
    ar.grar_codigrup                         AS GRUPO_ID,
    gr.descripc                              AS GRUPO,
    lc.descrip                               AS LINEA_COMPETENCIA,
    ar.valorfob                              AS FOB,
    pc.costo_promedio                        AS COSTO_PROMEDIO,
    sc.stock_total                           AS STOCK_TOTAL,
    sc.reservado_total                       AS STOCK_RESERVADO,
    (sc.stock_total - sc.reservado_total)    AS STOCK_DISPONIBLE,
    (sc.stock_total * pc.costo_promedio)     AS VALOR_INVENTARIO,
    pr.precvent                              AS PRECIO_SIN_IVA,
    pr.porcdesc                              AS DESCUENTO_MAX,
    ucom.fecha_ult_compra                    AS FECHA_UC,
    NVL(ucom.qty_ult_compra, 0)              AS QTY_UC,
    uven.fecha_ult_venta                     AS ULTIMA_VENTA,
    NVL(vum.cantidad, 0)                     AS VENDIDO_ULT_MES
FROM alm_articulos ar
LEFT JOIN alm_clasinve   cla  ON cla.clase = ar.grar_clase
LEFT JOIN alm_gruparti   gr   ON gr.cinv_compania=ar.grar_compania AND gr.cinv_clase=ar.grar_clase AND gr.codigrup=ar.grar_codigrup
LEFT JOIN alm_linecomp   lc   ON lc.codigo = ar.licp_codigo
LEFT JOIN promedio_costo pc   ON pc.artl_articulo = ar.articulo
LEFT JOIN stock_consolidado sc ON sc.artl_articulo=ar.articulo AND sc.artl_clase=ar.grar_clase
                               AND sc.artl_codigrup=ar.grar_codigrup AND sc.artl_compania=ar.grar_compania
LEFT JOIN ven_precdesc   pr   ON pr.artl_articulo=ar.articulo AND pr.artl_clase=ar.grar_clase
                              AND pr.artl_codigrup=ar.grar_codigrup AND pr.artl_compania=ar.grar_compania
                              AND pr.lspr_lspr_id=1
LEFT JOIN ultima_compra  ucom ON ucom.artl_articulo = ar.articulo
LEFT JOIN ultima_venta   uven ON uven.artl_articulo = ar.articulo
LEFT JOIN vendido_ult_mes vum ON vum.artl_articulo  = ar.articulo
WHERE SUBSTR(ar.grar_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')";

        // El llamador añade filtro por código y ORDER BY
        public const string OrdenesCompraPendientes = @"
WITH facturado AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_facturada,
        STRING_AGG(ib.invoicebl||'('||dibl.cantidad||')',' | ' ORDER BY ib.invoicebl) AS invoicebls
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    GROUP BY ib.ordenid, CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
en_transito AS (
    SELECT CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        SUM(dibl.cantidad) AS cantidad_transito
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado = 'transito'
    GROUP BY CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
bls_transito_nombres AS (
    SELECT CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(DISTINCT bl.nombre,' | ' ORDER BY bl.nombre) AS bls_transito
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado = 'transito'
    GROUP BY CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
arribados AS (
    SELECT CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(DISTINCT bl.nombre,' | ' ORDER BY bl.nombre) AS bls_arribados
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado <> 'transito'
    GROUP BY CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
por_arribar AS (
    SELECT ib.ordenid AS orden_id,
        CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END AS codigo,
        STRING_AGG(ib.invoicebl||'('||dibl.cantidad||')',' | ' ORDER BY ib.invoicebl) AS invoicebl_por_arribar
    FROM invoicebl ib JOIN detalleinvoicebl dibl ON dibl.invoiceblid = ib.id
    JOIN bl ON bl.id = ib.idbl AND bl.estado = 'transito'
    GROUP BY ib.ordenid, CASE WHEN dibl.codigo ~ '^S[0-9]+$' THEN SUBSTRING(dibl.codigo FROM 2) ELSE dibl.codigo END
),
detalle_agrupado AS (
    SELECT doc.orden_id,
        CASE WHEN doc.codigo ~ '^S[0-9]+$' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END AS codigo,
        MAX(doc.descripcion) AS descripcion, SUM(doc.cantidad) AS cantidad_solicitada
    FROM detalleordencompra doc
    GROUP BY doc.orden_id, CASE WHEN doc.codigo ~ '^S[0-9]+$' THEN SUBSTRING(doc.codigo FROM 2) ELSE doc.codigo END
)
SELECT oc.invoicen AS orden_compra, cot.fechasolicitud::DATE AS fecha_orden,
    NOW()::DATE - cot.fechasolicitud::DATE AS dias_transcurridos,
    p.nombre AS proveedor, cot.codigocot AS cotizacion, da.codigo, da.descripcion,
    da.cantidad_solicitada, COALESCE(f.cantidad_facturada,0) AS cantidad_enviada,
    GREATEST(da.cantidad_solicitada - COALESCE(f.cantidad_facturada,0),0) AS cantidad_pendiente,
    COALESCE(t.cantidad_transito,0) AS cantidad_transito,
    COALESCE(f.invoicebls,'—') AS invoice_bls,
    COALESCE(pa.invoicebl_por_arribar,'—') AS invoicebl_por_arribar,
    COALESCE(bn.bls_transito,'—') AS bls_en_transito,
    COALESCE(a.bls_arribados,'—') AS bls_arribados
FROM detalle_agrupado da
JOIN ordenescompra oc    ON oc.orden_id      = da.orden_id
JOIN cotizaciones  cot   ON cot.cotizacionid = oc.idcotizacion
JOIN proveedores   p     ON p.proveedor_id   = cot.proveedorid
LEFT JOIN facturado          f   ON f.orden_id  = da.orden_id AND f.codigo  = da.codigo
LEFT JOIN en_transito        t   ON t.codigo    = da.codigo
LEFT JOIN bls_transito_nombres bn ON bn.codigo  = da.codigo
LEFT JOIN arribados          a   ON a.codigo    = da.codigo
LEFT JOIN por_arribar        pa  ON pa.orden_id = da.orden_id AND pa.codigo = da.codigo
WHERE cot.proveedorid <> 1
  AND cot.usuario = 5
  AND da.cantidad_solicitada > COALESCE(f.cantidad_facturada, 0)";
    }
}