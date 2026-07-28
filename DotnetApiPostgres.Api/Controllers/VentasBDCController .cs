using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;

namespace DotnetApiPostgres.Api.Controllers
{
    // ═══════════════════════════════════════════════════════════════════════════
    // DTO
    // ═══════════════════════════════════════════════════════════════════════════

    public class VentasDto
    {
        public string TipoDocumento { get; set; } = string.Empty;
        public string Vin { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
    }
    public class TransitoDto
    {
        public string Modelo { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Anio { get; set; }
        public decimal Cantidad { get; set; }
        public DateTime? Fecha { get; set; }
        public string Orden { get; set; } = string.Empty;
        public string Contenedores { get; set; } = string.Empty;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // CONTROLLER
    // ═══════════════════════════════════════════════════════════════════════════

    [Route("api/[controller]")]
    [ApiController]
    public class VentasBDCController : ControllerBase
    {
        private readonly ILogger<VentasBDCController> _logger;
        private readonly string _connectionString;

        public VentasBDCController(
            ILogger<VentasBDCController> logger,
            IConfiguration configuration)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _connectionString = configuration.GetConnectionString("OracleBDC")
                ?? throw new InvalidOperationException(
                    "Falta 'OracleBDC' en ConnectionStrings del appsettings.json");
        }

        private OracleConnection CreateConnection() =>
            new OracleConnection(_connectionString);

        // ── Safe helpers ────────────────────────────────────────────────────
        private static string SafeString(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? string.Empty : reader.GetString(ord);
        }

        private static decimal SafeDecimal(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? 0m : Convert.ToDecimal(reader.GetValue(ord));
        }

        // ═══════════════════════════════════════════════════════════════════
        // GET /api/VentasBDC/ventas
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet("ventas")]
        public async Task<IActionResult> GetVentas(CancellationToken ct = default)
        {
            const string sql = "SELECT TIPODOCUMENTO, VIN, MODELO, CANTIDAD FROM VW_VENTAS";

            try
            {
                var resultado = new List<VentasDto>();

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 300,
                    BindByName = true
                };

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(new VentasDto
                    {
                        TipoDocumento = SafeString(reader, "TIPODOCUMENTO"),
                        Vin = SafeString(reader, "VIN"),
                        Modelo = SafeString(reader, "MODELO"),
                        Cantidad = SafeDecimal(reader, "CANTIDAD")
                    });
                }

                if (!resultado.Any())
                    return NotFound(new
                    {
                        success = false,
                        message = "No se encontraron registros en VW_VENTAS."
                    });

                return Ok(new
                {
                    success = true,
                    totalRegistros = resultado.Count,
                    totalVentas = resultado.Where(r => r.TipoDocumento == "VENTA").Sum(r => r.Cantidad),
                    totalDevoluciones = resultado.Where(r => r.TipoDocumento == "DEVOLUCION").Sum(r => r.Cantidad),
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "Error Oracle en GetVentas. Code={Code}", ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al obtener las ventas.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetVentas");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor.",
                    error = ex.Message
                });
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // GET /api/VentasBDC/ventas/por-tipo?tipo=VENTA
        // Filtra por TIPODOCUMENTO (VENTA o DEVOLUCION)
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet("ventas/por-tipo")]
        public async Task<IActionResult> GetVentasPorTipo(
            [FromQuery] string tipo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(tipo))
                return BadRequest(new { success = false, message = "El parámetro 'tipo' es requerido." });

            const string sql = @"
                SELECT TIPODOCUMENTO, VIN, MODELO, CANTIDAD 
                FROM VW_VENTAS 
                WHERE TIPODOCUMENTO = :P_TIPO";

            try
            {
                var resultado = new List<VentasDto>();

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 300,
                    BindByName = true
                };
                cmd.Parameters.Add(new OracleParameter("P_TIPO", OracleDbType.Varchar2)
                {
                    Value = tipo.Trim().ToUpper()
                });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(new VentasDto
                    {
                        TipoDocumento = SafeString(reader, "TIPODOCUMENTO"),
                        Vin = SafeString(reader, "VIN"),
                        Modelo = SafeString(reader, "MODELO"),
                        Cantidad = SafeDecimal(reader, "CANTIDAD")
                    });
                }

                if (!resultado.Any())
                    return NotFound(new
                    {
                        success = false,
                        message = $"No se encontraron registros con tipo '{tipo}'."
                    });

                return Ok(new
                {
                    success = true,
                    tipoBuscado = tipo.Trim().ToUpper(),
                    totalRegistros = resultado.Count,
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetVentasPorTipo. Code={Code}", ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetVentasPorTipo");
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

        private static DateTime? SafeDateTime(OracleDataReader reader, string column)
        {
            int ord = reader.GetOrdinal(column);
            return reader.IsDBNull(ord) ? (DateTime?)null : reader.GetDateTime(ord);
        }

        // ═══════════════════════════════════════════════════════════════════
        // GET /api/VentasBDC/transito
        // ═══════════════════════════════════════════════════════════════════
        [HttpGet("transito")]
        public async Task<IActionResult> GetTransito(CancellationToken ct = default)
        {
            const string sql = @"
        SELECT MODELO, COLOR, ANIO, CANTIDAD, FECHA, ORDEN, CONTENEDORES
        FROM VW_TRANSITO";

            try
            {
                var resultado = new List<TransitoDto>();

                await using var conn = CreateConnection();
                await conn.OpenAsync(ct);

                await using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 300,
                    BindByName = true
                };

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    resultado.Add(new TransitoDto
                    {
                        Modelo = SafeString(reader, "MODELO"),
                        Color = SafeString(reader, "COLOR"),
                        Anio = SafeInt(reader, "ANIO"),
                        Cantidad = SafeDecimal(reader, "CANTIDAD"),
                        Fecha = SafeDateTime(reader, "FECHA"),
                        Orden = SafeString(reader, "ORDEN"),
                        Contenedores = SafeString(reader, "CONTENEDORES")
                    });
                }

                if (!resultado.Any())
                    return NotFound(new
                    {
                        success = false,
                        message = "No se encontraron registros en VW_TRANSITO."
                    });

                return Ok(new
                {
                    success = true,
                    totalRegistros = resultado.Count,
                    totalCantidad = resultado.Sum(r => r.Cantidad),
                    datos = resultado
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en GetTransito. Code={Code}", ex.Number);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error de base de datos al obtener el tránsito.",
                    errorCode = ex.Number,
                    error = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general en GetTransito");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Error interno del servidor.",
                    error = ex.Message
                });
            }
        }
    }
}