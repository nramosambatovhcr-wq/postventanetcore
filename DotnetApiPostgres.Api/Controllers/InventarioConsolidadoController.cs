using FirebaseAdmin.Messaging;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http.Headers;

namespace DotnetApiPostgres.Api.Controllers
{
    public class InventarioConsolidadoRequest
    {
        public string? Articulo { get; set; }
        public string? Clase { get; set; }
        public string? Grupo { get; set; }
        public int Pagina { get; set; } = 1;
        public int RegistrosPorPagina { get; set; } = -1;
        public string? OrdenarPor { get; set; }
    }

    public class InventarioConsolidadoDto
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string ClaseId { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string GrupoId { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public string LineaCompId { get; set; } = string.Empty;
        public string LineaCompetencia { get; set; } = string.Empty;
        public decimal StockTotalConsolidado { get; set; }
        public decimal StockReservadoTotal { get; set; }
        public decimal StockDisponibleTotal { get; set; }
        public decimal Fob { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal ValorInventarioTotal { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal DescuentoMaximo { get; set; }
        public DateTime? PrimeraCompra { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public DateTime? UltimaVenta { get; set; }
        public decimal VendidoUltimoMes { get; set; }
        public int NumTransferencias { get; set; }
        public string AgenciasYUbicaciones { get; set; } = string.Empty;
        public int TiempoEntrega { get; set; } = 180;
        public int CantidadMinima { get; set; } = 1;
    }

    public class TiempoEntregaRequest
    {
        public int TiempoEntrega { get; set; }
        public string? Usuario { get; set; }
    }

    public class TiempoEntregaBatchRequest
    {
        public List<TiempoEntregaItem> Articulos { get; set; } = new();
        public string? Usuario { get; set; }
    }

    public class TiempoEntregaItem
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public int TiempoEntrega { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class InventarioConsolidadoController : ControllerBase
    {
        private readonly ILogger<InventarioConsolidadoController> _logger;

        // ── FIX 1: Todos los connection strings vienen del appsettings, sin hardcodear ──
        private readonly string _cnn;              // OracleVHCR
        private readonly string _connectionString;  // DefaultConnection  (importaciones)
        private readonly string _connectionString2; // RepuestosConnection (repuestosvhcr)

        private readonly IHttpClientFactory _httpClientFactory;

        public InventarioConsolidadoController(
            ILogger<InventarioConsolidadoController> logger,
            IConfiguration cfg,
            IHttpClientFactory httpClientFactory)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // ── FIX 2: El nombre "OracleVHCR" ahora coincide con appsettings.json ──
            _cnn = cfg.GetConnectionString("OracleVHCR")
                   ?? throw new InvalidOperationException(
                       "Falta 'OracleVHCR' en ConnectionStrings del appsettings.json");

            // ── FIX 3: Postgres también viene de config, sin valores hardcodeados ──
            _connectionString = cfg.GetConnectionString("DefaultConnection")
                   ?? throw new InvalidOperationException(
                       "Falta 'DefaultConnection' en ConnectionStrings del appsettings.json");

            _connectionString2 = cfg.GetConnectionString("RepuestosConnection")
                   ?? throw new InvalidOperationException(
                       "Falta 'RepuestosConnection' en ConnectionStrings del appsettings.json");

            _httpClientFactory = httpClientFactory;
        }

        // ============================================================
        //  GET /api/InventarioConsolidado/all
        // ============================================================
        [HttpGet("all")]
        public async Task<IActionResult> GetInventario(
            [FromQuery] InventarioConsolidadoRequest request,
            CancellationToken ct)
        {
            try
            {
                var columnasValidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "CODIGO_ARTICULO","DESCRIPCION","CLASE","GRUPO","LINEA_COMPETENCIA",
                    "STOCK_TOTAL_CONSOLIDADO","STOCK_RESERVADO_TOTAL","STOCK_DISPONIBLE_TOTAL",
                    "FOB","COSTO_PROMEDIO","VALOR_INVENTARIO_TOTAL","PRECIO_SIN_IVA","DESCUENTO_MAXIMO"
                };

                var orden = columnasValidas.Contains(request.OrdenarPor) ? request.OrdenarPor : "CODIGO_ARTICULO";
                var prm = new List<OracleParameter>();
                var where = new StringBuilder();

                if (!string.IsNullOrWhiteSpace(request.Articulo))
                {
                    where.Append(" AND UPPER(CODIGO_ARTICULO) LIKE UPPER(:articulo) ");
                    prm.Add(new OracleParameter("articulo", $"%{request.Articulo}%"));
                }
                if (!string.IsNullOrWhiteSpace(request.Clase))
                {
                    where.Append(" AND UPPER(CLASE) = UPPER(:clase) ");
                    prm.Add(new OracleParameter("clase", request.Clase));
                }
                if (!string.IsNullOrWhiteSpace(request.Grupo))
                {
                    where.Append(" AND UPPER(GRUPO) = UPPER(:grupo) ");
                    prm.Add(new OracleParameter("grupo", request.Grupo));
                }

                var paginado = request.RegistrosPorPagina == -1
                    ? ""
                    : "OFFSET :skip ROWS FETCH NEXT :take ROWS ONLY";

                var sql = $@"
                    SELECT CODIGO_ARTICULO, DESCRIPCION, CLASE_ID, CLASE, GRUPO_ID, GRUPO,
                           LINEA_COMP_ID, LINEA_COMPETENCIA, STOCK_TOTAL_CONSOLIDADO,
                           STOCK_RESERVADO_TOTAL, STOCK_DISPONIBLE_TOTAL, FOB, COSTO_PROMEDIO,
                           VALOR_INVENTARIO_TOTAL, PRECIO_SIN_IVA, DESCUENTO_MAXIMO,
                           PRIMERA_COMPRA, ULTIMA_COMPRA, ULTIMA_VENTA,
                           VENDIDO_ULTIMO_MES, NUM_TRANSFERENCIAS, AGENCIAS_Y_UBICACIONES
                    FROM MV_INVENTARIO_CONSOLIDADO
                    WHERE 1 = 1 {where}
                    ORDER BY {orden}
                    {paginado}";

                var sqlCount = $@"
                    SELECT COUNT(*) FROM MV_INVENTARIO_CONSOLIDADO WHERE 1 = 1 {where}";

                var dataOracle = new List<InventarioConsolidadoDto>();
                int totalRegistros = 0;

                // ── Oracle ───────────────────────────────────────────────────────
                await using (var conn = new OracleConnection(_cnn))
                {
                    await conn.OpenAsync(ct);

                    await using (var cmdCount = new OracleCommand(sqlCount, conn))
                    {
                        foreach (var p in prm)
                            cmdCount.Parameters.Add(new OracleParameter(p.ParameterName, p.Value));

                        totalRegistros = Convert.ToInt32(await cmdCount.ExecuteScalarAsync(ct));
                    }

                    if (totalRegistros > 0)
                    {
                        await using (var cmd = new OracleCommand(sql, conn))
                        {
                            cmd.Parameters.AddRange(prm.ToArray());

                            if (request.RegistrosPorPagina != -1)
                            {
                                cmd.Parameters.Add(new OracleParameter("skip", (request.Pagina - 1) * request.RegistrosPorPagina));
                                cmd.Parameters.Add(new OracleParameter("take", request.RegistrosPorPagina));
                            }

                            cmd.FetchSize = 200 * 1024;

                            await using (var r = await cmd.ExecuteReaderAsync(ct))
                            {
                                while (await r.ReadAsync(ct))
                                    dataOracle.Add(MapFromOracle(r));
                            }
                        }
                    }
                }

                // ── PostgreSQL ───────────────────────────────────────────────────
                if (dataOracle.Any())
                {
                    var codigos = dataOracle.Select(d => d.CodigoArticulo).ToList();

                    await using (var pgConn = new NpgsqlConnection(_connectionString))
                    {
                        await pgConn.OpenAsync(ct);

                        var tiempos = new Dictionary<string, int>();
                        await using (var cmdT = new NpgsqlCommand(
                            "SELECT codigo_articulo, tiempo_entrega FROM alm_tiempo_entrega WHERE codigo_articulo = ANY(@arts)", pgConn))
                        {
                            cmdT.Parameters.AddWithValue("arts", codigos.ToArray());
                            await using (var rt = await cmdT.ExecuteReaderAsync(ct))
                            {
                                while (await rt.ReadAsync(ct))
                                    tiempos[rt.GetString(0)] = rt.GetInt32(1);
                            }
                        }

                        var cantidades = new Dictionary<string, int>();
                        await using (var cmdC = new NpgsqlCommand(
                            "SELECT codigo_articulo, cantidad_minima FROM alm_cantidad_minima WHERE codigo_articulo = ANY(@arts)", pgConn))
                        {
                            cmdC.Parameters.AddWithValue("arts", codigos.ToArray());
                            await using (var rc = await cmdC.ExecuteReaderAsync(ct))
                            {
                                while (await rc.ReadAsync(ct))
                                    cantidades[rc.GetString(0)] = rc.GetInt32(1);
                            }
                        }

                        foreach (var item in dataOracle)
                        {
                            item.TiempoEntrega = tiempos.GetValueOrDefault(item.CodigoArticulo, 180);
                            item.CantidadMinima = cantidades.GetValueOrDefault(item.CodigoArticulo, 1);
                        }
                    }
                }

                return Ok(new
                {
                    success = true,
                    paginaActual = request.Pagina,
                    registrosPorPagina = request.RegistrosPorPagina,
                    totalRegistros,
                    totalPaginas = request.RegistrosPorPagina == -1
                                        ? 1
                                        : (int)Math.Ceiling(totalRegistros / (double)request.RegistrosPorPagina),
                    data = dataOracle
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error de Oracle en GetInventario");
                return StatusCode(500, new { success = false, message = "Error al consultar Oracle", error = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado en GetInventario");
                return StatusCode(500, new { success = false, message = "Error inesperado", error = ex.Message });
            }
        }

        // ============================================================
        //  PUT tiempo-entrega/{codigoArticulo}
        // ============================================================
        [HttpPut("tiempo-entrega/{codigoArticulo}")]
        public async Task<IActionResult> ActualizarTiempoEntrega(
            string codigoArticulo,
            [FromBody] TiempoEntregaRequest req,
            CancellationToken ct)
        {
            if (req == null || req.TiempoEntrega < 0)
                return BadRequest(new { success = false, message = "Datos incompletos o inválidos" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                await using (var checkCmd = new NpgsqlCommand(
                    "SELECT id FROM alm_tiempo_entrega WHERE codigo_articulo = @codigo", con, tx))
                {
                    checkCmd.Parameters.AddWithValue("codigo", codigoArticulo);
                    var existeId = await checkCmd.ExecuteScalarAsync(ct);

                    if (existeId != null)
                    {
                        await using var updateCmd = new NpgsqlCommand(
                            @"UPDATE alm_tiempo_entrega
                              SET tiempo_entrega = @tiempo, usuario_modif = @usuario, fecha_modif = NOW()
                              WHERE codigo_articulo = @codigo", con, tx);
                        updateCmd.Parameters.AddWithValue("codigo", codigoArticulo);
                        updateCmd.Parameters.AddWithValue("tiempo", req.TiempoEntrega);
                        updateCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                        await updateCmd.ExecuteNonQueryAsync(ct);
                    }
                    else
                    {
                        await using var insertCmd = new NpgsqlCommand(
                            @"INSERT INTO alm_tiempo_entrega (codigo_articulo, tiempo_entrega, usuario_modif, fecha_modif)
                              VALUES (@codigo, @tiempo, @usuario, NOW()) RETURNING id", con, tx);
                        insertCmd.Parameters.AddWithValue("codigo", codigoArticulo);
                        insertCmd.Parameters.AddWithValue("tiempo", req.TiempoEntrega);
                        insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                        await insertCmd.ExecuteScalarAsync(ct);
                    }
                }

                await tx.CommitAsync(ct);

                _logger.LogInformation("Tiempo de entrega actualizado: {articulo} = {dias} días por {usuario}",
                    codigoArticulo, req.TiempoEntrega, req.Usuario);

                return Ok(new
                {
                    success = true,
                    message = "Tiempo de entrega actualizado correctamente",
                    articulo = codigoArticulo,
                    tiempoEntrega = req.TiempoEntrega
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error actualizando tiempo de entrega para {articulo}", codigoArticulo);
                return StatusCode(500, new { success = false, message = "Error al actualizar tiempo de entrega", error = ex.Message });
            }
        }

        // ============================================================
        //  PUT tiempo-entrega/batch
        // ============================================================
        [HttpPut("tiempo-entrega/batch")]
        public async Task<IActionResult> ActualizarTiemposEntregaLote(
            [FromBody] TiempoEntregaBatchRequest req,
            CancellationToken ct)
        {
            if (req == null || req.Articulos == null || !req.Articulos.Any())
                return BadRequest(new { success = false, message = "Debe proporcionar al menos un artículo" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                var actualizados = 0;
                var insertados = 0;

                foreach (var item in req.Articulos)
                {
                    await using (var checkCmd = new NpgsqlCommand(
                        "SELECT id FROM alm_tiempo_entrega WHERE codigo_articulo = @codigo", con, tx))
                    {
                        checkCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                        var existeId = await checkCmd.ExecuteScalarAsync(ct);

                        if (existeId != null)
                        {
                            await using var updateCmd = new NpgsqlCommand(
                                @"UPDATE alm_tiempo_entrega
                                  SET tiempo_entrega = @tiempo, usuario_modif = @usuario, fecha_modif = NOW()
                                  WHERE codigo_articulo = @codigo", con, tx);
                            updateCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                            updateCmd.Parameters.AddWithValue("tiempo", item.TiempoEntrega);
                            updateCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                            await updateCmd.ExecuteNonQueryAsync(ct);
                            actualizados++;
                        }
                        else
                        {
                            await using var insertCmd = new NpgsqlCommand(
                                @"INSERT INTO alm_tiempo_entrega (codigo_articulo, tiempo_entrega, usuario_modif, fecha_modif)
                                  VALUES (@codigo, @tiempo, @usuario, NOW())", con, tx);
                            insertCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                            insertCmd.Parameters.AddWithValue("tiempo", item.TiempoEntrega);
                            insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                            await insertCmd.ExecuteNonQueryAsync(ct);
                            insertados++;
                        }
                    }
                }

                await tx.CommitAsync(ct);

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado: {actualizados} actualizados, {insertados} insertados",
                    actualizados,
                    insertados,
                    totalProcesados = req.Articulos.Count
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error en actualización por lote");
                return StatusCode(500, new { success = false, message = "Error al actualizar tiempos de entrega", error = ex.Message });
            }
        }

        // ============================================================
        //  GET tiempo-entrega/{codigoArticulo}
        // ============================================================
        [HttpGet("tiempo-entrega/{codigoArticulo}")]
        public async Task<IActionResult> ObtenerTiempoEntrega(string codigoArticulo, CancellationToken ct)
        {
            try
            {
                await using var con = new NpgsqlConnection(_connectionString);
                await con.OpenAsync(ct);

                await using var cmd = new NpgsqlCommand(
                    @"SELECT codigo_articulo, tiempo_entrega, usuario_modif, fecha_modif
                      FROM alm_tiempo_entrega WHERE codigo_articulo = @codigo", con);
                cmd.Parameters.AddWithValue("codigo", codigoArticulo);

                await using (var reader = await cmd.ExecuteReaderAsync(ct))
                {
                    if (await reader.ReadAsync(ct))
                        return Ok(new
                        {
                            success = true,
                            articulo = reader.GetString(0),
                            tiempoEntrega = reader.GetInt32(1),
                            usuarioModif = reader.IsDBNull(2) ? null : reader.GetString(2),
                            fechaModif = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3)
                        });
                }

                return Ok(new
                {
                    success = true,
                    articulo = codigoArticulo,
                    tiempoEntrega = 180,
                    mensaje = "Usando tiempo de entrega por defecto"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo tiempo de entrega");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // ============================================================
        //  DELETE tiempo-entrega/{codigoArticulo}
        // ============================================================
        [HttpDelete("tiempo-entrega/{codigoArticulo}")]
        public async Task<IActionResult> EliminarTiempoEntrega(string codigoArticulo, CancellationToken ct)
        {
            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                await using var cmd = new NpgsqlCommand(
                    "DELETE FROM alm_tiempo_entrega WHERE codigo_articulo = @codigo RETURNING id", con, tx);
                cmd.Parameters.AddWithValue("codigo", codigoArticulo);

                var deletedId = await cmd.ExecuteScalarAsync(ct);

                if (deletedId == null)
                    return NotFound(new
                    {
                        success = false,
                        message = $"No existe tiempo de entrega personalizado para '{codigoArticulo}'"
                    });

                await tx.CommitAsync(ct);

                return Ok(new
                {
                    success = true,
                    message = "Tiempo de entrega personalizado eliminado. Ahora usará el valor por defecto (180 días)",
                    articulo = codigoArticulo
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error eliminando tiempo de entrega");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // ============================================================
        //  POST refrescar
        // ============================================================
        [HttpPost("refrescar")]
        public async Task<IActionResult> RefrescarVista(CancellationToken cancellationToken = default)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _logger.LogWarning("⚠️ Refrescando vista materializada manualmente");

            try
            {
                await using (var conn = new OracleConnection(_cnn))
                {
                    await conn.OpenAsync(cancellationToken);

                    await using (var cmd = new OracleCommand(
                        "BEGIN DBMS_MVIEW.REFRESH('MV_INVENTARIO_CONSOLIDADO', 'C'); END;", conn))
                    {
                        cmd.CommandTimeout = 600;
                        await cmd.ExecuteNonQueryAsync(cancellationToken);
                    }
                }

                sw.Stop();
                _logger.LogInformation("✅ Vista refrescada en {ms}ms", sw.ElapsedMilliseconds);

                return Ok(new
                {
                    success = true,
                    mensaje = "Vista materializada actualizada correctamente",
                    tiempoMs = sw.ElapsedMilliseconds
                });
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogError(ex, "Error refrescando vista");
                return StatusCode(500, new { success = false, error = ex.Message, tiempoMs = sw.ElapsedMilliseconds });
            }
        }

        // ============================================================
        //  POST tiempo-entrega
        // ============================================================
        [HttpPost("tiempo-entrega")]
        public async Task<IActionResult> CrearTiempoEntrega(
            [FromBody] TiempoEntregaCreateRequest req,
            CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.CodigoArticulo) || req.TiempoEntrega < 0)
                return BadRequest(new { success = false, message = "Datos incompletos o inválidos" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                await using (var checkCmd = new NpgsqlCommand(
                    "SELECT id FROM alm_tiempo_entrega WHERE codigo_articulo = @codigo", con, tx))
                {
                    checkCmd.Parameters.AddWithValue("codigo", req.CodigoArticulo);
                    var existeId = await checkCmd.ExecuteScalarAsync(ct);

                    if (existeId != null)
                    {
                        await using var updateCmd = new NpgsqlCommand(
                            @"UPDATE alm_tiempo_entrega
                              SET tiempo_entrega = @tiempo, usuario_modif = @usuario, fecha_modif = NOW()
                              WHERE codigo_articulo = @codigo", con, tx);
                        updateCmd.Parameters.AddWithValue("codigo", req.CodigoArticulo);
                        updateCmd.Parameters.AddWithValue("tiempo", req.TiempoEntrega);
                        updateCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                        await updateCmd.ExecuteNonQueryAsync(ct);

                        await tx.CommitAsync(ct);
                        _logger.LogInformation("Tiempo de entrega actualizado: {articulo} = {dias} días", req.CodigoArticulo, req.TiempoEntrega);

                        return Ok(new
                        {
                            success = true,
                            message = "Tiempo de entrega actualizado correctamente",
                            accion = "actualizado",
                            articulo = req.CodigoArticulo,
                            tiempoEntrega = req.TiempoEntrega
                        });
                    }
                    else
                    {
                        await using var insertCmd = new NpgsqlCommand(
                            @"INSERT INTO alm_tiempo_entrega (codigo_articulo, tiempo_entrega, usuario_modif, fecha_modif)
                              VALUES (@codigo, @tiempo, @usuario, NOW()) RETURNING id", con, tx);
                        insertCmd.Parameters.AddWithValue("codigo", req.CodigoArticulo);
                        insertCmd.Parameters.AddWithValue("tiempo", req.TiempoEntrega);
                        insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                        var newId = await insertCmd.ExecuteScalarAsync(ct);

                        await tx.CommitAsync(ct);
                        _logger.LogInformation("Tiempo de entrega creado: {articulo} = {dias} días", req.CodigoArticulo, req.TiempoEntrega);

                        return Ok(new
                        {
                            success = true,
                            message = "Tiempo de entrega creado correctamente",
                            accion = "creado",
                            id = newId,
                            articulo = req.CodigoArticulo,
                            tiempoEntrega = req.TiempoEntrega
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error creando tiempo de entrega para {articulo}", req.CodigoArticulo);
                return StatusCode(500, new { success = false, message = "Error al crear tiempo de entrega", error = ex.Message });
            }
        }

        // ============================================================
        //  POST tiempo-entrega/batch
        // ============================================================
        [HttpPost("tiempo-entrega/batch")]
        public async Task<IActionResult> CrearTiemposEntregaLote(
            [FromBody] TiempoEntregaBatchRequest req,
            CancellationToken ct)
        {
            if (req == null || req.Articulos == null || !req.Articulos.Any())
                return BadRequest(new { success = false, message = "Debe proporcionar al menos un artículo" });

            var articulosInvalidos = req.Articulos.Where(a => string.IsNullOrWhiteSpace(a.CodigoArticulo)).ToList();
            if (articulosInvalidos.Any())
                return BadRequest(new
                {
                    success = false,
                    message = "Todos los artículos deben tener un código válido",
                    articulosInvalidos = articulosInvalidos.Count
                });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                var actualizados = 0;
                var insertados = 0;
                var errores = new List<string>();

                foreach (var item in req.Articulos)
                {
                    try
                    {
                        await using (var checkCmd = new NpgsqlCommand(
                            "SELECT id FROM alm_tiempo_entrega WHERE codigo_articulo = @codigo", con, tx))
                        {
                            checkCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                            var existeId = await checkCmd.ExecuteScalarAsync(ct);

                            if (existeId != null)
                            {
                                await using var updateCmd = new NpgsqlCommand(
                                    @"UPDATE alm_tiempo_entrega
                                      SET tiempo_entrega = @tiempo, usuario_modif = @usuario, fecha_modif = NOW()
                                      WHERE codigo_articulo = @codigo", con, tx);
                                updateCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                                updateCmd.Parameters.AddWithValue("tiempo", item.TiempoEntrega);
                                updateCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                                await updateCmd.ExecuteNonQueryAsync(ct);
                                actualizados++;
                            }
                            else
                            {
                                await using var insertCmd = new NpgsqlCommand(
                                    @"INSERT INTO alm_tiempo_entrega (codigo_articulo, tiempo_entrega, usuario_modif, fecha_modif)
                                      VALUES (@codigo, @tiempo, @usuario, NOW())", con, tx);
                                insertCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                                insertCmd.Parameters.AddWithValue("tiempo", item.TiempoEntrega);
                                insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                                await insertCmd.ExecuteNonQueryAsync(ct);
                                insertados++;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        errores.Add($"Error en artículo {item.CodigoArticulo}: {ex.Message}");
                        _logger.LogWarning(ex, "Error procesando artículo {codigo}", item.CodigoArticulo);
                    }
                }

                await tx.CommitAsync(ct);

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado: {insertados} creados, {actualizados} actualizados",
                    insertados,
                    actualizados,
                    totalProcesados = insertados + actualizados,
                    totalEnviados = req.Articulos.Count,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error en creación por lote");
                return StatusCode(500, new { success = false, message = "Error al crear tiempos de entrega en lote", error = ex.Message });
            }
        }

        // ============================================================
        //  PUT cantidad-minima/{codigoArticulo}
        // ============================================================
        [HttpPut("cantidad-minima/{codigoArticulo}")]
        public async Task<IActionResult> ActualizarCantidadMinima(
            string codigoArticulo,
            [FromBody] CantidadMinimaRequest req,
            CancellationToken ct)
        {
            if (req == null || req.CantidadMinima < 0)
                return BadRequest(new { success = false, message = "Datos incompletos o inválidos" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                await using (var checkCmd = new NpgsqlCommand(
                    "SELECT id FROM alm_cantidad_minima WHERE codigo_articulo = @codigo", con, tx))
                {
                    checkCmd.Parameters.AddWithValue("codigo", codigoArticulo);
                    var existeId = await checkCmd.ExecuteScalarAsync(ct);

                    if (existeId != null)
                    {
                        await using var updateCmd = new NpgsqlCommand(
                            @"UPDATE alm_cantidad_minima
                              SET cantidad_minima = @cantidad, usuario_modif = @usuario, fecha_modif = NOW()
                              WHERE codigo_articulo = @codigo", con, tx);
                        updateCmd.Parameters.AddWithValue("codigo", codigoArticulo);
                        updateCmd.Parameters.AddWithValue("cantidad", req.CantidadMinima);
                        updateCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                        await updateCmd.ExecuteNonQueryAsync(ct);
                    }
                    else
                    {
                        await using var insertCmd = new NpgsqlCommand(
                            @"INSERT INTO alm_cantidad_minima (codigo_articulo, cantidad_minima, usuario_modif, fecha_modif)
                              VALUES (@codigo, @cantidad, @usuario, NOW()) RETURNING id", con, tx);
                        insertCmd.Parameters.AddWithValue("codigo", codigoArticulo);
                        insertCmd.Parameters.AddWithValue("cantidad", req.CantidadMinima);
                        insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                        await insertCmd.ExecuteScalarAsync(ct);
                    }
                }

                await tx.CommitAsync(ct);
                _logger.LogInformation("Cantidad mínima actualizada: {articulo} = {cantidad} uds por {usuario}",
                    codigoArticulo, req.CantidadMinima, req.Usuario);

                return Ok(new
                {
                    success = true,
                    message = "Cantidad mínima actualizada correctamente",
                    articulo = codigoArticulo,
                    cantidadMinima = req.CantidadMinima
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error actualizando cantidad mínima para {articulo}", codigoArticulo);
                return StatusCode(500, new { success = false, message = "Error al actualizar cantidad mínima", error = ex.Message });
            }
        }

        // ============================================================
        //  PUT cantidad-minima/batch
        // ============================================================
        [HttpPut("cantidad-minima/batch")]
        public async Task<IActionResult> ActualizarCantidadesMinimasLote(
            [FromBody] CantidadMinimaBatchRequest req,
            CancellationToken ct)
        {
            if (req == null || req.Articulos == null || !req.Articulos.Any())
                return BadRequest(new { success = false, message = "Debe proporcionar al menos un artículo" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                var actualizados = 0;
                var insertados = 0;

                foreach (var item in req.Articulos)
                {
                    await using (var checkCmd = new NpgsqlCommand(
                        "SELECT id FROM alm_cantidad_minima WHERE codigo_articulo = @codigo", con, tx))
                    {
                        checkCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                        var existeId = await checkCmd.ExecuteScalarAsync(ct);

                        if (existeId != null)
                        {
                            await using var updateCmd = new NpgsqlCommand(
                                @"UPDATE alm_cantidad_minima
                                  SET cantidad_minima = @cantidad, usuario_modif = @usuario, fecha_modif = NOW()
                                  WHERE codigo_articulo = @codigo", con, tx);
                            updateCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                            updateCmd.Parameters.AddWithValue("cantidad", item.CantidadMinima);
                            updateCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                            await updateCmd.ExecuteNonQueryAsync(ct);
                            actualizados++;
                        }
                        else
                        {
                            await using var insertCmd = new NpgsqlCommand(
                                @"INSERT INTO alm_cantidad_minima (codigo_articulo, cantidad_minima, usuario_modif, fecha_modif)
                                  VALUES (@codigo, @cantidad, @usuario, NOW())", con, tx);
                            insertCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                            insertCmd.Parameters.AddWithValue("cantidad", item.CantidadMinima);
                            insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                            await insertCmd.ExecuteNonQueryAsync(ct);
                            insertados++;
                        }
                    }
                }

                await tx.CommitAsync(ct);

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado: {actualizados} actualizados, {insertados} insertados",
                    actualizados,
                    insertados,
                    totalProcesados = req.Articulos.Count
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error en actualización por lote de cantidades mínimas");
                return StatusCode(500, new { success = false, message = "Error al actualizar cantidades mínimas", error = ex.Message });
            }
        }

        // ============================================================
        //  GET cantidad-minima/{codigoArticulo}
        // ============================================================
        [HttpGet("cantidad-minima/{codigoArticulo}")]
        public async Task<IActionResult> ObtenerCantidadMinima(string codigoArticulo, CancellationToken ct)
        {
            try
            {
                await using var con = new NpgsqlConnection(_connectionString);
                await con.OpenAsync(ct);

                await using var cmd = new NpgsqlCommand(
                    @"SELECT codigo_articulo, cantidad_minima, usuario_modif, fecha_modif
                      FROM alm_cantidad_minima WHERE codigo_articulo = @codigo", con);
                cmd.Parameters.AddWithValue("codigo", codigoArticulo);

                await using (var reader = await cmd.ExecuteReaderAsync(ct))
                {
                    if (await reader.ReadAsync(ct))
                        return Ok(new
                        {
                            success = true,
                            articulo = reader.GetString(0),
                            cantidadMinima = reader.GetInt32(1),
                            usuarioModif = reader.IsDBNull(2) ? null : reader.GetString(2),
                            fechaModif = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3)
                        });
                }

                return Ok(new
                {
                    success = true,
                    articulo = codigoArticulo,
                    cantidadMinima = 0,
                    mensaje = "Usando cantidad mínima por defecto"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo cantidad mínima");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // ============================================================
        //  DELETE cantidad-minima/{codigoArticulo}
        // ============================================================
        [HttpDelete("cantidad-minima/{codigoArticulo}")]
        public async Task<IActionResult> EliminarCantidadMinima(string codigoArticulo, CancellationToken ct)
        {
            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                await using var cmd = new NpgsqlCommand(
                    "DELETE FROM alm_cantidad_minima WHERE codigo_articulo = @codigo RETURNING id", con, tx);
                cmd.Parameters.AddWithValue("codigo", codigoArticulo);

                var deletedId = await cmd.ExecuteScalarAsync(ct);

                if (deletedId == null)
                    return NotFound(new
                    {
                        success = false,
                        message = $"No existe cantidad mínima personalizada para '{codigoArticulo}'"
                    });

                await tx.CommitAsync(ct);

                return Ok(new
                {
                    success = true,
                    message = "Cantidad mínima personalizada eliminada. Ahora usará el valor por defecto (0)",
                    articulo = codigoArticulo
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error eliminando cantidad mínima");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // ============================================================
        //  POST cantidad-minima
        // ============================================================
        [HttpPost("cantidad-minima")]
        public async Task<IActionResult> CrearCantidadMinima(
            [FromBody] CantidadMinimaCreateRequest req,
            CancellationToken ct)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.CodigoArticulo) || req.CantidadMinima < 0)
                return BadRequest(new { success = false, message = "Datos incompletos o inválidos" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                await using (var checkCmd = new NpgsqlCommand(
                    "SELECT id FROM alm_cantidad_minima WHERE codigo_articulo = @codigo", con, tx))
                {
                    checkCmd.Parameters.AddWithValue("codigo", req.CodigoArticulo);
                    var existeId = await checkCmd.ExecuteScalarAsync(ct);

                    if (existeId != null)
                        return Conflict(new
                        {
                            success = false,
                            message = $"Ya existe cantidad mínima para '{req.CodigoArticulo}'. Use PUT para actualizar."
                        });
                }

                await using var insertCmd = new NpgsqlCommand(
                    @"INSERT INTO alm_cantidad_minima (codigo_articulo, cantidad_minima, usuario_modif, fecha_modif)
                      VALUES (@codigo, @cantidad, @usuario, NOW()) RETURNING id", con, tx);
                insertCmd.Parameters.AddWithValue("codigo", req.CodigoArticulo);
                insertCmd.Parameters.AddWithValue("cantidad", req.CantidadMinima);
                insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                var nuevoId = await insertCmd.ExecuteScalarAsync(ct);

                await tx.CommitAsync(ct);
                _logger.LogInformation("Cantidad mínima creada: {articulo} = {cantidad} uds", req.CodigoArticulo, req.CantidadMinima);

                return CreatedAtAction(nameof(ObtenerCantidadMinima),
                    new { codigoArticulo = req.CodigoArticulo },
                    new
                    {
                        success = true,
                        message = "Cantidad mínima creada correctamente",
                        id = nuevoId,
                        articulo = req.CodigoArticulo,
                        cantidadMinima = req.CantidadMinima
                    });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error creando cantidad mínima para {articulo}", req.CodigoArticulo);
                return StatusCode(500, new { success = false, message = "Error al crear cantidad mínima", error = ex.Message });
            }
        }

        // ============================================================
        //  POST cantidad-minima/batch
        // ============================================================
        [HttpPost("cantidad-minima/batch")]
        public async Task<IActionResult> CrearCantidadesMinimasLote(
            [FromBody] CantidadMinimaBatchCreateRequest req,
            CancellationToken ct)
        {
            if (req == null || req.Articulos == null || !req.Articulos.Any())
                return BadRequest(new { success = false, message = "Debe proporcionar al menos un artículo" });

            await using var con = new NpgsqlConnection(_connectionString);
            await con.OpenAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            try
            {
                var insertados = 0;
                var omitidos = 0;
                var errores = new List<string>();

                foreach (var item in req.Articulos)
                {
                    if (string.IsNullOrWhiteSpace(item.CodigoArticulo) || item.CantidadMinima < 0)
                    {
                        errores.Add($"Artículo inválido: {item.CodigoArticulo ?? "null"}");
                        omitidos++;
                        continue;
                    }

                    await using (var checkCmd = new NpgsqlCommand(
                        "SELECT id FROM alm_cantidad_minima WHERE codigo_articulo = @codigo", con, tx))
                    {
                        checkCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                        var existeId = await checkCmd.ExecuteScalarAsync(ct);

                        if (existeId != null)
                        {
                            errores.Add($"Ya existe cantidad mínima para: {item.CodigoArticulo}");
                            omitidos++;
                            continue;
                        }
                    }

                    await using var insertCmd = new NpgsqlCommand(
                        @"INSERT INTO alm_cantidad_minima (codigo_articulo, cantidad_minima, usuario_modif, fecha_modif)
                          VALUES (@codigo, @cantidad, @usuario, NOW())", con, tx);
                    insertCmd.Parameters.AddWithValue("codigo", item.CodigoArticulo);
                    insertCmd.Parameters.AddWithValue("cantidad", item.CantidadMinima);
                    insertCmd.Parameters.AddWithValue("usuario", req.Usuario ?? "API");
                    await insertCmd.ExecuteNonQueryAsync(ct);
                    insertados++;
                }

                await tx.CommitAsync(ct);
                _logger.LogInformation("Creación en lote: {insertados} insertados, {omitidos} omitidos", insertados, omitidos);

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado: {insertados} creados, {omitidos} omitidos",
                    insertados,
                    omitidos,
                    totalProcesados = req.Articulos.Count,
                    errores = errores.Any() ? errores : null
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Error en creación por lote de cantidades mínimas");
                return StatusCode(500, new { success = false, message = "Error al crear cantidades mínimas", error = ex.Message });
            }
        }

        // ============================================================
        //  GET tiempo-entrega  (todos)
        // ============================================================
        [HttpGet("tiempo-entrega")]
        public async Task<IActionResult> GetAllTiemposEntrega(CancellationToken ct)
        {
            try
            {
                await using var con = new NpgsqlConnection(_connectionString);
                await con.OpenAsync(ct);

                await using var cmd = new NpgsqlCommand(
                    @"SELECT codigo_articulo, tiempo_entrega, usuario_modif, fecha_modif
                      FROM alm_tiempo_entrega ORDER BY codigo_articulo", con);

                var lista = new List<object>();
                await using (var r = await cmd.ExecuteReaderAsync(ct))
                {
                    while (await r.ReadAsync(ct))
                        lista.Add(new
                        {
                            articulo = r.GetString(0),
                            tiempoEntrega = r.GetInt32(1),
                            usuarioModif = r.IsDBNull(2) ? null : r.GetString(2),
                            fechaModif = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3)
                        });
                }

                return Ok(new { success = true, data = lista });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo todos los tiempos de entrega");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // ============================================================
        //  GET cantidad-minima  (todos)
        // ============================================================
        [HttpGet("cantidad-minima")]
        public async Task<IActionResult> GetAllCantidadesMinimas(CancellationToken ct)
        {
            try
            {
                await using var con = new NpgsqlConnection(_connectionString);
                await con.OpenAsync(ct);

                await using var cmd = new NpgsqlCommand(
                    @"SELECT codigo_articulo, cantidad_minima, usuario_modif, fecha_modif
                      FROM alm_cantidad_minima ORDER BY codigo_articulo", con);

                var lista = new List<object>();
                await using (var r = await cmd.ExecuteReaderAsync(ct))
                {
                    while (await r.ReadAsync(ct))
                        lista.Add(new
                        {
                            articulo = r.GetString(0),
                            cantidadMinima = r.GetInt32(1),
                            usuarioModif = r.IsDBNull(2) ? null : r.GetString(2),
                            fechaModif = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3)
                        });
                }

                return Ok(new { success = true, data = lista });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo todas las cantidades mínimas");
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // ============================================================
        //  GET repuestos-por-oficina/{oficinaId}
        //  FIX 4: Agregado CancellationToken que faltaba
        // ============================================================
        [HttpGet("repuestos-por-oficina/{oficinaId}")]
        public async Task<ActionResult<object>> GetInventarioRepuestosPorOficina(
            string oficinaId,
            CancellationToken ct) // ← FIX: agregado CancellationToken
        {
            if (string.IsNullOrWhiteSpace(oficinaId))
                return BadRequest("El ID de oficina es requerido");

            var inventario = new List<InventarioRepuestoDto>();

            try
            {
                // ── Oracle ───────────────────────────────────────────────────────
                await using (var connection = new OracleConnection(_cnn))
                {
                    await connection.OpenAsync(ct); // ← FIX: pasar ct

                    const string query = @"
                        WITH promedio_costo AS (
                          select artl_articulo,
                            ROUND(NVL(case when sum(existencia)=0 then 0
                                          else sum(existencia*costo)/sum(existencia) end,0),2) costo_promedio
                          from alm_ubicacion where artl_clase IN ('IR20JAC','IR21FAW') group by artl_articulo
                        ),primera_fech_compra AS (
                          select dc.artl_articulo,min(c.fechemis) fecha from alm_detamovi dc
                          left join com_compras c on(c.prov_compania=dc.cmpr_compania and c.prov_ceduruc=dc.cmpr_ceduruc and c.serie=dc.cmpr_serie and c.numero=dc.cmpr_numero and c.alcance=dc.cmpr_alcance)
                          where dc.entrsali='E' and dc.cmpr_numero is not null and c.egen_estado not in('AN') and dc.artl_clase IN('IR20JAC','IR21FAW')
                          group by dc.artl_articulo
                        ),ultima_fech_compra AS (
                          select dc.artl_articulo,max(c.fechemis) fecha from alm_detamovi dc
                          left join com_compras c on(c.prov_compania=dc.cmpr_compania and c.prov_ceduruc=dc.cmpr_ceduruc and c.serie=dc.cmpr_serie and c.numero=dc.cmpr_numero and c.alcance=dc.cmpr_alcance)
                          where dc.entrsali='E' and dc.cmpr_numero is not null and c.egen_estado not in('AN') and dc.artl_clase IN('IR20JAC','IR21FAW')
                          group by dc.artl_articulo
                        ),ultima_fech_venta AS (
                          select dc.artl_articulo,max(v.fecha) fecha from alm_detamovi dc
                          left join ven_ventas v on(v.ofcn_compania=dc.vnta_compania and v.ofcn_oficina=dc.vnta_oficina and v.serie=dc.vnta_serie and v.numero=dc.vnta_numero and v.tpcm_tipocomp=dc.vnta_tipocomp)
                          where dc.entrsali='S' and dc.vnta_numero is not null and dc.vnta_serie is not null and v.egen_estado not in('AN') and dc.artl_clase IN('IR20JAC','IR21FAW')
                          group by dc.artl_articulo
                        ),stock_prod AS (
                          select artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode,
                            pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina) stock,
                            pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode) reservado
                          from alm_ubicacion where artl_clase IN('IR20JAC','IR21FAW')
                        ),num_transfer as (
                          select dc.artl_articulo,count(*) total_transf from alm_detamovi dc
                          left join alm_entrasali es on(es.ofcn_compania=dc.ensa_compania and es.ofcn_oficina=dc.ensa_oficina and es.tpdc_tipodocu=dc.ensa_tipodocu and es.numero=dc.ensa_numero)
                          where dc.entrsali='S' and dc.ensa_tipodocu='TE' and es.egen_estado not in('AN') and dc.artl_clase IN('IR20JAC','IR21FAW')
                          group by dc.artl_articulo
                        ),cant_ventas_ult_mes as (
                          select dc.artl_articulo,dc.vnta_oficina,nvl(sum(dc.cantidad),0) cantidad from alm_detamovi dc
                          left join ven_ventas v on(v.ofcn_compania=dc.vnta_compania and v.ofcn_oficina=dc.vnta_oficina and v.serie=dc.vnta_serie and v.numero=dc.vnta_numero and v.tpcm_tipocomp=dc.vnta_tipocomp)
                          where dc.entrsali='S' and dc.vnta_numero is not null and dc.vnta_serie is not null and v.egen_estado not in('AN')
                            and v.fecha>=add_months(trunc(sysdate),-1) and v.fecha<trunc(sysdate)+1 and dc.artl_clase IN('IR20JAC','IR21FAW')
                          group by dc.artl_articulo,dc.vnta_oficina
                        )
                        SELECT ub.secc_oficina OFICINA_ID,ofi.nombcort OFICINA,ub.secc_codibode BODEGA_ID,bo.descripc BODEGA,
                               ub.artl_clase CLASE_ID,cl.descripc CLASE,ub.artl_codigrup GRUPO_ID,gr.descripc GRUPO,
                               ub.artl_articulo ARTICULO,ar.nombre NOMBRE,ub.codiperc UBICACION,
                               ar.licp_codigo LINEA_COMP_ID,lc.descrip LINEA_COMPETENCIA,
                               s.stock STOCK,s.reservado STOCK_RESERVADO,(s.stock-s.reservado) STOCK_DISPONIBLE,
                               ar.valorfob FOB,ub.costo COSTO_UNI,(s.stock*ub.costo) COSTO_TOTAL,
                               pc.costo_promedio COSTO_PROMEDIO,pr.precvent PRECIO_SIN_IVA,pr.porcdesc DESCUENTO_MAXIMO,
                               pcom.fecha PRIMERA_FECHA_COMPRA,ucom.fecha ULTIMA_FECHA_COMPRA,uven.fecha ULTIMA_FECHA_VENTA,
                               nvl(cvum.cantidad,0) CANT_VENDIDA_ULT_MES,nvl(nt.total_transf,0) NUMERO_DE_TRANSFERENCIAS
                        FROM alm_ubicacion ub
                        left join alm_articulos ar on(ub.artl_articulo=ar.articulo and ub.artl_clase=ar.grar_clase and ub.artl_codigrup=ar.grar_codigrup and ub.artl_compania=ar.grar_compania)
                        left join alm_clasinve cl on(cl.clase=ub.artl_clase)
                        left join alm_gruparti gr on(gr.cinv_clase=ub.artl_clase and gr.codigrup=ub.artl_codigrup)
                        left join alm_linecomp lc on(lc.codigo=ar.licp_codigo)
                        left join promedio_costo pc on(pc.artl_articulo=ub.artl_articulo)
                        left join ven_precdesc pr on(pr.artl_articulo=ar.articulo and pr.artl_clase=ar.grar_clase and pr.artl_codigrup=ar.grar_codigrup and pr.artl_compania=ar.grar_compania and pr.lspr_lspr_id=1)
                        left join primera_fech_compra pcom on(pcom.artl_articulo=ub.artl_articulo)
                        left join ultima_fech_compra ucom on(ucom.artl_articulo=ub.artl_articulo)
                        left join ultima_fech_venta uven on(uven.artl_articulo=ub.artl_articulo)
                        left join stock_prod s on(s.artl_articulo=ub.artl_articulo and s.artl_clase=ub.artl_clase and s.artl_codigrup=ub.artl_codigrup and s.artl_compania=ub.artl_compania and s.secc_oficina=ub.secc_oficina and s.secc_codibode=ub.secc_codibode)
                        left join num_transfer nt on(nt.artl_articulo=ub.artl_articulo)
                        left join gen_oficina ofi on(ofi.oficina=ub.secc_oficina)
                        left join alm_bodegas bo on(bo.codibode=ub.secc_codibode)
                        left join cant_ventas_ult_mes cvum on(cvum.artl_articulo=ub.artl_articulo and cvum.vnta_oficina=ub.secc_oficina)
                        WHERE ub.artl_clase IN('IR20JAC','IR21FAW') AND ub.secc_oficina=:oficinaId
                        order by ub.artl_articulo,ub.secc_oficina";

                    await using (var command = new OracleCommand(query, connection))
                    {
                        command.Parameters.Add("oficinaId", OracleDbType.Varchar2).Value = oficinaId;
                        command.CommandTimeout = 120;

                        await using (var reader = await command.ExecuteReaderAsync(ct)) // ← FIX: pasar ct
                        {
                            while (await reader.ReadAsync(ct)) // ← FIX: pasar ct
                            {
                                inventario.Add(new InventarioRepuestoDto
                                {
                                    OficinaId = reader["OFICINA_ID"]?.ToString(),
                                    Oficina = reader["OFICINA"]?.ToString(),
                                    BodegaId = reader["BODEGA_ID"]?.ToString(),
                                    Bodega = reader["BODEGA"]?.ToString(),
                                    ClaseId = reader["CLASE_ID"]?.ToString(),
                                    Clase = reader["CLASE"]?.ToString(),
                                    GrupoId = reader["GRUPO_ID"]?.ToString(),
                                    Grupo = reader["GRUPO"]?.ToString(),
                                    Articulo = reader["ARTICULO"]?.ToString(),
                                    Nombre = reader["NOMBRE"]?.ToString(),
                                    Ubicacion = reader["UBICACION"]?.ToString(),
                                    LineaCompId = reader["LINEA_COMP_ID"]?.ToString(),
                                    LineaCompetencia = reader["LINEA_COMPETENCIA"]?.ToString(),
                                    Stock = reader["STOCK"] != DBNull.Value ? Convert.ToDecimal(reader["STOCK"]) : 0,
                                    StockReservado = reader["STOCK_RESERVADO"] != DBNull.Value ? Convert.ToDecimal(reader["STOCK_RESERVADO"]) : 0,
                                    StockDisponible = reader["STOCK_DISPONIBLE"] != DBNull.Value ? Convert.ToDecimal(reader["STOCK_DISPONIBLE"]) : 0,
                                    Fob = reader["FOB"] != DBNull.Value ? Convert.ToDecimal(reader["FOB"]) : 0,
                                    CostoUnitario = reader["COSTO_UNI"] != DBNull.Value ? Convert.ToDecimal(reader["COSTO_UNI"]) : 0,
                                    CostoTotal = reader["COSTO_TOTAL"] != DBNull.Value ? Convert.ToDecimal(reader["COSTO_TOTAL"]) : 0,
                                    CostoPromedio = reader["COSTO_PROMEDIO"] != DBNull.Value ? Convert.ToDecimal(reader["COSTO_PROMEDIO"]) : 0,
                                    PrecioSinIva = reader["PRECIO_SIN_IVA"] != DBNull.Value ? Convert.ToDecimal(reader["PRECIO_SIN_IVA"]) : 0,
                                    DescuentoMaximo = reader["DESCUENTO_MAXIMO"] != DBNull.Value ? Convert.ToDecimal(reader["DESCUENTO_MAXIMO"]) : 0,
                                    PrimeraFechaCompra = reader["PRIMERA_FECHA_COMPRA"] != DBNull.Value ? Convert.ToDateTime(reader["PRIMERA_FECHA_COMPRA"]) : (DateTime?)null,
                                    UltimaFechaCompra = reader["ULTIMA_FECHA_COMPRA"] != DBNull.Value ? Convert.ToDateTime(reader["ULTIMA_FECHA_COMPRA"]) : (DateTime?)null,
                                    UltimaFechaVenta = reader["ULTIMA_FECHA_VENTA"] != DBNull.Value ? Convert.ToDateTime(reader["ULTIMA_FECHA_VENTA"]) : (DateTime?)null,
                                    CantidadVendidaUltMes = reader["CANT_VENDIDA_ULT_MES"] != DBNull.Value ? Convert.ToDecimal(reader["CANT_VENDIDA_ULT_MES"]) : 0,
                                    NumeroTransferencias = reader["NUMERO_DE_TRANSFERENCIAS"] != DBNull.Value ? Convert.ToInt32(reader["NUMERO_DE_TRANSFERENCIAS"]) : 0
                                });
                            }
                        }
                    }
                }

                // ── PostgreSQL ───────────────────────────────────────────────────
                if (inventario.Any())
                    await GuardarInventarioEnPostgres(inventario, ct); // ← FIX: pasar ct

                return Ok(new
                {
                    mensaje = $"Se obtuvieron {inventario.Count} registros de la oficina {oficinaId}",
                    registrosGuardados = inventario.Count,
                    oficinaId,
                    datos = inventario
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle para oficina {OficinaId}", oficinaId);
                return StatusCode(500, new { mensaje = "Error al consultar Oracle", error = ex.Message, codigo = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando inventario para oficina {OficinaId}", oficinaId);
                return StatusCode(500, new { mensaje = "Error interno del servidor", error = ex.Message });
            }
        }

        // ============================================================
        //  GuardarInventarioEnPostgres
        //  FIX 5: Recibe CancellationToken y lo propaga a todas las llamadas
        // ============================================================
        private async Task GuardarInventarioEnPostgres(
            List<InventarioRepuestoDto> inventario,
            CancellationToken ct = default) // ← FIX: parámetro ct agregado
        {
            await using var connection = new NpgsqlConnection(_connectionString2);
            await connection.OpenAsync(ct); // ← FIX: pasar ct
            await using var transaction = await connection.BeginTransactionAsync(ct);

            try
            {
                const string sql = @"
                    INSERT INTO inventario_repuestosvhcr (
                        oficina_id,oficina,bodega_id,bodega,clase_id,clase,grupo_id,grupo,
                        articulo,nombre,ubicacion,linea_comp_id,linea_competencia,stock,
                        stock_reservado,stock_disponible,fob,costo_unitario,costo_total,
                        costo_promedio,precio_sin_iva,descuento_maximo,primera_fecha_compra,
                        ultima_fecha_compra,ultima_fecha_venta,cantidad_vendida_ult_mes,numero_transferencias
                    ) VALUES (
                        @oficina_id,@oficina,@bodega_id,@bodega,@clase_id,@clase,@grupo_id,@grupo,
                        @articulo,@nombre,@ubicacion,@linea_comp_id,@linea_competencia,@stock,
                        @stock_reservado,@stock_disponible,@fob,@costo_unitario,@costo_total,
                        @costo_promedio,@precio_sin_iva,@descuento_maximo,@primera_fecha_compra,
                        @ultima_fecha_compra,@ultima_fecha_venta,@cantidad_vendida_ult_mes,@numero_transferencias
                    )
                    ON CONFLICT (oficina_id, bodega_id, articulo) DO UPDATE SET
                        oficina=EXCLUDED.oficina, bodega=EXCLUDED.bodega,
                        clase_id=EXCLUDED.clase_id, clase=EXCLUDED.clase,
                        grupo_id=EXCLUDED.grupo_id, grupo=EXCLUDED.grupo,
                        nombre=EXCLUDED.nombre, ubicacion=EXCLUDED.ubicacion,
                        linea_comp_id=EXCLUDED.linea_comp_id, linea_competencia=EXCLUDED.linea_competencia,
                        stock=EXCLUDED.stock, stock_reservado=EXCLUDED.stock_reservado,
                        stock_disponible=EXCLUDED.stock_disponible, fob=EXCLUDED.fob,
                        costo_unitario=EXCLUDED.costo_unitario, costo_total=EXCLUDED.costo_total,
                        costo_promedio=EXCLUDED.costo_promedio, precio_sin_iva=EXCLUDED.precio_sin_iva,
                        descuento_maximo=EXCLUDED.descuento_maximo,
                        primera_fecha_compra=EXCLUDED.primera_fecha_compra,
                        ultima_fecha_compra=EXCLUDED.ultima_fecha_compra,
                        ultima_fecha_venta=EXCLUDED.ultima_fecha_venta,
                        cantidad_vendida_ult_mes=EXCLUDED.cantidad_vendida_ult_mes,
                        numero_transferencias=EXCLUDED.numero_transferencias,
                        fecha_actualizacion=CURRENT_TIMESTAMP";

                foreach (var item in inventario)
                {
                    await using var command = new NpgsqlCommand(sql, connection, transaction);

                    command.Parameters.AddWithValue("oficina_id", item.OficinaId ?? string.Empty);
                    command.Parameters.AddWithValue("oficina", item.Oficina ?? string.Empty);
                    command.Parameters.AddWithValue("bodega_id", item.BodegaId ?? string.Empty);
                    command.Parameters.AddWithValue("bodega", item.Bodega ?? string.Empty);
                    command.Parameters.AddWithValue("clase_id", item.ClaseId ?? string.Empty);
                    command.Parameters.AddWithValue("clase", item.Clase ?? string.Empty);
                    command.Parameters.AddWithValue("grupo_id", item.GrupoId ?? string.Empty);
                    command.Parameters.AddWithValue("grupo", item.Grupo ?? string.Empty);
                    command.Parameters.AddWithValue("articulo", item.Articulo ?? string.Empty);
                    command.Parameters.AddWithValue("nombre", item.Nombre ?? string.Empty);
                    command.Parameters.AddWithValue("ubicacion", item.Ubicacion ?? string.Empty);
                    command.Parameters.AddWithValue("linea_comp_id", item.LineaCompId ?? string.Empty);
                    command.Parameters.AddWithValue("linea_competencia", item.LineaCompetencia ?? string.Empty);
                    command.Parameters.AddWithValue("stock", item.Stock);
                    command.Parameters.AddWithValue("stock_reservado", item.StockReservado);
                    command.Parameters.AddWithValue("stock_disponible", item.StockDisponible);
                    command.Parameters.AddWithValue("fob", item.Fob);
                    command.Parameters.AddWithValue("costo_unitario", item.CostoUnitario);
                    command.Parameters.AddWithValue("costo_total", item.CostoTotal);
                    command.Parameters.AddWithValue("costo_promedio", item.CostoPromedio);
                    command.Parameters.AddWithValue("precio_sin_iva", item.PrecioSinIva);
                    command.Parameters.AddWithValue("descuento_maximo", item.DescuentoMaximo);
                    command.Parameters.AddWithValue("primera_fecha_compra", item.PrimeraFechaCompra.HasValue ? (object)item.PrimeraFechaCompra.Value : DBNull.Value);
                    command.Parameters.AddWithValue("ultima_fecha_compra", item.UltimaFechaCompra.HasValue ? (object)item.UltimaFechaCompra.Value : DBNull.Value);
                    command.Parameters.AddWithValue("ultima_fecha_venta", item.UltimaFechaVenta.HasValue ? (object)item.UltimaFechaVenta.Value : DBNull.Value);
                    command.Parameters.AddWithValue("cantidad_vendida_ult_mes", item.CantidadVendidaUltMes);
                    command.Parameters.AddWithValue("numero_transferencias", item.NumeroTransferencias);

                    await command.ExecuteNonQueryAsync(ct); // ← FIX: pasar ct
                }

                await transaction.CommitAsync(ct); // ← FIX: pasar ct
                _logger.LogInformation("Se guardaron {Count} registros en PostgreSQL", inventario.Count);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(ct);
                _logger.LogError(ex, "Error al guardar en PostgreSQL, rollback realizado");
                throw;
            }
        }

        // ============================================================
        //  GET repuestos-postgres
        // ============================================================
        [HttpGet("repuestos-postgres")]
        public async Task<ActionResult<IEnumerable<InventarioRepuestoDto>>> GetInventarioDesdePostgres(
            [FromQuery] string? oficinaId = null,
            CancellationToken ct = default)
        {
            try
            {
                var inventario = new List<InventarioRepuestoDto>();

                await using (var connection = new NpgsqlConnection(_connectionString2))
                {
                    await connection.OpenAsync(ct);

                    await using (var command = new NpgsqlCommand(
                        @"SELECT * FROM inventario_repuestosvhcr
                          WHERE (@oficina_id IS NULL OR oficina_id = @oficina_id)
                          ORDER BY oficina_id, articulo", connection))
                    {
                        command.Parameters.AddWithValue("oficina_id",
                            string.IsNullOrWhiteSpace(oficinaId) ? DBNull.Value : (object)oficinaId);

                        await using (var reader = await command.ExecuteReaderAsync(ct))
                        {
                            while (await reader.ReadAsync(ct))
                                inventario.Add(MapFromPostgres(reader));
                        }
                    }
                }

                return Ok(new { total = inventario.Count, oficinaId, datos = inventario });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar PostgreSQL");
                return StatusCode(500, new { mensaje = "Error al consultar PostgreSQL", error = ex.Message });
            }
        }

        // ============================================================
        //  GET articulo/{articulo}/oficina/{oficinaId}
        // ============================================================
        [HttpGet("articulo/{articulo}/oficina/{oficinaId}")]
        public async Task<ActionResult<InventarioRepuestoDto>> GetArticuloPorOficina(
            string articulo,
            string oficinaId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(articulo)) return BadRequest("El código de artículo es requerido");
            if (string.IsNullOrWhiteSpace(oficinaId)) return BadRequest("El ID de oficina es requerido");

            try
            {
                await using (var connection = new NpgsqlConnection(_connectionString2))
                {
                    await connection.OpenAsync(ct);

                    await using (var command = new NpgsqlCommand(
                        @"SELECT * FROM inventario_repuestosvhcr
                          WHERE articulo = @articulo AND oficina_id = @oficina_id LIMIT 1", connection))
                    {
                        command.Parameters.AddWithValue("articulo", articulo);
                        command.Parameters.AddWithValue("oficina_id", oficinaId);

                        await using (var reader = await command.ExecuteReaderAsync(ct))
                        {
                            if (await reader.ReadAsync(ct))
                                return Ok(MapFromPostgres(reader));
                        }
                    }
                }

                return NotFound(new
                {
                    mensaje = $"No se encontró el artículo {articulo} en la oficina {oficinaId}",
                    articulo,
                    oficinaId,
                    sugerencia = "Use /repuestos-por-oficina/{oficinaId} para cargar datos desde Oracle primero"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consultando artículo {Articulo} en oficina {OficinaId}", articulo, oficinaId);
                return StatusCode(500, new { mensaje = "Error al consultar PostgreSQL", error = ex.Message });
            }
        }

        // ============================================================
        //  GET oficinas-bodegas
        // ============================================================
        [HttpGet("oficinas-bodegas")]
        public async Task<ActionResult<List<OficinaBodegaDto>>> GetOficinasBodegas(
            [FromQuery] string? oficinaId = null,
            CancellationToken ct = default)
        {
            try
            {
                await using var conn = new OracleConnection(_cnn);
                await conn.OpenAsync(ct);

                var sql = @"
                    SELECT DISTINCT ub.secc_oficina OFICINA_ID, ofi.nombcort OFICINA,
                                    ub.secc_codibode BODEGA_ID, bo.descripc BODEGA
                    FROM alm_ubicacion ub
                    LEFT JOIN gen_oficina ofi ON (ofi.oficina = ub.secc_oficina)
                    LEFT JOIN alm_bodegas bo  ON (bo.codibode = ub.secc_codibode)
                    WHERE 1 = 1";

                var parametros = new List<OracleParameter>();
                if (!string.IsNullOrWhiteSpace(oficinaId))
                {
                    sql += " AND ub.secc_oficina = :oficinaId";
                    parametros.Add(new OracleParameter("oficinaId", oficinaId));
                }
                sql += " ORDER BY ub.secc_oficina, ub.secc_codibode";

                await using (var cmd = new OracleCommand(sql, conn))
                {
                    if (parametros.Any())
                        cmd.Parameters.AddRange(parametros.ToArray());

                    var resultado = new List<OficinaBodegaDto>();

                    await using (var reader = await cmd.ExecuteReaderAsync(ct))
                    {
                        while (await reader.ReadAsync(ct))
                            resultado.Add(new OficinaBodegaDto
                            {
                                OficinaId = reader["OFICINA_ID"]?.ToString() ?? string.Empty,
                                Oficina = reader["OFICINA"]?.ToString() ?? string.Empty,
                                BodegaId = reader["BODEGA_ID"]?.ToString() ?? string.Empty,
                                Bodega = reader["BODEGA"]?.ToString() ?? string.Empty
                            });
                    }

                    if (!resultado.Any())
                        return NotFound(new
                        {
                            mensaje = oficinaId != null
                                ? $"No se encontraron bodegas para la oficina {oficinaId}"
                                : "No se encontraron oficinas con bodegas",
                            oficinaId
                        });

                    _logger.LogInformation("Se obtuvieron {Count} registros de oficinas-bodegas", resultado.Count);
                    return Ok(resultado);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consultando oficinas-bodegas");
                return StatusCode(500, new { mensaje = "Error al consultar oficinas-bodegas", error = ex.Message });
            }
        }

        // ============================================================
        //  GET consolidado-directo
        // ============================================================
        [HttpGet("consolidado-directo")]
        public async Task<IActionResult> GetInventarioConsolidadoDirecto(
            [FromQuery] string? articulo = null,
            [FromQuery] string? clase = null,
            [FromQuery] string? grupo = null,
            [FromQuery] int pagina = 1,
            [FromQuery] int registrosPorPagina = -1,
            CancellationToken ct = default)
        {
            const string sqlBase = @"
                WITH promedio_costo AS (
                  SELECT artl_articulo,
                    ROUND(NVL(CASE WHEN SUM(existencia)=0 THEN 0
                                   ELSE SUM(existencia*costo)/SUM(existencia) END,0),2) AS costo_promedio
                  FROM alm_ubicacion GROUP BY artl_articulo
                ),primera_fech_compra AS (
                  SELECT dc.artl_articulo,MIN(c.fechemis) AS fecha FROM alm_detamovi dc
                  LEFT JOIN com_compras c ON(c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
                  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN('AN')
                  GROUP BY dc.artl_articulo
                ),ultima_fech_compra AS (
                  SELECT dc.artl_articulo,MAX(c.fechemis) AS fecha FROM alm_detamovi dc
                  LEFT JOIN com_compras c ON(c.prov_compania=dc.cmpr_compania AND c.prov_ceduruc=dc.cmpr_ceduruc AND c.serie=dc.cmpr_serie AND c.numero=dc.cmpr_numero AND c.alcance=dc.cmpr_alcance)
                  WHERE dc.entrsali='E' AND dc.cmpr_numero IS NOT NULL AND c.egen_estado NOT IN('AN')
                  GROUP BY dc.artl_articulo
                ),ultima_fech_venta AS (
                  SELECT dc.artl_articulo,MAX(v.fecha) AS fecha FROM alm_detamovi dc
                  LEFT JOIN ven_ventas v ON(v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
                  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND dc.vnta_serie IS NOT NULL AND v.egen_estado NOT IN('AN')
                  GROUP BY dc.artl_articulo
                ),stock_consolidado AS (
                  SELECT artl_compania,artl_clase,artl_codigrup,artl_articulo,
                    SUM(pkgeneral.f_articulo_existencia(artl_compania,artl_clase,artl_codigrup,artl_articulo,SYSDATE,secc_oficina)) AS stock_total,
                    SUM(pkgventas.f_articulo_reservado(artl_compania,artl_clase,artl_codigrup,artl_articulo,secc_oficina,secc_codibode)) AS reservado_total
                  FROM alm_ubicacion GROUP BY artl_compania,artl_clase,artl_codigrup,artl_articulo
                ),num_transfer AS (
                  SELECT dc.artl_articulo,COUNT(*) AS total_transf FROM alm_detamovi dc
                  LEFT JOIN alm_entrasali es ON(es.ofcn_compania=dc.ensa_compania AND es.ofcn_oficina=dc.ensa_oficina AND es.tpdc_tipodocu=dc.ensa_tipodocu AND es.numero=dc.ensa_numero)
                  WHERE dc.entrsali='S' AND dc.ensa_tipodocu='TE' AND es.egen_estado NOT IN('AN')
                  GROUP BY dc.artl_articulo
                ),cant_ventas_ult_mes AS (
                  SELECT dc.artl_articulo,NVL(SUM(dc.cantidad),0) AS cantidad FROM alm_detamovi dc
                  LEFT JOIN ven_ventas v ON(v.ofcn_compania=dc.vnta_compania AND v.ofcn_oficina=dc.vnta_oficina AND v.serie=dc.vnta_serie AND v.numero=dc.vnta_numero AND v.tpcm_tipocomp=dc.vnta_tipocomp)
                  WHERE dc.entrsali='S' AND dc.vnta_numero IS NOT NULL AND v.egen_estado NOT IN('AN')
                    AND v.fecha>=ADD_MONTHS(TRUNC(SYSDATE),-1) AND v.fecha<TRUNC(SYSDATE)+1
                  GROUP BY dc.artl_articulo
                ),ubicaciones_concatenadas AS (
                  SELECT ub.artl_articulo,
                    LISTAGG(ofi.nombcort||'/'||bo.descripc||' ('||ub.codiperc||')',', ')
                      WITHIN GROUP(ORDER BY ub.secc_oficina,ub.secc_codibode) AS ubicaciones_y_stock
                  FROM alm_ubicacion ub
                  LEFT JOIN gen_oficina ofi ON(ofi.oficina=ub.secc_oficina)
                  LEFT JOIN alm_bodegas bo ON(bo.codibode=ub.secc_codibode)
                  WHERE SUBSTR(ub.artl_clase,1,2) NOT IN('IV','S0','S9')
                  GROUP BY ub.artl_articulo
                )
                SELECT ar.articulo AS CODIGO_ARTICULO,ar.nombre AS DESCRIPCION,
                       ar.grar_clase AS CLASE_ID,cl.descripc AS CLASE,gr.descripc AS GRUPO,
                       lc.descrip AS LINEA_COMPETENCIA,sc.stock_total AS STOCK_TOTAL_CONSOLIDADO,
                       sc.reservado_total AS STOCK_RESERVADO_TOTAL,
                       (sc.stock_total-sc.reservado_total) AS STOCK_DISPONIBLE_TOTAL,
                       ar.valorfob AS FOB,pc.costo_promedio AS COSTO_PROMEDIO,
                       (sc.stock_total*pc.costo_promedio) AS VALOR_INVENTARIO_TOTAL,
                       pr.precvent AS PRECIO_SIN_IVA,pr.porcdesc AS DESCUENTO_MAXIMO,
                       pcom.fecha AS PRIMERA_COMPRA,ucom.fecha AS ULTIMA_COMPRA,uven.fecha AS ULTIMA_VENTA,
                       NVL(cvum.cantidad,0) AS VENDIDO_ULTIMO_MES,NVL(nt.total_transf,0) AS NUM_TRANSFERENCIAS,
                       uc.ubicaciones_y_stock AS AGENCIAS_Y_UBICACIONES
                FROM alm_articulos ar
                LEFT JOIN alm_clasinve cl ON(cl.clase=ar.grar_clase)
                LEFT JOIN alm_gruparti gr ON(gr.cinv_clase=ar.grar_clase AND gr.codigrup=ar.grar_codigrup)
                LEFT JOIN alm_linecomp lc ON(lc.codigo=ar.licp_codigo)
                LEFT JOIN promedio_costo pc ON(pc.artl_articulo=ar.articulo)
                LEFT JOIN ven_precdesc pr ON(pr.artl_articulo=ar.articulo AND pr.artl_clase=ar.grar_clase AND pr.artl_codigrup=ar.grar_codigrup AND pr.artl_compania=ar.grar_compania AND pr.lspr_lspr_id=1)
                LEFT JOIN primera_fech_compra pcom ON(pcom.artl_articulo=ar.articulo)
                LEFT JOIN ultima_fech_compra ucom ON(ucom.artl_articulo=ar.articulo)
                LEFT JOIN ultima_fech_venta uven ON(uven.artl_articulo=ar.articulo)
                LEFT JOIN stock_consolidado sc ON(sc.artl_articulo=ar.articulo AND sc.artl_clase=ar.grar_clase AND sc.artl_codigrup=ar.grar_codigrup AND sc.artl_compania=ar.grar_compania)
                LEFT JOIN num_transfer nt ON(nt.artl_articulo=ar.articulo)
                LEFT JOIN cant_ventas_ult_mes cvum ON(cvum.artl_articulo=ar.articulo)
                LEFT JOIN ubicaciones_concatenadas uc ON(uc.artl_articulo=ar.articulo)
                WHERE SUBSTR(ar.grar_clase,1,2) NOT IN('IV','S0','S9')
                  AND (sc.stock_total IS NOT NULL OR ar.articulo IS NOT NULL)
                  {0}
                ORDER BY ar.articulo
                {1}";

            try
            {
                var prm = new List<OracleParameter>();
                var where = new StringBuilder();

                if (!string.IsNullOrWhiteSpace(articulo)) { where.Append(" AND UPPER(ar.articulo) LIKE UPPER(:articulo) "); prm.Add(new OracleParameter("articulo", $"%{articulo}%")); }
                if (!string.IsNullOrWhiteSpace(clase)) { where.Append(" AND UPPER(cl.descripc) = UPPER(:clase) "); prm.Add(new OracleParameter("clase", clase)); }
                if (!string.IsNullOrWhiteSpace(grupo)) { where.Append(" AND UPPER(gr.descripc) = UPPER(:grupo) "); prm.Add(new OracleParameter("grupo", grupo)); }

                var paginado = registrosPorPagina == -1 ? "" : "OFFSET :skip ROWS FETCH NEXT :take ROWS ONLY";
                var sql = string.Format(sqlBase, where.ToString(), paginado);
                var sqlCount = $"SELECT COUNT(*) FROM ({string.Format(sqlBase, where.ToString(), "")})";

                var data = new List<InventarioConsolidadoDto>();
                int totalRegistros = 0;

                await using (var conn = new OracleConnection(_cnn))
                {
                    await conn.OpenAsync(ct);

                    await using (var cmdCount = new OracleCommand(sqlCount, conn))
                    {
                        cmdCount.Parameters.AddRange(prm.ToArray());
                        totalRegistros = Convert.ToInt32(await cmdCount.ExecuteScalarAsync(ct));
                    }

                    if (totalRegistros > 0)
                    {
                        await using (var cmd = new OracleCommand(sql, conn))
                        {
                            cmd.Parameters.AddRange(prm.ToArray());
                            if (registrosPorPagina != -1)
                            {
                                cmd.Parameters.Add(new OracleParameter("skip", (pagina - 1) * registrosPorPagina));
                                cmd.Parameters.Add(new OracleParameter("take", registrosPorPagina));
                            }
                            cmd.CommandTimeout = 300;
                            cmd.FetchSize = 200 * 1024;

                            await using (var r = await cmd.ExecuteReaderAsync(ct))
                            {
                                while (await r.ReadAsync(ct))
                                    data.Add(MapFromOracle(r));
                            }
                        }
                    }
                }

                if (data.Any())
                {
                    var codigos = data.Select(d => d.CodigoArticulo).ToList();

                    await using (var pgConn = new NpgsqlConnection(_connectionString))
                    {
                        await pgConn.OpenAsync(ct);

                        var tiempos = new Dictionary<string, int>();
                        await using (var cmdT = new NpgsqlCommand(
                            "SELECT codigo_articulo,tiempo_entrega FROM alm_tiempo_entrega WHERE codigo_articulo=ANY(@arts)", pgConn))
                        {
                            cmdT.Parameters.AddWithValue("arts", codigos.ToArray());
                            await using (var rt = await cmdT.ExecuteReaderAsync(ct))
                            {
                                while (await rt.ReadAsync(ct)) tiempos[rt.GetString(0)] = rt.GetInt32(1);
                            }
                        }

                        var cantidades = new Dictionary<string, int>();
                        await using (var cmdC = new NpgsqlCommand(
                            "SELECT codigo_articulo,cantidad_minima FROM alm_cantidad_minima WHERE codigo_articulo=ANY(@arts)", pgConn))
                        {
                            cmdC.Parameters.AddWithValue("arts", codigos.ToArray());
                            await using (var rc = await cmdC.ExecuteReaderAsync(ct))
                            {
                                while (await rc.ReadAsync(ct)) cantidades[rc.GetString(0)] = rc.GetInt32(1);
                            }
                        }

                        foreach (var item in data)
                        {
                            item.TiempoEntrega = tiempos.GetValueOrDefault(item.CodigoArticulo, 180);
                            item.CantidadMinima = cantidades.GetValueOrDefault(item.CodigoArticulo, 1);
                        }
                    }
                }

                return Ok(new
                {
                    success = true,
                    paginaActual = pagina,
                    registrosPorPagina,
                    totalRegistros,
                    totalPaginas = registrosPorPagina == -1 ? 1 : (int)Math.Ceiling(totalRegistros / (double)registrosPorPagina),
                    data
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en consulta directa");
                return StatusCode(500, new { success = false, message = ex.Message, errorCode = ex.Number });
            }
        }

        // ============================================================
        //  Proxy paqtana-orders
        // ============================================================
        [HttpGet("paqtana-orders")]
        public async Task PaqtanaOrdersProxy()
        {
            Response.Headers.Remove("X-Frame-Options");
            Response.Headers.Remove("Content-Security-Policy");

            using var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.UserAgent.TryParseAdd(Request.Headers.UserAgent.ToString());
            if (Request.Headers.TryGetValue("Cookie", out var cookie))
                client.DefaultRequestHeaders.Add("Cookie", cookie.ToString());

            using var resp = await client.GetAsync("https://app.paqtana.com/orders",
                HttpCompletionOption.ResponseHeadersRead);

            Response.StatusCode = (int)resp.StatusCode;
            foreach (var h in resp.Headers)
                if (h.Key != "X-Frame-Options" && h.Key != "Content-Security-Policy")
                    Response.Headers[h.Key] = h.Value.ToArray();

            foreach (var h in resp.Content.Headers)
                Response.Headers[h.Key] = h.Value.ToArray();

            Response.Headers["X-Frame-Options"] = "ALLOWALL";
            Response.Headers["Content-Security-Policy"] = "frame-ancestors *";

            await resp.Content.CopyToAsync(Response.Body);
        }

        // ============================================================
        //  GET /api/InventarioConsolidado/inventario-simplificado
        // ============================================================
        [HttpGet("inventario-simplificado")]
        public async Task<IActionResult> GetInventarioSimplificado(
            [FromQuery] InventarioSimplificadoRequest request,
            CancellationToken ct)
        {
            const string sqlBase = @"
        WITH promedio_costo AS (
          SELECT
            artl_articulo,
            ROUND(NVL(CASE WHEN SUM(existencia) = 0 THEN 0
                           ELSE SUM(existencia * costo) / SUM(existencia)
                      END, 0), 2) AS costo_promedio
          FROM alm_ubicacion
          GROUP BY artl_articulo
        ),
        stock_detalle AS (
          SELECT
            ub.artl_compania, ub.artl_clase, ub.artl_codigrup, ub.artl_articulo,
            ub.secc_oficina,  ub.secc_codibode,
            ofi.nombcort AS oficina_nombre,
            pkgeneral.f_articulo_existencia(
              ub.artl_compania, ub.artl_clase, ub.artl_codigrup,
              ub.artl_articulo, SYSDATE, ub.secc_oficina) AS stock,
            pkgventas.f_articulo_reservado(
              ub.artl_compania, ub.artl_clase, ub.artl_codigrup,
              ub.artl_articulo, ub.secc_oficina, ub.secc_codibode) AS reservado
          FROM alm_ubicacion ub
          LEFT JOIN gen_oficina ofi ON ofi.oficina = ub.secc_oficina
          WHERE SUBSTR(ub.artl_clase, 1, 2) NOT IN ('IV','S0','S9')
        ),
        stock_consolidado AS (
          SELECT
            artl_compania, artl_clase, artl_codigrup, artl_articulo,
            SUM(NVL(stock,     0))                  AS stock_total,
            SUM(NVL(reservado, 0))                  AS reservado_total,
            SUM(NVL(stock,0) - NVL(reservado, 0))   AS disponible_total
          FROM stock_detalle
          GROUP BY artl_compania, artl_clase, artl_codigrup, artl_articulo
        ),
        disponible_por_agencia AS (
          SELECT
            artl_articulo, secc_oficina, oficina_nombre,
            SUM(NVL(stock,0) - NVL(reservado,0)) AS disponible_agencia
          FROM stock_detalle
          GROUP BY artl_articulo, secc_oficina, oficina_nombre
          HAVING SUM(NVL(stock,0) - NVL(reservado,0)) > 0
        ),
        agencias_concatenadas AS (
          SELECT
            artl_articulo,
            LISTAGG(oficina_nombre || ': ' || disponible_agencia, '  |  ')
              WITHIN GROUP (ORDER BY oficina_nombre) AS agencias_disponible
          FROM disponible_por_agencia
          GROUP BY artl_articulo
        )
        SELECT
          ar.articulo                                               AS CODIGO_ARTICULO,
          ar.nombre                                                 AS DESCRIPCION,
          cl.descripc                                               AS CLASE,
          gr.descripc                                               AS GRUPO,
          NVL(sc.stock_total,      0)                               AS STOCK_TOTAL,
          NVL(sc.reservado_total,  0)                               AS STOCK_RESERVADO,
          NVL(sc.disponible_total, 0)                               AS STOCK_DISPONIBLE,
          ac.agencias_disponible                                    AS AGENCIAS_CON_DISPONIBLE,
          NVL(pc.costo_promedio,   0)                               AS COSTO_PROMEDIO,
          NVL(pr.precvent,         0)                               AS PRECIO_SIN_IVA,
          ROUND(NVL(pr.precvent,0) * CASE ar.iva WHEN 'S' THEN 1.15 ELSE 1.00 END, 2) AS PRECIO_CON_IVA
        FROM alm_articulos ar
        JOIN stock_consolidado sc ON (
          sc.artl_articulo = ar.articulo
          AND sc.artl_clase    = ar.grar_clase
          AND sc.artl_codigrup = ar.grar_codigrup
          AND sc.artl_compania = ar.grar_compania
        )
        LEFT JOIN alm_clasinve cl ON cl.clase = ar.grar_clase
        LEFT JOIN alm_gruparti gr ON (gr.cinv_clase = ar.grar_clase AND gr.codigrup = ar.grar_codigrup)
        LEFT JOIN promedio_costo     pc ON pc.artl_articulo    = ar.articulo
        LEFT JOIN agencias_concatenadas ac ON ac.artl_articulo = ar.articulo
        LEFT JOIN ven_precdesc pr ON (
          pr.artl_articulo = ar.articulo
          AND pr.artl_clase    = ar.grar_clase
          AND pr.artl_codigrup = ar.grar_codigrup
          AND pr.artl_compania = ar.grar_compania
          AND pr.lspr_lspr_id  = 1
          AND pr.activo        = 'S'
        )
        WHERE SUBSTR(ar.grar_clase, 1, 2) NOT IN ('IV','S0','S9')
          {0}
        ORDER BY ar.articulo
        {1}";

            try
            {
                var prm = new List<OracleParameter>();
                var where = new StringBuilder();

                if (!string.IsNullOrWhiteSpace(request.Articulo))
                {
                    where.Append(" AND UPPER(ar.articulo) LIKE UPPER(:articulo) ");
                    prm.Add(new OracleParameter("articulo", $"%{request.Articulo}%"));
                }
                if (!string.IsNullOrWhiteSpace(request.Clase))
                {
                    where.Append(" AND UPPER(cl.descripc) = UPPER(:clase) ");
                    prm.Add(new OracleParameter("clase", request.Clase));
                }
                if (!string.IsNullOrWhiteSpace(request.Grupo))
                {
                    where.Append(" AND UPPER(gr.descripc) = UPPER(:grupo) ");
                    prm.Add(new OracleParameter("grupo", request.Grupo));
                }
                if (request.SoloConStock)
                {
                    where.Append(" AND NVL(sc.stock_total, 0) > 0 ");
                }

                var paginado = request.RegistrosPorPagina == -1
                    ? ""
                    : "OFFSET :skip ROWS FETCH NEXT :take ROWS ONLY";

                var sql = string.Format(sqlBase, where.ToString(), paginado);
                var sqlCount = $"SELECT COUNT(*) FROM ({string.Format(sqlBase, where.ToString(), "")})";

                var data = new List<InventarioSimplificadoDto>();
                int totalRegistros = 0;

                await using (var conn = new OracleConnection(_cnn))
                {
                    await conn.OpenAsync(ct);

                    // — conteo —
                    await using (var cmdCount = new OracleCommand(sqlCount, conn))
                    {
                        foreach (var p in prm)
                            cmdCount.Parameters.Add(new OracleParameter(p.ParameterName, p.Value));

                        totalRegistros = Convert.ToInt32(await cmdCount.ExecuteScalarAsync(ct));
                    }

                    // — datos —
                    if (totalRegistros > 0)
                    {
                        await using (var cmd = new OracleCommand(sql, conn))
                        {
                            cmd.Parameters.AddRange(prm.ToArray());

                            if (request.RegistrosPorPagina != -1)
                            {
                                cmd.Parameters.Add(new OracleParameter("skip",
                                    (request.Pagina - 1) * request.RegistrosPorPagina));
                                cmd.Parameters.Add(new OracleParameter("take",
                                    request.RegistrosPorPagina));
                            }

                            cmd.CommandTimeout = 300;
                            cmd.FetchSize = 200 * 1024;

                            await using (var r = await cmd.ExecuteReaderAsync(ct))
                            {
                                while (await r.ReadAsync(ct))
                                    data.Add(MapInventarioSimplificado(r));
                            }
                        }
                    }
                }

                return Ok(new
                {
                    success = true,
                    paginaActual = request.Pagina,
                    registrosPorPagina = request.RegistrosPorPagina,
                    totalRegistros,
                    totalPaginas = request.RegistrosPorPagina == -1
                                            ? 1
                                            : (int)Math.Ceiling(totalRegistros / (double)request.RegistrosPorPagina),
                    data
                });
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Error Oracle en inventario-simplificado");
                return StatusCode(500, new { success = false, message = ex.Message, errorCode = ex.Number });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado en inventario-simplificado");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // — mapper privado —
        private static InventarioSimplificadoDto MapInventarioSimplificado(OracleDataReader r)
        {
            return new InventarioSimplificadoDto
            {
                CodigoArticulo = r["CODIGO_ARTICULO"]?.ToString() ?? string.Empty,
                Descripcion = r["DESCRIPCION"]?.ToString() ?? string.Empty,
                Clase = r["CLASE"]?.ToString() ?? string.Empty,
                Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
                StockTotal = r["STOCK_TOTAL"] != DBNull.Value ? Convert.ToDecimal(r["STOCK_TOTAL"]) : 0,
                StockReservado = r["STOCK_RESERVADO"] != DBNull.Value ? Convert.ToDecimal(r["STOCK_RESERVADO"]) : 0,
                StockDisponible = r["STOCK_DISPONIBLE"] != DBNull.Value ? Convert.ToDecimal(r["STOCK_DISPONIBLE"]) : 0,
                AgenciasConDisponible = r["AGENCIAS_CON_DISPONIBLE"]?.ToString() ?? string.Empty,
                CostoPromedio = r["COSTO_PROMEDIO"] != DBNull.Value ? Convert.ToDecimal(r["COSTO_PROMEDIO"]) : 0,
                PrecioSinIva = r["PRECIO_SIN_IVA"] != DBNull.Value ? Convert.ToDecimal(r["PRECIO_SIN_IVA"]) : 0,
                PrecioConIva = r["PRECIO_CON_IVA"] != DBNull.Value ? Convert.ToDecimal(r["PRECIO_CON_IVA"]) : 0,
            };
        }

        // ============================================================
        //  Helpers
        // ============================================================
        private InventarioConsolidadoDto MapFromOracle(OracleDataReader r)
        {
            return new InventarioConsolidadoDto
            {
                CodigoArticulo = r["CODIGO_ARTICULO"]?.ToString() ?? string.Empty,
                Descripcion = r["DESCRIPCION"]?.ToString() ?? string.Empty,
                ClaseId = r["CLASE_ID"]?.ToString() ?? string.Empty,
                Clase = r["CLASE"]?.ToString() ?? string.Empty,
                GrupoId = r["GRUPO_ID"]?.ToString() ?? string.Empty,
                Grupo = r["GRUPO"]?.ToString() ?? string.Empty,
                LineaCompId = r["LINEA_COMP_ID"]?.ToString() ?? string.Empty,
                LineaCompetencia = r["LINEA_COMPETENCIA"]?.ToString() ?? string.Empty,
                StockTotalConsolidado = r["STOCK_TOTAL_CONSOLIDADO"] != DBNull.Value ? Convert.ToDecimal(r["STOCK_TOTAL_CONSOLIDADO"]) : 0,
                StockReservadoTotal = r["STOCK_RESERVADO_TOTAL"] != DBNull.Value ? Convert.ToDecimal(r["STOCK_RESERVADO_TOTAL"]) : 0,
                StockDisponibleTotal = r["STOCK_DISPONIBLE_TOTAL"] != DBNull.Value ? Convert.ToDecimal(r["STOCK_DISPONIBLE_TOTAL"]) : 0,
                Fob = r["FOB"] != DBNull.Value ? Convert.ToDecimal(r["FOB"]) : 0,
                CostoPromedio = r["COSTO_PROMEDIO"] != DBNull.Value ? Convert.ToDecimal(r["COSTO_PROMEDIO"]) : 0,
                ValorInventarioTotal = r["VALOR_INVENTARIO_TOTAL"] != DBNull.Value ? Convert.ToDecimal(r["VALOR_INVENTARIO_TOTAL"]) : 0,
                PrecioSinIva = r["PRECIO_SIN_IVA"] != DBNull.Value ? Convert.ToDecimal(r["PRECIO_SIN_IVA"]) : 0,
                DescuentoMaximo = r["DESCUENTO_MAXIMO"] != DBNull.Value ? Convert.ToDecimal(r["DESCUENTO_MAXIMO"]) : 0,
                PrimeraCompra = r["PRIMERA_COMPRA"] != DBNull.Value ? Convert.ToDateTime(r["PRIMERA_COMPRA"]) : null,
                UltimaCompra = r["ULTIMA_COMPRA"] != DBNull.Value ? Convert.ToDateTime(r["ULTIMA_COMPRA"]) : null,
                UltimaVenta = r["ULTIMA_VENTA"] != DBNull.Value ? Convert.ToDateTime(r["ULTIMA_VENTA"]) : null,
                VendidoUltimoMes = r["VENDIDO_ULTIMO_MES"] != DBNull.Value ? Convert.ToDecimal(r["VENDIDO_ULTIMO_MES"]) : 0,
                NumTransferencias = r["NUM_TRANSFERENCIAS"] != DBNull.Value ? Convert.ToInt32(r["NUM_TRANSFERENCIAS"]) : 0,
                AgenciasYUbicaciones = r["AGENCIAS_Y_UBICACIONES"]?.ToString() ?? string.Empty,
                TiempoEntrega = 180
            };
        }

        private static InventarioRepuestoDto MapFromPostgres(NpgsqlDataReader r)
        {
            return new InventarioRepuestoDto
            {
                OficinaId = r["oficina_id"]?.ToString(),
                Oficina = r["oficina"]?.ToString(),
                BodegaId = r["bodega_id"]?.ToString(),
                Bodega = r["bodega"]?.ToString(),
                ClaseId = r["clase_id"]?.ToString(),
                Clase = r["clase"]?.ToString(),
                GrupoId = r["grupo_id"]?.ToString(),
                Grupo = r["grupo"]?.ToString(),
                Articulo = r["articulo"]?.ToString(),
                Nombre = r["nombre"]?.ToString(),
                Ubicacion = r["ubicacion"]?.ToString(),
                LineaCompId = r["linea_comp_id"]?.ToString(),
                LineaCompetencia = r["linea_competencia"]?.ToString(),
                Stock = Convert.ToDecimal(r["stock"]),
                StockReservado = Convert.ToDecimal(r["stock_reservado"]),
                StockDisponible = Convert.ToDecimal(r["stock_disponible"]),
                Fob = Convert.ToDecimal(r["fob"]),
                CostoUnitario = Convert.ToDecimal(r["costo_unitario"]),
                CostoTotal = Convert.ToDecimal(r["costo_total"]),
                CostoPromedio = Convert.ToDecimal(r["costo_promedio"]),
                PrecioSinIva = Convert.ToDecimal(r["precio_sin_iva"]),
                DescuentoMaximo = Convert.ToDecimal(r["descuento_maximo"]),
                PrimeraFechaCompra = r["primera_fecha_compra"] != DBNull.Value ? Convert.ToDateTime(r["primera_fecha_compra"]) : (DateTime?)null,
                UltimaFechaCompra = r["ultima_fecha_compra"] != DBNull.Value ? Convert.ToDateTime(r["ultima_fecha_compra"]) : (DateTime?)null,
                UltimaFechaVenta = r["ultima_fecha_venta"] != DBNull.Value ? Convert.ToDateTime(r["ultima_fecha_venta"]) : (DateTime?)null,
                CantidadVendidaUltMes = Convert.ToDecimal(r["cantidad_vendida_ult_mes"]),
                NumeroTransferencias = Convert.ToInt32(r["numero_transferencias"])
            };
        }

        // ============================================================
        //  DTOs internos
        // ============================================================
        public class InventarioConsolidadoDirectoDto
        {
            public string CodigoArticulo { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
            public string ClaseId { get; set; } = string.Empty;
            public string Clase { get; set; } = string.Empty;
            public string Grupo { get; set; } = string.Empty;
            public string LineaCompetencia { get; set; } = string.Empty;
            public decimal StockTotalConsolidado { get; set; }
            public decimal StockReservadoTotal { get; set; }
            public decimal StockDisponibleTotal { get; set; }
            public decimal Fob { get; set; }
            public decimal CostoPromedio { get; set; }
            public decimal ValorInventarioTotal { get; set; }
            public decimal PrecioSinIva { get; set; }
            public decimal DescuentoMaximo { get; set; }
            public DateTime? PrimeraCompra { get; set; }
            public DateTime? UltimaCompra { get; set; }
            public DateTime? UltimaVenta { get; set; }
            public decimal VendidoUltimoMes { get; set; }
            public int NumTransferencias { get; set; }
            public string AgenciasYUbicaciones { get; set; } = string.Empty;
            public int TiempoEntrega { get; set; } = 180;
            public int CantidadMinima { get; set; } = 1;
        }

        public class OficinaBodegaDto
        {
            public string OficinaId { get; set; } = string.Empty;
            public string Oficina { get; set; } = string.Empty;
            public string BodegaId { get; set; } = string.Empty;
            public string Bodega { get; set; } = string.Empty;
        }

        public class InventarioRepuestoDto
        {
            public string? OficinaId { get; set; }
            public string? Oficina { get; set; }
            public string? BodegaId { get; set; }
            public string? Bodega { get; set; }
            public string? ClaseId { get; set; }
            public string? Clase { get; set; }
            public string? GrupoId { get; set; }
            public string? Grupo { get; set; }
            public string? Articulo { get; set; }
            public string? Nombre { get; set; }
            public string? Ubicacion { get; set; }
            public string? LineaCompId { get; set; }
            public string? LineaCompetencia { get; set; }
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
            public decimal CantidadVendidaUltMes { get; set; }
            public int NumeroTransferencias { get; set; }
        }
    }

    // ================================================================
    //  Request DTOs (fuera del controller, mismo namespace)
    // ================================================================
    public class TiempoEntregaCreateRequest
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public int TiempoEntrega { get; set; }
        public string? Usuario { get; set; }
    }

    public class CantidadMinimaCreateRequest
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public int CantidadMinima { get; set; }
        public string? Usuario { get; set; }
    }

    public class CantidadMinimaBatchCreateRequest
    {
        public List<ArticuloCantidadMinima> Articulos { get; set; } = new();
        public string? Usuario { get; set; }
    }

    public class ArticuloCantidadMinima
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public int CantidadMinima { get; set; }
    }

    public class CantidadMinimaRequest
    {
        public int CantidadMinima { get; set; }
        public string? Usuario { get; set; }
    }

    public class CantidadMinimaBatchRequest
    {
        public List<CantidadMinimaItem> Articulos { get; set; } = new();
        public string? Usuario { get; set; }
    }

    public class CantidadMinimaItem
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public int CantidadMinima { get; set; }
    }

    public class InventarioSimplificadoDto
    {
        public string CodigoArticulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Clase { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public decimal StockTotal { get; set; }
        public decimal StockReservado { get; set; }
        public decimal StockDisponible { get; set; }
        public string AgenciasConDisponible { get; set; } = string.Empty;
        public decimal CostoPromedio { get; set; }
        public decimal PrecioSinIva { get; set; }
        public decimal PrecioConIva { get; set; }
    }

    public class InventarioSimplificadoRequest
    {
        public string? Articulo { get; set; }
        public string? Clase { get; set; }
        public string? Grupo { get; set; }
        public bool SoloConStock { get; set; } = false;
        public int Pagina { get; set; } = 1;
        public int RegistrosPorPagina { get; set; } = -1;
    }
}