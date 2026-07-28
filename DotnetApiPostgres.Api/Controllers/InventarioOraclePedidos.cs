using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Controllers
{
    // ═══════════════════════════════════════════════════════════════════════════
    // DTO
    // ═══════════════════════════════════════════════════════════════════════════

    public class MaestroParteDto
    {
        public string Articulo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? ClaseId { get; set; }
        public string? Clase { get; set; }
        public string? GrupoId { get; set; }
        public string? Grupo { get; set; }
        public string? LineaCompId { get; set; }
        public string? LineaCompetencia { get; set; }
        public decimal Fob { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // CONTROLLER
    // ═══════════════════════════════════════════════════════════════════════════

    [Route("api/[controller]")]
    [ApiController]
    public class MaestroPartesController : ControllerBase
    {
        private readonly ILogger<MaestroPartesController> _logger;
        private readonly string _connectionString;

        public MaestroPartesController(
            ILogger<MaestroPartesController> logger,
            IConfiguration configuration)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _connectionString = configuration.GetConnectionString("OraclePedidos")
                ?? throw new InvalidOperationException(
                    "Falta 'OraclePedidos' en ConnectionStrings del appsettings.json");
        }

        private OracleConnection CreateConnection() =>
            new OracleConnection(_connectionString);

        // ── Safe helpers ────────────────────────────────────────────────────
        private static string SafeString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? string.Empty : reader.GetString(ord);
        }

        private static string? SafeNullableString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? null : reader.GetString(ord);
        }

        private static decimal SafeDecimal(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? 0m : Convert.ToDecimal(reader.GetValue(ord));
        }

        private static MaestroParteDto MapRow(OracleDataReader reader) => new MaestroParteDto
        {
            Articulo = SafeString(reader, "ARTICULO"),
            Nombre = SafeString(reader, "NOMBRE"),
            ClaseId = SafeNullableString(reader, "CLASE_ID"),
            Clase = SafeNullableString(reader, "CLASE"),
            GrupoId = SafeNullableString(reader, "GRUPO_ID"),
            Grupo = SafeNullableString(reader, "GRUPO"),
            LineaCompId = SafeNullableString(reader, "LINEA_COMP_ID"),
            LineaCompetencia = SafeNullableString(reader, "LINEA_COMPETENCIA"),
            Fob = SafeDecimal(reader, "FOB")
        };

        // ═══════════════════════════════════════════════════════════════════
        // GET /api/MaestroPartes/{articulo}
        // Búsqueda por código exacto.
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet("{articulo}")]
        public async Task<IActionResult> GetPorArticulo(
            string articulo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(articulo))
                return BadRequest(new { success = false, message = "El parámetro 'articulo' es requerido." });

            const string sql = @"
SELECT MP.ARTICULO,
       MP.NOMBRE,
       MP.CLASE_ID,
       MP.CLASE,
       MP.GRUPO_ID,
       MP.GRUPO,
       MP.LINEA_COMP_ID,
       MP.LINEA_COMPETENCIA,
       MP.FOB
FROM   VW_MAESTRO_PARTES MP
WHERE  MP.ARTICULO = :P_ARTICULO";

            try
            {
                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 120,
                    BindByName = true
                };
                cmd.Parameters.Add(new OracleParameter("P_ARTICULO", OracleDbType.Varchar2)
                {
                    Value = articulo.Trim().ToUpper()
                });

                await using var reader = await cmd.ExecuteReaderAsync(ct);

                if (!await reader.ReadAsync(ct))
                    return NotFound(new
                    {
                        success = false,
                        message = $"El artículo '{articulo}' no existe en el maestro de partes."
                    });

                var dto = MapRow(reader);

                return Ok(new
                {
                    success = true,
                    datos = dto
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "Error Oracle en GetPorArticulo articulo={Articulo}. Code={Code}",
                    articulo, ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al obtener el artículo.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error general en GetPorArticulo articulo={Articulo}", articulo);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor.",
                    error = ex.Message
                });
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // GET /api/MaestroPartes/buscar?texto=...
        // Búsqueda flexible por código o nombre (parcial, case-insensitive).
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet("buscar")]
        public async Task<IActionResult> Buscar(
            [FromQuery, Required] string texto,
            [FromQuery] int limite = 50,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return BadRequest(new { success = false, message = "El parámetro 'texto' es requerido." });

            if (limite <= 0 || limite > 500)
                limite = 50;

            // Se filtra con UPPER() sobre ambas columnas; el wildcard se construye en C#
            // para evitar inyección y mantener BindByName.
            const string sql = @"
SELECT *
FROM (
    SELECT MP.ARTICULO,
           MP.NOMBRE,
           MP.CLASE_ID,
           MP.CLASE,
           MP.GRUPO_ID,
           MP.GRUPO,
           MP.LINEA_COMP_ID,
           MP.LINEA_COMPETENCIA,
           MP.FOB
    FROM   VW_MAESTRO_PARTES MP
    WHERE  UPPER(MP.ARTICULO) LIKE :P_TEXTO
       OR  UPPER(MP.NOMBRE)   LIKE :P_TEXTO
    ORDER BY MP.ARTICULO
)
WHERE ROWNUM <= :P_LIMITE";

            try
            {
                var resultado = new List<MaestroParteDto>();
                var patron = $"%{texto.Trim().ToUpper()}%";

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 120,
                    BindByName = true
                };
                cmd.Parameters.Add(new OracleParameter("P_TEXTO", OracleDbType.Varchar2) { Value = patron });
                cmd.Parameters.Add(new OracleParameter("P_LIMITE", OracleDbType.Int32) { Value = limite });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(MapRow(reader));
                }

                return Ok(new
                {
                    success = true,
                    textoBuscado = texto.Trim(),
                    total = resultado.Count,
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "Error Oracle en Buscar texto={Texto}. Code={Code}",
                    texto, ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al buscar artículos.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error general en Buscar texto={Texto}", texto);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor.",
                    error = ex.Message
                });
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // GET /api/MaestroPartes?pagina=1&tamanoPagina=50
        // Listado paginado de todo el maestro de partes.
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet]
        public async Task<IActionResult> GetPaginado(
            [FromQuery] int pagina = 1,
            [FromQuery] int tamanoPagina = 50,
            CancellationToken ct = default)
        {
            if (pagina <= 0) pagina = 1;
            if (tamanoPagina <= 0 || tamanoPagina > 500) tamanoPagina = 50;

            int desde = (pagina - 1) * tamanoPagina;
            int hasta = pagina * tamanoPagina;

            // Paginación clásica con ROWNUM (compatible con versiones Oracle sin OFFSET/FETCH)
            const string sql = @"
SELECT * FROM (
    SELECT BASE.*, ROWNUM RN
    FROM (
        SELECT MP.ARTICULO,
               MP.NOMBRE,
               MP.CLASE_ID,
               MP.CLASE,
               MP.GRUPO_ID,
               MP.GRUPO,
               MP.LINEA_COMP_ID,
               MP.LINEA_COMPETENCIA,
               MP.FOB
        FROM   VW_MAESTRO_PARTES MP
        ORDER BY MP.ARTICULO
    ) BASE
    WHERE ROWNUM <= :P_HASTA
)
WHERE RN > :P_DESDE";

            const string sqlTotal = "SELECT COUNT(*) FROM VW_MAESTRO_PARTES";

            try
            {
                var resultado = new List<MaestroParteDto>();

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                // Total de registros (para metadata de paginación)
                long total;
                await using (var cmdTotal = new OracleCommand(sqlTotal, conn) { CommandTimeout = 120 })
                {
                    total = Convert.ToInt64(await cmdTotal.ExecuteScalarAsync(ct));
                }

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 120,
                    BindByName = true
                };
                cmd.Parameters.Add(new OracleParameter("P_HASTA", OracleDbType.Int32) { Value = hasta });
                cmd.Parameters.Add(new OracleParameter("P_DESDE", OracleDbType.Int32) { Value = desde });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(MapRow(reader));
                }

                int totalPaginas = (int)Math.Ceiling(total / (double)tamanoPagina);

                return Ok(new
                {
                    success = true,
                    pagina,
                    tamanoPagina,
                    totalRegistros = total,
                    totalPaginas,
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "Error Oracle en GetPaginado pagina={Pagina}. Code={Code}",
                    pagina, ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al listar el maestro de partes.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error general en GetPaginado pagina={Pagina}", pagina);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor.",
                    error = ex.Message
                });
            }
        }


        // ═══════════════════════════════════════════════════════════════════
        // GET /api/MaestroPartes/{articulo}/stock
        // Stock del artículo por oficina/bodega, con resumen y agencias disponibles.
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet("{articulo}/stock")]
        public async Task<IActionResult> GetStockPorOficina(
            string articulo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(articulo))
                return BadRequest(new { success = false, message = "El parámetro 'articulo' es requerido." });

            const string sql = @"
SELECT OFI.OFICINA                       OFICINA_ID,
       OFI.NOMBCORT                      OFICINA,
       MP.ARTICULO                       ARTICULO,
       MP.NOMBRE                         NOMBRE,
       NVL(IR.BODEGA_ID, BO.CODIBODE)    BODEGA_ID,
       NVL(IR.BODEGA,    BO.DESCRIPC)    BODEGA,
       IR.UBICACION                      UBICACION,
       NVL(IR.STOCK,            0)       STOCK,
       NVL(IR.STOCK_RESERVADO,  0)       STOCK_RESERVADO,
       NVL(IR.STOCK_DISPONIBLE, 0)       STOCK_DISPONIBLE
FROM   GEN_OFICINA OFI
JOIN   ALM_BODEGAS BO
       ON BO.OFCN_OFICINA = OFI.OFICINA
JOIN   VW_MAESTRO_PARTES MP
       ON MP.ARTICULO = :P_ARTICULO
LEFT JOIN VW_INVENTARIO_REPUESTOS IR
       ON IR.OFICINA_ID = OFI.OFICINA
      AND IR.ARTICULO   = :P_ARTICULO
ORDER BY OFI.OFICINA";

            try
            {
                var resultado = new List<StockOficinaDto>();

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 120,
                    BindByName = true
                };
                cmd.Parameters.Add(new OracleParameter("P_ARTICULO", OracleDbType.Varchar2)
                {
                    Value = articulo.Trim().ToUpper()
                });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(MapStockRow(reader));
                }

                if (resultado.Count == 0)
                    return NotFound(new
                    {
                        success = false,
                        message = $"El artículo '{articulo}' no existe en el maestro de partes."
                    });

                // ── Consolidación ───────────────────────────────────────────────
                var disponibles = resultado
                    .Where(r => r.StockDisponible > 0)
                    .OrderByDescending(r => r.StockDisponible)
                    .ToList();

                var stockTotal = resultado.Sum(r => r.Stock);
                var reservadoTotal = resultado.Sum(r => r.StockReservado);
                var disponibleTotal = resultado.Sum(r => r.StockDisponible);
                var nombre = resultado.FirstOrDefault()?.Nombre ?? string.Empty;

                return Ok(new
                {
                    success = true,
                    articulo = articulo.Trim().ToUpper(),
                    nombre,
                    resumen = new
                    {
                        totalAgencias = resultado.Count,
                        agenciasConStock = disponibles.Count,
                        stockTotal,
                        reservadoTotal,
                        disponibleTotal,
                        tieneDisponibilidad = disponibleTotal > 0
                    },
                    agenciasConStock = disponibles.Select(r => new
                    {
                        r.OficinaId,
                        r.Oficina,
                        r.BodegaId,
                        r.Bodega,
                        r.Ubicacion,
                        r.Stock,
                        r.StockReservado,
                        r.StockDisponible
                    }),
                    detalle = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "Error Oracle en GetStockPorOficina articulo={Articulo}. Code={Code}",
                    articulo, ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al obtener el stock del artículo.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error general en GetStockPorOficina articulo={Articulo}", articulo);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor.",
                    error = ex.Message
                });
            }
        }

        private static int SafeInt(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? 0 : Convert.ToInt32(reader.GetValue(ord));
        }

        private static string SafeAnyString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord)
                ? string.Empty
                : reader.GetValue(ord)?.ToString()?.Trim() ?? string.Empty;
        }

        private static StockOficinaDto MapStockRow(OracleDataReader reader) => new StockOficinaDto
        {
            OficinaId = SafeInt(reader, "OFICINA_ID"),
            Oficina = SafeString(reader, "OFICINA"),
            Articulo = SafeString(reader, "ARTICULO"),
            Nombre = SafeString(reader, "NOMBRE"),
            BodegaId = SafeAnyString(reader, "BODEGA_ID"),
            Bodega = SafeString(reader, "BODEGA"),
            Ubicacion = SafeNullableString(reader, "UBICACION"),
            Stock = SafeDecimal(reader, "STOCK"),
            StockReservado = SafeDecimal(reader, "STOCK_RESERVADO"),
            StockDisponible = SafeDecimal(reader, "STOCK_DISPONIBLE")
        };

        public class StockOficinaDto
        {
            public int OficinaId { get; set; }
            public string Oficina { get; set; } = string.Empty;
            public string Articulo { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public string BodegaId { get; set; } = string.Empty;
            public string Bodega { get; set; } = string.Empty;
            public string? Ubicacion { get; set; }
            public decimal Stock { get; set; }
            public decimal StockReservado { get; set; }
            public decimal StockDisponible { get; set; }
        }

    }
}