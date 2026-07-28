using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System;
using System.Data;
using System.Linq;
using System.Text.Json.Serialization;

namespace DotnetApiPostgres.Api.Controllers
{
    // ═══════════════════════════════════════════════════════════════════════════
    // MODELOS
    // ═══════════════════════════════════════════════════════════════════════════

    public class InventarioRepuestosModel
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public string LineaCompId { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal? Fob { get; set; }
        public decimal? CostoUnitario { get; set; }
        public decimal? CostoTotal { get; set; }
        public decimal? CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraFechaCompra { get; set; }
        public DateTime? UltimaFechaCompra { get; set; }
        public DateTime? UltimaFechaVenta { get; set; }
        public decimal VentasUltimoMes { get; set; }
        public int NumeroTransferencias { get; set; }
    }

    public class InventarioRepuestosModel5
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Familia { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public string LineaCompId { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal Fob { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraFechaCompra { get; set; }
        public DateTime? UltimaFechaCompra { get; set; }
        public DateTime? UltimaFechaVenta { get; set; }
        public decimal VentasUltimoMes { get; set; }
        public int NumeroTransferencias { get; set; }
    }

    public class FiltrosInventarioModel
    {
        public string? Articulo { get; set; }
        public string? Oficina { get; set; }
        public string? Bodega { get; set; }
        public string? Clase { get; set; }
        public string? Grupo { get; set; }
        public decimal? StockMinimo { get; set; }
        public decimal? StockMaximo { get; set; }
        public decimal? ValorMinimo { get; set; }
        public decimal? ValorMaximo { get; set; }
        public string? OrderBy { get; set; }
        public int Limite { get; set; } = 1000;
        public int Offset { get; set; } = 0;
    }

    public class ResumenInventarioModel
    {
        public int TotalArticulos { get; set; }
        public decimal ValorTotalInventario { get; set; }
        public int ArticulosSinStock { get; set; }
        public int ArticulosStockCritico { get; set; }
        public int ArticulosObsoletos { get; set; }
        public decimal PromedioCostoTotal { get; set; }
    }

    public class InventarioRepuestosModel1
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public string LineaCompId { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal Fob { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraFechaCompra { get; set; }
        public DateTime? UltimaFechaCompra { get; set; }
        public DateTime? UltimaFechaVenta { get; set; }
        public decimal CantidadVendidaUltimoMes { get; set; }
        public decimal NumeroDeTransferencias { get; set; }
    }

    public class InventarioRepuestosModel2
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public string LineaCompId { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal Fob { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraFechaCompra { get; set; }
        public DateTime? UltimaFechaCompra { get; set; }
        public DateTime? UltimaFechaVenta { get; set; }
        public decimal CantidadVendidaUltimoMes { get; set; }
        public decimal NumeroDeTransferencias { get; set; }
    }

    public class AgenciaStockDto
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public decimal StockTotal { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // CONTROLLER
    // ═══════════════════════════════════════════════════════════════════════════

    [Route("api/[controller]")]
    [ApiController]
    public class InventarioOracleController : ControllerBase
    {
        private readonly ILogger<InventarioOracleController> _logger;
        private readonly string _connectionString;
        private readonly string _oracleInventarioConnectionString;  // ← NUEVA

        private OracleConnection CreateConnection() =>
            new OracleConnection(_connectionString);

        private OracleConnection CreateOracleConnection() =>        // ← NUEVA
            new OracleConnection(_oracleInventarioConnectionString);

        public InventarioOracleController(
            ILogger<InventarioOracleController> logger,
            IConfiguration configuration)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            _connectionString = configuration.GetConnectionString("OracleVHCR")
                ?? throw new InvalidOperationException(
                    "Falta 'OracleVHCR' en ConnectionStrings del appsettings.json");

            _oracleInventarioConnectionString = configuration.GetConnectionString("OraclePedidos")  // ← NUEVA
                ?? throw new InvalidOperationException(
                    "Falta 'OraclePedidos' en ConnectionStrings del appsettings.json");
        }

        // ═══════════════════════════════════════════════════════════════════════
        // HELPERS DE LECTURA SEGUROS
        // Todos los métodos del controller deben usar ESTOS helpers, no acceder
        // directamente a reader["COLUMNA"] con ?? o sin chequeo de DBNull.
        //
        // REGLA: DBNull.Value ?? 0  ≠  0   (DBNull no es null en C#)
        //        Convert.ToDecimal(DBNull.Value) lanza InvalidCastException
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>Lee un string de forma segura. Devuelve string.Empty si es DBNull.</summary>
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

        // ═══════════════════════════════════════════════════════════════════════
        // ENDPOINTS
        // ═══════════════════════════════════════════════════════════════════════

        // -----------------------------------------------------------------------
        // GET /repuestos
        // await using garantiza cierre de reader → command → connection en orden,
        // incluso si hay excepción dentro del bucle while.
        // -----------------------------------------------------------------------
        [HttpGet("repuestos")]
        public async Task<IActionResult> GetInventarioRepuestos(CancellationToken ct = default)
        {
            var inventoryList = new List<InventarioRepuestosModel1>();

            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(InventarioQueries.InventarioRepuestosQuery, connection)
                {
                    CommandTimeout = 300
                };

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    inventoryList.Add(MapearInventarioModel1(reader));
                }
                // reader → command → connection se cierran al salir de los bloques await using
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioRepuestos");
                return StatusCode(500, "Error de base de datos al obtener el inventario.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioRepuestos");
                return StatusCode(500, "Error interno del servidor.");
            }

            return Ok(inventoryList);
        }

        // -----------------------------------------------------------------------
        // GET /repuestos/paginado
        // -----------------------------------------------------------------------
        [HttpGet("repuestos/paginado")]
        public async Task<IActionResult> GetInventarioRepuestosPaginado(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 100,
            CancellationToken ct = default)
        {
            if (pageNumber < 1 || pageSize < 1)
                return BadRequest("El número de página y el tamaño de la página deben ser mayores que 0.");

            var inventoryList = new List<InventarioRepuestosModel2>();
            var skipCount = (pageNumber - 1) * pageSize;

            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                var paginatedQuery = InventarioQueries2.InventarioRepuestosQueryPaginada
                    .Replace("/*OFFSET_COUNT*/", skipCount.ToString())
                    .Replace("/*FETCH_COUNT*/", pageSize.ToString());

                await using var command = new OracleCommand(paginatedQuery, connection)
                {
                    CommandTimeout = 300
                };

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    inventoryList.Add(MapearInventarioModel2(reader));
                }
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioRepuestosPaginado");
                return StatusCode(500, "Error de base de datos al obtener el inventario.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioRepuestosPaginado");
                return StatusCode(500, "Error interno del servidor.");
            }

            return Ok(inventoryList);
        }

        // -----------------------------------------------------------------------
        // GET /articulo
        // -----------------------------------------------------------------------
        [HttpGet("articulo")]
        public async Task<IActionResult> GetInventarioByArticulo([FromQuery, Required] string articulo,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest("El parámetro 'articulo' es requerido.");

                var sql = ObtenerConsultaBaseInventario()
                        + " AND ub.artl_articulo = :P_ARTICULO AND NVL(s.stock, 0) > 0";

                var result = new List<InventarioRepuestosModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection)
                {
                    CommandTimeout = 300
                };
                command.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearInventario(reader));
                // reader → command → connection se cierran aquí

                if (result.Count == 0)
                    return NotFound(new { success = false, message = $"No se encontró inventario para el artículo '{articulo}'." });

                return Ok(new { success = true, articuloBuscado = articulo, totalRegistros = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetInventarioByArticulo articulo={Articulo}", articulo);
                return BadRequest($"Error al obtener inventario por artículo: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET /articulo-stock-consolidado
        // -----------------------------------------------------------------------
        [HttpGet("articulo-stock-consolidado")]
        public async Task<IActionResult> GetStockConsolidado([FromQuery, Required] string articulo,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest("El parámetro 'articulo' es requerido.");

                const string sql = @"
SELECT ofi.oficina    OFICINA_ID,
       ofi.nombcort   OFICINA,
       SUM(NVL(pkgeneral.f_articulo_existencia(artl_compania, artl_clase, artl_codigrup, artl_articulo, SYSDATE, secc_oficina), 0)) STOCK_TOTAL,
       SUM(NVL(pkgventas.f_articulo_reservado(artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode), 0)) STOCK_RESERVADO,
       SUM(NVL(pkgeneral.f_articulo_existencia(artl_compania, artl_clase, artl_codigrup, artl_articulo, SYSDATE, secc_oficina), 0)
         - NVL(pkgventas.f_articulo_reservado(artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode), 0)) STOCK_DISPONIBLE
FROM   alm_ubicacion ub
JOIN   gen_oficina   ofi ON ofi.oficina = ub.secc_oficina
WHERE  ub.artl_articulo = :P_ARTICULO
GROUP  BY ofi.oficina, ofi.nombcort
HAVING SUM(NVL(pkgeneral.f_articulo_existencia(artl_compania, artl_clase, artl_codigrup, artl_articulo, SYSDATE, secc_oficina), 0)
         - NVL(pkgventas.f_articulo_reservado(artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode), 0)) > 0
ORDER  BY ofi.nombcort";

                var agencias = new List<AgenciaStockDto>();

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    agencias.Add(new AgenciaStockDto
                    {
                        OficinaId = SafeString(reader, "OFICINA_ID"),
                        Oficina = SafeString(reader, "OFICINA"),
                        StockTotal = SafeDecimal(reader, "STOCK_TOTAL"),
                        StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                        StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE")
                    });
                }
                // reader → cmd → conn cerrados aquí

                if (!agencias.Any())
                    return NotFound(new { success = false, message = $"Artículo '{articulo}' no tiene stock disponible en ninguna agencia." });

                return Ok(new { success = true, articulo, totalAgenciasConStock = agencias.Count, agencias });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetStockConsolidado articulo={Articulo}", articulo);
                return BadRequest($"Error al obtener stock consolidado: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET /articulo-total
        // Una sola conexión reutilizada para las dos queries secuenciales.
        // -----------------------------------------------------------------------
        [HttpGet("articulo-total")]
        public async Task<IActionResult> GetInventarioArticuloTotal([FromQuery, Required] string articulo,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest("El parámetro 'articulo' es requerido.");

                const string sqlArticulo = @"
SELECT ar.articulo ARTICULO, ar.nombre NOMBRE,
       ar.grar_clase CLASE_ID, cl.descripc CLASE,
       ar.grar_codigrup GRUPO_ID, gr.descripc GRUPO,
       ar.licp_codigo LINEA_COMP_ID, lc.descrip LINEA_COMPETENCIA,
       NVL(ar.valorfob,0) FOB
FROM   alm_articulos ar
LEFT JOIN alm_clasinve cl ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti gr ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
LEFT JOIN alm_linecomp lc ON lc.codigo = ar.licp_codigo
WHERE  ar.articulo = :P_ARTICULO";

                const string sqlInventario = @"
SELECT ofi.oficina OFICINA_ID, ofi.nombcort OFICINA,
       bo.codibode BODEGA_ID, bo.descripc BODEGA,
       ub.codiperc UBICACION,
       NVL(s.stock,0) STOCK,
       NVL(s.reservado,0) STOCK_RESERVADO,
       (NVL(s.stock,0) - NVL(s.reservado,0)) STOCK_DISPONIBLE
FROM   alm_ubicacion ub
JOIN   gen_oficina ofi ON ofi.oficina = ub.secc_oficina
JOIN   alm_bodegas bo  ON bo.codibode  = ub.secc_codibode
LEFT JOIN (
    SELECT artl_articulo, secc_oficina, secc_codibode,
           pkgeneral.f_articulo_existencia(artl_compania, artl_clase, artl_codigrup, artl_articulo, SYSDATE, secc_oficina) stock,
           pkgventas.f_articulo_reservado(artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode) reservado
    FROM   alm_ubicacion
) s ON s.artl_articulo = ub.artl_articulo
   AND s.secc_oficina  = ub.secc_oficina
   AND s.secc_codibode = ub.secc_codibode
WHERE  ub.artl_articulo = :P_ARTICULO
ORDER  BY ofi.nombcort, bo.descripc";

                // ── UNA SOLA CONEXIÓN para ambas queries ──────────────────────
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                // 1. Datos maestros del artículo
                ArticuloMasterDto master;
                await using (var cmdM = new OracleCommand(sqlArticulo, conn) { CommandTimeout = 300 })
                {
                    cmdM.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));
                    await using var reader = await cmdM.ExecuteReaderAsync(ct);

                    if (!await reader.ReadAsync(ct))
                        return NotFound(new { success = false, message = $"Artículo '{articulo}' no existe en maestro." });

                    master = new ArticuloMasterDto
                    {
                        Articulo = SafeString(reader, "ARTICULO"),
                        Nombre = SafeString(reader, "NOMBRE"),
                        ClaseId = SafeString(reader, "CLASE_ID"),
                        Clase = SafeString(reader, "CLASE"),
                        GrupoId = SafeString(reader, "GRUPO_ID"),
                        Grupo = SafeString(reader, "GRUPO"),
                        LineaCompetenciaId = SafeNullableString(reader, "LINEA_COMP_ID"),
                        LineaCompetencia = SafeNullableString(reader, "LINEA_COMPETENCIA"),
                        Fob = SafeDecimal(reader, "FOB")
                    };
                } // cmdM y su reader cerrados aquí

                // 2. Inventario por agencia — misma conexión, nuevo command
                var inventario = new List<InventarioAgenciaDto>();
                await using (var cmdI = new OracleCommand(sqlInventario, conn) { CommandTimeout = 300 })
                {
                    cmdI.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));
                    await using var reader = await cmdI.ExecuteReaderAsync(ct);

                    while (await reader.ReadAsync(ct))
                    {
                        inventario.Add(new InventarioAgenciaDto
                        {
                            OficinaId = SafeString(reader, "OFICINA_ID"),
                            Oficina = SafeString(reader, "OFICINA"),
                            BodegaId = SafeString(reader, "BODEGA_ID"),
                            Bodega = SafeString(reader, "BODEGA"),
                            Ubicacion = SafeString(reader, "UBICACION"),
                            Stock = SafeDecimal(reader, "STOCK"),
                            StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                            StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE")
                        });
                    }
                } // cmdI y su reader cerrados aquí
                // conn cerrada aquí al salir del await using externo

                return Ok(new
                {
                    success = true,
                    articuloBuscado = articulo,
                    master,
                    totalAgencias = inventario.Count,
                    inventario
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetInventarioArticuloTotal articulo={Articulo}", articulo);
                return BadRequest($"Error al obtener inventario total: {ex.Message}");
            }
        }



        // -----------------------------------------------------------------------
        // GET /articuloagenparcial
        // -----------------------------------------------------------------------
        [HttpGet("articuloagenparcial")]
        public async Task<IActionResult> GetInventarioByArticulopar(
            [FromQuery, Required] string articulo,
            [FromQuery] string agencia = null,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest(new { success = false, message = "El parámetro 'articulo' es requerido." });

                var sql = ObtenerConsultaBaseInventario()
                        + " AND UPPER(ub.artl_articulo) LIKE UPPER(:P_ARTICULO)";

                if (!string.IsNullOrWhiteSpace(agencia))
                    sql += " AND ub.secc_oficina = :P_AGENCIA";

                sql += " ORDER BY ub.secc_oficina, ub.artl_articulo";

                var result = new List<InventarioRepuestosModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                command.Parameters.Add(new OracleParameter("P_ARTICULO", $"%{articulo}%"));

                if (!string.IsNullOrWhiteSpace(agencia))
                    command.Parameters.Add(new OracleParameter("P_AGENCIA", NormalizarAgencia(agencia)));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearInventario(reader));
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                {
                    var mensaje = !string.IsNullOrWhiteSpace(agencia)
                        ? $"No se encontró inventario para el artículo '{articulo}' en la agencia '{agencia}'."
                        : $"No se encontró inventario para el artículo '{articulo}'.";
                    return NotFound(new { success = false, message = mensaje, articuloBuscado = articulo, agenciaBuscada = agencia });
                }

                return Ok(new
                {
                    success = true,
                    articuloBuscado = articulo,
                    agenciaFiltrada = string.IsNullOrWhiteSpace(agencia) ? null : agencia,
                    totalRegistros = result.Count,
                    stockTotal = result.Sum(r => r.Stock),
                    datos = result
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioByArticulopar");
                return StatusCode(500, new { success = false, message = "Error de base de datos", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioByArticulopar");
                return StatusCode(500, new { success = false, message = "Error al obtener inventario por artículo", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /articuloagenparcial1
        // -----------------------------------------------------------------------
        [HttpGet("articuloagenparcial1")]
        public async Task<IActionResult> GetInventarioByArticulopar1(
            [FromQuery, Required] string articulo,
            [FromQuery] string agencia = null,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest(new { success = false, message = "El parámetro 'articulo' es requerido." });

                const string sqlArticulo = @"
SELECT ar.articulo, ar.nombre, ar.grar_clase CLASE_ID, cl.descripc CLASE,
       ar.grar_codigrup GRUPO_ID, gr.descripc GRUPO,
       ar.licp_codigo LINEA_COMP_ID, lc.descrip LINEA_COMPETENCIA,
       NVL(ar.valorfob, 0) FOB
FROM alm_articulos ar
LEFT JOIN alm_clasinve cl ON cl.clase = ar.grar_clase
LEFT JOIN alm_gruparti gr ON gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup
LEFT JOIN alm_linecomp lc ON lc.codigo = ar.licp_codigo
WHERE UPPER(ar.articulo) LIKE UPPER(:P_ARTICULO)
  AND SUBSTR(ar.grar_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
  AND ROWNUM = 1";

                // ── UNA SOLA CONEXIÓN para ambas queries ──────────────────────
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                // 1. Info del artículo
                ArticuloMasterDto infoArticulo = null;
                await using (var cmdArticulo = new OracleCommand(sqlArticulo, connection) { CommandTimeout = 120 })
                {
                    cmdArticulo.Parameters.Add(new OracleParameter("P_ARTICULO", $"%{articulo}%"));
                    await using var readerArticulo = await cmdArticulo.ExecuteReaderAsync();

                    if (await readerArticulo.ReadAsync())
                    {
                        infoArticulo = new ArticuloMasterDto
                        {
                            Articulo = SafeString(readerArticulo, "ARTICULO"),
                            Nombre = SafeString(readerArticulo, "NOMBRE"),
                            ClaseId = SafeString(readerArticulo, "CLASE_ID"),
                            Clase = SafeString(readerArticulo, "CLASE"),
                            GrupoId = SafeString(readerArticulo, "GRUPO_ID"),
                            Grupo = SafeString(readerArticulo, "GRUPO"),
                            LineaCompetenciaId = SafeNullableString(readerArticulo, "LINEA_COMP_ID"),
                            LineaCompetencia = SafeNullableString(readerArticulo, "LINEA_COMPETENCIA"),
                            Fob = SafeDecimal(readerArticulo, "FOB")
                        };
                    }
                } // cmdArticulo cerrado

                if (infoArticulo == null)
                    return NotFound(new { success = false, message = $"El artículo '{articulo}' no existe en el sistema.", articuloBuscado = articulo });

                // 2. Inventario — misma conexión
                var sqlInventario = ObtenerConsultaBaseInventario()
                                  + " AND UPPER(ub.artl_articulo) LIKE UPPER(:P_ARTICULO)";
                if (!string.IsNullOrWhiteSpace(agencia))
                    sqlInventario += " AND ub.secc_oficina = :P_AGENCIA";
                sqlInventario += " ORDER BY ub.secc_oficina, ub.artl_articulo";

                var inventarios = new List<InventarioRepuestosModel>();
                await using (var cmdInventario = new OracleCommand(sqlInventario, connection) { CommandTimeout = 300 })
                {
                    cmdInventario.Parameters.Add(new OracleParameter("P_ARTICULO", $"%{articulo}%"));
                    if (!string.IsNullOrWhiteSpace(agencia))
                        cmdInventario.Parameters.Add(new OracleParameter("P_AGENCIA", NormalizarAgencia(agencia)));

                    await using var readerInventario = await cmdInventario.ExecuteReaderAsync();
                    while (await readerInventario.ReadAsync())
                        inventarios.Add(MapearInventario(readerInventario));
                } // cmdInventario cerrado
                // connection cerrada aquí

                return Ok(new
                {
                    success = true,
                    articuloEncontrado = true,
                    informacionArticulo = new
                    {
                        articulo = infoArticulo.Articulo,
                        nombre = infoArticulo.Nombre,
                        clase = infoArticulo.Clase,
                        grupo = infoArticulo.Grupo
                    },
                    consultaRealizada = new
                    {
                        articuloBuscado = articulo,
                        agenciaFiltrada = string.IsNullOrWhiteSpace(agencia) ? "TODAS" : agencia
                    },
                    inventario = new
                    {
                        tieneStock = inventarios.Any(r => r.Stock > 0),
                        stockTotal = inventarios.Sum(r => r.Stock),
                        totalUbicaciones = inventarios.Count,
                        mensaje = inventarios.Count == 0
                            ? (!string.IsNullOrWhiteSpace(agencia)
                                ? $"El artículo existe pero no tiene inventario en la agencia '{agencia}'."
                                : "El artículo existe pero no tiene inventario en ninguna ubicación.")
                            : null
                    },
                    datos = inventarios
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioByArticulopar1");
                return StatusCode(500, new { success = false, message = "Error de base de datos", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioByArticulopar1");
                return StatusCode(500, new { success = false, message = "Error al obtener inventario por artículo", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /articuloagen
        // -----------------------------------------------------------------------
        [HttpGet("articuloagen")]
        public async Task<IActionResult> GetInventarioByArticuloAgen(
            [FromQuery, Required] string articulo,
            [FromQuery] string agencia = null,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest(new { success = false, message = "El parámetro 'articulo' es requerido." });

                var sql = ObtenerConsultaBaseInventario()
                        + " AND ub.artl_articulo = :P_ARTICULO AND NVL(s.stock, 0) > 0";

                if (!string.IsNullOrWhiteSpace(agencia))
                    sql += " AND ub.secc_oficina = :P_AGENCIA";

                var result = new List<InventarioRepuestosModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                command.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));

                if (!string.IsNullOrWhiteSpace(agencia))
                    command.Parameters.Add(new OracleParameter("P_AGENCIA", NormalizarAgencia(agencia)));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearInventario(reader));
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                {
                    var mensaje = !string.IsNullOrWhiteSpace(agencia)
                        ? $"No se encontró inventario para el artículo '{articulo}' en la agencia '{agencia}'."
                        : $"No se encontró inventario para el artículo '{articulo}'.";
                    return NotFound(new { success = false, message = mensaje, articuloBuscado = articulo, agenciaBuscada = agencia });
                }

                return Ok(new
                {
                    success = true,
                    articuloBuscado = articulo,
                    agenciaFiltrada = string.IsNullOrWhiteSpace(agencia) ? null : agencia,
                    totalRegistros = result.Count,
                    stockTotal = result.Sum(r => r.Stock),
                    datos = result
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioByArticuloAgen");
                return StatusCode(500, new { success = false, message = "Error de base de datos", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioByArticuloAgen");
                return StatusCode(500, new { success = false, message = "Error al obtener inventario por artículo", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /articulo/basico
        // -----------------------------------------------------------------------
        [HttpGet("articulo/basico")]
        public async Task<IActionResult> GetInventarioBasicoByArticulo([FromQuery, Required] string articulo,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(articulo))
                    return BadRequest("El parámetro 'articulo' es requerido.");

                var result = new List<InventarioBasicoModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(ObtenerConsultaOptimizadaInventario22(), connection)
                {
                    CommandTimeout = 300
                };
                command.Parameters.Add(new OracleParameter("P_ARTICULO", articulo));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearInventarioBasico(reader));
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                    return NotFound(new { success = false, message = $"No se encontró inventario para el artículo '{articulo}'." });

                return Ok(new { success = true, articuloBuscado = articulo, totalRegistros = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetInventarioBasicoByArticulo articulo={Articulo}", articulo);
                return BadRequest($"Error al obtener inventario básico por artículo: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET (con filtros)
        // -----------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> GetInventario([FromQuery] FiltrosInventarioModel filtros,
            CancellationToken ct = default)
        {
            var result = new List<InventarioRepuestosModel>();
            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                var sql = GenerarConsultaInventario(filtros);
                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                AgregarParametros(command, filtros);

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearInventario(reader));
                // reader → command → connection cerrados aquí

                return Ok(new { success = true, totalRegistros = result.Count, filtros, datos = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetInventario");
                return BadRequest($"Error al consultar inventario: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET /resumen
        // -----------------------------------------------------------------------
        [HttpGet("resumen")]
        public async Task<IActionResult> GetResumenInventario(CancellationToken ct = default)
        {
            try
            {
                const string sql = @"
SELECT COUNT(*) TOTAL_ARTICULOS,
       SUM(NVL(s.stock, 0) * NVL(ub.costo, 0)) VALOR_TOTAL,
       SUM(CASE WHEN NVL(s.stock, 0) = 0 THEN 1 ELSE 0 END) SIN_STOCK,
       SUM(CASE WHEN (NVL(s.stock,0)-NVL(s.reservado,0)) <= 5 AND NVL(s.stock,0)>0 THEN 1 ELSE 0 END) STOCK_CRITICO,
       SUM(CASE WHEN uven.fecha < ADD_MONTHS(SYSDATE,-12) OR uven.fecha IS NULL THEN 1 ELSE 0 END) OBSOLETOS,
       AVG(NVL(s.stock,0)*NVL(ub.costo,0)) PROMEDIO_COSTO
FROM alm_ubicacion ub
LEFT JOIN (
    SELECT artl_articulo, secc_oficina, secc_codibode,
           pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina) stock,
           pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode) reservado
    FROM alm_ubicacion
) s ON s.artl_articulo=ub.artl_articulo AND s.secc_oficina=ub.secc_oficina AND s.secc_codibode=ub.secc_codibode
LEFT JOIN (
    SELECT dc.artl_articulo, MAX(v.fecha) fecha
    FROM alm_detamovi dc
    LEFT JOIN ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
        AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
    WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL AND v.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
) uven ON uven.artl_articulo=ub.artl_articulo
WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')";

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                await using var reader = await command.ExecuteReaderAsync(ct);

                if (await reader.ReadAsync(ct))
                {
                    var resumen = new ResumenInventarioModel
                    {
                        TotalArticulos = SafeInt(reader, "TOTAL_ARTICULOS"),
                        ValorTotalInventario = SafeDecimal(reader, "VALOR_TOTAL"),
                        ArticulosSinStock = SafeInt(reader, "SIN_STOCK"),
                        ArticulosStockCritico = SafeInt(reader, "STOCK_CRITICO"),
                        ArticulosObsoletos = SafeInt(reader, "OBSOLETOS"),
                        PromedioCostoTotal = SafeDecimal(reader, "PROMEDIO_COSTO")
                    };
                    // reader → command → connection cerrados al salir del await using
                    return Ok(resumen);
                }

                return NotFound("No se pudo generar el resumen");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetResumenInventario");
                return BadRequest($"Error al generar resumen: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET /analisis-abc
        // -----------------------------------------------------------------------
        [HttpGet("analisis-abc")]
        public async Task<IActionResult> GetAnalisisABC(CancellationToken ct = default)
        {
            try
            {
                const string sql = @"
WITH valor_total AS (
    SELECT ub.artl_articulo,
           NVL(s.stock,0)*NVL(ub.costo,0) valor_inventario
    FROM alm_ubicacion ub
    LEFT JOIN (
        SELECT artl_articulo, secc_oficina, secc_codibode,
               pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina) stock
        FROM alm_ubicacion
    ) s ON s.artl_articulo=ub.artl_articulo AND s.secc_oficina=ub.secc_oficina AND s.secc_codibode=ub.secc_codibode
    WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9') AND NVL(s.stock,0)>0
),
ranking AS (
    SELECT artl_articulo, valor_inventario,
           SUM(valor_inventario) OVER () valor_total_inventario,
           ROUND((SUM(valor_inventario) OVER (ORDER BY valor_inventario DESC)*100)/SUM(valor_inventario) OVER(),2) porcentaje_acumulado
    FROM valor_total WHERE valor_inventario>0
)
SELECT COUNT(CASE WHEN porcentaje_acumulado<=80 THEN 1 END) articulos_a,
       COUNT(CASE WHEN porcentaje_acumulado>80 AND porcentaje_acumulado<=95 THEN 1 END) articulos_b,
       COUNT(CASE WHEN porcentaje_acumulado>95 THEN 1 END) articulos_c,
       SUM(CASE WHEN porcentaje_acumulado<=80 THEN valor_inventario ELSE 0 END) valor_a,
       SUM(CASE WHEN porcentaje_acumulado>80 AND porcentaje_acumulado<=95 THEN valor_inventario ELSE 0 END) valor_b,
       SUM(CASE WHEN porcentaje_acumulado>95 THEN valor_inventario ELSE 0 END) valor_c,
       SUM(valor_inventario) valor_total
FROM ranking";

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                await using var reader = await command.ExecuteReaderAsync(ct);

                if (await reader.ReadAsync(ct))
                {
                    var vt = SafeDecimal(reader, "valor_total");
                    if (vt == 0) vt = 1; // evitar división por cero
                    var result = new
                    {
                        ClaseA = new { Articulos = SafeInt(reader, "articulos_a"), Valor = SafeDecimal(reader, "valor_a"), Porcentaje = Math.Round(SafeDecimal(reader, "valor_a") / vt * 100, 2) },
                        ClaseB = new { Articulos = SafeInt(reader, "articulos_b"), Valor = SafeDecimal(reader, "valor_b"), Porcentaje = Math.Round(SafeDecimal(reader, "valor_b") / vt * 100, 2) },
                        ClaseC = new { Articulos = SafeInt(reader, "articulos_c"), Valor = SafeDecimal(reader, "valor_c"), Porcentaje = Math.Round(SafeDecimal(reader, "valor_c") / vt * 100, 2) },
                        ValorTotalInventario = vt
                    };
                    // reader → command → connection cerrados al salir del await using
                    return Ok(result);
                }

                return NotFound("No se pudo generar el análisis ABC");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetAnalisisABC");
                return BadRequest($"Error al generar análisis ABC: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET /stock-critico
        // -----------------------------------------------------------------------
        [HttpGet("stock-critico")]
        public async Task<IActionResult> GetStockCritico([FromQuery] int? nivelCritico = 5,
            CancellationToken ct = default)
        {
            try
            {
                var sql = ObtenerConsultaBaseInventario()
                        + @" AND (NVL(s.stock, 0) - NVL(s.reservado, 0)) <= :P_NIVEL_CRITICO
                            AND NVL(s.stock, 0) > 0
                          ORDER BY (NVL(s.stock,0)-NVL(s.reservado,0)), (NVL(s.stock,0)*NVL(ub.costo,0)) DESC";

                var result = new List<InventarioRepuestosModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                command.Parameters.Add(new OracleParameter("P_NIVEL_CRITICO", nivelCritico ?? 5));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearInventario(reader));
                // reader → command → connection cerrados aquí

                return Ok(new { success = true, nivelCritico, totalRegistros = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetStockCritico");
                return BadRequest($"Error al obtener stock crítico: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // GET /transferencia
        // -----------------------------------------------------------------------
        [HttpGet("transferencia")]
        public async Task<IActionResult> GetTransferenciaByNumero([FromQuery, Required] decimal numero,
            CancellationToken ct = default)
        {
            try
            {
                const string sql = @"
SELECT t1.numero, t1.fecha, t1.egen_estado, t1.ofcn_oficina,
       t1.usuacrea, t1.ofcn_oficina_dest, t2.cantsoli,
       t3.articulo, t3.nombre
FROM PRD.ALM_ENTRASALI t1
LEFT JOIN PRD.ALM_DETAMOVI t2 ON t2.ensa_compania=t1.ofcn_compania AND t2.ensa_oficina=t1.ofcn_oficina
    AND t2.ensa_tipodocu=t1.tpdc_tipodocu AND t2.ensa_numero=t1.numero
LEFT JOIN PRD.ALM_ARTICULOS t3 ON t3.grar_compania=t2.ensa_compania AND t3.grar_clase=t2.artl_clase
    AND t3.grar_codigrup=t2.artl_codigrup AND t3.articulo=t2.artl_articulo
WHERE t1.egen_estado='SO' AND t1.numero=:P_NUMERO
ORDER BY t1.FECHA DESC";

                var result = new List<TransferenciaModel>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 120 };
                // FIX: el parámetro es decimal, no string
                command.Parameters.Add(new OracleParameter("P_NUMERO", OracleDbType.Decimal) { Value = numero });

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    result.Add(new TransferenciaModel
                    {
                        Numero = SafeDecimal(reader, "NUMERO"),
                        Fecha = SafeDateTime(reader, "FECHA") ?? DateTime.MinValue,
                        Estado = SafeString(reader, "EGEN_ESTADO"),
                        OficinaOrigen = SafeString(reader, "OFCN_OFICINA"),
                        UsuarioCreacion = SafeString(reader, "USUACREA"),
                        OficinaDestino = SafeString(reader, "OFCN_OFICINA_DEST"),
                        CantidadSolicitada = SafeDecimal(reader, "CANTSOLI"),
                        Articulo = SafeString(reader, "ARTICULO"),
                        NombreArticulo = SafeString(reader, "NOMBRE")
                    });
                }
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                    return NotFound(new { success = false, message = $"No se encontró la transferencia '{numero}' en estado 'SO'." });

                return Ok(new { success = true, numeroBuscado = numero, totalRegistros = result.Count, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetTransferenciaByNumero");
                return StatusCode(500, "Error de base de datos al obtener la transferencia.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetTransferenciaByNumero");
                return StatusCode(500, "Error interno del servidor.");
            }
        }

        // -----------------------------------------------------------------------
        // GET /transferencias-solicitadas
        // FIX: el filtro AND t1.ofcn_oficina_dest=002 ahora usa parámetro
        // -----------------------------------------------------------------------
        [HttpGet("transferencias-solicitadas")]
        public async Task<IActionResult> GetTransferenciasSolicitadas(CancellationToken ct = default)
        {
            try
            {
                const string sql = @"
SELECT t1.numero, t1.tpdc_tipodocu, t1.fecha, t1.egen_estado, t1.usuacrea,
       t1.ofcn_oficina, ofi_origen.nombcort AS oficina_origen,
       t1.ofcn_oficina_dest, ofi_destino.nombcort AS oficina_destino,
       t2.cantsoli, t3.articulo, t3.nombre,
       stock_destino.STOCK, stock_destino.STOCK_RESERVADO, stock_destino.STOCK_DISPONIBLE,
       stock_destino.UBICACION, stock_destino.CANT_VENDIDA_ULT_MES,
       LISTAGG(mov_detalle.entrsali,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_tipo,
       LISTAGG(mov_detalle.usuacrea,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_usuario,
       LISTAGG(TO_CHAR(mov_detalle.fechcrea,'DD/MM/YYYY HH24:MI:SS'),'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_fecha,
       LISTAGG(mov_detalle.cantidad_movimiento,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_cantidad,
       LISTAGG(mov_detalle.impt_oficina,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_oficina,
       COUNT(mov_detalle.entrsali) AS total_movimientos
FROM PRD.ALM_ENTRASALI t1
LEFT JOIN PRD.ALM_DETAMOVI t2 ON t2.ensa_compania=t1.ofcn_compania AND t2.ensa_oficina=t1.ofcn_oficina
    AND t2.ensa_tipodocu=t1.tpdc_tipodocu AND t2.ensa_numero=t1.numero
LEFT JOIN PRD.ALM_ARTICULOS t3 ON t3.grar_compania=t2.artl_compania AND t3.grar_clase=t2.artl_clase
    AND t3.grar_codigrup=t2.artl_codigrup AND t3.articulo=t2.artl_articulo
LEFT JOIN PRD.GEN_OFICINA ofi_origen ON ofi_origen.oficina=t1.ofcn_oficina
LEFT JOIN PRD.GEN_OFICINA ofi_destino ON ofi_destino.oficina=t1.ofcn_oficina_dest
LEFT JOIN (
    SELECT d.artl_articulo, d.impt_oficina, d.entrsali, d.usuacrea, d.fechcrea, d.cantidad AS cantidad_movimiento
    FROM PRD.ALM_DETAMOVI d WHERE d.impt_oficina=:P_OFICINA_DEST AND d.entrsali IN ('E','INV')
) mov_detalle ON mov_detalle.artl_articulo=t3.articulo
LEFT JOIN (
    SELECT ub.secc_oficina OFICINA_ID, ub.artl_articulo ARTICULO, ub.codiperc UBICACION,
           NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0) STOCK,
           NVL(pkgventas.f_articulo_reservado(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,ub.secc_oficina,ub.secc_codibode),0) STOCK_RESERVADO,
           (NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0)
           -NVL(pkgventas.f_articulo_reservado(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,ub.secc_oficina,ub.secc_codibode),0)) STOCK_DISPONIBLE,
           NVL(cvum.cantidad,0) CANT_VENDIDA_ULT_MES
    FROM PRD.alm_ubicacion ub
    LEFT JOIN (
        SELECT dc.artl_articulo, dc.vnta_oficina, NVL(SUM(dc.cantidad),0) cantidad
        FROM PRD.alm_detamovi dc
        LEFT JOIN PRD.ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
            AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
        WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
            AND v.egen_estado NOT IN ('AN')
            AND v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-1) AND v.fecha<TRUNC(SYSDATE)+1
        GROUP BY dc.artl_articulo, dc.vnta_oficina
    ) cvum ON cvum.artl_articulo=ub.artl_articulo AND cvum.vnta_oficina=ub.secc_oficina
    WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
) stock_destino ON stock_destino.ARTICULO=t3.articulo AND stock_destino.OFICINA_ID=t1.ofcn_oficina_dest
WHERE t1.egen_estado='SO' AND t1.ofcn_oficina_dest=:P_OFICINA_DEST
GROUP BY t1.numero,t1.tpdc_tipodocu,t1.fecha,t1.egen_estado,t1.usuacrea,
         t1.ofcn_oficina,ofi_origen.nombcort,t1.ofcn_oficina_dest,ofi_destino.nombcort,
         t2.cantsoli,t3.articulo,t3.nombre,
         stock_destino.STOCK,stock_destino.STOCK_RESERVADO,stock_destino.STOCK_DISPONIBLE,
         stock_destino.UBICACION,stock_destino.CANT_VENDIDA_ULT_MES
ORDER BY t1.fecha DESC";

                var result = new List<TransferenciaModel1>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                // FIX: parámetro en lugar de literal hardcodeado
                command.Parameters.Add(new OracleParameter("P_OFICINA_DEST", OracleDbType.Decimal) { Value = 2 });

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearTransferenciaModel1(reader));
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                    return NotFound(new { success = false, message = "No se encontraron transferencias en estado 'SO'." });

                return Ok(new { success = true, totalRegistros = result.Count, datos = result });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetTransferenciasSolicitadas. Code={Code}", ex.Number);
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetTransferenciasSolicitadas");
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /transferencias/{numero}
        // FIX: parámetro numero como OracleDbType.Decimal (no string)
        // -----------------------------------------------------------------------
        [HttpGet("transferencias/{numero}")]
        public async Task<IActionResult> GetTransferenciaPorNumero(decimal numero,
            CancellationToken ct = default)
        {
            try
            {
                const string sql = @"
SELECT t1.numero, t1.tpdc_tipodocu, t1.fecha, t1.egen_estado, t1.usuacrea,
       t1.ofcn_oficina, ofi_origen.nombcort AS oficina_origen,
       t1.ofcn_oficina_dest, ofi_destino.nombcort AS oficina_destino,
       t2.cantsoli, t3.articulo, t3.nombre,
       stock_destino.STOCK, stock_destino.STOCK_RESERVADO, stock_destino.STOCK_DISPONIBLE,
       stock_destino.UBICACION, stock_destino.CANT_VENDIDA_ULT_MES,
       LISTAGG(mov_detalle.entrsali,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_tipo,
       LISTAGG(mov_detalle.usuacrea,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_usuario,
       LISTAGG(TO_CHAR(mov_detalle.fechcrea,'DD/MM/YYYY HH24:MI:SS'),'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_fecha,
       LISTAGG(mov_detalle.cantidad_movimiento,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_cantidad,
       LISTAGG(mov_detalle.impt_oficina,'|') WITHIN GROUP (ORDER BY mov_detalle.fechcrea) AS movimientos_oficina,
       COUNT(mov_detalle.entrsali) AS total_movimientos
FROM PRD.ALM_ENTRASALI t1
LEFT JOIN PRD.ALM_DETAMOVI t2 ON t2.ensa_compania=t1.ofcn_compania AND t2.ensa_oficina=t1.ofcn_oficina
    AND t2.ensa_tipodocu=t1.tpdc_tipodocu AND t2.ensa_numero=t1.numero
LEFT JOIN PRD.ALM_ARTICULOS t3 ON t3.grar_compania=t2.artl_compania AND t3.grar_clase=t2.artl_clase
    AND t3.grar_codigrup=t2.artl_codigrup AND t3.articulo=t2.artl_articulo
LEFT JOIN PRD.GEN_OFICINA ofi_origen ON ofi_origen.oficina=t1.ofcn_oficina
LEFT JOIN PRD.GEN_OFICINA ofi_destino ON ofi_destino.oficina=t1.ofcn_oficina_dest
LEFT JOIN (
    SELECT d.artl_articulo, d.impt_oficina, d.entrsali, d.usuacrea, d.fechcrea, d.cantidad AS cantidad_movimiento
    FROM PRD.ALM_DETAMOVI d WHERE d.impt_oficina='002' AND d.entrsali IN ('E','INV')
) mov_detalle ON mov_detalle.artl_articulo=t3.articulo
LEFT JOIN (
    SELECT ub.secc_oficina OFICINA_ID, ub.artl_articulo ARTICULO, ub.codiperc UBICACION,
           NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0) STOCK,
           NVL(pkgventas.f_articulo_reservado(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,ub.secc_oficina,ub.secc_codibode),0) STOCK_RESERVADO,
           (NVL(pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina),0)
           -NVL(pkgventas.f_articulo_reservado(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,ub.secc_oficina,ub.secc_codibode),0)) STOCK_DISPONIBLE,
           NVL(cvum.cantidad,0) CANT_VENDIDA_ULT_MES
    FROM PRD.alm_ubicacion ub
    LEFT JOIN (
        SELECT dc.artl_articulo, dc.vnta_oficina, NVL(SUM(dc.cantidad),0) cantidad
        FROM PRD.alm_detamovi dc
        LEFT JOIN PRD.ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
            AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
        WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
            AND v.egen_estado NOT IN ('AN')
            AND v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-1) AND v.fecha<TRUNC(SYSDATE)+1
        GROUP BY dc.artl_articulo, dc.vnta_oficina
    ) cvum ON cvum.artl_articulo=ub.artl_articulo AND cvum.vnta_oficina=ub.secc_oficina
    WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
) stock_destino ON stock_destino.ARTICULO=t3.articulo AND stock_destino.OFICINA_ID=t1.ofcn_oficina_dest
WHERE t1.numero=:numero AND t1.ofcn_oficina_dest=002
GROUP BY t1.numero,t1.tpdc_tipodocu,t1.fecha,t1.egen_estado,t1.usuacrea,
         t1.ofcn_oficina,ofi_origen.nombcort,t1.ofcn_oficina_dest,ofi_destino.nombcort,
         t2.cantsoli,t3.articulo,t3.nombre,
         stock_destino.STOCK,stock_destino.STOCK_RESERVADO,stock_destino.STOCK_DISPONIBLE,
         stock_destino.UBICACION,stock_destino.CANT_VENDIDA_ULT_MES
ORDER BY t3.articulo";

                var result = new List<TransferenciaModel1>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 300 };
                // FIX: tipo correcto para número de transferencia
                command.Parameters.Add(new OracleParameter("numero", OracleDbType.Decimal) { Value = numero });

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(MapearTransferenciaModel1(reader));
                // reader → command → connection cerrados aquí

                if (result.Count == 0)
                    return NotFound(new { success = false, message = $"No se encontraron artículos para la transferencia {numero}." });

                return Ok(new { success = true, totalRegistros = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetTransferenciaPorNumero numero={Numero}", numero);
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /agencia/{oficinaId}
        // Una sola conexión para conteo + datos.
        // -----------------------------------------------------------------------
        [HttpGet("agencia/{oficinaId}")]
        public async Task<IActionResult> GetInventarioByAgencia(
            [FromRoute, Required] string oficinaId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 100,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(oficinaId))
                    return BadRequest("El parámetro 'oficinaId' es requerido.");

                const int PAGINATION_THRESHOLD = 5000;
                const string countQuery = @"
SELECT COUNT(*)
FROM alm_ubicacion ub
LEFT JOIN alm_articulos ar ON ub.artl_articulo=ar.articulo AND ub.artl_clase=ar.grar_clase
    AND ub.artl_codigrup=ar.grar_codigrup AND ub.artl_compania=ar.grar_compania
WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
  AND ub.secc_oficina=:P_OFICINA_ID
  AND pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina) > 0";

                // ── UNA SOLA CONEXIÓN para conteo + datos ─────────────────────
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                // 1. Conteo
                int totalRecords;
                await using (var countCmd = new OracleCommand(countQuery, connection) { CommandTimeout = 300 })
                {
                    countCmd.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficinaId));
                    totalRecords = Convert.ToInt32(await countCmd.ExecuteScalarAsync(ct) ?? 0);
                }

                if (totalRecords == 0)
                    return NotFound(new { success = false, message = $"No se encontró inventario con stock para la oficina '{oficinaId}'." });

                // 2. Datos (paginado o completo según threshold)
                bool shouldPaginate = totalRecords > PAGINATION_THRESHOLD;
                string dataQuery;

                if (shouldPaginate)
                {
                    int offset = (page - 1) * pageSize;
                    dataQuery = InventarioQueries4.InventarioAgenciaQueryPaginada
                        .Replace("/*OFFSET_COUNT*/", offset.ToString())
                        .Replace("/*FETCH_COUNT*/", pageSize.ToString());
                }
                else
                {
                    dataQuery = InventarioQueries4.InventarioAgenciaQuery;
                }

                var inventoryList = new List<InventarioRepuestosModel1>();
                await using (var dataCmd = new OracleCommand(dataQuery, connection) { CommandTimeout = 300 })
                {
                    dataCmd.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficinaId));
                    await using var reader = await dataCmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct))
                        inventoryList.Add(MapearInventarioModel1(reader));
                }
                // connection cerrada aquí

                if (shouldPaginate)
                {
                    int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
                    return Ok(new
                    {
                        success = true,
                        oficinaId,
                        totalRegistros = totalRecords,
                        paginado = true,
                        paginaActual = page,
                        totalPaginas = totalPages,
                        registrosPorPagina = pageSize,
                        registrosEnPagina = inventoryList.Count,
                        valorTotalInventario = inventoryList.Sum(x => x.CostoTotal),
                        mensaje = $"Consulta paginada automáticamente por exceder {PAGINATION_THRESHOLD:N0} registros",
                        datos = inventoryList
                    });
                }

                return Ok(new
                {
                    success = true,
                    oficinaId,
                    totalRegistros = inventoryList.Count,
                    paginado = false,
                    valorTotalInventario = inventoryList.Sum(x => x.CostoTotal),
                    mensaje = $"Mostrando todos los {totalRecords:N0} registros",
                    datos = inventoryList
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioByAgencia. Code={Code}", ex.Number);
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioByAgencia");
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /agencia/{oficinaId}/count
        // -----------------------------------------------------------------------
        [HttpGet("agencia/{oficinaId}/count")]
        public async Task<IActionResult> GetInventarioCountByAgencia([FromRoute, Required] string oficinaId,
            CancellationToken ct = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(oficinaId))
                    return BadRequest("El parámetro 'oficinaId' es requerido.");

                const string countQuery = @"
SELECT COUNT(*)
FROM alm_ubicacion ub
LEFT JOIN alm_articulos ar ON ub.artl_articulo=ar.articulo AND ub.artl_clase=ar.grar_clase
    AND ub.artl_codigrup=ar.grar_codigrup AND ub.artl_compania=ar.grar_compania
WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
  AND ub.secc_oficina=:P_OFICINA_ID
  AND pkgeneral.f_articulo_existencia(ub.artl_compania,ub.artl_clase,ub.artl_codigrup,ub.artl_articulo,SYSDATE,ub.secc_oficina) > 0";

                const int PAGINATION_THRESHOLD = 5000;

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(countQuery, connection) { CommandTimeout = 300 };
                command.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficinaId));
                int totalRecords = Convert.ToInt32(await command.ExecuteScalarAsync(ct) ?? 0);
                // command → connection cerrados aquí

                return Ok(new { success = true, oficinaId, totalRegistros = totalRecords, requierePaginacion = totalRecords > PAGINATION_THRESHOLD, umbralPaginacion = PAGINATION_THRESHOLD });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetInventarioCountByAgencia");
                return StatusCode(500, new { success = false, message = "Error al obtener el conteo de registros.", error = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /agencia/{oficinaId}/paginado
        // -----------------------------------------------------------------------
        [HttpGet("agencia/{oficinaId}/paginado")]
        public async Task<IActionResult> GetInventarioByAgenciaPaginado(
            [FromRoute, Required] string oficinaId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 100,
            CancellationToken ct = default)
        {
            if (pageNumber < 1 || pageSize < 1)
                return BadRequest("El número de página y el tamaño de la página deben ser mayores que 0.");
            if (string.IsNullOrWhiteSpace(oficinaId))
                return BadRequest("El parámetro 'oficinaId' es requerido.");

            var inventoryList = new List<InventarioRepuestosModel1>();
            var skipCount = (pageNumber - 1) * pageSize;

            try
            {
                var paginatedQuery = InventarioQueries4.InventarioAgenciaQueryPaginada
                    .Replace("/*OFFSET_COUNT*/", skipCount.ToString())
                    .Replace("/*FETCH_COUNT*/", pageSize.ToString());

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(paginatedQuery, connection) { CommandTimeout = 300 };
                command.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficinaId));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    inventoryList.Add(MapearInventarioModel1(reader));
                // reader → command → connection cerrados aquí

                return Ok(new
                {
                    success = true,
                    oficinaId,
                    paginaActual = pageNumber,
                    tamanoPagina = pageSize,
                    totalRegistros = inventoryList.Count,
                    valorTotalInventario = inventoryList.Sum(x => x.CostoTotal),
                    datos = inventoryList
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioByAgenciaPaginado");
                return StatusCode(500, new { success = false, message = "Error de base de datos.", error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioByAgenciaPaginado");
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", error = ex.Message });
            }
        }

       

        // -----------------------------------------------------------------------
        // GET /lubricantes
        // -----------------------------------------------------------------------
        [HttpGet("lubricantes")]
        public async Task<IActionResult> GetInventarioLubricantes(
            [FromQuery] string oficina = null,
            [FromQuery] int? limite = null,
            CancellationToken ct = default)
        {
            _logger.LogInformation("Iniciando consulta de inventario de lubricantes. Oficina={Oficina}, Limite={Limite}",
                oficina ?? "TODAS", limite?.ToString() ?? "SIN LÍMITE");

            var startTime = DateTime.Now;
            var lubricantes = new List<Dictionary<string, object>>();

            string sql = BuildLubricantesQuery(oficina, limite);

            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection)
                {
                    CommandTimeout = 600,
                    FetchSize = 1024 * 1024
                };

                if (!string.IsNullOrEmpty(oficina))
                    command.Parameters.Add(new OracleParameter("oficina", OracleDbType.Varchar2) { Value = oficina });

                await using var reader = await command.ExecuteReaderAsync(ct);
                int contador = 0;

                while (await reader.ReadAsync(ct))
                {
                    var row = new Dictionary<string, object>(reader.FieldCount);
                    for (int i = 0; i < reader.FieldCount; i++)
                        row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    lubricantes.Add(row);

                    if (++contador % 100 == 0)
                        _logger.LogInformation("Procesados {Count} registros...", contador);
                }
                // reader → command → connection cerrados aquí

                var duration = DateTime.Now - startTime;
                _logger.LogInformation("Lubricantes OK. Registros={Count}, Duración={Secs:F2}s", lubricantes.Count, duration.TotalSeconds);

                return Ok(new
                {
                    success = true,
                    message = "Inventario de lubricantes obtenido correctamente",
                    totalRegistros = lubricantes.Count,
                    tiempoEjecucionSegundos = duration.TotalSeconds,
                    filtros = new { oficina = oficina ?? "TODAS", limite = limite?.ToString() ?? "SIN LÍMITE" },
                    data = lubricantes
                });
            }
            catch (OracleException ex)
            {
                var duration = DateTime.Now - startTime;
                _logger.LogError(ex, "Error Oracle en GetInventarioLubricantes después de {Secs:F2}s", duration.TotalSeconds);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al obtener el inventario de lubricantes",
                    errorType = "OracleException",
                    errorCode = ex.Number,
                    errorMessage = ex.Message,
                    tiempoEjecucionSegundos = duration.TotalSeconds
                });
            }
            catch (Exception ex)
            {
                var duration = DateTime.Now - startTime;
                _logger.LogError(ex, "Error general en GetInventarioLubricantes después de {Secs:F2}s", duration.TotalSeconds);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor",
                    errorType = ex.GetType().Name,
                    errorMessage = ex.Message,
                    tiempoEjecucionSegundos = duration.TotalSeconds
                });
            }
        }

        // -----------------------------------------------------------------------
        // GET /lubricantes-simple
        // -----------------------------------------------------------------------
        [HttpGet("lubricantes-simple")]
        public async Task<IActionResult> GetInventarioLubricantesSimple([FromQuery] int limite = 50,
            CancellationToken ct = default)
        {
            string sql = $@"
SELECT ub.secc_oficina OFICINA_ID, ofi.nombcort OFICINA,
       ub.artl_articulo ARTICULO, ar.nombre NOMBRE_LUBRICANTE,
       ub.existencia STOCK, ub.costo COSTO_UNI,
       TO_CHAR(ub.existencia*ub.costo,'999,999,999.99') VALOR_TOTAL
FROM alm_ubicacion ub
LEFT JOIN alm_articulos ar ON ub.artl_articulo=ar.articulo AND ub.artl_clase=ar.grar_clase
    AND ub.artl_codigrup=ar.grar_codigrup AND ub.artl_compania=ar.grar_compania
LEFT JOIN gen_oficina ofi ON ofi.oficina=ub.secc_oficina
WHERE ub.artl_codigrup='LUB' AND ub.existencia>0
ORDER BY ub.existencia DESC
FETCH FIRST {limite} ROWS ONLY";

            var lubricantes = new List<Dictionary<string, object>>();

            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 60 };
                await using var reader = await command.ExecuteReaderAsync(ct);

                while (await reader.ReadAsync(ct))
                {
                    var row = new Dictionary<string, object>(reader.FieldCount);
                    for (int i = 0; i < reader.FieldCount; i++)
                        row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    lubricantes.Add(row);
                }
                // reader → command → connection cerrados aquí

                return Ok(new { success = true, message = "Consulta simplificada ejecutada correctamente", totalRegistros = lubricantes.Count, data = lubricantes });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetInventarioLubricantesSimple");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // GET /oficinas
        // -----------------------------------------------------------------------
        [HttpGet("oficinas")]
        public async Task<IActionResult> GetOficinas(CancellationToken ct = default)
        {
            const string sql = @"
SELECT DISTINCT o.oficina CODIGO, o.nombcort NOMBRE_CORTO, o.nombre NOMBRE_COMPLETO
FROM gen_oficina o
WHERE EXISTS (SELECT 1 FROM alm_ubicacion ub WHERE ub.secc_oficina=o.oficina AND ub.artl_codigrup='LUB')
ORDER BY o.nombcort";

            var oficinas = new List<object>();
            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 60 };
                await using var reader = await command.ExecuteReaderAsync(ct);

                while (await reader.ReadAsync(ct))
                {
                    oficinas.Add(new
                    {
                        codigo = SafeString(reader, "CODIGO"),
                        nombreCorto = SafeString(reader, "NOMBRE_CORTO"),
                        nombreCompleto = SafeString(reader, "NOMBRE_COMPLETO")
                    });
                }
                // reader → command → connection cerrados aquí

                return Ok(new { success = true, totalOficinas = oficinas.Count, data = oficinas });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOficinas");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // -----------------------------------------------------------------------
        // POST /stock-min-max
        // -----------------------------------------------------------------------
        [HttpPost("stock-min-max")]
        public async Task<IActionResult> GetStockMinMaxForArticles(
            [FromQuery] string oficina,
            [FromBody] ArticulosStockRequest request,
            CancellationToken ct = default)
        {
            _logger.LogInformation("Consulta Min/Max para la oficina {Oficina}, {Count} artículos.", oficina, request?.Articulos?.Count ?? 0);

            if (string.IsNullOrEmpty(oficina))
                return BadRequest(new { success = false, message = "El parámetro 'oficina' es obligatorio." });
            if (request?.Articulos == null || !request.Articulos.Any())
                return BadRequest(new { success = false, message = "La lista de artículos no puede estar vacía." });

            var sanitizedArticles = request.Articulos
                .Where(a => !string.IsNullOrEmpty(a))
                .Select(a => a.Replace("'", "''"))
                .ToList();

            if (!sanitizedArticles.Any())
                return BadRequest(new { success = false, message = "La lista de artículos proporcionada no es válida." });

            var articlesInClause = string.Join(",", sanitizedArticles.Select(a => $"'{a}'"));
            var startTime = DateTime.Now;

            string sql = $@"
WITH ventas_historicas AS (
    SELECT dc.artl_articulo,
        NVL(SUM(CASE WHEN v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-3) THEN dc.cantidad ELSE 0 END),0) cant_3_meses,
        NVL(SUM(CASE WHEN v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-6) THEN dc.cantidad ELSE 0 END),0) cant_6_meses,
        NVL(SUM(CASE WHEN v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-12) THEN dc.cantidad ELSE 0 END),0) cant_12_meses
    FROM alm_detamovi dc
    LEFT JOIN ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
        AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
    WHERE dc.entrsali='S' AND v.egen_estado NOT IN ('AN') AND dc.artl_codigrup='LUB'
      AND dc.vnta_oficina=:oficina AND dc.artl_articulo IN ({articlesInClause})
      AND v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-12)
    GROUP BY dc.artl_articulo
),
prom_ventas AS (
    SELECT artl_articulo,
           ROUND(cant_3_meses/3,2) prom_mensual_3m,
           ROUND(cant_6_meses/6,2) prom_mensual_6m,
           ROUND(cant_12_meses/12,2) prom_mensual_12m
    FROM ventas_historicas
),
stock_minmax AS (
    SELECT pv.artl_articulo,
           CEIL(GREATEST(pv.prom_mensual_3m,pv.prom_mensual_6m)*0.5) stock_minimo,
           CEIL(GREATEST(pv.prom_mensual_3m,pv.prom_mensual_6m)*3) stock_maximo,
           CEIL(GREATEST(pv.prom_mensual_3m,pv.prom_mensual_6m)*1) punto_reorden,
           pv.prom_mensual_3m, pv.prom_mensual_6m, pv.prom_mensual_12m
    FROM prom_ventas pv
)
SELECT ar.articulo, ar.nombre NOMBRE_LUBRICANTE, :oficina OFICINA_ID,
       NVL(smm.stock_minimo,0) STOCK_MINIMO_SUGERIDO, NVL(smm.stock_maximo,0) STOCK_MAXIMO_SUGERIDO,
       NVL(smm.punto_reorden,0) PUNTO_REORDEN_SUGERIDO,
       NVL(smm.prom_mensual_3m,0) PROM_VENTA_3M,
       NVL(smm.prom_mensual_6m,0) PROM_VENTA_6M,
       NVL(smm.prom_mensual_12m,0) PROM_VENTA_12M
FROM alm_articulos ar
LEFT JOIN stock_minmax smm ON ar.articulo=smm.artl_articulo
WHERE ar.grar_codigrup='LUB' AND ar.articulo IN ({articlesInClause})";

            var resultados = new List<StockMinMaxResponse>();

            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 120 };
                command.Parameters.Add(new OracleParameter("oficina", OracleDbType.Varchar2) { Value = oficina });

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultados.Add(new StockMinMaxResponse
                    {
                        Articulo = SafeString(reader, "ARTICULO"),
                        NombreLubricante = SafeString(reader, "NOMBRE_LUBRICANTE"),
                        OficinaId = SafeString(reader, "OFICINA_ID"),
                        StockMinimoSugerido = SafeDecimal(reader, "STOCK_MINIMO_SUGERIDO"),
                        StockMaximoSugerido = SafeDecimal(reader, "STOCK_MAXIMO_SUGERIDO"),
                        PuntoReordenSugerido = SafeDecimal(reader, "PUNTO_REORDEN_SUGERIDO"),
                        PromVenta3M = SafeDecimal(reader, "PROM_VENTA_3M"),
                        PromVenta6M = SafeDecimal(reader, "PROM_VENTA_6M"),
                        PromVenta12M = SafeDecimal(reader, "PROM_VENTA_12M")
                    });
                }
                // reader → command → connection cerrados aquí

                var duration = DateTime.Now - startTime;
                _logger.LogInformation("Min/Max OK. Registros={Count}, Duración={Secs:F2}s", resultados.Count, duration.TotalSeconds);

                return Ok(new
                {
                    success = true,
                    message = $"Mínimos y Máximos sugeridos para {resultados.Count} artículos en oficina {oficina}.",
                    tiempoEjecucionSegundos = duration.TotalSeconds,
                    data = resultados
                });
            }
            catch (Exception ex)
            {
                var duration = DateTime.Now - startTime;
                _logger.LogError(ex, "Error en GetStockMinMaxForArticles después de {Secs:F2}s", duration.TotalSeconds);
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", errorType = ex.GetType().Name, errorMessage = ex.Message, tiempoEjecucionSegundos = duration.TotalSeconds });
            }
        }

        // -----------------------------------------------------------------------

        // -----------------------------------------------------------------------
        // GET /stock-repuestos
        // Cálculo SIEMPRE por agencia. Acepta ?grupos=LUB,FLT,INS o ?grupo=LUB (o ambos).
        // -----------------------------------------------------------------------
        [HttpGet("stock-repuestos")]
        public async Task<IActionResult> GetStockRepuestos(
            [FromQuery, Required] string oficina,
            [FromQuery] string grupos = null,
            [FromQuery] string grupo = null,
            CancellationToken ct = default)
        {
            var startTime = DateTime.Now;

            if (string.IsNullOrWhiteSpace(oficina))
                return BadRequest(new { success = false, message = "El parámetro 'oficina' es obligatorio." });

            // Acepta ?grupos=LUB,FLT,INS  o  ?grupo=LUB  (o ambos). Si no viene nada → default.
            var crudo = string.Join(",",
                new[] { grupos, grupo }.Where(g => !string.IsNullOrWhiteSpace(g)));

            if (string.IsNullOrWhiteSpace(crudo))
                crudo = "LUB,FLT,INS";

            var listaGrupos = crudo
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(g => g.ToUpperInvariant())
                .Distinct()
                .ToList();

            if (!listaGrupos.Any())
                return BadRequest(new { success = false, message = "Debe indicar al menos un grupo (ej: LUB,FLT,INS)." });

            // :P_GRUPO_0, :P_GRUPO_1, ...
            var grupoInClause = string.Join(", ", listaGrupos.Select((_, i) => $":P_GRUPO_{i}"));
            var sql = BuildStockRepuestosQuery(grupoInClause);

            _logger.LogInformation("Stock Repuestos - Oficina={Oficina}, Grupos={Grupos}", oficina, string.Join(",", listaGrupos));

            var resultados = new List<StockRepuestoResponse>();

            try
            {
                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                // BindByName es OBLIGATORIO: :P_OFICINA y :P_GRUPO_x se repiten en varios CTEs.
                await using var command = new OracleCommand(sql, connection) { CommandTimeout = 180, BindByName = true };
                command.Parameters.Add(new OracleParameter("P_OFICINA", OracleDbType.Varchar2) { Value = oficina });
                for (int i = 0; i < listaGrupos.Count; i++)
                    command.Parameters.Add(new OracleParameter($"P_GRUPO_{i}", OracleDbType.Varchar2) { Value = listaGrupos[i] });

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultados.Add(new StockRepuestoResponse
                    {
                        OficinaId = SafeString(reader, "OFICINA_ID"),
                        Oficina = SafeString(reader, "OFICINA"),
                        BodegaId = SafeString(reader, "BODEGA_ID"),
                        Bodega = SafeString(reader, "BODEGA"),
                        ClaseId = SafeString(reader, "CLASE_ID"),
                        Clase = SafeString(reader, "CLASE"),
                        GrupoId = SafeString(reader, "GRUPO_ID"),
                        Grupo = SafeString(reader, "GRUPO"),
                        Articulo = SafeString(reader, "ARTICULO"),
                        Nombre = SafeString(reader, "NOMBRE"),
                        Ubicacion = SafeString(reader, "UBICACION"),
                        LineaCompId = SafeString(reader, "LINEA_COMP_ID"),
                        LineaCompetencia = SafeString(reader, "LINEA_COMPETENCIA"),
                        Stock = SafeDecimal(reader, "STOCK"),
                        StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                        StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                        Fob = SafeDecimal(reader, "FOB"),
                        CostoUni = SafeDecimal(reader, "COSTO_UNI"),
                        CostoTotal = SafeDecimal(reader, "COSTO_TOTAL"),
                        CostoPromedio = SafeDecimal(reader, "COSTO_PROMEDIO"),
                        PrecioSinIva = SafeDecimal(reader, "PRECIO_SIN_IVA"),
                        DescuentoMaximo = SafeDecimal(reader, "DESCUENTO_MAXIMO"),
                        PrimeraFechaCompra = SafeDateTime(reader, "PRIMERA_FECHA_COMPRA"),
                        UltimaFechaCompra = SafeDateTime(reader, "ULTIMA_FECHA_COMPRA"),
                        UltimaFechaVenta = SafeDateTime(reader, "ULTIMA_FECHA_VENTA"),
                        CantVendidaUltMes = SafeDecimal(reader, "CANT_VENDIDA_ULT_MES"),
                        NumeroDeTransferencias = SafeDecimal(reader, "NUMERO_DE_TRANSFERENCIAS"),
                        CantVendida3Meses = SafeDecimal(reader, "CANT_VENDIDA_3_MESES"),
                        CantVendida6Meses = SafeDecimal(reader, "CANT_VENDIDA_6_MESES"),
                        CantVendida12Meses = SafeDecimal(reader, "CANT_VENDIDA_12_MESES"),
                        PromVentaMensual3M = SafeDecimal(reader, "PROM_VENTA_MENSUAL_3M"),
                        PromVentaMensual6M = SafeDecimal(reader, "PROM_VENTA_MENSUAL_6M"),
                        PromVentaMensual12M = SafeDecimal(reader, "PROM_VENTA_MENSUAL_12M"),
                        StockMinimoSugerido = SafeDecimal(reader, "STOCK_MINIMO_SUGERIDO"),
                        StockMaximoSugerido = SafeDecimal(reader, "STOCK_MAXIMO_SUGERIDO"),
                        PuntoReorden = SafeDecimal(reader, "PUNTO_REORDEN"),
                        EstadoStock = SafeString(reader, "ESTADO_STOCK"),
                        MesesInventarioDisponible = SafeNullableDecimal(reader, "MESES_INVENTARIO_DISPONIBLE"),
                        RotacionAnual = SafeDecimal(reader, "ROTACION_ANUAL")
                    });
                }

                var duration = DateTime.Now - startTime;
                _logger.LogInformation("StockRepuestos OK. Registros={Count}, Duración={Secs:F2}s", resultados.Count, duration.TotalSeconds);

                // Resumen accionable: qué hay que pedir
                var sugeridoPedir = resultados
                    .Where(r => r.EstadoStock == "SIN_STOCK" || r.EstadoStock == "BAJO_MINIMO")
                    .ToList();

                return Ok(new
                {
                    success = true,
                    message = $"Inventario obtenido para {resultados.Count} registros.",
                    filtros = new { oficina, grupos = string.Join(",", listaGrupos) },
                    resumen = new
                    {
                        totalArticulos = resultados.Count,
                        sinStock = resultados.Count(r => r.EstadoStock == "SIN_STOCK"),
                        bajoMinimo = resultados.Count(r => r.EstadoStock == "BAJO_MINIMO"),
                        exceso = resultados.Count(r => r.EstadoStock == "EXCESO"),
                        sinRotacion = resultados.Count(r => r.EstadoStock == "SIN_ROTACION"),
                        articulosAPedir = sugeridoPedir.Count,
                        unidadesSugeridasAPedir = sugeridoPedir.Sum(r => Math.Max(0, r.StockMaximoSugerido - r.StockDisponible))
                    },
                    tiempoEjecucionSegundos = duration.TotalSeconds,
                    data = resultados
                });
            }
            catch (Exception ex)
            {
                var duration = DateTime.Now - startTime;
                _logger.LogError(ex, "Error en GetStockRepuestos después de {Secs:F2}s", duration.TotalSeconds);
                return StatusCode(500, new { success = false, message = "Error interno del servidor.", errorType = ex.GetType().Name, errorMessage = ex.Message, tiempoEjecucionSegundos = duration.TotalSeconds });
            }
        }


        private string BuildStockRepuestosQuery(string grupoInClause) => $@"
WITH promedio_costo AS (
  SELECT artl_articulo,
         ROUND(NVL(CASE WHEN SUM(existencia)=0 THEN 0
                        ELSE SUM(existencia*costo)/SUM(existencia) END,0),2) costo_promedio
  FROM alm_ubicacion
  WHERE artl_codigrup IN ({grupoInClause})
  GROUP BY artl_articulo
),
primera_fech_compra AS (
  SELECT dc.artl_articulo, MIN(c.fechemis) fecha FROM alm_detamovi dc
  LEFT JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
    AND dc.artl_codigrup IN ({grupoInClause})
  GROUP BY dc.artl_articulo
),
ultima_fech_compra AS (
  SELECT dc.artl_articulo, MAX(c.fechemis) fecha FROM alm_detamovi dc
  LEFT JOIN com_compras c ON (c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
    AND dc.artl_codigrup IN ({grupoInClause})
  GROUP BY dc.artl_articulo
),
ultima_fech_venta AS (
  SELECT dc.artl_articulo, MAX(v.fecha) fecha FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND dc.artl_codigrup IN ({grupoInClause})
    AND dc.vnta_oficina = :P_OFICINA
  GROUP BY dc.artl_articulo
),
stock_prod AS (
  SELECT artl_compania, artl_clase, artl_codigrup, artl_articulo, secc_oficina, secc_codibode,
         pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina) stock,
         pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode) reservado
  FROM alm_ubicacion
  WHERE secc_oficina = :P_OFICINA
    AND artl_codigrup IN ({grupoInClause})
),
num_transfer AS (
  SELECT dc.artl_articulo, COUNT(*) total_transf FROM alm_detamovi dc
  LEFT JOIN alm_entrasali es ON (es.ofcn_compania=dc.ensa_compania AND es.ofcn_oficina=dc.ensa_oficina AND es.tpdc_tipodocu=dc.ensa_tipodocu AND es.numero=dc.ensa_numero)
  WHERE dc.entrsali='S' AND dc.ensa_tipodocu='TE' AND es.egen_estado NOT IN ('AN')
    AND dc.artl_codigrup IN ({grupoInClause})
  GROUP BY dc.artl_articulo
),
cant_ventas_ult_mes AS (
  SELECT dc.artl_articulo, NVL(SUM(dc.cantidad),0) cantidad FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND dc.artl_codigrup IN ({grupoInClause})
    AND dc.vnta_oficina = :P_OFICINA
    AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-1) AND v.fecha < TRUNC(SYSDATE)+1
  GROUP BY dc.artl_articulo
),
ventas_hist AS (
  SELECT dc.artl_articulo,
         NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-3)  THEN dc.cantidad ELSE 0 END),0) cant_3m,
         NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-6)  THEN dc.cantidad ELSE 0 END),0) cant_6m,
         NVL(SUM(CASE WHEN v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-12) THEN dc.cantidad ELSE 0 END),0) cant_12m
  FROM alm_detamovi dc
  LEFT JOIN ven_ventas v ON (v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL AND v.egen_estado NOT IN ('AN')
    AND dc.artl_codigrup IN ({grupoInClause})
    AND dc.vnta_oficina = :P_OFICINA
    AND v.fecha >= ADD_MONTHS(TRUNC(SYSDATE),-12)
  GROUP BY dc.artl_articulo
)
SELECT ub.secc_oficina OFICINA_ID
, ofi.nombcort OFICINA
, ub.secc_codibode BODEGA_ID
, bo.descripc BODEGA
, ub.artl_clase CLASE_ID
, cl.descripc CLASE
, ub.artl_codigrup GRUPO_ID
, gr.descripc GRUPO
, ub.artl_articulo ARTICULO
, ar.nombre NOMBRE
, ub.codiperc UBICACION
, ar.licp_codigo LINEA_COMP_ID
, lc.descrip LINEA_COMPETENCIA
, NVL(s.stock,0) STOCK
, NVL(s.reservado,0) STOCK_RESERVADO
, (NVL(s.stock,0)-NVL(s.reservado,0)) STOCK_DISPONIBLE
, NVL(ar.valorfob,0) FOB
, NVL(ub.costo,0) COSTO_UNI
, (NVL(s.stock,0)*NVL(ub.costo,0)) COSTO_TOTAL
, NVL(pc.costo_promedio,0) COSTO_PROMEDIO
, NVL(pr.precvent,0) PRECIO_SIN_IVA
, NVL(pr.porcdesc,0) DESCUENTO_MAXIMO
, pcom.fecha PRIMERA_FECHA_COMPRA
, ucom.fecha ULTIMA_FECHA_COMPRA
, uven.fecha ULTIMA_FECHA_VENTA
, NVL(cvum.cantidad,0) CANT_VENDIDA_ULT_MES
, NVL(nt.total_transf,0) NUMERO_DE_TRANSFERENCIAS
, NVL(vh.cant_3m,0)  CANT_VENDIDA_3_MESES
, NVL(vh.cant_6m,0)  CANT_VENDIDA_6_MESES
, NVL(vh.cant_12m,0) CANT_VENDIDA_12_MESES
, ROUND(NVL(vh.cant_3m,0)/3,2)   PROM_VENTA_MENSUAL_3M
, ROUND(NVL(vh.cant_6m,0)/6,2)   PROM_VENTA_MENSUAL_6M
, ROUND(NVL(vh.cant_12m,0)/12,2) PROM_VENTA_MENSUAL_12M
, CEIL(GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6) * 1) STOCK_MINIMO_SUGERIDO
, CEIL(GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6) * 2) STOCK_MAXIMO_SUGERIDO
, CEIL(GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6) * 1) PUNTO_REORDEN
, CASE
    WHEN (NVL(s.stock,0)-NVL(s.reservado,0)) <= 0 THEN 'SIN_STOCK'
    WHEN GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6) = 0 THEN 'SIN_ROTACION'
    WHEN (NVL(s.stock,0)-NVL(s.reservado,0)) <= CEIL(GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6)) THEN 'BAJO_MINIMO'
    WHEN (NVL(s.stock,0)-NVL(s.reservado,0)) >= CEIL(GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6)*2) THEN 'EXCESO'
    ELSE 'NORMAL'
  END ESTADO_STOCK
, CASE WHEN GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6) = 0 THEN NULL
       ELSE ROUND((NVL(s.stock,0)-NVL(s.reservado,0)) / GREATEST(NVL(vh.cant_3m,0)/3, NVL(vh.cant_6m,0)/6),2)
  END MESES_INVENTARIO_DISPONIBLE
, CASE WHEN NVL(s.stock,0)=0 THEN 0
       ELSE ROUND(NVL(vh.cant_12m,0)/NVL(s.stock,0),2)
  END ROTACION_ANUAL
FROM alm_ubicacion ub
LEFT JOIN alm_articulos ar ON (ub.artl_articulo=ar.articulo AND ub.artl_clase=ar.grar_clase AND ub.artl_codigrup=ar.grar_codigrup AND ub.artl_compania=ar.grar_compania)
LEFT JOIN alm_clasinve cl ON (cl.clase=ub.artl_clase)
LEFT JOIN alm_gruparti gr ON (gr.cinv_clase=ub.artl_clase AND gr.codigrup=ub.artl_codigrup)
LEFT JOIN alm_linecomp lc ON (lc.codigo=ar.licp_codigo)
LEFT JOIN promedio_costo pc ON (pc.artl_articulo=ub.artl_articulo)
LEFT JOIN ven_precdesc pr ON (pr.artl_articulo=ar.articulo AND pr.artl_clase=ar.grar_clase AND pr.artl_codigrup=ar.grar_codigrup AND pr.artl_compania=ar.grar_compania AND pr.lspr_lspr_id=1)
LEFT JOIN primera_fech_compra pcom ON (pcom.artl_articulo=ub.artl_articulo)
LEFT JOIN ultima_fech_compra ucom ON (ucom.artl_articulo=ub.artl_articulo)
LEFT JOIN ultima_fech_venta uven ON (uven.artl_articulo=ub.artl_articulo)
LEFT JOIN stock_prod s ON (s.artl_articulo=ub.artl_articulo AND s.artl_clase=ub.artl_clase AND s.artl_codigrup=ub.artl_codigrup AND s.artl_compania=ub.artl_compania AND s.secc_oficina=ub.secc_oficina AND s.secc_codibode=ub.secc_codibode)
LEFT JOIN num_transfer nt ON (nt.artl_articulo=ub.artl_articulo)
LEFT JOIN gen_oficina ofi ON (ofi.oficina=ub.secc_oficina)
LEFT JOIN alm_bodegas bo ON (bo.codibode=ub.secc_codibode)
LEFT JOIN cant_ventas_ult_mes cvum ON (cvum.artl_articulo=ub.artl_articulo)
LEFT JOIN ventas_hist vh ON (vh.artl_articulo=ub.artl_articulo)
WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')
  AND ub.secc_oficina = :P_OFICINA
  AND ub.artl_codigrup IN ({grupoInClause})
ORDER BY ub.artl_codigrup, ub.artl_articulo";

        // -----------------------------------------------------------------------
        // GET /comprasl
        // -----------------------------------------------------------------------
        [HttpGet("comprasl")]
        public async Task<IActionResult> GetComprasPorUsuario([FromQuery] string usuario = "JCATOTA",
            CancellationToken ct = default)
        {
            const string sql = @"
SELECT cc.prov_compania, cc.fechemis, cc.fechcrea, cc.fechactu,
       cc.prov_ceduruc, gp.nombre, gp.ciudad, aa.linecomp,
       aa.artl_clase, aa.grar_clase, aa.grar_codigrup, aa.articulo,
       aa.nombre AS articulo_nombre, aa.descripc,
       adm.entrsali, adm.cantidad, adm.precunit, adm.costunit,
       adm.artl_articulo, adm.valor, cc.serie, cc.numero, cc.alcance,
       cc.rowid AS compra_rowid, gp.rowid AS proveedor_rowid,
       adm.rowid AS detalle_rowid, aa.rowid AS articulo_rowid
FROM PRD.COM_COMPRAS cc
LEFT JOIN PRD.GEN_PROVEEDOR gp ON gp.cmpn_compania=cc.prov_compania AND gp.ceduruc=cc.prov_ceduruc
LEFT JOIN PRD.ALM_DETAMOVI adm ON adm.cmpr_compania=cc.prov_compania AND adm.cmpr_ceduruc=cc.prov_ceduruc
    AND adm.cmpr_serie=cc.serie AND adm.cmpr_numero=cc.numero AND adm.cmpr_alcance=cc.alcance
LEFT JOIN PRD.ALM_ARTICULOS aa ON aa.grar_compania=adm.artl_compania AND aa.grar_clase=adm.artl_clase
    AND aa.grar_codigrup=adm.artl_codigrup AND aa.articulo=adm.artl_articulo
WHERE cc.usuacrea=:usuario
ORDER BY cc.fechemis DESC";

            var compras = new List<CompraDetalles1>();

            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 300 };
                cmd.Parameters.Add(new OracleParameter("usuario", OracleDbType.Varchar2) { Value = usuario });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    compras.Add(new CompraDetalles1
                    {
                        ProvCompania = SafeNullableString(reader, "PROV_COMPANIA"),
                        FechaEmision = SafeDateTime(reader, "FECHEMIS"),
                        FechaCreacion = SafeDateTime(reader, "FECHCREA"),
                        FechaActualizacion = SafeDateTime(reader, "FECHACTU"),
                        ProvCeduruc = SafeNullableString(reader, "PROV_CEDURUC"),
                        ProveedorNombre = SafeNullableString(reader, "NOMBRE"),
                        ProveedorCiudad = SafeNullableString(reader, "CIUDAD"),
                        LineaComplemento = SafeNullableString(reader, "LINECOMP"),
                        ArtlClase = SafeNullableString(reader, "ARTL_CLASE"),
                        GrarClase = SafeNullableString(reader, "GRAR_CLASE"),
                        GrarCodigrup = SafeNullableString(reader, "GRAR_CODIGRUP"),
                        Articulo = SafeNullableString(reader, "ARTICULO"),
                        ArticuloNombre = SafeNullableString(reader, "ARTICULO_NOMBRE"),
                        Descripcion = SafeNullableString(reader, "DESCRIPC"),
                        EntrSali = SafeNullableString(reader, "ENTRSALI"),
                        Cantidad = SafeNullableDecimal(reader, "CANTIDAD"),
                        PrecioUnitario = SafeNullableDecimal(reader, "PRECUNIT"),
                        CostoUnitario = SafeNullableDecimal(reader, "COSTUNIT"),
                        ArtlArticulo = SafeNullableString(reader, "ARTL_ARTICULO"),
                        Valor = SafeNullableDecimal(reader, "VALOR"),
                        Serie = SafeNullableString(reader, "SERIE"),
                        Numero = SafeNullableString(reader, "NUMERO"),
                        Alcance = SafeNullableString(reader, "ALCANCE"),
                        CompraRowId = SafeNullableString(reader, "COMPRA_ROWID"),
                        ProveedorRowId = SafeNullableString(reader, "PROVEEDOR_ROWID"),
                        DetalleRowId = SafeNullableString(reader, "DETALLE_ROWID"),
                        ArticuloRowId = SafeNullableString(reader, "ARTICULO_ROWID")
                    });
                }
                // reader → cmd → conn cerrados aquí

                return Ok(new { total = compras.Count, usuario, data = compras });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetComprasPorUsuario");
                return StatusCode(500, new { message = "Error al consultar las compras", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        // HELPERS INTERNOS ADICIONALES
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Versión nullable de SafeString — devuelve null (no string.Empty) si es DBNull.
        /// Útil para modelos que tienen string? como tipo.
        /// </summary>
        private static string? SafeNullableString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? null : reader.GetString(ord);
        }

        

        [HttpGet("inventario-agencia22")]
        public async Task<IActionResult> GetInventarioAgencia22(
            [FromQuery, Required] string oficina_id,
            [FromQuery] string? bodega_id = null,
            [FromQuery] string? clase_id = null,
            [FromQuery] string? grupo_id = null,
            [FromQuery] string? articulo = null,
            [FromQuery] bool solo_con_stock = false,
            [FromQuery] int page = 1,
            [FromQuery] int page_size = 2000,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(oficina_id))
                return BadRequest(new { success = false, mensaje = "El parámetro 'oficina_id' es obligatorio." });

            if (page < 1) page = 1;
            if (page_size < 1) page_size = 500;
            if (page_size > 2000) page_size = 2000;

            var offsetRows = (page - 1) * page_size;

            try
            {
                var resultado = new List<InventarioUnaAgenciaDto>();

                await using var connection = CreateConnection();
                await connection.OpenAsync(ct);

                // ── COUNT: usa las funciones Oracle directamente (stock_prod es un CTE,
                //           no existe como tabla real fuera del WITH principal) ──────────
                var sqlCount = @"
                    SELECT COUNT(*)
                    FROM   alm_ubicacion ub
                    WHERE  SUBSTR(ub.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
                      AND  ub.secc_oficina      = :P_OFICINA_ID
                      AND  (:P_BODEGA_ID IS NULL OR ub.secc_codibode  = :P_BODEGA_ID)
                      AND  (:P_CLASE_ID  IS NULL OR ub.artl_clase     = :P_CLASE_ID)
                      AND  (:P_GRUPO_ID  IS NULL OR ub.artl_codigrup  = :P_GRUPO_ID)
                      AND  (:P_ARTICULO  IS NULL OR ub.artl_articulo LIKE :P_ARTICULO)
                      AND  (:P_SOLO_STOCK = 0 OR (
                               pkgeneral.f_articulo_existencia(
                                   ub.artl_compania, ub.artl_clase, ub.artl_codigrup,
                                   ub.artl_articulo, SYSDATE, ub.secc_oficina)
                             - pkgventas.f_articulo_reservado(
                                   ub.artl_compania, ub.artl_clase, ub.artl_codigrup,
                                   ub.artl_articulo, ub.secc_oficina, ub.secc_codibode)
                           ) > 0)";

                await using var cmdCount = new OracleCommand(sqlCount, connection) { BindByName = true };
                cmdCount.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficina_id.Trim()));
                cmdCount.Parameters.Add(new OracleParameter("P_BODEGA_ID", string.IsNullOrWhiteSpace(bodega_id) ? (object)DBNull.Value : bodega_id.Trim()));
                cmdCount.Parameters.Add(new OracleParameter("P_CLASE_ID", string.IsNullOrWhiteSpace(clase_id) ? (object)DBNull.Value : clase_id.Trim()));
                cmdCount.Parameters.Add(new OracleParameter("P_GRUPO_ID", string.IsNullOrWhiteSpace(grupo_id) ? (object)DBNull.Value : grupo_id.Trim()));
                cmdCount.Parameters.Add(new OracleParameter("P_ARTICULO", string.IsNullOrWhiteSpace(articulo) ? (object)DBNull.Value : $"%{articulo.Trim()}%"));
                cmdCount.Parameters.Add(new OracleParameter("P_SOLO_STOCK", solo_con_stock ? 1 : 0));

                var totalRegistros = Convert.ToInt32(await cmdCount.ExecuteScalarAsync(ct));

                var sql = @"
WITH promedio_costo AS (
    SELECT  artl_articulo,
            ROUND(NVL(
                CASE WHEN SUM(existencia) = 0 THEN 0
                     ELSE SUM(existencia * costo) / SUM(existencia)
                END, 0), 2) costo_promedio
    FROM    alm_ubicacion
    GROUP BY artl_articulo
),
primera_fech_compra AS (
    SELECT  dc.artl_articulo,
            MIN(c.fechemis) fecha
    FROM    alm_detamovi dc
    LEFT JOIN com_compras c
           ON (    c.prov_compania = dc.cmpr_compania
               AND c.prov_ceduruc = dc.cmpr_ceduruc
               AND c.serie        = dc.cmpr_serie
               AND c.numero       = dc.cmpr_numero
               AND c.alcance      = dc.cmpr_alcance)
    WHERE   dc.entrsali    = 'E'
      AND   dc.cmpr_numero IS NOT NULL
      AND   c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
ultima_fech_compra AS (
    SELECT  dc.artl_articulo,
            MAX(c.fechemis) fecha
    FROM    alm_detamovi dc
    LEFT JOIN com_compras c
           ON (    c.prov_compania = dc.cmpr_compania
               AND c.prov_ceduruc = dc.cmpr_ceduruc
               AND c.serie        = dc.cmpr_serie
               AND c.numero       = dc.cmpr_numero
               AND c.alcance      = dc.cmpr_alcance)
    WHERE   dc.entrsali    = 'E'
      AND   dc.cmpr_numero IS NOT NULL
      AND   c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
ultima_fech_venta AS (
    SELECT  dc.artl_articulo,
            MAX(v.fecha) fecha
    FROM    alm_detamovi dc
    LEFT JOIN ven_ventas v
           ON (    v.ofcn_compania = dc.vnta_compania
               AND v.ofcn_oficina  = dc.vnta_oficina
               AND v.serie         = dc.vnta_serie
               AND v.numero        = dc.vnta_numero
               AND v.tpcm_tipocomp = dc.vnta_tipocomp)
    WHERE   dc.entrsali    = 'S'
      AND   dc.vnta_numero IS NOT NULL
      AND   dc.vnta_serie  IS NOT NULL
      AND   v.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
stock_prod AS (
    SELECT  artl_compania,
            artl_clase,
            artl_codigrup,
            artl_articulo,
            secc_oficina,
            secc_codibode,
            pkgeneral.f_articulo_existencia(
                artl_compania, artl_clase, artl_codigrup, artl_articulo,
                SYSDATE, secc_oficina)                                         stock,
            pkgventas.f_articulo_reservado(
                artl_compania, artl_clase, artl_codigrup, artl_articulo,
                secc_oficina, secc_codibode)                                   reservado
    FROM    alm_ubicacion
),
num_transfer AS (
    SELECT  dc.artl_articulo,
            COUNT(*) total_transf
    FROM    alm_detamovi dc
    LEFT JOIN alm_entrasali es
           ON (    es.ofcn_compania = dc.ensa_compania
               AND es.ofcn_oficina  = dc.ensa_oficina
               AND es.tpdc_tipodocu = dc.ensa_tipodocu
               AND es.numero        = dc.ensa_numero)
    WHERE   dc.entrsali     = 'S'
      AND   dc.ensa_tipodocu = 'TE'
      AND   es.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
),
cant_ventas_ult_mes AS (
    SELECT  dc.artl_articulo,
            dc.vnta_oficina,
            NVL(SUM(dc.cantidad), 0) cantidad
    FROM    alm_detamovi dc
    LEFT JOIN ven_ventas v
           ON (    v.ofcn_compania = dc.vnta_compania
               AND v.ofcn_oficina  = dc.vnta_oficina
               AND v.serie         = dc.vnta_serie
               AND v.numero        = dc.vnta_numero
               AND v.tpcm_tipocomp = dc.vnta_tipocomp)
    WHERE   dc.entrsali    = 'S'
      AND   dc.vnta_numero IS NOT NULL
      AND   dc.vnta_serie  IS NOT NULL
      AND   v.egen_estado NOT IN ('AN')
      AND   v.fecha >= ADD_MONTHS(TRUNC(SYSDATE), -1)
      AND   v.fecha <  TRUNC(SYSDATE) + 1
    GROUP BY dc.artl_articulo, dc.vnta_oficina
),
base AS (
    SELECT  ub.secc_oficina                                 OFICINA_ID,
            ofi.nombcort                                    OFICINA,
            ub.secc_codibode                                BODEGA_ID,
            bo.descripc                                     BODEGA,
            ub.artl_clase                                   CLASE_ID,
            cl.descripc                                     CLASE,
            ub.artl_codigrup                                GRUPO_ID,
            gr.descripc                                     GRUPO,
            ub.artl_articulo                                ARTICULO,
            ar.nombre                                       NOMBRE,
            ub.codiperc                                     UBICACION,
            ar.licp_codigo                                  LINEA_COMP_ID,
            lc.descrip                                      LINEA_COMPETENCIA,
            NVL(s.stock, 0)                                 STOCK,
            NVL(s.reservado, 0)                             STOCK_RESERVADO,
            (NVL(s.stock, 0) - NVL(s.reservado, 0))        STOCK_DISPONIBLE,
            ar.valorfob                                     FOB,
            ub.costo                                        COSTO_UNI,
            (NVL(s.stock, 0) * ub.costo)                   COSTO_TOTAL,
            pc.costo_promedio                               COSTO_PROMEDIO,
            pr.precvent                                     PRECIO_SIN_IVA,
            pr.porcdesc                                     DESCUENTO_MAXIMO,
            pcom.fecha                                      PRIMERA_FECHA_COMPRA,
            ucom.fecha                                      ULTIMA_FECHA_COMPRA,
            uven.fecha                                      ULTIMA_FECHA_VENTA,
            NVL(cvum.cantidad, 0)                           CANT_VENDIDA_ULT_MES,
            NVL(nt.total_transf, 0)                         NUMERO_DE_TRANSFERENCIAS
    FROM    alm_ubicacion          ub
    LEFT JOIN alm_articulos        ar   ON (    ub.artl_articulo  = ar.articulo
                                            AND ub.artl_clase     = ar.grar_clase
                                            AND ub.artl_codigrup  = ar.grar_codigrup
                                            AND ub.artl_compania  = ar.grar_compania)
    LEFT JOIN alm_clasinve         cl   ON  cl.clase              = ub.artl_clase
    LEFT JOIN alm_gruparti         gr   ON (    gr.cinv_clase     = ub.artl_clase
                                            AND gr.codigrup       = ub.artl_codigrup)
    LEFT JOIN alm_linecomp         lc   ON  lc.codigo             = ar.licp_codigo
    LEFT JOIN promedio_costo        pc   ON  pc.artl_articulo     = ub.artl_articulo
    LEFT JOIN ven_precdesc          pr   ON (    pr.artl_articulo = ar.articulo
                                            AND pr.artl_clase     = ar.grar_clase
                                            AND pr.artl_codigrup  = ar.grar_codigrup
                                            AND pr.artl_compania  = ar.grar_compania
                                            AND pr.lspr_lspr_id   = 1)
    LEFT JOIN primera_fech_compra  pcom ON  pcom.artl_articulo   = ub.artl_articulo
    LEFT JOIN ultima_fech_compra   ucom ON  ucom.artl_articulo   = ub.artl_articulo
    LEFT JOIN ultima_fech_venta    uven ON  uven.artl_articulo   = ub.artl_articulo
    LEFT JOIN stock_prod             s   ON (    s.artl_articulo  = ub.artl_articulo
                                            AND s.artl_clase      = ub.artl_clase
                                            AND s.artl_codigrup   = ub.artl_codigrup
                                            AND s.artl_compania   = ub.artl_compania
                                            AND s.secc_oficina    = ub.secc_oficina
                                            AND s.secc_codibode   = ub.secc_codibode)
    LEFT JOIN num_transfer            nt  ON  nt.artl_articulo   = ub.artl_articulo
    LEFT JOIN gen_oficina            ofi ON  ofi.oficina          = ub.secc_oficina
    LEFT JOIN alm_bodegas            bo  ON  bo.codibode          = ub.secc_codibode
    LEFT JOIN cant_ventas_ult_mes   cvum ON (    cvum.artl_articulo = ub.artl_articulo
                                            AND  cvum.vnta_oficina  = ub.secc_oficina)
    WHERE   SUBSTR(ub.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
      AND   ub.secc_oficina = :P_OFICINA_ID
      AND   (:P_BODEGA_ID IS NULL OR ub.secc_codibode  = :P_BODEGA_ID)
      AND   (:P_CLASE_ID  IS NULL OR ub.artl_clase     = :P_CLASE_ID)
      AND   (:P_GRUPO_ID  IS NULL OR ub.artl_codigrup  = :P_GRUPO_ID)
      AND   (:P_ARTICULO  IS NULL OR ub.artl_articulo LIKE :P_ARTICULO)
      AND   (:P_SOLO_STOCK = 0 OR (NVL(s.stock, 0) - NVL(s.reservado, 0)) > 0)
)
SELECT  b.*
FROM    base b
ORDER BY b.ARTICULO, b.BODEGA_ID
OFFSET :P_OFFSET ROWS FETCH NEXT :P_PAGE_SIZE ROWS ONLY";

                await using var command = new OracleCommand(sql, connection)
                {
                    CommandTimeout = 300,
                    BindByName = true
                };

                command.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficina_id.Trim()));
                command.Parameters.Add(new OracleParameter("P_BODEGA_ID", string.IsNullOrWhiteSpace(bodega_id) ? (object)DBNull.Value : bodega_id.Trim()));
                command.Parameters.Add(new OracleParameter("P_CLASE_ID", string.IsNullOrWhiteSpace(clase_id) ? (object)DBNull.Value : clase_id.Trim()));
                command.Parameters.Add(new OracleParameter("P_GRUPO_ID", string.IsNullOrWhiteSpace(grupo_id) ? (object)DBNull.Value : grupo_id.Trim()));
                command.Parameters.Add(new OracleParameter("P_ARTICULO", string.IsNullOrWhiteSpace(articulo) ? (object)DBNull.Value : $"%{articulo.Trim()}%"));
                command.Parameters.Add(new OracleParameter("P_SOLO_STOCK", solo_con_stock ? 1 : 0));
                command.Parameters.Add(new OracleParameter("P_OFFSET", offsetRows));
                command.Parameters.Add(new OracleParameter("P_PAGE_SIZE", page_size));

                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(new InventarioUnaAgenciaDto
                    {
                        OficinaId = SafeString(reader, "OFICINA_ID"),
                        Oficina = SafeString(reader, "OFICINA"),
                        BodegaId = SafeString(reader, "BODEGA_ID"),
                        Bodega = SafeString(reader, "BODEGA"),
                        ClaseId = SafeString(reader, "CLASE_ID"),
                        Clase = SafeString(reader, "CLASE"),
                        GrupoId = SafeString(reader, "GRUPO_ID"),
                        Grupo = SafeString(reader, "GRUPO"),
                        Articulo = SafeString(reader, "ARTICULO"),
                        Nombre = SafeString(reader, "NOMBRE"),
                        Ubicacion = SafeString(reader, "UBICACION"),
                        LineaCompId = SafeString(reader, "LINEA_COMP_ID"),
                        LineaCompetencia = SafeString(reader, "LINEA_COMPETENCIA"),
                        Stock = SafeDecimal(reader, "STOCK"),
                        StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                        StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                        Fob = SafeNullableDecimal(reader, "FOB"),
                        CostoUnitario = SafeNullableDecimal(reader, "COSTO_UNI"),
                        CostoTotal = SafeNullableDecimal(reader, "COSTO_TOTAL"),
                        CostoPromedio = SafeNullableDecimal(reader, "COSTO_PROMEDIO"),
                        PrecioSinIva = SafeDecimal(reader, "PRECIO_SIN_IVA"),
                        DescuentoMaximo = SafeDecimal(reader, "DESCUENTO_MAXIMO"),
                        PrimeraFechaCompra = SafeDateTime(reader, "PRIMERA_FECHA_COMPRA"),
                        UltimaFechaCompra = SafeDateTime(reader, "ULTIMA_FECHA_COMPRA"),
                        UltimaFechaVenta = SafeDateTime(reader, "ULTIMA_FECHA_VENTA"),
                        CantVendidaUltMes = SafeDecimal(reader, "CANT_VENDIDA_ULT_MES"),
                        NumeroTransferencias = SafeInt(reader, "NUMERO_DE_TRANSFERENCIAS"),
                    });
                }

                return Ok(new
                {
                    success = true,
                    oficina = oficina_id,
                    pagina = page,
                    tamano_pagina = page_size,
                    total_registros = totalRegistros,
                    total = resultado.Count,
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioAgencia oficina={OficinaId}", oficina_id);
                return StatusCode(500, new { success = false, mensaje = "Error de base de datos al obtener el inventario.", detalle = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioAgencia oficina={OficinaId}", oficina_id);
                return StatusCode(500, new { success = false, mensaje = "Error interno del servidor.", detalle = ex.Message });
            }
        }

        [HttpGet("inventario-agencia")]
        public async Task<IActionResult> GetInventarioAgencia(
    [FromQuery, Required] string oficina_id,
    [FromQuery] string? bodega_id = null,
    [FromQuery] string? clase_id = null,
    [FromQuery] string? grupo_id = null,
    [FromQuery] string? articulo = null,
    [FromQuery] bool solo_con_stock = false,
    [FromQuery] int page = 1,
    [FromQuery] int page_size = 2000,
    CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(oficina_id))
                return BadRequest(new { success = false, mensaje = "El parámetro 'oficina_id' es obligatorio." });

            if (page < 1) page = 1;
            if (page_size < 1) page_size = 500;
            if (page_size > 2000) page_size = 2000;

            var offsetRows = (page - 1) * page_size;

            try
            {
                var resultado = new List<InventarioUnaAgenciaDto>();

                await using var connection = CreateOracleConnection();
                await connection.OpenAsync(ct);

                // ── Filtros compartidos ──────────────────────────────────────────────
                const string whereBase = @"
            WHERE  OFICINA_ID = :P_OFICINA_ID
              AND  (:P_BODEGA_ID  IS NULL OR BODEGA_ID  = :P_BODEGA_ID)
              AND  (:P_CLASE_ID   IS NULL OR CLASE_ID   = :P_CLASE_ID)
              AND  (:P_GRUPO_ID   IS NULL OR GRUPO_ID   = :P_GRUPO_ID)
              AND  (:P_ARTICULO   IS NULL OR ARTICULO  LIKE :P_ARTICULO)
              AND  (:P_SOLO_STOCK = 0     OR STOCK_DISPONIBLE > 0)";

                // ── COUNT ────────────────────────────────────────────────────────────
                var sqlCount = $"SELECT COUNT(*) FROM VW_INVENTARIO_REPUESTOS {whereBase}";

                await using var cmdCount = new OracleCommand(sqlCount, connection) { BindByName = true };
                AgregarParametros(cmdCount, oficina_id, bodega_id, clase_id, grupo_id, articulo, solo_con_stock);

                var totalRegistros = Convert.ToInt32(await cmdCount.ExecuteScalarAsync(ct));

                // ── DATA ─────────────────────────────────────────────────────────────
                var sqlData = $@"
            SELECT *
            FROM   VW_INVENTARIO_REPUESTOS
            {whereBase}
            ORDER  BY ARTICULO, BODEGA_ID
            OFFSET :P_OFFSET ROWS FETCH NEXT :P_PAGE_SIZE ROWS ONLY";

                await using var command = new OracleCommand(sqlData, connection)
                {
                    CommandTimeout = 300,
                    BindByName = true
                };
                AgregarParametros(command, oficina_id, bodega_id, clase_id, grupo_id, articulo, solo_con_stock);
                command.Parameters.Add(new OracleParameter("P_OFFSET", offsetRows));
                command.Parameters.Add(new OracleParameter("P_PAGE_SIZE", page_size));

                await using var reader = await command.ExecuteReaderAsync(ct);

                // Detectar columnas disponibles en la vista
                var columnasReales = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < reader.FieldCount; i++)
                    columnasReales.Add(reader.GetName(i));

                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(new InventarioUnaAgenciaDto
                    {
                        OficinaId = SafeString(reader, "OFICINA_ID"),
                        Oficina = SafeString(reader, "OFICINA"),
                        BodegaId = SafeString(reader, "BODEGA_ID"),
                        Bodega = SafeString(reader, "BODEGA"),
                        ClaseId = SafeString(reader, "CLASE_ID"),
                        Clase = SafeString(reader, "CLASE"),
                        GrupoId = SafeString(reader, "GRUPO_ID"),
                        Grupo = SafeString(reader, "GRUPO"),
                        Articulo = SafeString(reader, "ARTICULO"),
                        Nombre = SafeString(reader, "NOMBRE"),
                        Ubicacion = SafeString(reader, "UBICACION"),
                        LineaCompId = SafeString(reader, "LINEA_COMP_ID"),
                        LineaCompetencia = SafeString(reader, "LINEA_COMPETENCIA"),
                        Stock = SafeDecimal(reader, "STOCK"),
                        StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                        StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                        Fob = SafeNullableDecimal(reader, "FOB"),
                        CostoUnitario = SafeNullableDecimal(reader, "COSTO_UNI"),
                        CostoTotal = SafeNullableDecimal(reader, "COSTO_TOTAL"),
                        CostoPromedio = SafeNullableDecimal(reader, "COSTO_PROMEDIO"),
                        PrecioSinIva = SafeDecimal(reader, "PRECIO_SIN_IVA"),
                        // Columnas que la vista puede no traer → null automático
                        DescuentoMaximo = columnasReales.Contains("DESCUENTO_MAXIMO") ? SafeDecimal(reader, "DESCUENTO_MAXIMO") : 0,
                        PrimeraFechaCompra = columnasReales.Contains("PRIMERA_FECHA_COMPRA") ? SafeDateTime(reader, "PRIMERA_FECHA_COMPRA") : null,
                        UltimaFechaCompra = columnasReales.Contains("ULTIMA_FECHA_COMPRA") ? SafeDateTime(reader, "ULTIMA_FECHA_COMPRA") : null,
                        UltimaFechaVenta = columnasReales.Contains("ULTIMA_FECHA_VENTA") ? SafeDateTime(reader, "ULTIMA_FECHA_VENTA") : null,
                        CantVendidaUltMes = columnasReales.Contains("CANT_VENDIDA_ULT_MES") ? SafeDecimal(reader, "CANT_VENDIDA_ULT_MES") : 0,
                        NumeroTransferencias = columnasReales.Contains("NUMERO_DE_TRANSFERENCIAS") ? SafeInt(reader, "NUMERO_DE_TRANSFERENCIAS") : 0,
                    });
                }

                return Ok(new
                {
                    success = true,
                    oficina = oficina_id,
                    pagina = page,
                    tamano_pagina = page_size,
                    total_registros = totalRegistros,
                    total = resultado.Count,
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetInventarioAgencia oficina={OficinaId}", oficina_id);
                return StatusCode(500, new { success = false, mensaje = "Error de base de datos.", detalle = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetInventarioAgencia oficina={OficinaId}", oficina_id);
                return StatusCode(500, new { success = false, mensaje = "Error interno del servidor.", detalle = ex.Message });
            }
        }

        // ── Helper: parámetros comunes reutilizados en COUNT y DATA ─────────────────
        private static void AgregarParametros(
            OracleCommand cmd,
            string oficina_id, string? bodega_id, string? clase_id,
            string? grupo_id, string? articulo, bool solo_con_stock)
        {
            cmd.Parameters.Add(new OracleParameter("P_OFICINA_ID", oficina_id.Trim()));
            cmd.Parameters.Add(new OracleParameter("P_BODEGA_ID", string.IsNullOrWhiteSpace(bodega_id) ? (object)DBNull.Value : bodega_id.Trim()));
            cmd.Parameters.Add(new OracleParameter("P_CLASE_ID", string.IsNullOrWhiteSpace(clase_id) ? (object)DBNull.Value : clase_id.Trim()));
            cmd.Parameters.Add(new OracleParameter("P_GRUPO_ID", string.IsNullOrWhiteSpace(grupo_id) ? (object)DBNull.Value : grupo_id.Trim()));
            cmd.Parameters.Add(new OracleParameter("P_ARTICULO", string.IsNullOrWhiteSpace(articulo) ? (object)DBNull.Value : $"%{articulo.Trim()}%"));
            cmd.Parameters.Add(new OracleParameter("P_SOLO_STOCK", solo_con_stock ? 1 : 0));
        }


        // -----------------------------------------------------------------------
        // MAPPERS (usan los helpers Safe* — cero acceso directo a reader["CAMPO"])
        // -----------------------------------------------------------------------
        private static InventarioRepuestosModel1 MapearInventarioModel1(OracleDataReader reader) =>
            new InventarioRepuestosModel1
            {
                OficinaId = SafeString(reader, "OFICINA_ID"),
                Oficina = SafeString(reader, "OFICINA"),
                BodegaId = SafeString(reader, "BODEGA_ID"),
                Bodega = SafeString(reader, "BODEGA"),
                ClaseId = SafeString(reader, "CLASE_ID"),
                Clase = SafeString(reader, "CLASE"),
                GrupoId = SafeString(reader, "GRUPO_ID"),
                Grupo = SafeString(reader, "GRUPO"),
                Articulo = SafeString(reader, "ARTICULO"),
                Nombre = SafeString(reader, "NOMBRE"),
                Ubicacion = SafeString(reader, "UBICACION"),
                LineaCompId = SafeString(reader, "LINEA_COMP_ID"),
                LineaCompetencia = SafeString(reader, "LINEA_COMPETENCIA"),
                Stock = SafeDecimal(reader, "STOCK"),
                StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                Fob = SafeDecimal(reader, "FOB"),
                CostoUnitario = SafeDecimal(reader, "COSTO_UNI"),
                CostoTotal = SafeDecimal(reader, "COSTO_TOTAL"),
                CostoPromedio = SafeDecimal(reader, "COSTO_PROMEDIO"),
                PrecioSinIva = SafeDecimal(reader, "PRECIO_SIN_IVA"),
                DescuentoMaximo = SafeDecimal(reader, "DESCUENTO_MAXIMO"),
                PrimeraFechaCompra = SafeDateTime(reader, "PRIMERA_FECHA_COMPRA"),
                UltimaFechaCompra = SafeDateTime(reader, "ULTIMA_FECHA_COMPRA"),
                UltimaFechaVenta = SafeDateTime(reader, "ULTIMA_FECHA_VENTA"),
                CantidadVendidaUltimoMes = SafeDecimal(reader, "CANT_VENDIDA_ULT_MES"),
                NumeroDeTransferencias = SafeDecimal(reader, "NUMERO_DE_TRANSFERENCIAS")
            };

        private static InventarioRepuestosModel2 MapearInventarioModel2(OracleDataReader reader) =>
            new InventarioRepuestosModel2
            {
                OficinaId = SafeString(reader, "OFICINA_ID"),
                Oficina = SafeString(reader, "OFICINA"),
                BodegaId = SafeString(reader, "BODEGA_ID"),
                Bodega = SafeString(reader, "BODEGA"),
                ClaseId = SafeString(reader, "CLASE_ID"),
                Clase = SafeString(reader, "CLASE"),
                GrupoId = SafeString(reader, "GRUPO_ID"),
                Grupo = SafeString(reader, "GRUPO"),
                Articulo = SafeString(reader, "ARTICULO"),
                Nombre = SafeString(reader, "NOMBRE"),
                Ubicacion = SafeString(reader, "UBICACION"),
                LineaCompId = SafeString(reader, "LINEA_COMP_ID"),
                LineaCompetencia = SafeString(reader, "LINEA_COMPETENCIA"),
                Stock = SafeDecimal(reader, "STOCK"),
                StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                Fob = SafeDecimal(reader, "FOB"),
                CostoUnitario = SafeDecimal(reader, "COSTO_UNI"),
                CostoTotal = SafeDecimal(reader, "COSTO_TOTAL"),
                CostoPromedio = SafeDecimal(reader, "COSTO_PROMEDIO"),
                PrecioSinIva = SafeDecimal(reader, "PRECIO_SIN_IVA"),
                DescuentoMaximo = SafeDecimal(reader, "DESCUENTO_MAXIMO"),
                PrimeraFechaCompra = SafeDateTime(reader, "PRIMERA_FECHA_COMPRA"),
                UltimaFechaCompra = SafeDateTime(reader, "ULTIMA_FECHA_COMPRA"),
                UltimaFechaVenta = SafeDateTime(reader, "ULTIMA_FECHA_VENTA"),
                CantidadVendidaUltimoMes = SafeDecimal(reader, "CANT_VENDIDA_ULT_MES"),
                NumeroDeTransferencias = SafeDecimal(reader, "NUMERO_DE_TRANSFERENCIAS")
            };

        /// <summary>
        /// CORRECCIÓN CRÍTICA: el original usaba reader["COLUMNA"] ?? 0 que NO funciona con DBNull.
        /// Ahora usa SafeDecimal/SafeString que verifican IsDBNull explícitamente.
        /// </summary>
        private static InventarioRepuestosModel MapearInventario(OracleDataReader reader) =>
            new InventarioRepuestosModel
            {
                OficinaId = SafeString(reader, "OFICINA_ID"),
                Oficina = SafeString(reader, "OFICINA"),
                BodegaId = SafeString(reader, "BODEGA_ID"),
                Bodega = SafeString(reader, "BODEGA"),
                ClaseId = SafeString(reader, "CLASE_ID"),
                Clase = SafeString(reader, "CLASE"),
                GrupoId = SafeString(reader, "GRUPO_ID"),
                Grupo = SafeString(reader, "GRUPO"),
                Articulo = SafeString(reader, "ARTICULO"),
                Nombre = SafeString(reader, "NOMBRE"),
                Ubicacion = SafeString(reader, "UBICACION"),
                LineaCompId = SafeString(reader, "LINEA_COMP_ID"),
                LineaCompetencia = SafeString(reader, "LINEA_COMPETENCIA"),
                Stock = SafeDecimal(reader, "STOCK"),
                StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                Fob = SafeDecimal(reader, "FOB"),
                CostoUnitario = SafeDecimal(reader, "COSTO_UNI"),
                CostoTotal = SafeDecimal(reader, "COSTO_TOTAL"),
                CostoPromedio = SafeDecimal(reader, "COSTO_PROMEDIO"),
                PrecioSinIva = SafeDecimal(reader, "PRECIO_SIN_IVA"),
                DescuentoMaximo = SafeDecimal(reader, "DESCUENTO_MAXIMO"),
                PrimeraFechaCompra = SafeDateTime(reader, "PRIMERA_FECHA_COMPRA"),
                UltimaFechaCompra = SafeDateTime(reader, "ULTIMA_FECHA_COMPRA"),
                UltimaFechaVenta = SafeDateTime(reader, "ULTIMA_FECHA_VENTA"),
                VentasUltimoMes = SafeDecimal(reader, "CANT_VENDIDA_ULT_MES"),
                NumeroTransferencias = SafeInt(reader, "NUMERO_DE_TRANSFERENCIAS")
            };

        private static TransferenciaModel1 MapearTransferenciaModel1(OracleDataReader reader) =>
            new TransferenciaModel1
            {
                Numero = SafeDecimal(reader, "NUMERO"),
                TipoDocumento = SafeString(reader, "TPDC_TIPODOCU"),
                Fecha = SafeDateTime(reader, "FECHA") ?? DateTime.MinValue,
                Estado = SafeString(reader, "EGEN_ESTADO"),
                UsuarioCreacion = SafeString(reader, "USUACREA"),
                OficinaOrigenCodigo = SafeString(reader, "OFCN_OFICINA"),
                OficinaOrigenNombre = SafeString(reader, "OFICINA_ORIGEN"),
                OficinaDestinoCodigo = SafeString(reader, "OFCN_OFICINA_DEST"),
                OficinaDestinoNombre = SafeString(reader, "OFICINA_DESTINO"),
                CantidadSolicitada = SafeDecimal(reader, "CANTSOLI"),
                Articulo = SafeString(reader, "ARTICULO"),
                NombreArticulo = SafeString(reader, "NOMBRE"),
                Stock = SafeDecimal(reader, "STOCK"),
                StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
                StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE"),
                Ubicacion = SafeString(reader, "UBICACION"),
                CantidadVendidaUltimoMes = SafeDecimal(reader, "CANT_VENDIDA_ULT_MES"),
                MovimientosTipo = SafeString(reader, "MOVIMIENTOS_TIPO"),
                MovimientosUsuario = SafeString(reader, "MOVIMIENTOS_USUARIO"),
                MovimientosFecha = SafeString(reader, "MOVIMIENTOS_FECHA"),
                MovimientosCantidad = SafeString(reader, "MOVIMIENTOS_CANTIDAD"),
                MovimientosOficina = SafeString(reader, "MOVIMIENTOS_OFICINA"),
                TotalMovimientos = SafeInt(reader, "TOTAL_MOVIMIENTOS")
            };

        private static InventarioBasicoModel MapearInventarioBasico(OracleDataReader reader) =>
            new InventarioBasicoModel
            {
                ClaseId = SafeNullableString(reader, "CLASE_ID"),
                Clase = SafeNullableString(reader, "CLASE"),
                GrupoId = SafeNullableString(reader, "GRUPO_ID"),
                Grupo = SafeNullableString(reader, "GRUPO"),
                Articulo = SafeNullableString(reader, "ARTICULO"),
                Nombre = SafeNullableString(reader, "NOMBRE"),
                Ubicacion = null,
                LineaCompId = null,
                LineaCompetencia = null
            };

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

        // -----------------------------------------------------------------------
        // SQL builders
        // -----------------------------------------------------------------------
        private string ObtenerConsultaBaseInventario() => @"
SELECT ub.secc_oficina OFICINA_ID, ofi.nombcort OFICINA,
       ub.secc_codibode BODEGA_ID, bo.descripc BODEGA,
       ub.artl_clase CLASE_ID, cl.descripc CLASE,
       ub.artl_codigrup GRUPO_ID, gr.descripc GRUPO,
       ub.artl_articulo ARTICULO, ar.nombre NOMBRE,
       ub.codiperc UBICACION, ar.licp_codigo LINEA_COMP_ID, lc.descrip LINEA_COMPETENCIA,
       NVL(s.stock,0) STOCK, NVL(s.reservado,0) STOCK_RESERVADO,
       (NVL(s.stock,0)-NVL(s.reservado,0)) STOCK_DISPONIBLE,
       NVL(ar.valorfob,0) FOB, NVL(ub.costo,0) COSTO_UNI,
       (NVL(s.stock,0)*NVL(ub.costo,0)) COSTO_TOTAL,
       NVL(pc.costo_promedio,0) COSTO_PROMEDIO,
       NVL(pr.precvent,0) PRECIO_SIN_IVA, NVL(pr.porcdesc,0) DESCUENTO_MAXIMO,
       pcom.fecha PRIMERA_FECHA_COMPRA, ucom.fecha ULTIMA_FECHA_COMPRA,
       uven.fecha ULTIMA_FECHA_VENTA,
       NVL(cvum.cantidad,0) CANT_VENDIDA_ULT_MES,
       NVL(nt.total_transf,0) NUMERO_DE_TRANSFERENCIAS
FROM alm_ubicacion ub
LEFT JOIN alm_articulos ar ON ub.artl_articulo=ar.articulo AND ub.artl_clase=ar.grar_clase
    AND ub.artl_codigrup=ar.grar_codigrup AND ub.artl_compania=ar.grar_compania
LEFT JOIN alm_clasinve cl ON cl.clase=ub.artl_clase
LEFT JOIN alm_gruparti gr ON gr.cinv_clase=ub.artl_clase AND gr.codigrup=ub.artl_codigrup
LEFT JOIN alm_linecomp lc ON lc.codigo=ar.licp_codigo
LEFT JOIN (
    SELECT artl_articulo,
           ROUND(NVL(CASE WHEN SUM(existencia)=0 THEN 0 ELSE SUM(existencia*costo)/SUM(existencia) END,0),2) costo_promedio
    FROM alm_ubicacion GROUP BY artl_articulo
) pc ON pc.artl_articulo=ub.artl_articulo
LEFT JOIN ven_precdesc pr ON pr.artl_articulo=ar.articulo AND pr.artl_clase=ar.grar_clase
    AND pr.artl_codigrup=ar.grar_codigrup AND pr.artl_compania=ar.grar_compania AND pr.lspr_lspr_id=1
LEFT JOIN (
    SELECT dc.artl_articulo, MIN(c.fechemis) fecha FROM alm_detamovi dc
    LEFT JOIN com_compras c ON c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
        AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance
    WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
) pcom ON pcom.artl_articulo=ub.artl_articulo
LEFT JOIN (
    SELECT dc.artl_articulo, MAX(c.fechemis) fecha FROM alm_detamovi dc
    LEFT JOIN com_compras c ON c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc
        AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance
    WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
) ucom ON ucom.artl_articulo=ub.artl_articulo
LEFT JOIN (
    SELECT dc.artl_articulo, MAX(v.fecha) fecha FROM alm_detamovi dc
    LEFT JOIN ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
        AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
    WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL AND v.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
) uven ON uven.artl_articulo=ub.artl_articulo
LEFT JOIN (
    SELECT artl_articulo, secc_oficina, secc_codibode,
           pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina) stock,
           pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode) reservado
    FROM alm_ubicacion
) s ON s.artl_articulo=ub.artl_articulo AND s.secc_oficina=ub.secc_oficina AND s.secc_codibode=ub.secc_codibode
LEFT JOIN (
    SELECT dc.artl_articulo, COUNT(*) total_transf FROM alm_detamovi dc
    LEFT JOIN alm_entrasali es ON es.ofcn_compania=dc.ensa_compania AND es.ofcn_oficina=dc.ensa_oficina
        AND es.tpdc_tipodocu=dc.ensa_tipodocu AND es.numero=dc.ensa_numero
    WHERE dc.entrsali='S' AND dc.ensa_tipodocu='TE' AND es.egen_estado NOT IN ('AN')
    GROUP BY dc.artl_articulo
) nt ON nt.artl_articulo=ub.artl_articulo
LEFT JOIN gen_oficina ofi ON ofi.oficina=ub.secc_oficina
LEFT JOIN alm_bodegas bo ON bo.codibode=ub.secc_codibode
LEFT JOIN (
    SELECT dc.artl_articulo, dc.vnta_oficina, NVL(SUM(dc.cantidad),0) cantidad FROM alm_detamovi dc
    LEFT JOIN ven_ventas v ON v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina
        AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp
    WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL
        AND v.egen_estado NOT IN ('AN')
        AND v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-1) AND v.fecha<TRUNC(SYSDATE)+1
    GROUP BY dc.artl_articulo, dc.vnta_oficina
) cvum ON cvum.artl_articulo=ub.artl_articulo AND cvum.vnta_oficina=ub.secc_oficina
WHERE SUBSTR(ub.artl_clase,1,2) NOT IN ('IV','S0','S9')";

        private string ObtenerConsultaOptimizadaInventario22() => @"
SELECT CLASE_ID, CLASE, GRUPO_ID, GRUPO, ARTICULO, NOMBRE FROM (
    SELECT ub.artl_clase CLASE_ID, cl.descripc CLASE,
           ub.artl_codigrup GRUPO_ID, gr.descripc GRUPO,
           ub.artl_articulo ARTICULO, ar.nombre NOMBRE,
           ROW_NUMBER() OVER (
               PARTITION BY ub.artl_articulo, ar.nombre
               ORDER BY CASE WHEN ub.codiperc IS NOT NULL THEN 1 ELSE 2 END, ub.artl_clase, ub.codiperc
           ) rn
    FROM alm_ubicacion ub
    LEFT JOIN alm_articulos ar ON ub.artl_articulo=ar.articulo AND ub.artl_clase=ar.grar_clase
        AND ub.artl_codigrup=ar.grar_codigrup AND ub.artl_compania=ar.grar_compania
    LEFT JOIN alm_clasinve cl ON cl.clase=ub.artl_clase
    LEFT JOIN alm_gruparti gr ON gr.cinv_clase=ub.artl_clase AND gr.codigrup=ub.artl_codigrup
    WHERE ub.artl_clase IN ('IR20JAC','IR21FAW')
      AND ub.artl_articulo=:P_ARTICULO AND ub.artl_articulo IS NOT NULL
) WHERE rn=1";

       
        private string GenerarConsultaInventario(FiltrosInventarioModel filtros)
        {
            var sql = ObtenerConsultaBaseInventario();
            if (!string.IsNullOrEmpty(filtros.Articulo)) sql += " AND ub.artl_articulo = :P_ARTICULO";
            if (!string.IsNullOrEmpty(filtros.Oficina)) sql += " AND ub.secc_oficina = :P_OFICINA";
            if (!string.IsNullOrEmpty(filtros.Bodega)) sql += " AND ub.secc_codibode = :P_BODEGA";
            if (!string.IsNullOrEmpty(filtros.Clase)) sql += " AND ub.artl_clase = :P_CLASE";
            if (!string.IsNullOrEmpty(filtros.Grupo)) sql += " AND ub.artl_codigrup = :P_GRUPO";
            if (filtros.StockMinimo.HasValue) sql += " AND NVL(s.stock,0) >= :P_STOCK_MINIMO";
            if (filtros.StockMaximo.HasValue) sql += " AND NVL(s.stock,0) <= :P_STOCK_MAXIMO";
            if (filtros.ValorMinimo.HasValue) sql += " AND (NVL(s.stock,0)*NVL(ub.costo,0)) >= :P_VALOR_MINIMO";
            if (filtros.ValorMaximo.HasValue) sql += " AND (NVL(s.stock,0)*NVL(ub.costo,0)) <= :P_VALOR_MAXIMO";

            sql += " ORDER BY " + (filtros.OrderBy?.ToLower() switch
            {
                "valor" => "COSTO_TOTAL DESC",
                "stock" => "STOCK DESC",
                "ventas" => "CANT_VENDIDA_ULT_MES DESC",
                "obsoletos" => "ULTIMA_FECHA_VENTA ASC NULLS FIRST",
                _ => "ub.artl_articulo, ub.secc_oficina"
            });

            sql += " OFFSET :P_OFFSET ROWS FETCH NEXT :P_LIMITE ROWS ONLY";
            return sql;
        }

        private void AgregarParametros(OracleCommand command, FiltrosInventarioModel filtros)
        {
            if (!string.IsNullOrEmpty(filtros.Articulo)) command.Parameters.Add(new OracleParameter("P_ARTICULO", filtros.Articulo));
            if (!string.IsNullOrEmpty(filtros.Oficina)) command.Parameters.Add(new OracleParameter("P_OFICINA", filtros.Oficina));
            if (!string.IsNullOrEmpty(filtros.Bodega)) command.Parameters.Add(new OracleParameter("P_BODEGA", filtros.Bodega));
            if (!string.IsNullOrEmpty(filtros.Clase)) command.Parameters.Add(new OracleParameter("P_CLASE", filtros.Clase));
            if (!string.IsNullOrEmpty(filtros.Grupo)) command.Parameters.Add(new OracleParameter("P_GRUPO", filtros.Grupo));
            if (filtros.StockMinimo.HasValue) command.Parameters.Add(new OracleParameter("P_STOCK_MINIMO", filtros.StockMinimo.Value));
            if (filtros.StockMaximo.HasValue) command.Parameters.Add(new OracleParameter("P_STOCK_MAXIMO", filtros.StockMaximo.Value));
            if (filtros.ValorMinimo.HasValue) command.Parameters.Add(new OracleParameter("P_VALOR_MINIMO", filtros.ValorMinimo.Value));
            if (filtros.ValorMaximo.HasValue) command.Parameters.Add(new OracleParameter("P_VALOR_MAXIMO", filtros.ValorMaximo.Value));
            command.Parameters.Add(new OracleParameter("P_LIMITE", filtros.Limite));
            command.Parameters.Add(new OracleParameter("P_OFFSET", filtros.Offset));
        }

       

     

        private string BuildLubricantesQuery(string oficina, int? limite)
        {
            var oficFiltro = string.IsNullOrEmpty(oficina) ? "" : "AND secc_oficina = :oficina";
            var limiteFiltro = limite.HasValue ? $"FETCH FIRST {limite.Value} ROWS ONLY" : "";
            // Reemplaza este comentario con tu query real de lubricantes usando {oficFiltro} y {limiteFiltro}
            return $@"/* query lubricantes — usa {oficFiltro} y {limiteFiltro} */";
        }

        private string BuildStockRepuestosQuery() =>
            @"/* query stock-repuestos — pega aquí tu query original */";

        // ═══════════════════════════════════════════════════════════════════════
        // MODELOS INTERNOS
        // ═══════════════════════════════════════════════════════════════════════

        public class InventarioBasicoModel
        {
            [JsonPropertyName("claseId")] public string ClaseId { get; set; }
            [JsonPropertyName("clase")] public string Clase { get; set; }
            [JsonPropertyName("grupoId")] public string GrupoId { get; set; }
            [JsonPropertyName("grupo")] public string Grupo { get; set; }
            [JsonPropertyName("articulo")] public string Articulo { get; set; }
            [JsonPropertyName("nombre")] public string Nombre { get; set; }
            [JsonPropertyName("ubicacion")] public string Ubicacion { get; set; }
            [JsonPropertyName("lineaCompId")] public string LineaCompId { get; set; }
            [JsonPropertyName("lineaCompetencia")] public string LineaCompetencia { get; set; }
        }

        public class OrdenTrabajoModel
        {
            public DateTime? FechaVencimiento { get; set; }
            public DateTime? FechaSolicitud { get; set; }
            public decimal Numero { get; set; }
            public string Oficina { get; set; } = string.Empty;
            public string TipoOrden { get; set; } = string.Empty;
            public string Motivo { get; set; } = string.Empty;
            public decimal Monto { get; set; }
            public decimal BaseIva { get; set; }
            public decimal BaseIva0 { get; set; }
            public decimal Total { get; set; }
            public decimal TasaIva { get; set; }
            public string UsuarioCreacion { get; set; } = string.Empty;
            public string UsuarioActualizacion { get; set; } = string.Empty;
            public string Compania { get; set; } = string.Empty;
            public string Estado { get; set; } = string.Empty;
            public string RowId { get; set; } = string.Empty;
        }

        public class FiltrosOrdenTrabajoModel
        {
            public DateTime? FechaDesde { get; set; }
            public DateTime? FechaHasta { get; set; }
            public string? Oficina { get; set; }
            public string? TipoOrden { get; set; }
            public string? Estado { get; set; }
            public decimal? MontoMinimo { get; set; }
            public decimal? MontoMaximo { get; set; }
            public string? OrderBy { get; set; }
            public int Limite { get; set; } = 1000;
            public int Offset { get; set; } = 0;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // STATIC QUERY CLASSES (marcadores — pega aquí tus queries reales)
        // ═══════════════════════════════════════════════════════════════════════

        public static class InventarioQueries
        {
            public const string InventarioRepuestosQuery = @"/* mismo SQL que tenías */";
        }

        public static class InventarioQueries2
        {
            public const string InventarioRepuestosQueryPaginada = @"/* mismo SQL paginado que tenías */";
        }

        public static class InventarioQueries4
        {
            public const string InventarioAgenciaQuery = @"/* mismo SQL de agencia que tenías */";
            public const string InventarioAgenciaQueryPaginada = @"/* mismo SQL paginado de agencia que tenías */";
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // CLASES FUERA DEL CONTROLLER (sin cambios estructurales)
    // ═══════════════════════════════════════════════════════════════════════════

    public class TransferenciaModel
    {
        public decimal Numero { get; set; }
        public DateTime Fecha { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string OficinaOrigen { get; set; } = string.Empty;
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string OficinaDestino { get; set; } = string.Empty;
        public decimal CantidadSolicitada { get; set; }
        public string Articulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
    }

    public class TransferenciaModel1
    {
        public decimal Numero { get; set; }
        public string TipoDocumento { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string OficinaOrigenCodigo { get; set; } = string.Empty;
        public string OficinaOrigenNombre { get; set; } = string.Empty;
        public string OficinaDestinoCodigo { get; set; } = string.Empty;
        public string OficinaDestinoNombre { get; set; } = string.Empty;
        public decimal CantidadSolicitada { get; set; }
        public string Articulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public string Ubicacion { get; set; } = string.Empty;
        public decimal CantidadVendidaUltimoMes { get; set; }
        public string MovimientosTipo { get; set; } = string.Empty;
        public string MovimientosUsuario { get; set; } = string.Empty;
        public string MovimientosFecha { get; set; } = string.Empty;
        public string MovimientosCantidad { get; set; } = string.Empty;
        public string MovimientosOficina { get; set; } = string.Empty;
        public int TotalMovimientos { get; set; }
    }

    public class ArticuloMasterDto
    {
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string? LineaCompetenciaId { get; set; }
        public string? LineaCompetencia { get; set; }
        public decimal Fob { get; set; }
    }

    public class InventarioAgenciaDto
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
    }

    public class StockMinMaxResponse
    {
        public string Articulo { get; set; } = string.Empty;
        public string NombreLubricante { get; set; } = string.Empty;
        public string OficinaId { get; set; } = string.Empty;
        public decimal StockMinimoSugerido { get; set; }
        public decimal StockMaximoSugerido { get; set; }
        public decimal PuntoReordenSugerido { get; set; }
        public decimal PromVenta3M { get; set; }
        public decimal PromVenta6M { get; set; }
        public decimal PromVenta12M { get; set; }
    }

    public class ArticulosStockRequest
    {
        [Required]
        public List<string> Articulos { get; set; }
    }

    public class StockRepuestoResponse
    {
        public string OficinaId { get; set; }
        public string Oficina { get; set; }
        public string BodegaId { get; set; }
        public string Bodega { get; set; }
        public string ClaseId { get; set; }
        public string Clase { get; set; }
        public string GrupoId { get; set; }
        public string Grupo { get; set; }
        public string Articulo { get; set; }
        public string Nombre { get; set; }
        public string Ubicacion { get; set; }
        public string LineaCompId { get; set; }
        public string LineaCompetencia { get; set; }
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal Fob { get; set; }
        public decimal CostoUni { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraFechaCompra { get; set; }
        public DateTime? UltimaFechaCompra { get; set; }
        public DateTime? UltimaFechaVenta { get; set; }
        public decimal CantVendidaUltMes { get; set; }
        public decimal NumeroDeTransferencias { get; set; }
        public decimal CantVendida3Meses { get; set; }
        public decimal CantVendida6Meses { get; set; }
        public decimal CantVendida12Meses { get; set; }
        public decimal PromVentaMensual3M { get; set; }
        public decimal PromVentaMensual6M { get; set; }
        public decimal PromVentaMensual12M { get; set; }
        public decimal StockMinimoSugerido { get; set; }
        public decimal StockMaximoSugerido { get; set; }
        public decimal PuntoReorden { get; set; }
        public string EstadoStock { get; set; }
        public decimal? MesesInventarioDisponible { get; set; }
        public decimal RotacionAnual { get; set; }
    }

    public class OrdenTrabajo
    {
        public string? OficinaId { get; set; }
        public string? OficinaNombre { get; set; }
        public string? Numero { get; set; }
        public string? Tipo { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaSolicitud { get; set; }
        public decimal? DiasAbierto { get; set; }
        public string? ClienteCedula { get; set; }
        public string? ClienteNombre { get; set; }
        public string? Chasis { get; set; }
        public string? Modelo { get; set; }
        public string? ArticuloId { get; set; }
        public string? ArticuloClase { get; set; }
        public string? ArticuloGrupo { get; set; }
        public string? ArticuloDescripcion { get; set; }
        public string? UsuarioCreacion { get; set; }
        public string? UsuarioActualizacion { get; set; }
        public decimal? Cantidad { get; set; }
        public decimal? PrecioUnitario { get; set; }
        public decimal? PrecioTotal { get; set; }
        public string? Motivo { get; set; }
        public decimal? Monto { get; set; }
        public decimal? TasaIva { get; set; }
        public decimal? Total { get; set; }
    }

    public class OrdenTrabajoResumen
    {
        public string? OficinaId { get; set; }
        public string? OficinaNombre { get; set; }
        public string? Numero { get; set; }
        public string? Tipo { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaSolicitud { get; set; }
        public decimal? DiasAbierto { get; set; }
        public string? ClienteCedula { get; set; }
        public string? ClienteNombre { get; set; }
        public string? Chasis { get; set; }
        public string? Placa { get; set; }
        public string? Modelo { get; set; }
        public string? UsuarioCreacion { get; set; }
        public string? UsuarioActualizacion { get; set; }
        public string? Motivo { get; set; }
        public decimal? Monto { get; set; }
        public decimal? TasaIva { get; set; }
        public decimal? Total { get; set; }
    }

    public class CompraDetalles1
    {
        public string? ProvCompania { get; set; }
        public DateTime? FechaEmision { get; set; }
        public DateTime? FechaCreacion { get; set; }
        public DateTime? FechaActualizacion { get; set; }
        public string? ProvCeduruc { get; set; }
        public string? Serie { get; set; }
        public string? Numero { get; set; }
        public string? Alcance { get; set; }
        public string? ProveedorNombre { get; set; }
        public string? ProveedorCiudad { get; set; }
        public string? LineaComplemento { get; set; }
        public string? ArtlClase { get; set; }
        public string? GrarClase { get; set; }
        public string? GrarCodigrup { get; set; }
        public string? Articulo { get; set; }
        public string? ArticuloNombre { get; set; }
        public string? Descripcion { get; set; }
        public string? EntrSali { get; set; }
        public decimal? Cantidad { get; set; }
        public decimal? PrecioUnitario { get; set; }
        public decimal? CostoUnitario { get; set; }
        public string? ArtlArticulo { get; set; }
        public decimal? Valor { get; set; }
        public string? CompraRowId { get; set; }
        public string? ProveedorRowId { get; set; }
        public string? DetalleRowId { get; set; }
        public string? ArticuloRowId { get; set; }
    }

    public class InventarioUnaAgenciaDto
    {
        public string OficinaId { get; set; } = string.Empty;
        public string Oficina { get; set; } = string.Empty;
        public string BodegaId { get; set; } = string.Empty;
        public string Bodega { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public string LineaCompId { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public decimal? Fob { get; set; }
        public decimal? CostoUnitario { get; set; }
        public decimal? CostoTotal { get; set; }
        public decimal? CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraFechaCompra { get; set; }
        public DateTime? UltimaFechaCompra { get; set; }
        public DateTime? UltimaFechaVenta { get; set; }
        public decimal CantVendidaUltMes { get; set; }
        public int NumeroTransferencias { get; set; }
    }

}