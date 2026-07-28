using Microsoft.AspNetCore.Http;
using System.IO;
using DotnetApiPostgres.Api.Models.Subca;
using System.ComponentModel.DataAnnotations;
namespace DotnetApiPostgres.Api.Controllers;
using OfficeOpenXml;
using System.Text.Json;
using System.ComponentModel;
using System.Text.Json;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Npgsql;
using Oracle.ManagedDataAccess.Client;
using OfficeOpenXml;


[Route("api/[controller]")]
[ApiController]
public class CotizacionController : ControllerBase
{
    // FIX: connection strings vienen del appsettings.json
    private readonly string _connectionString;        // DefaultConnection
    private readonly string _oracleConnectionString;  // OracleVHCR
    private readonly ILogger<CotizacionController> _logger;
    private readonly string _googleApiKey;
    private readonly IConfiguration _configuration;
    private readonly string _oraclePedidosConnectionString;  // OraclePedidos

    public CotizacionController(
        IConfiguration configuration,
        ILogger<CotizacionController> logger)
    {
        _logger = logger;
        _googleApiKey = configuration["GoogleTranslate:ApiKey"];
        _configuration = configuration;
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta 'DefaultConnection' en ConnectionStrings");
        _oracleConnectionString = configuration.GetConnectionString("OracleVHCR")
            ?? throw new InvalidOperationException("Falta 'OracleVHCR' en ConnectionStrings");
        _oraclePedidosConnectionString = configuration.GetConnectionString("OraclePedidos")
    ?? throw new InvalidOperationException("Falta 'OraclePedidos' en ConnectionStrings");
    }

    // ══════════════════════════════════════════════════════════
    // TRADUCCIÓN INTELIGENTE — DETECCIÓN DE IDIOMA + SMART TRANSLATE
    // ══════════════════════════════════════════════════════════

    /// <summary>
    /// Detecta el idioma de un texto usando Google Translate Detect API.
    /// Retorna el código de idioma detectado (ej: "es", "en", "zh").
    /// </summary>
    private async Task<string> DetectLanguageAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "es";

        try
        {
            var apiKey = _configuration["GoogleTranslate:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey)) return "es";

            using var httpClient = new HttpClient();
            var url = $"https://translation.googleapis.com/language/translate/v2/detect?key={apiKey}";

            var requestBody = new { q = text };
            var response = await httpClient.PostAsJsonAsync(url, requestBody);

            if (!response.IsSuccessStatusCode) return "es";

            var result = await response.Content.ReadFromJsonAsync<GoogleDetectResponse>();
            var detectedLang = result?.Data?.Detections?
                .FirstOrDefault()?
                .FirstOrDefault()?
                .Language;

            _logger.LogInformation("🔍 Idioma detectado para '{Text}': {Lang}", text, detectedLang);
            return detectedLang ?? "es";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo detectar idioma, asumiendo español");
            return "es";
        }
    }

    /// <summary>
    /// Traduce inteligentemente según el idioma detectado.
    /// Siempre garantiza tener los 3 idiomas: español, chino e inglés.
    /// Retorna (español, chino, inglés).
    /// </summary>
    private async Task<(string es, string zh, string en)> SmartTranslateAsync(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return ("", "", "");

        var idiomaDetectado = await DetectLanguageAsync(texto);
        string es, zh, en;

        switch (idiomaDetectado)
        {
            case "es":
                // Viene en español → traducir a chino e inglés
                es = texto;
                var tareasEs = await Task.WhenAll(
                    TranslateTextAsync(texto, "zh"),
                    TranslateTextAsync(texto, "en")
                );
                zh = tareasEs[0];
                en = tareasEs[1];
                break;

            case "zh":
                // Viene en chino → traducir a español e inglés
                zh = texto;
                var tareasCh = await Task.WhenAll(
                    TranslateTextAsync(texto, "es"),
                    TranslateTextAsync(texto, "en")
                );
                es = tareasCh[0];
                en = tareasCh[1];
                break;

            case "en":
                // Viene en inglés → traducir a español y chino
                en = texto;
                var tareasEn = await Task.WhenAll(
                    TranslateTextAsync(texto, "es"),
                    TranslateTextAsync(texto, "zh")
                );
                es = tareasEn[0];
                zh = tareasEn[1];
                break;

            default:
                // Idioma desconocido → tratar como español
                _logger.LogWarning("Idioma no reconocido '{Lang}', tratando como español", idiomaDetectado);
                es = texto;
                var tareasDefault = await Task.WhenAll(
                    TranslateTextAsync(texto, "zh"),
                    TranslateTextAsync(texto, "en")
                );
                zh = tareasDefault[0];
                en = tareasDefault[1];
                break;
        }

        _logger.LogInformation(
            "✅ SmartTranslate [{Lang}] ES='{Es}' | ZH='{Zh}' | EN='{En}'",
            idiomaDetectado, es, zh, en);

        return (es, zh, en);
    }

    // ══════════════════════════════════════════════════════════
    // GET COTIZACIONES
    // ══════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> GetCotizacione(CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                    c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                    c.observacionessolicitud, c.observacionesrespuesta, c.codigocot, c.cotigeneral,
                    p.nombre as nombre_proveedor, usu.nombre_usuario, usu.rol
                    FROM public.cotizaciones c
                    INNER JOIN public.proveedores p ON c.proveedorid = p.proveedor_id
                    LEFT JOIN public.ordenescompra o ON c.cotizacionid = o.idcotizacion
                    LEFT JOIN public.usuarios usu ON c.usuario = usu.id
                    ORDER BY c.fechasolicitud DESC";

                var cotizaciones = new List<Cotizacion1>();
                await using var selectCommand = new NpgsqlCommand(selectSql, connection);
                await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                {
                    while (await reader.ReadAsync(ct))
                    {
                        cotizaciones.Add(new Cotizacion1
                        {
                            CotizacionId = reader.GetInt32(0),
                            ProveedorId = reader.GetInt32(1),
                            FechaSolicitud = reader.GetDateTime(2),
                            FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                            EstadoCotizacion = reader.GetString(4),
                            ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                            ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                            ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                            ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                            CodigoCot = reader.GetString(9),
                            Cotigeneral = reader.IsDBNull(10) ? null : reader.GetString(10),
                            NombreProveedor = reader.GetString(11),
                            Nombreusuario = reader.IsDBNull(12) ? null : reader.GetString(12),
                            Rolusuario = reader.IsDBNull(13) ? null : reader.GetString(13)
                        });
                    }
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound("No se encontraron cotizaciones.");
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener cotizaciones: {ex.Message}");
        }
    }

    [HttpGet("asignada")]
    public async Task<IActionResult> GetCotizacioneAsui(CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                    c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                    c.observacionessolicitud, c.observacionesrespuesta, c.codigocot, c.cotigeneral,
                    p.nombre as nombre_proveedor, usu.nombre_usuario, usu.rol
                    FROM public.cotizaciones c
                    INNER JOIN public.proveedores p ON c.proveedorid = p.proveedor_id
                    LEFT JOIN public.ordenescompra o ON c.cotizacionid = o.idcotizacion
                    LEFT JOIN public.usuarios usu ON c.usuario = usu.id
                    ORDER BY c.fechasolicitud DESC";

                var cotizaciones = new List<Cotizacion1>();
                await using var selectCommand = new NpgsqlCommand(selectSql, connection);
                await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                {
                    while (await reader.ReadAsync(ct))
                    {
                        cotizaciones.Add(new Cotizacion1
                        {
                            CotizacionId = reader.GetInt32(0),
                            ProveedorId = reader.GetInt32(1),
                            FechaSolicitud = reader.GetDateTime(2),
                            FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                            EstadoCotizacion = reader.GetString(4),
                            ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                            ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                            ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                            ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                            CodigoCot = reader.GetString(9),
                            Cotigeneral = reader.IsDBNull(10) ? null : reader.GetString(10),
                            NombreProveedor = reader.GetString(11),
                            Nombreusuario = reader.IsDBNull(12) ? null : reader.GetString(12),
                            Rolusuario = reader.IsDBNull(13) ? null : reader.GetString(13)
                        });
                    }
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound("No se encontraron cotizaciones.");
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener cotizaciones: {ex.Message}");
        }
    }

    [HttpGet("sindetalles")]
    public async Task<IActionResult> GetCotizacionesSinDetalles(CancellationToken ct = default)
    {
        List<Cotizacion> cotizacionesSinDetalles = new List<Cotizacion>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                    c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                    c.observacionessolicitud, c.observacionesrespuesta, c.codigocot,
                    c.cotigeneral, c.usuario
                    FROM public.cotizaciones c
                    LEFT JOIN public.detallescotizacion dc ON c.cotizacionid = dc.cotizacionid
                    WHERE dc.detallecotizacionid IS NULL
                    ORDER BY c.cotizacionid DESC";

                await using var selectCommand = new NpgsqlCommand(selectSql, connection);
                await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                {
                    var idxCotigeneral = reader.GetOrdinal("codigocot");
                    var idxUsuario = reader.GetOrdinal("usuario");

                    while (await reader.ReadAsync(ct))
                    {
                        cotizacionesSinDetalles.Add(new Cotizacion
                        {
                            CotizacionId = reader.GetInt32(reader.GetOrdinal("cotizacionid")),
                            ProveedorId = reader.GetInt32(reader.GetOrdinal("proveedorid")),
                            FechaSolicitud = reader.GetDateTime(reader.GetOrdinal("fechasolicitud")),
                            FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecharespuesta")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecharespuesta")),
                            EstadoCotizacion = reader.GetString(reader.GetOrdinal("estadocotizacion")),
                            ReferenciaSolicitud = reader.IsDBNull(reader.GetOrdinal("referenciasolicitud")) ? null : reader.GetString(reader.GetOrdinal("referenciasolicitud")),
                            ReferenciaProveedor = reader.IsDBNull(reader.GetOrdinal("referenciaproveedor")) ? null : reader.GetString(reader.GetOrdinal("referenciaproveedor")),
                            ObservacionesSolicitud = reader.IsDBNull(reader.GetOrdinal("observacionessolicitud")) ? null : reader.GetString(reader.GetOrdinal("observacionessolicitud")),
                            ObservacionesRespuesta = reader.IsDBNull(reader.GetOrdinal("observacionesrespuesta")) ? null : reader.GetString(reader.GetOrdinal("observacionesrespuesta")),
                            CodigoCot = reader.GetString(reader.GetOrdinal("codigocot")),
                            Cotigeneral = reader.GetString(idxCotigeneral),
                            usuario = reader.GetInt32(idxUsuario)
                        });
                    }
                }
            }

            if (cotizacionesSinDetalles.Count > 0) return Ok(cotizacionesSinDetalles);
            return NotFound("No se encontraron cotizaciones sin detalles.");
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error al obtener cotizaciones sin detalles: {ex.Message}");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateCotizacion([FromBody] Cotizacion cotizacion,
        CancellationToken ct = default)
    {
        try
        {
            bool codigoExiste = false;
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                await using var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM cotizaciones WHERE codigocot = @codigo", connection);
                checkCmd.Parameters.AddWithValue("@codigo", cotizacion.CodigoCot);
                int count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync(ct));
                codigoExiste = count > 0;
            }

            if (codigoExiste)
                return Conflict(new
                {
                    error = $"El código de cotización '{cotizacion.CodigoCot}' ya existe.",
                    message = "Validation Error: Duplicate code."
                });

            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                try
                {
                    var insertSql = @"
                        INSERT INTO public.cotizaciones(
                            proveedorid, fechasolicitud, fecharespuesta, 
                            estadocotizacion, referenciasolicitud, referenciaproveedor, 
                            observacionessolicitud, observacionesrespuesta, codigocot, usuario, cotigeneral)
                        VALUES (
                            @proveedorid, @fechasolicitud, @fecharespuesta, 
                            @estadocotizacion, @referenciasolicitud, @referenciaproveedor, 
                            @observacionessolicitud, @observacionesrespuesta, @codigocot, @usuario, @cotigeneral)
                        RETURNING cotizacionid;";

                    await using (var insertCommand = new NpgsqlCommand(insertSql, connection))
                    {
                        insertCommand.Parameters.AddWithValue("@proveedorid", cotizacion.ProveedorId);
                        insertCommand.Parameters.AddWithValue("@fechasolicitud", cotizacion.FechaSolicitud);
                        insertCommand.Parameters.AddWithValue("@fecharespuesta", cotizacion.FechaRespuesta.HasValue ? (object)cotizacion.FechaRespuesta : DBNull.Value);
                        insertCommand.Parameters.AddWithValue("@estadocotizacion", cotizacion.EstadoCotizacion);
                        insertCommand.Parameters.AddWithValue("@referenciasolicitud", string.IsNullOrEmpty(cotizacion.ReferenciaSolicitud) ? DBNull.Value : (object)cotizacion.ReferenciaSolicitud);
                        insertCommand.Parameters.AddWithValue("@referenciaproveedor", string.IsNullOrEmpty(cotizacion.ReferenciaProveedor) ? DBNull.Value : (object)cotizacion.ReferenciaProveedor);
                        insertCommand.Parameters.AddWithValue("@observacionessolicitud", string.IsNullOrEmpty(cotizacion.ObservacionesSolicitud) ? DBNull.Value : (object)cotizacion.ObservacionesSolicitud);
                        insertCommand.Parameters.AddWithValue("@observacionesrespuesta", string.IsNullOrEmpty(cotizacion.ObservacionesRespuesta) ? DBNull.Value : (object)cotizacion.ObservacionesRespuesta);
                        insertCommand.Parameters.AddWithValue("@codigocot", cotizacion.CodigoCot.ToUpper());
                        insertCommand.Parameters.AddWithValue("@usuario", cotizacion.usuario);
                        insertCommand.Parameters.AddWithValue("@cotigeneral", cotizacion.Cotigeneral);

                        var idGenerado = await insertCommand.ExecuteScalarAsync(ct);
                        if (idGenerado != null)
                            cotizacion.CotizacionId = Convert.ToInt32(idGenerado);

                        return CreatedAtAction(nameof(GetCotizacionById), new { id = cotizacion.CotizacionId }, cotizacion);
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == "23505")
                {
                    return Conflict("Error de restricción única: " + ex.ConstraintName);
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al crear cotización: {ex.Message}");
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetCotizacionById(int id,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT cotizacionid, proveedorid, fechasolicitud, fecharespuesta, 
                    estadocotizacion, referenciasolicitud, referenciaproveedor, 
                    observacionessolicitud, observacionesrespuesta, codigocot
                    FROM public.cotizaciones
                    WHERE cotizacionid = @id";

                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@id", id);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                    {
                        if (await reader.ReadAsync(ct))
                        {
                            return Ok(new Cotizacion
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9)
                            });
                        }
                        return NotFound($"No se encontró cotización con el ID: {id}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener cotización: {ex.Message}");
        }
    }

    // ══════════════════════════════════════════════════════════
    // GET DETALLES
    // ══════════════════════════════════════════════════════════

    [HttpGet("detalles-por-general1/{cotiGeneralCodigo}")]
    public async Task<ActionResult<List<DetalleCotizacion>>> GetDetallesByCotiGeneral11(string cotiGeneralCodigo, CancellationToken ct = default)
    {
        List<DetalleCotizacion> detalles = new List<DetalleCotizacion>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectDetailsSql = @"
                    SELECT dc.detallecotizacionid, dc.cotizacionid, dc.productoid, dc.codigo,
                    dc.descripcion, dc.chinese, dc.cantidad, dc.unidad, dc.precio, pro.nombre
                    FROM public.detallescotizacion dc
                    INNER JOIN public.cotizaciones c ON dc.cotizacionid = c.cotizacionid
                    INNER JOIN proveedores pro ON pro.proveedor_id = c.proveedorid
                    WHERE c.cotigeneral = @cotiGeneral";

                await using (var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection))
                {
                    selectDetailCommand.Parameters.AddWithValue("@cotiGeneral", cotiGeneralCodigo);
                    await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);
                    {
                        while (await detailReader.ReadAsync(ct))
                        {
                            detalles.Add(new DetalleCotizacion
                            {
                                DetalleCotizacionId = detailReader.GetInt32(0),
                                CotizacionId = detailReader.GetInt32(1),
                                Codigo = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                                Descripcion = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                                Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                                Cantidad = detailReader.GetInt32(6),
                                Unidad = detailReader.IsDBNull(7) ? null : detailReader.GetString(7),
                                Precio = detailReader.GetDecimal(8),
                                Proveedor = detailReader.IsDBNull(9) ? null : detailReader.GetString(9),
                            });
                        }
                    }
                }
            }
            return Ok(detalles);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles por cotigeneral: {ex.Message}");
        }
    }

    [HttpGet("detalles-por-general/{cotiGeneralCodigo}")]
    public async Task<ActionResult<List<DetalleCotizacion>>> GetDetallesByCotiGeneral1(string cotiGeneralCodigo, CancellationToken ct = default)
    {
        var detalles = new List<DetalleCotizacion>();
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            const string selectDetailsSql = @"
                SELECT dc.detallecotizacionid, dc.cotizacionid, dc.productoid, dc.codigo,
                dc.descripcion, dc.chinese, dc.cantidad, dc.unidad, dc.precio,
                dc.cantidad_proveedor, dc.cantidad_aprobada, pro.nombre
                FROM public.detallescotizacion dc
                INNER JOIN public.cotizaciones c ON dc.cotizacionid = c.cotizacionid
                INNER JOIN public.proveedores pro ON pro.proveedor_id = c.proveedorid
                WHERE c.cotigeneral = @cotiGeneral";

            await using var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection);
            selectDetailCommand.Parameters.AddWithValue("@cotiGeneral", cotiGeneralCodigo);

            await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);
            while (await detailReader.ReadAsync(ct))
            {
                detalles.Add(new DetalleCotizacion
                {
                    DetalleCotizacionId = detailReader.GetInt32(0),
                    CotizacionId = detailReader.GetInt32(1),
                    Codigo = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                    Descripcion = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                    Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                    Cantidad = detailReader.GetInt32(6),
                    Unidad = detailReader.IsDBNull(7) ? null : detailReader.GetString(7),
                    Precio = detailReader.GetDecimal(8),
                    CantidadProveedor = detailReader.IsDBNull(9) ? 0 : detailReader.GetInt32(9),
                    CantidadAprobada = detailReader.IsDBNull(10) ? 0 : detailReader.GetInt32(10),
                    Proveedor = detailReader.IsDBNull(11) ? null : detailReader.GetString(11)
                });
            }

            return Ok(detalles);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles por cotigeneral: {ex.Message}");
        }
    }


    [HttpGet("detalles-por-generalall/{cotiGeneralCodigo}")]
    public async Task<ActionResult<List<DetalleCotizacion>>> GetDetallesByCotiGeneral121(
     string cotiGeneralCodigo, CancellationToken ct = default)
    {
        var detalles = new List<DetalleCotizacion>();

        // ── BLOQUE 1: Leer detalles de PostgreSQL ──
        await using (var pgConn = new NpgsqlConnection(_connectionString))
        {
            await pgConn.OpenAsync(ct);

            const string selectDetailsSql = @"
            SELECT dc.detallecotizacionid, dc.cotizacionid, dc.productoid, dc.codigo, dc.equivalent_code,
                   dc.descripcion, dc.chinese, dc.cantidad, dc.unidad, dc.precio,
                   dc.cantidad_proveedor, dc.cantidad_aprobada, pro.nombre, c.estadocotizacion,
                   dc.es_consolidado, dc.existe_en_oracle
            FROM public.detallescotizacion dc
            INNER JOIN public.cotizaciones c ON dc.cotizacionid = c.cotizacionid
            INNER JOIN public.proveedores pro ON pro.proveedor_id = c.proveedorid
            WHERE c.cotigeneral = @cotiGeneral";

            await using var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, pgConn);
            selectDetailCommand.Parameters.AddWithValue("@cotiGeneral", cotiGeneralCodigo);

            await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);

            while (await detailReader.ReadAsync(ct))
            {
                detalles.Add(new DetalleCotizacion
                {
                    DetalleCotizacionId = detailReader.GetInt32(0),
                    CotizacionId = detailReader.GetInt32(1),
                    Codigo = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                    NuevoCodigo = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                    Descripcion = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                    Chinese = detailReader.IsDBNull(6) ? null : detailReader.GetString(6),
                    Cantidad = detailReader.GetInt32(7),
                    Unidad = detailReader.IsDBNull(8) ? null : detailReader.GetString(8),
                    Precio = detailReader.IsDBNull(9) ? (decimal?)null : detailReader.GetDecimal(9),
                    CantidadProveedor = detailReader.IsDBNull(10) ? 0 : detailReader.GetInt32(10),
                    CantidadAprobada = detailReader.IsDBNull(11) ? 0 : detailReader.GetInt32(11),
                    Proveedor = detailReader.IsDBNull(12) ? null : detailReader.GetString(12),
                    Estado = detailReader.IsDBNull(13) ? null : detailReader.GetString(13),
                    EsConsolidado = !detailReader.IsDBNull(14) && detailReader.GetBoolean(14),
                    ExisteEnOracle = detailReader.IsDBNull(15) ? (bool?)null : detailReader.GetBoolean(15)
                });
            }
        } // ✅ pgConn y detailReader se cierran aquí

        // ── BLOQUE 2: Consultar Oracle y actualizar PostgreSQL ──
        /// await using var oracleConn = new OracleConnection(_oracleConnectionString);
        //await oracleConn.OpenAsync(ct);

        // ✅ Conexión separada exclusiva para los UPDATEs
        await using var pgUpdateConn = new NpgsqlConnection(_connectionString);
        await pgUpdateConn.OpenAsync(ct);

      /*  const string oracleQuery = "SELECT nombre FROM alm_articulos WHERE articulo = :codigo";
        const string updateSql = @"
        UPDATE public.detallescotizacion
        SET descripcion = @nuevaDescripcion
        WHERE detallecotizacionid = @id";

        foreach (var detalle in detalles.Where(d => !string.IsNullOrEmpty(d.Codigo)))
        {
            await using var oracleCmd = new OracleCommand(oracleQuery, oracleConn);
            oracleCmd.Parameters.Add(new OracleParameter("codigo", detalle.Codigo));

            var result = await oracleCmd.ExecuteScalarAsync(ct);
            var descripcionOracle = result?.ToString()?.Trim();

            if (!string.IsNullOrWhiteSpace(descripcionOracle) &&
                !string.Equals(detalle.Descripcion, descripcionOracle, StringComparison.OrdinalIgnoreCase))
            {
                // ✅ Usa pgUpdateConn, completamente libre del reader anterior
                await using var updateCmd = new NpgsqlCommand(updateSql, pgUpdateConn);
                updateCmd.Parameters.AddWithValue("@nuevaDescripcion", descripcionOracle);
                updateCmd.Parameters.AddWithValue("@id", detalle.DetalleCotizacionId);
                await updateCmd.ExecuteNonQueryAsync(ct);

                detalle.Descripcion = descripcionOracle;
            }
        }*/

        return Ok(detalles);
    }

    [HttpGet("detalles/{id}")]
    public async Task<ActionResult<List<DetalleCotizacion>>> GetDetallesByCotizacionId(int id, CancellationToken ct = default)
    {
        List<DetalleCotizacion> detalles = new List<DetalleCotizacion>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectDetailsSql = @"
    SELECT detallecotizacionid, cotizacionid, productoid, codigo,
           descripcion, chinese, cantidad, unidad, precio, equivalent_code,
           es_consolidado, existe_en_oracle, cantidad_proveedor, cantidad_aprobada
    FROM public.detallescotizacion
    WHERE cotizacionid = @cotizacionId";

                await using (var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection))
                {
                    selectDetailCommand.Parameters.AddWithValue("@cotizacionId", id);
                    await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);

                    while (await detailReader.ReadAsync(ct))
                    {
                        detalles.Add(new DetalleCotizacion
                        {
                            DetalleCotizacionId = detailReader.GetInt32(0),
                            CotizacionId = detailReader.GetInt32(1),
                            ProductoId = detailReader.IsDBNull(2) ? 0 : detailReader.GetInt32(2),
                            Codigo = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                            Equivalente = "",
                            Descripcion = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                            Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                            Cantidad = detailReader.GetInt32(6),
                            Unidad = detailReader.IsDBNull(7) ? null : detailReader.GetString(7),
                            Precio = detailReader.IsDBNull(8) ? (decimal?)null : detailReader.GetDecimal(8),
                            NuevoCodigo = detailReader.IsDBNull(9) ? null : detailReader.GetString(9),
                            EsConsolidado = !detailReader.IsDBNull(10) && detailReader.GetBoolean(10),
                            ExisteEnOracle = detailReader.IsDBNull(11) ? (bool?)null : detailReader.GetBoolean(11),
                            CantidadProveedor = detailReader.IsDBNull(12) ? (int?)null : detailReader.GetInt32(12),
                            CantidadAprobada = detailReader.IsDBNull(13) ? (int?)null : detailReader.GetInt32(13)
                        });
                    }
                }
            }
            return Ok(detalles);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles de cotización: {ex.Message}");
        }
    }



    [HttpGet("detallestodo")]
    public async Task<ActionResult<List<DetalleCotizacion2>>> GetDetallesByCotizacionAll(CancellationToken ct = default)
    {
        List<DetalleCotizacion2> detalles = new List<DetalleCotizacion2>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectDetailsSql = @"
                    SELECT dc.detallecotizacionid, dc.cotizacionid, dc.productoid, dc.codigo,
                    dc.descripcion, dc.chinese, dc.cantidad, dc.unidad, dc.precio, c.codigocot
                    FROM public.detallescotizacion dc
                    INNER JOIN public.cotizaciones c ON dc.cotizacionid = c.cotizacionid
                    ORDER BY dc.detallecotizacionid, c.codigocot";

                await using var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection);
                await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);
                {
                    while (await detailReader.ReadAsync(ct))
                    {
                        detalles.Add(new DetalleCotizacion2
                        {
                            DetalleCotizacionId = detailReader.GetInt32(0),
                            CotizacionId = detailReader.GetInt32(1),
                            Codigo = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                            Equivalente = "",
                            Descripcion = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                            Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                            Cantidad = detailReader.GetInt32(6),
                            Unidad = detailReader.IsDBNull(7) ? null : detailReader.GetString(7),
                            Precio = detailReader.GetDecimal(8),
                            Coticod = detailReader.IsDBNull(9) ? null : detailReader.GetString(9),
                        });
                    }
                }
            }
            return Ok(detalles);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles de cotización: {ex.Message}");
        }
    }

    [HttpGet("detallescot/{codigo}")]
    public async Task<ActionResult<List<DetalleCotizacion3>>> GetDetallesByCotizacionAll1(string codigo, CancellationToken ct = default)
    {
        List<DetalleCotizacion3> detalles = new List<DetalleCotizacion3>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectDetailsSql = @"SELECT a.*, b.codigocot, b.proveedorid FROM public.detallescotizacion a, cotizaciones b where b.cotizacionid=a.cotizacionid and a.codigo= @cotizacionId";

                await using (var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection))
                {
                    selectDetailCommand.Parameters.AddWithValue("@cotizacionId", codigo);
                    await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);
                    {
                        while (await detailReader.ReadAsync(ct))
                        {
                            detalles.Add(new DetalleCotizacion3
                            {
                                Codigo = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                                Descripcion = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                                Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                                Cantidad = detailReader.GetInt32(6),
                                Coticod = detailReader.IsDBNull(9) ? null : detailReader.GetString(9)
                            });
                        }
                    }
                }
            }
            return Ok(detalles);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles de cotización: {ex.Message}");
        }
    }

    [HttpGet("detalles-por-cotigeneral/{cotiGeneral}")]
    public async Task<ActionResult<List<DetalleCotizacionUnificado>>> GetDetallesByCotiGeneral(string cotiGeneral, CancellationToken ct = default)
    {
        List<DetalleCotizacionUnificado> detallesUnificados = new List<DetalleCotizacionUnificado>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);

                var getCotizacionIdsSql = @"SELECT cotizacionid FROM public.cotizaciones WHERE cotigeneral = @cotiGeneral";
                List<int> cotizacionIds = new List<int>();

                await using (var getCotizacionIdsCommand = new NpgsqlCommand(getCotizacionIdsSql, connection))
                {
                    getCotizacionIdsCommand.Parameters.AddWithValue("@cotiGeneral", cotiGeneral);
                    await using var cotizacionReader = await getCotizacionIdsCommand.ExecuteReaderAsync(ct);
                        while (await cotizacionReader.ReadAsync(ct))
                            cotizacionIds.Add(cotizacionReader.GetInt32(0));
                }

                if (cotizacionIds.Count == 0) return Ok(detallesUnificados);

                var getDetailsSql = @"
                    SELECT dc.detallecotizacionid, dc.cotizacionid, dc.productoid, dc.codigo,
                    dc.descripcion, dc.chinese, dc.cantidad, dc.unidad, dc.precio,
                    c.cotigeneral, c.proveedorid
                    FROM public.detallescotizacion dc
                    INNER JOIN public.cotizaciones c ON dc.cotizacionid = c.cotizacionid
                    WHERE dc.cotizacionid = ANY(@cotizacionIds)
                    ORDER BY dc.codigo, c.proveedorid";

                await using (var getDetailsCommand = new NpgsqlCommand(getDetailsSql, connection))
                {
                    getDetailsCommand.Parameters.AddWithValue("@cotizacionIds", cotizacionIds.ToArray());
                    await using var detailReader = await getDetailsCommand.ExecuteReaderAsync(ct);
                    {
                        Dictionary<string, DetalleCotizacionUnificado> detallesPorCodigo = new Dictionary<string, DetalleCotizacionUnificado>();
                        while (await detailReader.ReadAsync(ct))
                        {
                            string codigoDet = detailReader.IsDBNull(3) ? "SIN_CODIGO" : detailReader.GetString(3);
                            string proveedor = detailReader.IsDBNull(10) ? "SIN_PROVEEDOR" : detailReader.GetString(10);

                            if (!detallesPorCodigo.ContainsKey(codigoDet))
                            {
                                detallesPorCodigo[codigoDet] = new DetalleCotizacionUnificado
                                {
                                    Codigo = codigoDet,
                                    Descripcion = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                                    Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                                    Unidad = detailReader.IsDBNull(7) ? null : detailReader.GetString(7),
                                    CotiGeneral = detailReader.GetString(9),
                                    DetallesPorProveedor = new List<DetalleProveedor>()
                                };
                            }

                            detallesPorCodigo[codigoDet].DetallesPorProveedor.Add(new DetalleProveedor
                            {
                                DetalleCotizacionId = detailReader.GetInt32(0),
                                CotizacionId = detailReader.GetInt32(1),
                                ProductoId = detailReader.IsDBNull(2) ? (int?)null : detailReader.GetInt32(2),
                                Proveedor = proveedor,
                                Cantidad = detailReader.GetInt32(6),
                                Precio = detailReader.GetDecimal(8)
                            });
                        }
                        detallesUnificados = detallesPorCodigo.Values.ToList();
                    }
                }
            }
            return Ok(detallesUnificados);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles por cotigeneral: {ex.Message}");
        }
    }

    public class DetalleCotizacionUnificado
    {
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Chinese { get; set; }
        public string Unidad { get; set; }
        public string CotiGeneral { get; set; }
        public List<DetalleProveedor> DetallesPorProveedor { get; set; }
    }

    public class DetalleProveedor
    {
        public int DetalleCotizacionId { get; set; }
        public int CotizacionId { get; set; }
        public int? ProductoId { get; set; }
        public string Proveedor { get; set; }
        public int Cantidad { get; set; }
        public decimal Precio { get; set; }
    }

    [HttpGet("details/{id}")]
    public async Task<ActionResult<List<DetalleCotizacion1>>> GetDetallesByIds(int id, CancellationToken ct = default)
    {
        List<DetalleCotizacion1> detalles = new List<DetalleCotizacion1>();
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectDetailsSql = @"
                    SELECT detallecotizacionid, cotizacionid, productoid, codigo,
                    descripcion, chinese, cantidad, unidad, precio
                    FROM public.detallescotizacion
                    WHERE cotizacionid = @cotizacionId";

                await using (var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection))
                {
                    selectDetailCommand.Parameters.AddWithValue("@cotizacionId", id);
                    await using var detailReader = await selectDetailCommand.ExecuteReaderAsync(ct);
                    {
                        while (await detailReader.ReadAsync(ct))
                        {
                            detalles.Add(new DetalleCotizacion1
                            {
                                DetalleCotizacionId = detailReader.GetInt32(0),
                                CotizacionId = detailReader.GetInt32(1),
                                Code = detailReader.IsDBNull(3) ? null : detailReader.GetString(3),
                                Equivalent_Code = "",
                                Description = detailReader.IsDBNull(4) ? null : detailReader.GetString(4),
                                Chinese = detailReader.IsDBNull(5) ? null : detailReader.GetString(5),
                                Observations = "",
                                Qty = detailReader.GetInt32(6),
                                Unit = detailReader.IsDBNull(7) ? null : detailReader.GetString(7),
                                Price = detailReader.GetDecimal(8),
                                Total_Price = 0
                            });
                        }
                    }
                }
            }
            return Ok(detalles);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener detalles de cotización: {ex.Message}");
        }
    }

    // ══════════════════════════════════════════════════════════
    // TEST TRANSLATE
    // ══════════════════════════════════════════════════════════

    [HttpGet("test-translate")]
    public IActionResult TestTranslate()
    {
        var apiKey = _configuration["GoogleTranslate:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return Ok(new { success = false, message = "❌ API Key NO encontrada en configuración" });

        var maskedKey = apiKey.Length > 10
            ? $"{apiKey.Substring(0, 6)}...{apiKey.Substring(apiKey.Length - 4)}"
            : "***";

        return Ok(new { success = true, message = "✅ API Key encontrada", maskedKey });
    }

    // ══════════════════════════════════════════════════════════
    // MÉTODOS PRIVADOS DE TRADUCCIÓN
    // ══════════════════════════════════════════════════════════

    private async Task<Dictionary<string, string>> TranslateBatchAsync(List<string> texts, string targetLanguage)
    {
        var translations = new Dictionary<string, string>();
        if (texts == null || !texts.Any()) return translations;

        try
        {
            foreach (var text in texts)
            {
                if (!string.IsNullOrWhiteSpace(text))
                    translations[text] = await TranslateTextAsync(text, targetLanguage);
            }
            return translations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al traducir lote de textos a {Language}", targetLanguage);
            foreach (var text in texts)
                if (!string.IsNullOrWhiteSpace(text))
                    translations[text] = text;
            return translations;
        }
    }

    /// <summary>
    /// Traduce un texto a un idioma destino.
    /// IMPORTANTE: Este método asume que el source es español.
    /// Para traducciones inteligentes usa SmartTranslateAsync que detecta el idioma primero.
    /// </summary>
    private async Task<string> TranslateTextAsync(string text, string targetLanguage, string sourceLang = "es")
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        try
        {
            var apiKey = _configuration["GoogleTranslate:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogWarning("API Key de Google Translate no configurada");
                return $"[NO TRADUCIDO: {text}]";
            }

            using var httpClient = new HttpClient();
            var url = $"https://translation.googleapis.com/language/translate/v2?key={apiKey}";

            var requestBody = new
            {
                q = text,
                target = targetLanguage,
                source = sourceLang,
                format = "text"
            };

            var response = await httpClient.PostAsJsonAsync(url, requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("Error en Google Translate API: {StatusCode} - {Error}", response.StatusCode, errorContent);
                return text;
            }

            var result = await response.Content.ReadFromJsonAsync<GoogleTranslateResponse>();
            var translatedText = result?.Data?.Translations?.FirstOrDefault()?.TranslatedText;

            if (string.IsNullOrWhiteSpace(translatedText))
            {
                _logger.LogWarning("Google Translate retornó traducción vacía para: {Text}", text);
                return text;
            }

            _logger.LogInformation("Texto traducido: '{Original}' → '{Translated}' ({Language})", text, translatedText, targetLanguage);
            return translatedText;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error de red al traducir texto a {Language}", targetLanguage);
            return text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al traducir texto a {Language}", targetLanguage);
            return text;
        }
    }

    // ══════════════════════════════════════════════════════════
    // MODELOS GOOGLE TRANSLATE / DETECT API
    // ══════════════════════════════════════════════════════════

    private class GoogleTranslateResponse
    {
        public GoogleTranslateData Data { get; set; }
    }
    private class GoogleTranslateData
    {
        public List<GoogleTranslation> Translations { get; set; }
    }
    private class GoogleTranslation
    {
        public string TranslatedText { get; set; }
    }
    public class GoogleDetectResponse
    {
        public GoogleDetectData Data { get; set; }
    }
    public class GoogleDetectData
    {
        public List<List<GoogleDetection>> Detections { get; set; }
    }
    public class GoogleDetection
    {
        public string Language { get; set; }
        public float Confidence { get; set; }
        public bool IsReliable { get; set; }
    }

    // ══════════════════════════════════════════════════════════
    // GET DETALLES CON TRADUCCIÓN AUTOMÁTICA
    // ══════════════════════════════════════════════════════════

    [HttpGet("details2/{id}")]
    [ProducesResponseType(typeof(List<DetalleCotizacion1>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<List<DetalleCotizacion1>>> GetDetallesByIds1(int id, CancellationToken ct = default)
    {
        if (id <= 0) return BadRequest("El ID debe ser mayor a 0");

        var detalles = new List<DetalleCotizacion1>();
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            const string query = @"
                SELECT detallecotizacionid, cotizacionid, productoid, codigo, cantidad,
                descripcion, chinese, english, unidad, precio
                FROM detallescotizacion
                WHERE cotizacionid = @id
                ORDER BY detallecotizacionid";

            await using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                detalles.Add(new DetalleCotizacion1
                {
                    DetalleCotizacionId = reader.GetInt32(0),
                    CotizacionId = reader.GetInt32(1),
                    Code = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Qty = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Chinese = reader.IsDBNull(6) ? null : reader.GetString(6),
                    English = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Unit = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9)
                });
            }

            if (detalles.Count == 0) return NotFound($"No se encontraron detalles para la cotización {id}");

            bool IsValidTranslation(string? text) =>
                !string.IsNullOrWhiteSpace(text) &&
                !text.StartsWith("[TRADUCCIÓN CHINA AUTO:", StringComparison.OrdinalIgnoreCase) &&
                !text.StartsWith("[NO TRADUCIDO:", StringComparison.OrdinalIgnoreCase) &&
                !text.StartsWith("[AUTO:", StringComparison.OrdinalIgnoreCase);

            var textsToTranslateChinese = detalles
                .Where(d => !string.IsNullOrWhiteSpace(d.Description) && !IsValidTranslation(d.Chinese))
                .Select(d => d.Description).Distinct().ToList();

            var textsToTranslateEnglish = detalles
                .Where(d => !string.IsNullOrWhiteSpace(d.Description) && !IsValidTranslation(d.English))
                .Select(d => d.Description).Distinct().ToList();

            var translationTasks = new List<Task<Dictionary<string, string>>>();
            int chineseTaskIndex = -1, englishTaskIndex = -1;

            if (textsToTranslateChinese.Any()) { chineseTaskIndex = translationTasks.Count; translationTasks.Add(TranslateBatchAsync(textsToTranslateChinese, "zh")); }
            if (textsToTranslateEnglish.Any()) { englishTaskIndex = translationTasks.Count; translationTasks.Add(TranslateBatchAsync(textsToTranslateEnglish, "en")); }

            Dictionary<string, string> chineseTranslations = new();
            Dictionary<string, string> englishTranslations = new();

            if (translationTasks.Any())
            {
                var translations = await Task.WhenAll(translationTasks);
                if (chineseTaskIndex >= 0) chineseTranslations = translations[chineseTaskIndex];
                if (englishTaskIndex >= 0) englishTranslations = translations[englishTaskIndex];
            }

            foreach (var detalle in detalles)
            {
                if (!string.IsNullOrWhiteSpace(detalle.Description))
                {
                    if (!IsValidTranslation(detalle.Chinese))
                        detalle.Chinese = chineseTranslations.TryGetValue(detalle.Description, out var ch) ? $"[AUTO:{ch}]" : $"[AUTO:{detalle.Description}]";

                    if (!IsValidTranslation(detalle.English))
                        detalle.English = englishTranslations.TryGetValue(detalle.Description, out var en) ? $"[AUTO:{en}]" : $"[AUTO:{detalle.Description}]";

                    detalle.Translations = new Dictionary<string, string>
                    {
                        { "es", detalle.Description },
                        { "en", detalle.English ?? detalle.Description },
                        { "zh", detalle.Chinese ?? detalle.Description }
                    };
                }
                else
                {
                    detalle.Translations = new Dictionary<string, string> { { "es", "" }, { "en", "" }, { "zh", "" } };
                }
            }

            await SaveTranslationsAsync(connection, detalles, chineseTranslations, englishTranslations);
            return Ok(detalles);
        }
        catch (NpgsqlException ex)
        {
            _logger.LogError(ex, "Error de base de datos al obtener detalles de cotización {Id}", id);
            return BadRequest($"Error de base de datos: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al obtener detalles de cotización {Id}", id);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    [HttpGet("details1/{id}")]
    [ProducesResponseType(typeof(List<DetalleCotizacion1>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<List<DetalleCotizacion1>>> GetDetallesByIds2(int id, CancellationToken ct = default)
    {
        if (id <= 0) return BadRequest("El ID debe ser mayor a 0");

        var detalles = new List<DetalleCotizacion1>();
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            const string query = @"
                SELECT detallecotizacionid, cotizacionid, productoid, codigo, cantidad, 
                descripcion, chinese, english, unidad, cantidad_proveedor, precio , equivalent_code
                FROM detallescotizacion
                WHERE cotizacionid = @id
                ORDER BY detallecotizacionid";

            await using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                detalles.Add(new DetalleCotizacion1
                {
                    DetalleCotizacionId = reader.GetInt32(0),
                    CotizacionId = reader.GetInt32(1),
                    Code = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Qty = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Chinese = reader.IsDBNull(6) ? null : reader.GetString(6),
                    English = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Unit = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Cantidad_proveedor = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),
                    Price = reader.IsDBNull(10) ? 0 : reader.GetDecimal(10),
                    Equivalent_Code = reader.IsDBNull(11) ? null : reader.GetString(11),
                });
            }

            if (detalles.Count == 0) return NotFound($"No se encontraron detalles para la cotización {id}");

            bool IsValidTranslation(string? text) => !string.IsNullOrWhiteSpace(text);

            var textsToTranslateChinese = detalles
                .Where(d => !string.IsNullOrWhiteSpace(d.Description) && !IsValidTranslation(d.Chinese))
                .Select(d => d.Description!).Distinct().ToList();

            var textsToTranslateEnglish = detalles
                .Where(d => !string.IsNullOrWhiteSpace(d.Description) && !IsValidTranslation(d.English))
                .Select(d => d.Description!).Distinct().ToList();

            _logger.LogInformation("📊 Textos a traducir: {ChineseCount} al chino, {EnglishCount} al inglés",
                textsToTranslateChinese.Count, textsToTranslateEnglish.Count);

            var translationTasks = new List<Task<Dictionary<string, string>>>();
            int chineseTaskIndex = -1, englishTaskIndex = -1;

            if (textsToTranslateChinese.Any()) { chineseTaskIndex = translationTasks.Count; translationTasks.Add(TranslateBatchAsync(textsToTranslateChinese, "zh")); }
            if (textsToTranslateEnglish.Any()) { englishTaskIndex = translationTasks.Count; translationTasks.Add(TranslateBatchAsync(textsToTranslateEnglish, "en")); }

            Dictionary<string, string> chineseTranslations = new();
            Dictionary<string, string> englishTranslations = new();

            if (translationTasks.Any())
            {
                var translations = await Task.WhenAll(translationTasks);
                if (chineseTaskIndex >= 0) chineseTranslations = translations[chineseTaskIndex];
                if (englishTaskIndex >= 0) englishTranslations = translations[englishTaskIndex];
            }

            string CleanTranslation(string? text)
            {
                if (string.IsNullOrWhiteSpace(text)) return string.Empty;
                if (text.StartsWith("[AUTO:", StringComparison.OrdinalIgnoreCase))
                {
                    var cleaned = text.Substring(6);
                    if (cleaned.EndsWith("]")) cleaned = cleaned.Substring(0, cleaned.Length - 1);
                    return cleaned;
                }
                return text;
            }

            foreach (var detalle in detalles)
            {
                if (!string.IsNullOrWhiteSpace(detalle.Description))
                {
                    if (!IsValidTranslation(detalle.Chinese))
                        detalle.Chinese = chineseTranslations.TryGetValue(detalle.Description, out var ch) ? ch : detalle.Description;

                    if (!IsValidTranslation(detalle.English))
                        detalle.English = englishTranslations.TryGetValue(detalle.Description, out var en) ? en : detalle.Description;

                    detalle.Translations = new Dictionary<string, string>
                    {
                        { "es", detalle.Description },
                        { "en", CleanTranslation(detalle.English) },
                        { "zh", CleanTranslation(detalle.Chinese) }
                    };
                }
                else
                {
                    detalle.Translations = new Dictionary<string, string> { { "es", "" }, { "en", "" }, { "zh", "" } };
                }
            }

            if (chineseTranslations.Any() || englishTranslations.Any())
                await SaveTranslationsAsync(connection, detalles, chineseTranslations, englishTranslations);

            return Ok(detalles);
        }
        catch (NpgsqlException ex)
        {
            _logger.LogError(ex, "Error de base de datos al obtener detalles de cotización {Id}", id);
            return BadRequest($"Error de base de datos: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al obtener detalles de cotización {Id}", id);
            return StatusCode(500, "Error interno del servidor");
        }
    }

    private async Task SaveTranslationsAsync(
        NpgsqlConnection connection,
        List<DetalleCotizacion1> detalles,
        Dictionary<string, string> chineseTranslations,
        Dictionary<string, string> englishTranslations, CancellationToken ct = default)
    {
        try
        {
            int savedChineseCount = 0, savedEnglishCount = 0;

            foreach (var detalle in detalles)
            {
                if (string.IsNullOrWhiteSpace(detalle.Description)) continue;

                bool hasChineseTranslation = chineseTranslations.TryGetValue(detalle.Description, out var newChinese);
                bool hasEnglishTranslation = englishTranslations.TryGetValue(detalle.Description, out var newEnglish);

                if (!hasChineseTranslation && !hasEnglishTranslation) continue;

                var setClauses = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (hasChineseTranslation) { setClauses.Add("chinese = @chinese"); parameters.Add(new NpgsqlParameter("@chinese", newChinese)); savedChineseCount++; }
                if (hasEnglishTranslation) { setClauses.Add("english = @english"); parameters.Add(new NpgsqlParameter("@english", newEnglish)); savedEnglishCount++; }

                string updateQuery = $"UPDATE detallescotizacion SET {string.Join(", ", setClauses)} WHERE detallecotizacionid = @id";

                await using var updateCmd = new NpgsqlCommand(updateQuery, connection);
                parameters.Add(new NpgsqlParameter("@id", detalle.DetalleCotizacionId));
                updateCmd.Parameters.AddRange(parameters.ToArray());
                await updateCmd.ExecuteNonQueryAsync(ct);
            }

            if (savedChineseCount > 0 || savedEnglishCount > 0)
                _logger.LogInformation("💾 Traducciones guardadas en BD: {ChineseCount} al chino, {EnglishCount} al inglés", savedChineseCount, savedEnglishCount);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Error al guardar traducciones, continuando sin guardar");
        }
    }

    // ══════════════════════════════════════════════════════════
    // GET COTIZACIONES POR USUARIO
    // ══════════════════════════════════════════════════════════

    [HttpGet("usuario/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuario(int usuarioId,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                    c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                    c.observacionessolicitud, c.observacionesrespuesta, c.codigocot, c.cotigeneral,
                    p.nombre as nombre_proveedor
                    FROM public.cotizaciones c
                    INNER JOIN public.proveedores p ON c.proveedorid = p.proveedor_id
                    LEFT JOIN public.ordenescompra o ON c.cotizacionid = o.idcotizacion
                    WHERE c.usuario = @usuarioId 
                    AND c.estadocotizacion NOT IN ('Aprobada', 'Rechazada', 'Asignada')
                    ORDER BY c.fechasolicitud DESC";

                var cotizaciones = new List<Cotizacion1>();
                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                        while (await reader.ReadAsync(ct))
                            cotizaciones.Add(new Cotizacion1
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9),
                                Cotigeneral = reader.IsDBNull(10) ? null : reader.GetString(10),
                                NombreProveedor = reader.GetString(11)
                            });
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound($"No se encontraron cotizaciones para el usuario con ID: {usuarioId}");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener cotizaciones: {ex.Message}"); }
    }

    [HttpGet("asigusuario/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuarioAsig(int usuarioId,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                    c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                    c.observacionessolicitud, c.observacionesrespuesta, c.codigocot, c.cotigeneral,
                    p.nombre as nombre_proveedor
                    FROM public.cotizaciones c
                    INNER JOIN public.proveedores p ON c.proveedorid = p.proveedor_id
                    LEFT JOIN public.ordenescompra o ON c.cotizacionid = o.idcotizacion
                    WHERE c.usuario = @usuarioId AND c.estadocotizacion = 'Asignada'
                    ORDER BY c.fechasolicitud DESC";

                var cotizaciones = new List<Cotizacion1>();
                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                        while (await reader.ReadAsync(ct))
                            cotizaciones.Add(new Cotizacion1
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9),
                                Cotigeneral = reader.IsDBNull(10) ? null : reader.GetString(10),
                                NombreProveedor = reader.GetString(11)
                            });
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound($"No se encontraron cotizaciones para el usuario con ID: {usuarioId}");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener cotizaciones: {ex.Message}"); }
    }

    [HttpGet("usuarioap/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuarioap(int usuarioId,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                    c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                    c.observacionessolicitud, c.observacionesrespuesta, c.codigocot, p.nombre
                    FROM public.cotizaciones c
                    LEFT JOIN proveedores p ON p.proveedor_id = c.proveedorid
                    WHERE usuario = @usuarioId AND estadocotizacion='Aprobada'";

                var cotizaciones = new List<Cotizacion>();
                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                        while (await reader.ReadAsync(ct))
                            cotizaciones.Add(new Cotizacion
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9),
                                Proveedor = reader.IsDBNull(10) ? null : reader.GetString(10)
                            });
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound($"No se encontraron cotizaciones para el usuario con ID: {usuarioId}");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener cotizaciones: {ex.Message}"); }
    }

    [HttpGet("usuariopro/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuariopro(int usuarioId,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT cotizacionid, proveedorid, fechasolicitud, fecharespuesta, 
                    estadocotizacion, referenciasolicitud, referenciaproveedor, 
                    observacionessolicitud, observacionesrespuesta, codigocot
                    FROM public.cotizaciones
                    WHERE proveedorid = @usuarioId AND estadocotizacion='Aprobada'
                    ORDER BY cotizacionid DESC";

                var cotizaciones = new List<Cotizacion>();
                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                        while (await reader.ReadAsync(ct))
                            cotizaciones.Add(new Cotizacion
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9)
                            });
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound($"No se encontraron cotizaciones para el usuario con ID: {usuarioId}");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener cotizaciones: {ex.Message}"); }
    }

    [HttpGet("usuarioproasig/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuarioprAsigo(int usuarioId,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT cotizacionid, proveedorid, fechasolicitud, fecharespuesta, 
                    estadocotizacion, referenciasolicitud, referenciaproveedor, 
                    observacionessolicitud, observacionesrespuesta, codigocot
                    FROM public.cotizaciones
                    WHERE proveedorid = @usuarioId AND estadocotizacion='Asignada'
                    ORDER BY cotizacionid DESC";

                var cotizaciones = new List<Cotizacion>();
                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                        while (await reader.ReadAsync(ct))
                            cotizaciones.Add(new Cotizacion
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9)
                            });
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound($"No se encontraron cotizaciones para el usuario con ID: {usuarioId}");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener cotizaciones: {ex.Message}"); }
    }

    [HttpGet("usuariore/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuarior(int usuarioId,
        CancellationToken ct = default)
    {
        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                var selectSql = @"
                    SELECT cotizacionid, proveedorid, fechasolicitud, fecharespuesta, 
                    estadocotizacion, referenciasolicitud, referenciaproveedor, 
                    observacionessolicitud, observacionesrespuesta, codigocot
                    FROM public.cotizaciones
                    WHERE usuario = @usuarioId AND estadocotizacion='Rechazada'";

                var cotizaciones = new List<Cotizacion>();
                await using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    await using var reader = await selectCommand.ExecuteReaderAsync(ct);
                        while (await reader.ReadAsync(ct))
                            cotizaciones.Add(new Cotizacion
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9)
                            });
                }

                if (cotizaciones.Count > 0) return Ok(cotizaciones);
                return NotFound($"No se encontraron cotizaciones para el usuario con ID: {usuarioId}");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener cotizaciones: {ex.Message}"); }
    }

    // ══════════════════════════════════════════════════════════
    // IMPORTAR ITEMS CON SMART TRANSLATE ← CAMBIO PRINCIPAL
    // ══════════════════════════════════════════════════════════

    public class NuevoItemCotizacionDto
    {
        public string Code { get; set; }
        public int Qty { get; set; }
        public int? CantidadProveedor { get; set; }
        public decimal Price { get; set; }
        public string? Equivalent_Code { get; set; }
        public string? Observations { get; set; }
        public string? Chinese { get; set; }
        public string? Description { get; set; }
        public int CotizacionId { get; set; }
    }

    [HttpPost("{cotizacionId}/items")]
    public async Task<IActionResult> ImportarNuevosItems(
        int cotizacionId,
        [FromBody] List<NuevoItemCotizacionDto> items,
        CancellationToken ct = default)
    {
        if (cotizacionId <= 0)
            return BadRequest("El ID de cotización debe ser mayor a 0.");

        if (items == null || !items.Any())
            return BadRequest("No se proporcionaron ítems para insertar.");

        var itemsInvalidos = items.Where(i => i.CotizacionId != cotizacionId).ToList();
        if (itemsInvalidos.Any())
            return BadRequest($"Todos los ítems deben pertenecer a la cotización {cotizacionId}.");

        var insertados = new List<object>();
        var errores = new List<object>();

        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            await using var checkCmd = new NpgsqlCommand(
                "SELECT COUNT(1) FROM public.cotizaciones WHERE cotizacionid = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", cotizacionId);
            var existe = Convert.ToInt32(await checkCmd.ExecuteScalarAsync(ct));

            if (existe == 0)
                return NotFound($"No existe la cotización con ID {cotizacionId}.");

            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                foreach (var item in items)
                {
                    if (string.IsNullOrWhiteSpace(item.Code))
                    {
                        errores.Add(new { item.Code, error = "El código es obligatorio." });
                        continue;
                    }

                    // ─── SMART TRANSLATE: detecta idioma y genera ES + ZH + EN ───
                    string descripcionEs, chineseTraducido, englishTraducido;

                    if (!string.IsNullOrWhiteSpace(item.Description))
                    {
                        // Detectar idioma y traducir a los 3 idiomas según el que venga
                        (descripcionEs, chineseTraducido, englishTraducido) =
                            await SmartTranslateAsync(item.Description);

                        // Si el item ya traía chinese manual válido, respetarlo
                        if (!string.IsNullOrWhiteSpace(item.Chinese))
                            chineseTraducido = item.Chinese;
                    }
                    else
                    {
                        descripcionEs = "";
                        chineseTraducido = "";
                        englishTraducido = "";
                    }

                    _logger.LogInformation(
                        "📝 Item [{Code}] | Original: '{Original}' | ES: '{Es}' | ZH: '{Zh}' | EN: '{En}'",
                        item.Code, item.Description, descripcionEs, chineseTraducido, englishTraducido);
                    // ─────────────────────────────────────────────────────────────

                    const string insertSql = @"
                        INSERT INTO public.detallescotizacion (
                            cotizacionid, productoid, codigo, descripcion,
                            chinese, english,
                            cantidad, cantidad_proveedor, unidad, precio,
                            equivalent_code, observations
                        ) VALUES (
                            @cotizacionid, NULL, @codigo, @descripcion,
                            @chinese, @english,
                            @cantidad, @cantidad_proveedor, '', @precio,
                            @equivalent_code, @observations
                        ) RETURNING detallecotizacionid;";

                    await using var cmd = new NpgsqlCommand(insertSql, connection, transaction);
                    cmd.Parameters.AddWithValue("@cotizacionid", cotizacionId);
                    cmd.Parameters.AddWithValue("@codigo", item.Code);
                    cmd.Parameters.AddWithValue("@descripcion", descripcionEs == "" ? "" : descripcionEs);
                    cmd.Parameters.AddWithValue("@chinese", chineseTraducido);
                    cmd.Parameters.AddWithValue("@english", englishTraducido);
                    cmd.Parameters.AddWithValue("@cantidad", item.Qty);
                    cmd.Parameters.AddWithValue("@cantidad_proveedor", item.CantidadProveedor.HasValue
                                                                        ? (object)item.CantidadProveedor.Value
                                                                        : DBNull.Value);
                    cmd.Parameters.AddWithValue("@precio", item.Price);
                    cmd.Parameters.AddWithValue("@equivalent_code", string.IsNullOrWhiteSpace(item.Equivalent_Code) ? "" : item.Equivalent_Code);
                    cmd.Parameters.AddWithValue("@observations", string.IsNullOrWhiteSpace(item.Observations) ? "" : item.Observations);

                    var nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));

                    insertados.Add(new
                    {
                        detalleCotizacionId = nuevoId,
                        code = item.Code,
                        descripcion = descripcionEs,
                        chinese = chineseTraducido,
                        english = englishTraducido,
                        status = "insertado"
                    });
                }

                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }

            return Ok(new
            {
                cotizacionId,
                totalRecibidos = items.Count,
                totalInsertados = insertados.Count,
                totalErrores = errores.Count,
                insertados,
                errores
            });
        }
        catch (NpgsqlException ex)
        {
            _logger.LogError(ex, "Error de BD al insertar ítems en cotización {Id}", cotizacionId);
            return StatusCode(500, $"Error de base de datos: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al insertar ítems en cotización {Id}", cotizacionId);
            return StatusCode(500, "Error interno del servidor.");
        }
    }

    // ══════════════════════════════════════════════════════════
    // EXCEL IMPORTS
    // ══════════════════════════════════════════════════════════

    [HttpPost("excel")]
    public async Task<IActionResult> UploadExcel(IFormFile excelFile,
        CancellationToken ct = default)
    {
        if (excelFile == null || excelFile.Length <= 0) return BadRequest("No se ha proporcionado ningún archivo.");
        if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) return BadRequest("Solo se permiten archivos Excel (.xlsx).");

        var processingDetails = new List<object>();
        int successCount = 0, failedCount = 0;

        try
        {
            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
            using (var package = new ExcelPackage(excelFile.OpenReadStream()))
            {
                var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                if (worksheet == null || worksheet.Dimension == null) return BadRequest("El archivo Excel está vacío o tiene un formato incorrecto.");

                int rowCount = worksheet.Dimension.Rows;
                if (rowCount <= 1) return BadRequest("El archivo Excel no contiene datos para importar.");
                if (!ValidateHeaders(worksheet)) return BadRequest("El archivo no contiene las columnas requeridas: CODIGO, CHINO, DESCRIPCION ESPAÑOL, QTY, UNIT, UNIT FOB, TOTAL FOB, COT.");

                int idxCotizacionId = GetColumnIndex(worksheet, "COT");
                int idxCodigo = GetColumnIndex(worksheet, "CODIGO");
                int idxChinese = GetColumnIndex(worksheet, "CHINO");
                int idxDescripcion = GetColumnIndex(worksheet, "DESCRIPCION ESPAÑOL");
                int idxCantidad = GetColumnIndex(worksheet, "QTY");
                int idxUnidad = GetColumnIndex(worksheet, "UNIT");
                int idxPrecio = GetColumnIndex(worksheet, "UNIT FOB");

                await using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync(ct);
                    await using var transaction = await connection.BeginTransactionAsync(ct);
                    {
                        try
                        {
                            for (int row = 2; row <= rowCount; row++)
                            {
                                try
                                {
                                    string cotizacionIdStr = worksheet.Cells[row, idxCotizacionId].Value?.ToString().Trim() ?? "";
                                    string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                    string chinese = idxChinese > 0 ? worksheet.Cells[row, idxChinese].Value?.ToString().Trim() ?? "" : "";
                                    string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                    string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";
                                    string unidad = worksheet.Cells[row, idxUnidad].Value?.ToString().Trim() ?? "";
                                    string precioStr = worksheet.Cells[row, idxPrecio].Value?.ToString().Trim() ?? "0";

                                    if (!int.TryParse(cotizacionIdStr, out int cotizacionId) || cotizacionId <= 0) { processingDetails.Add(new { row, status = "error", message = "El Id de Cotización debe ser un número entero positivo." }); failedCount++; continue; }
                                    if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion) || string.IsNullOrWhiteSpace(unidad)) { processingDetails.Add(new { row, codigo, descripcion, unidad, status = "error", message = "Falta código, descripción o unidad." }); failedCount++; continue; }
                                    if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0) { processingDetails.Add(new { row, codigo, descripcion, unidad, status = "error", message = "Cantidad debe ser un número positivo." }); failedCount++; continue; }
                                    if (!decimal.TryParse(precioStr, out decimal precio) || precio < 0) { processingDetails.Add(new { row, codigo, descripcion, unidad, status = "error", message = "El precio unitario debe ser un número positivo o cero." }); failedCount++; continue; }

                                    var insertSql = @"INSERT INTO public.detallescotizacion (cotizacionid, productoid, codigo, descripcion, chinese, cantidad, unidad, precio) VALUES (@cotizacionid, @productoid, @codigo, @descripcion, @chinese, @cantidad, @unidad, @precio) RETURNING detallecotizacionid;";

                                    await using (var insertCommand = new NpgsqlCommand(insertSql, connection, transaction))
                                    {
                                        insertCommand.Parameters.AddWithValue("@cotizacionid", cotizacionId);
                                        insertCommand.Parameters.AddWithValue("@productoid", DBNull.Value);
                                        insertCommand.Parameters.AddWithValue("@codigo", codigo);
                                        insertCommand.Parameters.AddWithValue("@descripcion", descripcion);
                                        insertCommand.Parameters.AddWithValue("@chinese", string.IsNullOrEmpty(chinese) ? "" : chinese);
                                        insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                        insertCommand.Parameters.AddWithValue("@unidad", unidad);
                                        insertCommand.Parameters.AddWithValue("@precio", precio);

                                        var detalleCotizacionId = await insertCommand.ExecuteScalarAsync(ct);
                                        processingDetails.Add(new { row, cotizacionId, codigo, descripcion, unidad, status = "success", detalleCotizacionId = Convert.ToInt32(detalleCotizacionId) });
                                        successCount++;
                                    }
                                }
                                catch (Exception ex) { processingDetails.Add(new { row, status = "error", message = $"Error al procesar la fila: {ex.Message}" }); failedCount++; }
                            }
                            await transaction.CommitAsync();
                        }
                        catch (Exception) { await transaction.RollbackAsync(); throw; }
                    }
                }
            }

            return Ok(new { success = successCount, failed = failedCount, total = successCount + failedCount, details = processingDetails });
        }
        catch (Exception ex) { return StatusCode(500, $"Error interno del servidor: {ex.Message}"); }
    }

    private bool ValidateHeaders(ExcelWorksheet worksheet)
    {
        return worksheet.Cells[1, GetColumnIndex(worksheet, "CODIGO")].Value?.ToString().Trim().Equals("CODIGO", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "CHINO")].Value?.ToString().Trim().Equals("CHINO", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "DESCRIPCION ESPAÑOL")].Value?.ToString().Trim().Equals("DESCRIPCION ESPAÑOL", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "QTY")].Value?.ToString().Trim().Equals("QTY", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "UNIT")].Value?.ToString().Trim().Equals("UNIT", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "UNIT FOB")].Value?.ToString().Trim().Equals("UNIT FOB", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "TOTAL FOB")].Value?.ToString().Trim().Equals("TOTAL FOB", StringComparison.OrdinalIgnoreCase) == true &&
               worksheet.Cells[1, GetColumnIndex(worksheet, "COT")].Value?.ToString().Trim().Equals("COT", StringComparison.OrdinalIgnoreCase) == true;
    }

    private int GetColumnIndex(ExcelWorksheet worksheet, string columnName)
    {
        if (worksheet.Dimension == null) return -1;
        for (int col = 1; col <= worksheet.Dimension.Columns; col++)
            if (worksheet.Cells[1, col].Value?.ToString().Trim().Equals(columnName, StringComparison.OrdinalIgnoreCase) == true)
                return col;
        return -1;
    }

    [HttpPost("excel-masivo")]
    public async Task<IActionResult> UploadExcelMasivo(IFormFile excelFile, [FromForm] int[] cotizationIds,
        CancellationToken ct = default)
    {
        if (excelFile == null || excelFile.Length <= 0) return BadRequest("No se ha proporcionado ningún archivo.");
        if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) return BadRequest("Solo se permiten archivos Excel (.xlsx).");
        if (cotizationIds == null || cotizationIds.Length == 0) return BadRequest("No se proporcionaron IDs de cotización para la importación.");

        var processingDetails = new List<object>();
        int successCount = 0, failedCount = 0, totalRowsProcessed = 0;
        var requiredHeaders = new[] { "CODIGO", "DESCRIPCION ESPAÑOL", "QTY" };

        try
        {
            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
            using (var package = new ExcelPackage(excelFile.OpenReadStream()))
            {
                var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                if (worksheet == null || worksheet.Dimension == null) return BadRequest("El archivo Excel está vacío o tiene un formato incorrecto.");
                int rowCount = worksheet.Dimension.Rows;
                if (rowCount <= 1) return BadRequest("El archivo Excel no contiene datos para importar.");
                if (!ValidateHeaders(worksheet, requiredHeaders)) return BadRequest($"El archivo no contiene las columnas requeridas: {string.Join(", ", requiredHeaders)}.");

                int idxCodigo = GetColumnIndex(worksheet, "CODIGO");
                int idxDescripcion = GetColumnIndex(worksheet, "DESCRIPCION ESPAÑOL");
                int idxCantidad = GetColumnIndex(worksheet, "QTY");

                await using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync(ct);
                    await using var transaction = await connection.BeginTransactionAsync(ct);
                    {
                        try
                        {
                            for (int row = 2; row <= rowCount; row++)
                            {
                                string codigo = worksheet.Cells[row, idxCodigo].Value?.ToString().Trim() ?? "";
                                string descripcion = worksheet.Cells[row, idxDescripcion].Value?.ToString().Trim() ?? "";
                                string cantidadStr = worksheet.Cells[row, idxCantidad].Value?.ToString().Trim() ?? "0";

                                if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descripcion)) { processingDetails.Add(new { row, status = "error", message = "Falta código o descripción." }); failedCount++; continue; }
                                if (!int.TryParse(cantidadStr, out int cantidad) || cantidad <= 0) { processingDetails.Add(new { row, status = "error", message = "Cantidad debe ser un número positivo." }); failedCount++; continue; }

                                foreach (var cotizacionId in cotizationIds)
                                {
                                    totalRowsProcessed++;
                                    var insertSql = @"INSERT INTO public.detallescotizacion (cotizacionid, productoid, codigo, descripcion, chinese, cantidad, unidad, precio) VALUES (@cotizacionid, @productoid, @codigo, @descripcion, @chinese, @cantidad, @unidad, @precio) RETURNING detallecotizacionid;";

                                    await using (var insertCommand = new NpgsqlCommand(insertSql, connection, transaction))
                                    {
                                        insertCommand.Parameters.AddWithValue("@cotizacionid", cotizacionId);
                                        insertCommand.Parameters.AddWithValue("@productoid", DBNull.Value);
                                        insertCommand.Parameters.AddWithValue("@codigo", codigo);
                                        insertCommand.Parameters.AddWithValue("@descripcion", descripcion);
                                        insertCommand.Parameters.AddWithValue("@chinese", "");
                                        insertCommand.Parameters.AddWithValue("@cantidad", cantidad);
                                        insertCommand.Parameters.AddWithValue("@unidad", "");
                                        insertCommand.Parameters.AddWithValue("@precio", 0);

                                        try { await insertCommand.ExecuteScalarAsync(ct); successCount++; }
                                        catch (Exception ex) { failedCount++; processingDetails.Add(new { row, cotizacionId, status = "error", message = $"Error al insertar en COT {cotizacionId}: {ex.Message}" }); }
                                    }
                                }
                            }
                            await transaction.CommitAsync();
                        }
                        catch (Exception) { await transaction.RollbackAsync(); throw; }
                    }
                }
            }

            return Ok(new { success = successCount, failed = failedCount, total = totalRowsProcessed });
        }
        catch (Exception ex) { return StatusCode(500, $"Error interno durante la importación masiva: {ex.Message}"); }
    }

    [HttpPost("excel-masivo-oracle")]
    public async Task<IActionResult> UploadExcelMasivo2(
    IFormFile excelFile,
    [FromForm] int[] cotizationIds,
    [FromForm] string[] consolidatedCodes,        // ← NUEVO: códigos que fueron consolidados en el frontend
    CancellationToken ct = default)
    {
        if (excelFile == null || excelFile.Length <= 0) return BadRequest("No se ha proporcionado ningún archivo.");
        if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) return BadRequest("Solo se permiten archivos Excel (.xlsx).");
        if (cotizationIds == null || cotizationIds.Length == 0) return BadRequest("No se proporcionaron IDs de cotización.");

        // HashSet para lookup O(1) de códigos consolidados
        var consolidatedSet = new HashSet<string>(
            consolidatedCodes ?? Array.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);

        // REEMPLAZAR POR:
        var sw = Stopwatch.StartNew();
        int successCount = 0, failedCount = 0, totalRows = 0;

        // ← Declarar fuera del try para que el return Ok(...) final pueda acceder a ellos
        var cantidadesConsolidadas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var descOracle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        bool oracleDisponible = false;

        await using var pgConn = new NpgsqlConnection(_connectionString);
        await pgConn.OpenAsync(ct);
        await using var tx = await pgConn.BeginTransactionAsync();

        try
        {
            var deleteDupsSql = @"DELETE FROM detallescotizacion d USING (SELECT cotizacionid, codigo, MIN(ctid) AS min_ctid FROM detallescotizacion GROUP BY cotizacionid, codigo HAVING COUNT(*) > 1) dup WHERE d.cotizacionid = dup.cotizacionid AND d.codigo = dup.codigo AND d.ctid <> dup.min_ctid;";
            await using (var cmdDels = new NpgsqlCommand(deleteDupsSql, pgConn, tx)) await cmdDels.ExecuteNonQueryAsync(ct);

            var checkIdxSql = @"SELECT 1 FROM pg_indexes WHERE tablename = 'detallescotizacion' AND indexname = 'idx_detallescotizacion_cotizacionid_codigo';";
            bool idxExists = false;
            await using (var cmdCheck = new NpgsqlCommand(checkIdxSql, pgConn, tx)) idxExists = await cmdCheck.ExecuteScalarAsync(ct) != null;

            if (!idxExists)
            {
                var createIdxSql = @"CREATE UNIQUE INDEX idx_detallescotizacion_cotizacionid_codigo ON public.detallescotizacion (cotizacionid, codigo);";
                await using (var cmdCreate = new NpgsqlCommand(createIdxSql, pgConn, tx)) await cmdCreate.ExecuteNonQueryAsync(ct);
            }

            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
            using var package = new ExcelPackage(excelFile.OpenReadStream());
            var ws = package.Workbook.Worksheets.FirstOrDefault();
            if (ws == null || ws.Dimension == null) return BadRequest("Excel vacío o mal formato.");
            int rowCount = ws.Dimension.Rows;
            if (rowCount <= 1) return BadRequest("No hay datos para importar.");

            int idxCodigo = GetColumnIndex(ws, "CODIGO");
            int idxDescEsp = GetColumnIndex(ws, "DESCRIPCION ESPAÑOL");
            int idxCantidad = GetColumnIndex(ws, "QTY");
            int idxUnit = GetColumnIndex(ws, "UNIT");

            if (idxCodigo == -1 || idxDescEsp == -1 || idxCantidad == -1)
                return BadRequest("Faltan columnas requeridas: CODIGO, DESCRIPCION ESPAÑOL, QTY");

            // ── Recolectar códigos únicos del Excel ──────────────────────────────
            var codigos = new HashSet<string>();
            for (int row = 2; row <= rowCount; row++)
            {
                var cod = ws.Cells[row, idxCodigo].Text.Trim();
                if (!string.IsNullOrWhiteSpace(cod)) codigos.Add(cod);
            }

            // ── Consulta Oracle VW_MAESTRO_PARTES ────────────────────────────────
            // REEMPLAZAR POR (sin var, ya declaradas arriba):
            descOracle.Clear();
            oracleDisponible = false;
            

            if (codigos.Any())
            {
                try
                {
                    await using var oraConn = new OracleConnection(_oraclePedidosConnectionString);
                    await oraConn.OpenAsync(ct);

                    var paramNames = codigos.Select((_, i) => $":p{i}").ToList();
                    var oraSql = $@"
                    SELECT DISTINCT articulo, nombre
                    FROM VW_MAESTRO_PARTES
                    WHERE articulo IN ({string.Join(", ", paramNames)})";

                    await using var oraCmd = new OracleCommand(oraSql, oraConn);
                    int pi = 0;
                    foreach (var cod in codigos)
                        oraCmd.Parameters.Add(new OracleParameter($":p{pi++}", cod));

                    await using var oraReader = await oraCmd.ExecuteReaderAsync(ct);
                    while (await oraReader.ReadAsync(ct))
                        descOracle[oraReader.GetString(0).Trim()] = oraReader.GetString(1).Trim();

                    oracleDisponible = true;  // ← Oracle respondió correctamente

                    _logger.LogInformation("✅ VW_MAESTRO_PARTES: {Count} nombres encontrados de {Total} códigos",
                        descOracle.Count, codigos.Count);
                }
                catch (Exception exOracle)
                {
                    _logger.LogWarning(exOracle, "⚠️ No se pudo consultar VW_MAESTRO_PARTES. Se usará la descripción del Excel.");
                    // oracleDisponible queda false → existe_en_oracle se guardará como NULL
                }
            }

            var toTranslate = new List<(string codigo, string descripcion)>();
            var toUpdateDesc = new List<(string codigo, string nuevaDesc)>();

            // ── Consolidar cantidades de códigos duplicados en el Excel ──────────
            // (El frontend ya lo hace, pero consolidamos también en el backend
            //  para que el INSERT use la cantidad correcta aunque vengan filas duplicadas)
            // y más abajo:
            cantidadesConsolidadas.Clear();
            var descripcionPorCodigo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (int row = 2; row <= rowCount; row++)
            {
                var cod = ws.Cells[row, idxCodigo].Text.Trim();
                var desc = ws.Cells[row, idxDescEsp].Text.Trim();
                var qty = int.TryParse(ws.Cells[row, idxCantidad].Text, out int q) ? q : 0;

                if (string.IsNullOrWhiteSpace(cod) || string.IsNullOrWhiteSpace(desc) || qty <= 0) continue;

                if (cantidadesConsolidadas.ContainsKey(cod))
                    cantidadesConsolidadas[cod] += qty;
                else
                {
                    cantidadesConsolidadas[cod] = qty;
                    descripcionPorCodigo[cod] = desc;
                }
            }

            // ── Insertar una fila por código (ya consolidado) ────────────────────
            foreach (var (codigo, cantidad) in cantidadesConsolidadas)
            {
                totalRows++;
                var descEsp = descripcionPorCodigo[codigo];
                var descOracleActual = descOracle.GetValueOrDefault(codigo);
                var descripcionOficial = !string.IsNullOrWhiteSpace(descOracleActual) ? descOracleActual : descEsp;

                // Determinar existe_en_oracle
                // true  → encontrado en Oracle
                // false → Oracle disponible pero código no existe
                // NULL  → Oracle no disponible (error de conexión)
                bool? existeEnOracle = oracleDisponible
                    ? descOracle.ContainsKey(codigo)
                    : null;

                // Marcar para actualizar descripción si Oracle tiene un nombre diferente
                if (!string.IsNullOrWhiteSpace(descOracleActual) &&
                    !descOracleActual.Equals(descEsp, StringComparison.OrdinalIgnoreCase))
                {
                    toUpdateDesc.Add((codigo, descripcionOficial));
                    toTranslate.Add((codigo, descripcionOficial));
                }
                else if (!descOracle.ContainsKey(codigo))
                {
                    toTranslate.Add((codigo, descripcionOficial));
                }

                // Determinar si fue consolidado (viene del frontend O se detectó en el backend)
                bool esConsolidado = consolidatedSet.Contains(codigo);

                foreach (var cotId in cotizationIds)
                {
                    var cols = "cotizacionid, productoid, codigo, descripcion, chinese, english, cantidad, precio, es_consolidado, existe_en_oracle";
                    var vals = "@cot, -1, @cod, @desc, @chi, @eng, @qty, @precio, @esConsolidado, @existeOracle";
                    var unitValue = idxUnit != -1 ? ws.Cells[2, idxUnit].Text.Trim() : string.Empty; // unidad del primer row del código

                    if (idxUnit != -1) { cols += ", unidad"; vals += ", @unit"; }

                    var ins = $@"INSERT INTO detallescotizacion ({cols})
                             VALUES ({vals})
                             ON CONFLICT (cotizacionid, codigo) DO UPDATE SET
                               descripcion      = EXCLUDED.descripcion,
                               chinese          = EXCLUDED.chinese,
                               english          = EXCLUDED.english,
                               cantidad         = EXCLUDED.cantidad,
                               es_consolidado   = EXCLUDED.es_consolidado,
                               existe_en_oracle = EXCLUDED.existe_en_oracle
                               {(idxUnit != -1 ? ", unidad = EXCLUDED.unidad" : "")};";

                    await using var cmd = new NpgsqlCommand(ins, pgConn, tx);
                    cmd.Parameters.AddWithValue("@cot", cotId);
                    cmd.Parameters.AddWithValue("@cod", codigo);
                    cmd.Parameters.AddWithValue("@desc", descripcionOficial);
                    cmd.Parameters.AddWithValue("@chi", "");
                    cmd.Parameters.AddWithValue("@eng", "");
                    cmd.Parameters.AddWithValue("@qty", cantidad);
                    cmd.Parameters.AddWithValue("@precio", 0);
                    cmd.Parameters.AddWithValue("@esConsolidado", esConsolidado);
                    cmd.Parameters.AddWithValue("@existeOracle", (object?)existeEnOracle ?? DBNull.Value);
                    if (idxUnit != -1) cmd.Parameters.AddWithValue("@unit", unitValue);

                    await cmd.ExecuteNonQueryAsync(ct);
                    successCount++;
                }
            }

            // ── Actualizar descripciones desde Oracle ────────────────────────────
            if (toUpdateDesc.Any())
            {
                var descParams = new List<string>();
                for (int i = 0; i < toUpdateDesc.Count; i++) descParams.Add($"(@c{i},@d{i})");

                var descSql = $@"UPDATE detallescotizacion d
                SET descripcion = v.description,
                    translations = jsonb_build_object('es', v.description, 'en', '[AUTO:'||v.description||']', 'zh', '[AUTO:'||v.description||']')
                FROM (VALUES {string.Join(",", descParams)}) AS v(cod, description)
                WHERE v.cod = d.codigo";

                await using var cmdDesc = new NpgsqlCommand(descSql, pgConn, tx);
                for (int i = 0; i < toUpdateDesc.Count; i++)
                {
                    cmdDesc.Parameters.AddWithValue($"@c{i}", toUpdateDesc[i].codigo);
                    cmdDesc.Parameters.AddWithValue($"@d{i}", toUpdateDesc[i].nuevaDesc);
                }
                await cmdDesc.ExecuteNonQueryAsync(ct);
            }

            // ── Traducciones ─────────────────────────────────────────────────────
            if (toTranslate.Any())
            {
                var chDic = await TranslateWithCacheAsync(toTranslate.Select(t => t.descripcion).Distinct().ToList(), "zh");
                var enDic = await TranslateWithCacheAsync(toTranslate.Select(t => t.descripcion).Distinct().ToList(), "en");

                var transParams = new List<string>();
                for (int i = 0; i < toTranslate.Count; i++) transParams.Add($"(@c{i},@e{i},@z{i})");

                var transSql = $@"UPDATE detallescotizacion d
                SET chinese = v.chi,
                    english = v.eng,
                    translations = jsonb_build_object('es', d.descripcion, 'en', v.eng, 'zh', v.chi)
                FROM (VALUES {string.Join(",", transParams)}) AS v(cod, eng, chi)
                WHERE v.cod = d.codigo";

                await using var cmdTrans = new NpgsqlCommand(transSql, pgConn, tx);
                for (int i = 0; i < toTranslate.Count; i++)
                {
                    var (cod, desc) = toTranslate[i];
                    cmdTrans.Parameters.AddWithValue($"@c{i}", cod);
                    cmdTrans.Parameters.AddWithValue($"@e{i}", $"[AUTO:{enDic[desc]}]");
                    cmdTrans.Parameters.AddWithValue($"@z{i}", $"[AUTO:{chDic[desc]}]");
                }
                await cmdTrans.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, $"Error durante la importación: {ex.Message}");
        }

        // Incluir resumen Oracle en la respuesta
        int sinMatchOracle = consolidatedCodes?.Length > 0
            ? 0  // ya calculado arriba
            : 0;

        return Ok(new
        {
            success = successCount,
            failed = failedCount,
            total = totalRows,
            consolidados = consolidatedSet.Count,
            sinMatchOracle = cantidadesConsolidadas.Keys.Count(k => oracleDisponible && !descOracle.ContainsKey(k)),
            tiempoMs = sw.ElapsedMilliseconds
        });
    }

    // ══════════════════════════════════════════════════════════
    // CACHE DE TRADUCCIÓN
    // ══════════════════════════════════════════════════════════

    private static readonly ConcurrentDictionary<string, string> _memoryCache = new();
    private const int MAX_BATCH_SIZE = 50;

    private async Task<Dictionary<string, string>> TranslateWithCacheAsync(List<string> texts, string lang)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!texts.Any()) return result;

        var missing = new List<string>();
        foreach (var t in texts)
            if (_memoryCache.TryGetValue(CacheKey(t, lang), out var cached)) result[t] = cached;
            else missing.Add(t);

        var tasks = missing.Chunk(MAX_BATCH_SIZE).Select(chunk => TranslateBatchAsync(chunk.ToList(), lang));
        var batches = await Task.WhenAll(tasks);

        foreach (var batch in batches)
            foreach (var kvp in batch) { _memoryCache[CacheKey(kvp.Key, lang)] = kvp.Value; result[kvp.Key] = kvp.Value; }

        return result;

        static string CacheKey(string t, string l) => $"{l}:{t}";
    }

    // ══════════════════════════════════════════════════════════
    // HELPERS EXCEL
    // ══════════════════════════════════════════════════════════

    private bool ValidateHeaders(ExcelWorksheet worksheet, string[] requiredHeaders)
    {
        if (worksheet.Dimension == null) return false;
        foreach (var header in requiredHeaders)
            if (GetColumnIndex1(worksheet, header) == -1) return false;
        return true;
    }

    private int GetColumnIndex1(ExcelWorksheet worksheet, string columnName)
    {
        if (worksheet.Dimension == null) return -1;
        for (int col = 1; col <= worksheet.Dimension.Columns; col++)
        {
            var cellValue = worksheet.Cells[1, col].Value?.ToString().Trim();
            if (cellValue != null && cellValue.Equals(columnName, StringComparison.OrdinalIgnoreCase)) return col;
        }
        return -1;
    }

    // ══════════════════════════════════════════════════════════
    // ITEMS ADICIONALES
    // ══════════════════════════════════════════════════════════

    [HttpPost("items-adicionales")]
    public async Task<IActionResult> GuardarItemsAdicionales([FromBody] List<ItemAdicionalExcel> items,
        CancellationToken ct = default)
    {
        if (items == null || !items.Any())
            return BadRequest(new { message = "La lista de items adicionales está vacía o es inválida." });

        try
        {
            await using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync(ct);
                int insertados = 0;

                foreach (var item in items)
                {
                    var insertSql = @"INSERT INTO public.items_adicionales (cotizacionid, codigo, descripcion, cantidad, unidad, precio, observaciones) VALUES (@cotizacionid, @codigo, @descripcion, @cantidad, @unidad, @precio, @observaciones)";

                    await using (var cmd = new NpgsqlCommand(insertSql, connection))
                    {
                        cmd.Parameters.AddWithValue("@cotizacionid", item.CotizacionId);
                        cmd.Parameters.AddWithValue("@codigo", string.IsNullOrEmpty(item.Codigo) ? DBNull.Value : (object)item.Codigo);
                        cmd.Parameters.AddWithValue("@descripcion", string.IsNullOrEmpty(item.Descripcion) ? DBNull.Value : (object)item.Descripcion);
                        cmd.Parameters.AddWithValue("@cantidad", item.Cantidad);
                        cmd.Parameters.AddWithValue("@unidad", string.IsNullOrEmpty(item.Unidad) ? DBNull.Value : (object)item.Unidad);
                        cmd.Parameters.AddWithValue("@precio", item.Precio.HasValue ? (object)item.Precio.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(item.Observaciones) ? DBNull.Value : (object)item.Observaciones);
                        insertados += await cmd.ExecuteNonQueryAsync(ct);
                    }
                }

                return Ok(new { message = $"Se guardaron {insertados} item(s) adicional(es) correctamente." });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar items adicionales");
            return StatusCode(500, new { message = $"Error al guardar los items adicionales: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // PEGA ESTE BLOQUE DENTRO DE CotizacionController, antes del último corchete }
    // ══════════════════════════════════════════════════════════════════════════════

    // ── DTO ──────────────────────────────────────────────────────────────────────
    public class ItemAdicionalDetalleDto
    {
        public int CotizacionId { get; set; }
        public string Codigo { get; set; } = "";
        public string? Descripcion { get; set; }
        public int Cantidad { get; set; }
        public string? Unidad { get; set; }
        public decimal Precio { get; set; } = 0;
        public string? Observaciones { get; set; }
    }

    // ── ENDPOINT ─────────────────────────────────────────────────────────────────
    // POST /api/Cotizacion/agregar-item-adicional
    // Recibe lista de { cotizacionId, codigo, descripcion, cantidad, ... }
    // Inserta en detallescotizacion SOLO si la cotización está en estado "Solicitada"
    [HttpPost("agregar-item-adicional")]
    public async Task<IActionResult> AgregarItemAdicional(
    [FromBody] List<ItemAdicionalDetalleDto> items,
    CancellationToken ct = default)
    {
        if (items == null || !items.Any())
            return BadRequest(new { message = "La lista de items está vacía." });

        var invalidos = items.Where(i => string.IsNullOrWhiteSpace(i.Codigo) || i.Cantidad <= 0).ToList();
        if (invalidos.Any())
            return BadRequest(new { message = "Todos los items deben tener Codigo y Cantidad > 0." });

        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            // ── 1. Verificar estado de cada cotización ────────────────────────
            var cotizacionIds = items.Select(i => i.CotizacionId).Distinct().ToArray();

            var estadosPorId = new Dictionary<int, string>();
            await using var checkCmd = new NpgsqlCommand(
                "SELECT cotizacionid, estadocotizacion FROM public.cotizaciones WHERE cotizacionid = ANY(@ids)",
                connection);
            checkCmd.Parameters.AddWithValue("@ids", cotizacionIds);

            await using var checkReader = await checkCmd.ExecuteReaderAsync(ct);
            while (await checkReader.ReadAsync(ct))
                estadosPorId[checkReader.GetInt32(0)] = checkReader.GetString(1);
            await checkReader.CloseAsync();

            var idsValidos = estadosPorId
                .Where(kv => kv.Value.Equals("Solicitada", StringComparison.OrdinalIgnoreCase))
                .Select(kv => kv.Key)
                .ToHashSet();

            if (!idsValidos.Any())
                return BadRequest(new { message = "Ninguna cotización está en estado Solicitada." });

            // ── 2. Consultar VW_MAESTRO_PARTES en Oracle (OraclePedidos) ─────
            //    Una sola consulta para todos los códigos únicos del request
            var codigosUnicos = items
                .Select(i => i.Codigo.Trim().ToUpper())
                .Distinct()
                .ToList();

            // Mapa codigo → nombre oficial desde Oracle
            var nombresOracle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                await using var oraConn = new OracleConnection(_oraclePedidosConnectionString);
                await oraConn.OpenAsync(ct);

                // Construir WHERE articulo IN (:p0, :p1, ...)
                var paramNames = codigosUnicos.Select((_, i) => $":p{i}").ToList();
                var oraSql = $@"
                SELECT DISTINCT articulo, nombre
                FROM VW_MAESTRO_PARTES
                WHERE articulo IN ({string.Join(", ", paramNames)})";

                await using var oraCmd = new OracleCommand(oraSql, oraConn);
                for (int i = 0; i < codigosUnicos.Count; i++)
                    oraCmd.Parameters.Add(new OracleParameter($":p{i}", codigosUnicos[i]));

                await using var oraReader = await oraCmd.ExecuteReaderAsync(ct);
                while (await oraReader.ReadAsync(ct))
                    nombresOracle[oraReader.GetString(0).Trim()] = oraReader.GetString(1).Trim();
            }
            catch (Exception exOracle)
            {
                // Oracle no disponible → continuar sin nombre oficial
                _logger.LogWarning(exOracle, "⚠️ No se pudo consultar VW_MAESTRO_PARTES. Se usará la descripción recibida.");
            }

            // ── 3. Traducir descripciones (igual que excel-masivo-oracle) ─────
            //    Determinar descripción oficial por código y traducir en batch
            var descripcionPorCodigo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var codigo in codigosUnicos)
            {
                var descOracle = nombresOracle.GetValueOrDefault(codigo);
                // Buscar la descripción que vino en el request para este código
                var descRequest = items.FirstOrDefault(i =>
                    i.Codigo.Trim().Equals(codigo, StringComparison.OrdinalIgnoreCase))?.Descripcion ?? "";

                descripcionPorCodigo[codigo] = !string.IsNullOrWhiteSpace(descOracle)
                    ? descOracle   // Oracle manda
                    : descRequest; // Fallback al request
            }

            // Traducir al chino e inglés en batch
            var descripciones = descripcionPorCodigo.Values
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct()
                .ToList();

            var chineseDic = await TranslateWithCacheAsync(descripciones, "zh");
            var englishDic = await TranslateWithCacheAsync(descripciones, "en");

            // ── 4. Insertar ───────────────────────────────────────────────────
            await using var transaction = await connection.BeginTransactionAsync(ct);
            int insertados = 0;
            var rechazados = new List<object>();

            try
            {
                const string insertSql = @"
                INSERT INTO public.detallescotizacion
                    (cotizacionid, productoid, codigo, descripcion, chinese, english,
                     cantidad, cantidad_proveedor, unidad, precio, observations)
                VALUES
                    (@cotizacionid, NULL, @codigo, @descripcion, @chinese, @english,
                     @cantidad, 0, @unidad, @precio, @observaciones)
                ON CONFLICT (cotizacionid, codigo) DO UPDATE
                    SET descripcion = EXCLUDED.descripcion,
                        chinese     = EXCLUDED.chinese,
                        english     = EXCLUDED.english,
                        cantidad    = EXCLUDED.cantidad";

                foreach (var item in items)
                {
                    if (!idsValidos.Contains(item.CotizacionId))
                    {
                        rechazados.Add(new
                        {
                            cotizacionId = item.CotizacionId,
                            motivo = estadosPorId.ContainsKey(item.CotizacionId)
                                ? $"Estado '{estadosPorId[item.CotizacionId]}' — solo se permiten cotizaciones Solicitadas"
                                : "Cotización no encontrada"
                        });
                        continue;
                    }

                    var codigoUpper = item.Codigo.Trim().ToUpper();
                    var descripcionFinal = descripcionPorCodigo.GetValueOrDefault(codigoUpper, item.Descripcion ?? "");
                    var chineseFinal = chineseDic.GetValueOrDefault(descripcionFinal, "");
                    var englishFinal = englishDic.GetValueOrDefault(descripcionFinal, "");

                    _logger.LogInformation(
                        "📝 AgregarItem [{Codigo}] | DESC: '{Desc}' | ZH: '{Zh}' | EN: '{En}'",
                        codigoUpper, descripcionFinal, chineseFinal, englishFinal);

                    await using var cmd = new NpgsqlCommand(insertSql, connection, transaction);
                    cmd.Parameters.AddWithValue("@cotizacionid", item.CotizacionId);
                    cmd.Parameters.AddWithValue("@codigo", codigoUpper);
                    cmd.Parameters.AddWithValue("@descripcion", string.IsNullOrEmpty(descripcionFinal) ? (object)DBNull.Value : descripcionFinal);
                    cmd.Parameters.AddWithValue("@chinese", chineseFinal);
                    cmd.Parameters.AddWithValue("@english", englishFinal);
                    cmd.Parameters.AddWithValue("@cantidad", item.Cantidad);
                    cmd.Parameters.AddWithValue("@unidad", string.IsNullOrEmpty(item.Unidad) ? "" : item.Unidad);
                    cmd.Parameters.AddWithValue("@precio", item.Precio);
                    cmd.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(item.Observaciones) ? "" : item.Observaciones);

                    insertados += await cmd.ExecuteNonQueryAsync(ct);
                }

                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }

            return Ok(new
            {
                message = $"Se insertaron/actualizaron {insertados} detalle(s) en cotizaciones Solicitadas.",
                insertados,
                rechazados,
                codigosConNombreOracle = nombresOracle.Keys.ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al agregar items adicionales a detallescotizacion");
            return StatusCode(500, new { message = $"Error interno: {ex.Message}" });
        }
    }


    [HttpDelete("detalle/{detalleId}")]
    public async Task<IActionResult> EliminarDetalleCotizacion(int detalleId, CancellationToken ct = default)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            // Verificar que existe antes de eliminar
            await using var checkCmd = new NpgsqlCommand(
                "SELECT cotizacionid FROM public.detallescotizacion WHERE detallecotizacionid = @id",
                connection);
            checkCmd.Parameters.AddWithValue("@id", detalleId);
            var cotizacionId = await checkCmd.ExecuteScalarAsync(ct);

            if (cotizacionId == null)
                return NotFound($"No se encontró el detalle con ID {detalleId}.");

            await using var deleteCmd = new NpgsqlCommand(
                "DELETE FROM public.detallescotizacion WHERE detallecotizacionid = @id",
                connection);
            deleteCmd.Parameters.AddWithValue("@id", detalleId);
            await deleteCmd.ExecuteNonQueryAsync(ct);

            return Ok(new { message = $"Detalle {detalleId} eliminado correctamente.", cotizacionId });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error al eliminar detalle: {ex.Message}");
        }
    }

    [HttpDelete("detalles/bulk")]
    public async Task<IActionResult> EliminarDetallesBulk([FromBody] List<int> ids)
    {
        if (ids == null || !ids.Any())
            return BadRequest("No se proporcionaron IDs para eliminar.");

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var trx = await conn.BeginTransactionAsync();

        try
        {
            const string sql = @"
            DELETE FROM public.detallescotizacion
            WHERE detallecotizacionid = ANY(@ids)";

            await using var cmd = new NpgsqlCommand(sql, conn, trx);
            cmd.Parameters.AddWithValue("ids", ids.ToArray());
            int eliminados = await cmd.ExecuteNonQueryAsync();

            await trx.CommitAsync();
            return Ok(new { message = $"{eliminados} detalle(s) eliminados correctamente.", eliminados });
        }
        catch (Exception ex)
        {
            await trx.RollbackAsync();
            return StatusCode(500, $"Error al eliminar: {ex.Message}");
        }
    }

    // DELETE: api/Cotizacion/{id}
    // Elimina la cotización y todos sus detalles (cascada manual)
    [HttpDelete("{id}")]
    public async Task<IActionResult> EliminarCotizacion(int id, CancellationToken ct = default)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            // ── 1. Verificar que existe y obtener su estado ──────────────────
            await using var checkCmd = new NpgsqlCommand(
                "SELECT estadocotizacion, codigocot FROM public.cotizaciones WHERE cotizacionid = @id",
                connection);
            checkCmd.Parameters.AddWithValue("@id", id);

            string? estado = null, codigoCot = null;
            await using (var reader = await checkCmd.ExecuteReaderAsync(ct))
            {
                if (!await reader.ReadAsync(ct))
                    return NotFound($"No se encontró la cotización con ID {id}.");
                estado = reader.GetString(0);
                codigoCot = reader.GetString(1);
            }

            // ── 2. Proteger cotizaciones ya aprobadas u ordenadas ─────────────
            var estadosProtegidos = new[] { "Aprobada", "liquidado" };
            if (estadosProtegidos.Contains(estado, StringComparer.OrdinalIgnoreCase))
                return BadRequest($"La cotización '{codigoCot}' tiene estado '{estado}' y no puede eliminarse.");

            // ── 3. Verificar que no tenga una orden de compra vinculada ───────
            await using var checkOrdenCmd = new NpgsqlCommand(
                "SELECT COUNT(*) FROM public.ordenescompra WHERE idcotizacion = @id",
                connection);
            checkOrdenCmd.Parameters.AddWithValue("@id", id);
            var tieneOrden = Convert.ToInt32(await checkOrdenCmd.ExecuteScalarAsync(ct)) > 0;
            if (tieneOrden)
                return BadRequest($"La cotización '{codigoCot}' tiene una orden de compra vinculada y no puede eliminarse.");

            // ── 4. Eliminar en transacción: detalles → cotización ─────────────
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                // Eliminar detalles primero (FK)
                await using var deleteDetallesCmd = new NpgsqlCommand(
                    "DELETE FROM public.detallescotizacion WHERE cotizacionid = @id",
                    connection, transaction);
                deleteDetallesCmd.Parameters.AddWithValue("@id", id);
                int detallesEliminados = await deleteDetallesCmd.ExecuteNonQueryAsync(ct);

                // Eliminar la cotización
                await using var deleteCotCmd = new NpgsqlCommand(
                    "DELETE FROM public.cotizaciones WHERE cotizacionid = @id",
                    connection, transaction);
                deleteCotCmd.Parameters.AddWithValue("@id", id);
                int rowsAffected = await deleteCotCmd.ExecuteNonQueryAsync(ct);

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync(ct);
                    return NotFound($"No se pudo eliminar la cotización con ID {id}.");
                }

                await transaction.CommitAsync(ct);

                return Ok(new
                {
                    mensaje = $"Cotización '{codigoCot}' eliminada correctamente.",
                    cotizacionId = id,
                    codigoCot,
                    detallesEliminados
                });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar cotización {Id}", id);
            return StatusCode(500, $"Error al eliminar cotización: {ex.Message}");
        }
    }

    // PATCH: api/Cotizacion/{id}/estado
    [HttpPatch("{id}/estado")]
    public async Task<IActionResult> CambiarEstadoCotizacion(int id, [FromBody] CambiarEstadoCotizacionDto dto,
      CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Estado))
            return BadRequest("El estado no puede estar vacío.");

        var estadosValidos = new[]
        {
        "Solicitada", "Asignada", "Aprobada", "Rechazada",
        "En proceso", "Cancelada", "liquidado"
    };

        if (!estadosValidos.Contains(dto.Estado, StringComparer.OrdinalIgnoreCase))
            return BadRequest($"Estado inválido. Valores permitidos: {string.Join(", ", estadosValidos)}");

        // Estados que requieren resetear cantidad_aprobada a NULL
        var estadosQueResetean = new[] { "Solicitada", "Rechazada", "Cancelada" };
        bool debeResetearAprobadas = estadosQueResetean.Contains(dto.Estado, StringComparer.OrdinalIgnoreCase);

        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);

            // ── 1. Verificar que existe y obtener estado actual ───────────────
            await using var checkCmd = new NpgsqlCommand(
                "SELECT estadocotizacion, codigocot FROM public.cotizaciones WHERE cotizacionid = @id",
                connection);
            checkCmd.Parameters.AddWithValue("@id", id);

            string? estadoActual = null, codigoCot = null;
            await using (var reader = await checkCmd.ExecuteReaderAsync(ct))
            {
                if (!await reader.ReadAsync(ct))
                    return NotFound($"No se encontró la cotización con ID {id}.");
                estadoActual = reader.GetString(0);
                codigoCot = reader.GetString(1);
            }

            // ── 2. Proteger cotizaciones liquidadas ───────────────────────────
            if (estadoActual.Equals("liquidado", StringComparison.OrdinalIgnoreCase))
                return BadRequest($"La cotización '{codigoCot}' está liquidada y no puede cambiar de estado.");

            // ── 3. Ejecutar en transacción: actualizar estado + resetear aprobadas ──
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                // 3a. Cambiar estado de la cotización
                await using var updateCmd = new NpgsqlCommand(@"
                UPDATE public.cotizaciones
                SET estadocotizacion = @estado
                WHERE cotizacionid   = @id",
                    connection, transaction);
                updateCmd.Parameters.AddWithValue("@estado", dto.Estado);
                updateCmd.Parameters.AddWithValue("@id", id);
                await updateCmd.ExecuteNonQueryAsync(ct);

                // 3b. Resetear cantidad_aprobada si el nuevo estado lo requiere
                int detallesReseteados = 0;
                if (debeResetearAprobadas)
                {
                    await using var resetCmd = new NpgsqlCommand(@"
                    UPDATE public.detallescotizacion
                    SET cantidad_aprobada = NULL
                    WHERE cotizacionid    = @id
                      AND cantidad_aprobada IS NOT NULL",
                        connection, transaction);
                    resetCmd.Parameters.AddWithValue("@id", id);
                    detallesReseteados = await resetCmd.ExecuteNonQueryAsync(ct);
                }

                await transaction.CommitAsync(ct);

                return Ok(new
                {
                    cotizacionId = id,
                    codigoCot,
                    estadoAnterior = estadoActual,
                    estadoNuevo = dto.Estado,
                    detallesReseteados,
                    mensaje = $"Cotización '{codigoCot}' actualizada de '{estadoActual}' → '{dto.Estado}'." +
                                         (detallesReseteados > 0
                                             ? $" {detallesReseteados} detalle(s) con cantidad aprobada reseteados a NULL."
                                             : "")
                });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cambiar estado de cotización {Id}", id);
            return StatusCode(500, $"Error al cambiar estado: {ex.Message}");
        }
    }

    public class CambiarEstadoCotizacionDto
    {
        public string Estado { get; set; } = string.Empty;
    }

}

// ══════════════════════════════════════════════════════════
// MODELOS
// ══════════════════════════════════════════════════════════

public class Cotizacion
{
    public int CotizacionId { get; set; }
    [Required] public int ProveedorId { get; set; }
    [Required] public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    [Required] public string EstadoCotizacion { get; set; }
    public string? ReferenciaSolicitud { get; set; }
    public string? ReferenciaProveedor { get; set; }
    public string? ObservacionesSolicitud { get; set; }
    public string? ObservacionesRespuesta { get; set; }
    public string? CodigoCot { get; set; }
    public string? Cotigeneral { get; set; }
    public string? Proveedor { get; set; }
    [Required] public int usuario { get; set; }
}

public class Cotizacion1
{
    public int CotizacionId { get; set; }
    [Required] public int ProveedorId { get; set; }
    public string NombreProveedor { get; set; }
    [Required] public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    [Required] public string EstadoCotizacion { get; set; }
    public string? ReferenciaSolicitud { get; set; }
    public string? ReferenciaProveedor { get; set; }
    public string? ObservacionesSolicitud { get; set; }
    public string? ObservacionesRespuesta { get; set; }
    [Required] public string CodigoCot { get; set; }
    [Required] public string Cotigeneral { get; set; }
    [Required] public int usuario { get; set; }
    public string? Nombreusuario { get; set; }
    public string? Rolusuario { get; set; }
}

public class DetalleCotizacion
{
    public int DetalleCotizacionId { get; set; }
    public int CotizacionId { get; set; }
    public int ProductoId { get; set; }
    public string? Estado { get; set; }
    public string Codigo { get; set; }
    public string? NuevoCodigo { get; set; }
    public string Equivalente { get; set; }
    public string Descripcion { get; set; }
    public string Chinese { get; set; }
    public int Cantidad { get; set; }
    public string Unidad { get; set; }
    public decimal? Precio { get; set; }
    public string? Proveedor { get; set; }
    public int? CantidadProveedor { get; set; }
    public int? CantidadAprobada { get; set; }
    public bool EsConsolidado { get; set; }       // true si se fusionaron filas duplicadas del Excel
    public bool? ExisteEnOracle { get; set; }
}

public class DetalleCotizacion2
{
    public int DetalleCotizacionId { get; set; }
    public int CotizacionId { get; set; }
    public int? ProductoId { get; set; }
    public string Codigo { get; set; }
    public string Equivalente { get; set; }
    public string Descripcion { get; set; }
    public string Chinese { get; set; }
    public int Cantidad { get; set; }
    public string Unidad { get; set; }
    public decimal Precio { get; set; }
    public string Coticod { get; set; }

    public int? CantidadAprobada { get; set; }
    public bool EsConsolidado { get; set; }       // true si se fusionaron filas duplicadas del Excel
    public bool? ExisteEnOracle { get; set; }
}

public class DetalleCotizacion3
{
    public int DetalleCotizacionId { get; set; }
    public int CotizacionId { get; set; }
    public int ProductoId { get; set; }
    public string Codigo { get; set; }
    public string Equivalente { get; set; }
    public string Descripcion { get; set; }
    public string Chinese { get; set; }
    public int Cantidad { get; set; }
    public string Unidad { get; set; }
    public decimal Precio { get; set; }
    public string Coticod { get; set; }
}

public class DetalleCotizacion1
{
    public int DetalleCotizacionId { get; set; }
    public int CotizacionId { get; set; }
    public string Code { get; set; }
    public string Equivalent_Code { get; set; }
    public string Description { get; set; }
    public string Chinese { get; set; }
    public string? English { get; set; }
    public string Observations { get; set; }
    public int Qty { get; set; }
    public int? Cantidad_proveedor { get; set; }
    public string Unit { get; set; }
    public decimal Price { get; set; }
    public decimal Total_Price { get; set; }
    public Dictionary<string, string> Translations { get; set; } = new Dictionary<string, string>();
}

public class ItemAdicionalExcel
{
    public int CotizacionId { get; set; }
    public string? Codigo { get; set; }
    public string? Descripcion { get; set; }
    public int Cantidad { get; set; }
    public string? Unidad { get; set; }
    public decimal? Precio { get; set; }
    public string? Observaciones { get; set; }
}