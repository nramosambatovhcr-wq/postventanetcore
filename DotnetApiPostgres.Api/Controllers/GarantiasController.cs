using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Npgsql;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using static DotnetApiPostgres.Api.Controllers.InventarioOracleController;

namespace DotnetApiPostgres.Api.Controllers;

// ══════════════════════════════════════════════════════════
// GARANTÍAS CONTROLLER — Vista del Técnico
// ══════════════════════════════════════════════════════════

[Route("api/[controller]")]
[ApiController]
public class GarantiasController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=garantias";
    private readonly ILogger<GarantiasController> _logger;

    public GarantiasController(ILogger<GarantiasController> logger)
    {
        _logger = logger;
    }
  

    // ══════════════════════════════════════════════════════════
    // TÉCNICO — Listado de sus OT tipo GRT
    // ══════════════════════════════════════════════════════════

    /// <summary>
    /// Retorna todas las garantías (OT tipo GRT) visibles para un técnico.
    /// Incluye estado, placa, VIN, cliente y cantidad de archivos subidos.
    /// </summary>
    [HttpGet("tecnico/{tecnicoId}")]
    public async Task<IActionResult> GetOtPorTecnico(Guid tecnicoId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    numero_ot,
                    ot_id,
                    garantia_id,
                    estado,
                    es_urgente,
                    placa,
                    numero_vin,
                    cliente,
                    fecha_inicio,
                    actualizado_en,
                    total_archivos
                FROM v_ot_tecnico
                WHERE tecnico_id = @tecnicoId
                ORDER BY actualizado_en DESC";

            var lista = new List<OtTecnicoDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@tecnicoId", tecnicoId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new OtTecnicoDto
                {
                    NumeroOt = reader.GetString(0),
                    OtId = reader.GetGuid(1),
                    GarantiaId = reader.GetGuid(2),
                    Estado = reader.GetString(3),
                    EsUrgente = reader.GetBoolean(4),
                    Placa = reader.GetString(5),
                    NumeroVin = reader.GetString(6),
                    Cliente = reader.GetString(7),
                    FechaInicio = reader.GetDateTime(8),
                    ActualizadoEn = reader.GetDateTime(9),
                    TotalArchivos = reader.GetInt64(10)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener OT del técnico {TecnicoId}", tecnicoId);
            return StatusCode(500, new { message = $"Error al obtener órdenes de trabajo: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // JEFE DE TALLER — Listado de garantías (urgentes primero)
    // ══════════════════════════════════════════════════════════

    /// <summary>
    /// Retorna el listado completo para el jefe de taller.
    /// Las urgentes aparecen primero con color llamativo.
    /// Excluye aprobadas y cerradas.
    /// </summary>
    [HttpGet("jefe/{tallerId}")]
    public async Task<IActionResult> GetGarantiasPorJefe(Guid tallerId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    garantia_id,
                    numero_ot,
                    estado,
                    es_urgente,
                    prioridad,
                    placa,
                    numero_vin,
                    cliente,
                    tecnico,
                    fecha_inicio,
                    motivo_rechazo,
                    ultima_respuesta_fabrica,
                    total_archivos,
                    tiene_diagnostico
                FROM v_garantias_jefe
                WHERE taller_id = @tallerId";

            var lista = new List<GarantiaJefeDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@tallerId", tallerId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new GarantiaJefeDto
                {
                    GarantiaId = reader.GetGuid(0),
                    NumeroOt = reader.GetString(1),
                    Estado = reader.GetString(2),
                    EsUrgente = reader.GetBoolean(3),
                    Prioridad = reader.GetInt16(4),
                    Placa = reader.GetString(5),
                    NumeroVin = reader.GetString(6),
                    Cliente = reader.GetString(7),
                    Tecnico = reader.GetString(8),
                    FechaInicio = reader.GetDateTime(9),
                    MotivoRechazo = reader.IsDBNull(10) ? null : reader.GetString(10),
                    UltimaRespuestaFabrica = reader.IsDBNull(11) ? null : reader.GetString(11),
                    TotalArchivos = reader.GetInt64(12),
                    TieneDiagnostico = !reader.IsDBNull(13)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener garantías para jefe, taller {TallerId}", tallerId);
            return StatusCode(500, new { message = $"Error al obtener garantías: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // ENCARGADO — Garantías finalizadas / tramitadas
    // ══════════════════════════════════════════════════════════

    /// <summary>
    /// Retorna garantías finalizadas por taller para el encargado.
    /// Incluye estado en Simscloud y respuesta de fábrica.
    /// </summary>
    [HttpGet("encargado/{tallerId}")]
    public async Task<IActionResult> GetGarantiasEncargado(Guid tallerId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    g.garantia_id,
                    g.numero_ot,
                    g.estado,
                    g.placa,
                    g.numero_vin,
                    g.cliente,
                    g.fecha_finalizacion,
                    g.numero_tramite_simscloud,
                    g.fecha_envio_simscloud,
                    g.respuesta_fabrica,
                    g.motivo_rechazo
                FROM v_garantias_encargado g
                JOIN garantias gx ON gx.id = g.garantia_id
                WHERE gx.taller_id = @tallerId
                ORDER BY g.fecha_finalizacion DESC";

            var lista = new List<GarantiaEncargadoDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@tallerId", tallerId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new GarantiaEncargadoDto
                {
                    GarantiaId = reader.GetGuid(0),
                    NumeroOt = reader.GetString(1),
                    Estado = reader.GetString(2),
                    Placa = reader.GetString(3),
                    NumeroVin = reader.GetString(4),
                    Cliente = reader.GetString(5),
                    FechaFinalizacion = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                    NumeroTramiteSimscloud = reader.IsDBNull(7) ? null : reader.GetString(7),
                    FechaEnvioSimscloud = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                    RespuestaFabrica = reader.IsDBNull(9) ? null : reader.GetString(9),
                    MotivoRechazo = reader.IsDBNull(10) ? null : reader.GetString(10)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener garantías para encargado, taller {TallerId}", tallerId);
            return StatusCode(500, new { message = $"Error al obtener garantías: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // DETALLE — Una garantía completa por ID
    // ══════════════════════════════════════════════════════════

    [HttpGet("{garantiaId}")]
    public async Task<IActionResult> GetGarantiaById(Guid garantiaId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    g.id, g.estado, g.es_urgente, g.prioridad,
                    g.fecha_inicio, g.fecha_envio_jefe, g.fecha_finalizacion,
                    g.fecha_envio_simscloud, g.fecha_respuesta_fabrica,
                    g.observaciones_tecnico,
                    ot.numero_ot, ot.tipo_ot, ot.fecha_apertura, ot.descripcion,
                    v.placa, v.numero_vin, v.modelo, v.anio, v.kilometraje,
                    c.razon_social, c.numero_documento, c.telefono, c.email,
                    t.nombre as taller,
                    tec.nombre || ' ' || tec.apellido as tecnico,
                    jefe.nombre || ' ' || jefe.apellido as jefe_taller,
                    enc.nombre  || ' ' || enc.apellido  as encargado
                FROM garantias g
                JOIN ordenes_trabajo ot ON ot.id  = g.ot_id
                JOIN vehiculos       v  ON v.id   = ot.vehiculo_id
                JOIN clientes        c  ON c.id   = v.cliente_id
                JOIN talleres        t  ON t.id   = g.taller_id
                JOIN usuarios        tec  ON tec.id  = g.tecnico_id
                LEFT JOIN usuarios   jefe ON jefe.id = g.jefe_taller_id
                LEFT JOIN usuarios   enc  ON enc.id  = g.encargado_id
                WHERE g.id = @garantiaId";

            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound(new { message = "Garantía no encontrada." });

            var detalle = new GarantiaDetalleDto
            {
                GarantiaId = reader.GetGuid(0),
                Estado = reader.GetString(1),
                EsUrgente = reader.GetBoolean(2),
                Prioridad = reader.GetInt16(3),
                FechaInicio = reader.GetDateTime(4),
                FechaEnvioJefe = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                FechaFinalizacion = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                FechaEnvioSimscloud = reader.IsDBNull(7) ? (DateTime?)null : reader.GetDateTime(7),
                FechaRespuestaFabrica = reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8),
                ObservacionesTecnico = reader.IsDBNull(9) ? null : reader.GetString(9),
                NumeroOt = reader.GetString(10),
                TipoOt = reader.GetString(11),
                FechaApertura = reader.GetDateTime(12),
                DescripcionOt = reader.IsDBNull(13) ? null : reader.GetString(13),
                Placa = reader.GetString(14),
                NumeroVin = reader.GetString(15),
                Modelo = reader.IsDBNull(16) ? null : reader.GetString(16),
                Anio = reader.IsDBNull(17) ? (short?)null : reader.GetInt16(17),
                Kilometraje = reader.IsDBNull(18) ? (int?)null : reader.GetInt32(18),
                Cliente = reader.GetString(19),
                NumeroDocumentoCliente = reader.GetString(20),
                TelefonoCliente = reader.IsDBNull(21) ? null : reader.GetString(21),
                EmailCliente = reader.IsDBNull(22) ? null : reader.GetString(22),
                Taller = reader.GetString(23),
                Tecnico = reader.GetString(24),
                JefeTaller = reader.IsDBNull(25) ? null : reader.GetString(25),
                Encargado = reader.IsDBNull(26) ? null : reader.GetString(26)
            };

            return Ok(detalle);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener detalle de garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error al obtener detalle: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // TÉCNICO — Actualizar observaciones
    // ══════════════════════════════════════════════════════════

    [HttpPut("{garantiaId}/observaciones")]
    public async Task<IActionResult> ActualizarObservaciones(Guid garantiaId, [FromBody] ObservacionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Observaciones))
            return BadRequest(new { message = "Las observaciones no pueden estar vacías." });

        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                UPDATE garantias
                SET observaciones_tecnico = @obs,
                    actualizado_en        = NOW()
                WHERE id         = @garantiaId
                  AND tecnico_id = @tecnicoId";

            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@obs", request.Observaciones);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);
            cmd.Parameters.AddWithValue("@tecnicoId", request.UsuarioId);

            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
                return NotFound(new { message = "Garantía no encontrada o no pertenece al técnico." });

            return Ok(new { message = "Observaciones actualizadas correctamente." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar observaciones de garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // JEFE DE TALLER — Finalizar garantía
    // ══════════════════════════════════════════════════════════

    /// <summary>
    /// El jefe finaliza la garantía. Cambia estado a 'finalizada_taller',
    /// la OT desaparece del listado activo y se notifica al técnico.
    /// </summary>
    [HttpPost("{garantiaId}/finalizar")]
    public async Task<IActionResult> FinalizarGarantia(Guid garantiaId, [FromBody] AccionUsuarioRequest request)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "SELECT finalizar_garantia_taller(@garantiaId, @jefeId)";
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);
            cmd.Parameters.AddWithValue("@jefeId", request.UsuarioId);

            await cmd.ExecuteNonQueryAsync();

            _logger.LogInformation("✅ Garantía {GarantiaId} finalizada por jefe {JefeId}", garantiaId, request.UsuarioId);
            return Ok(new { message = "Garantía finalizada correctamente. El técnico ha sido notificado." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al finalizar garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error al finalizar garantía: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // HISTORIAL DE ESTADOS
    // ══════════════════════════════════════════════════════════

    [HttpGet("{garantiaId}/historial")]
    public async Task<IActionResult> GetHistorialEstados(Guid garantiaId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    h.id,
                    h.estado_anterior,
                    h.estado_nuevo,
                    h.es_urgente,
                    h.comentario,
                    h.creado_en,
                    u.nombre || ' ' || u.apellido as usuario,
                    u.rol
                FROM historial_estados h
                JOIN usuarios u ON u.id = h.usuario_id
                WHERE h.garantia_id = @garantiaId
                ORDER BY h.creado_en ASC";

            var lista = new List<HistorialEstadoDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new HistorialEstadoDto
                {
                    Id = reader.GetGuid(0),
                    EstadoAnterior = reader.IsDBNull(1) ? null : reader.GetString(1),
                    EstadoNuevo = reader.GetString(2),
                    EsUrgente = reader.GetBoolean(3),
                    Comentario = reader.IsDBNull(4) ? null : reader.GetString(4),
                    CreadoEn = reader.GetDateTime(5),
                    Usuario = reader.GetString(6),
                    Rol = reader.GetString(7)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener historial de {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }
}

// ══════════════════════════════════════════════════════════
// ARCHIVOS MULTIMEDIA CONTROLLER
// ══════════════════════════════════════════════════════════

[Route("api/[controller]")]
[ApiController]
public class ArchivosGarantiasController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=garantias";
    private readonly ILogger<ArchivosGarantiasController> _logger;
    private readonly string _rutaBase = "uploads/garantias";

    public ArchivosGarantiasController(ILogger<ArchivosGarantiasController> logger)
    {
        _logger = logger;
    }

    // ══════════════════════════════════════════════════════════
    // SUBIR ARCHIVOS (máx. 100 por garantía — validado en BD)
    // ══════════════════════════════════════════════════════════

    [HttpPost("{garantiaId}/upload")]
    [RequestSizeLimit(500_000_000)]
    public async Task<IActionResult> SubirArchivos(Guid garantiaId, [FromQuery] Guid subidoPor, IFormFileCollection archivos)
    {
        if (archivos == null || archivos.Count == 0)
            return BadRequest(new { message = "No se recibieron archivos." });

        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".mp4", ".avi", ".mov", ".pdf", ".docx" };

        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            int subidos = 0;
            var errores = new List<string>();

            foreach (var archivo in archivos)
            {
                var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
                if (!Array.Exists(extensionesPermitidas, e => e == ext))
                {
                    errores.Add($"'{archivo.FileName}' — extensión no permitida.");
                    continue;
                }

                // Determinar tipo
                var tipo = ext switch
                {
                    ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" => "imagen",
                    ".mp4" or ".avi" or ".mov" => "video",
                    _ => "documento"
                };

                // Guardar físicamente
                var nombreAlmacenado = $"{Guid.NewGuid()}{ext}";
                var rutaDirectorio = Path.Combine(_rutaBase, garantiaId.ToString());
                Directory.CreateDirectory(rutaDirectorio);
                var rutaCompleta = Path.Combine(rutaDirectorio, nombreAlmacenado);

                await using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                    await archivo.CopyToAsync(stream);

                // Registrar en BD (trigger verifica límite de 100)
                var sql = @"
                    INSERT INTO archivos_multimedia
                        (garantia_id, subido_por, nombre_original, nombre_almacenado,
                         ruta_almacenamiento, tipo_archivo, extension, tamano_bytes, mime_type)
                    VALUES
                        (@garantiaId, @subidoPor, @nombreOriginal, @nombreAlmacenado,
                         @ruta, @tipo::tipo_archivo, @ext, @tamano, @mime)";

                using var cmd = new NpgsqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@garantiaId", garantiaId);
                cmd.Parameters.AddWithValue("@subidoPor", subidoPor);
                cmd.Parameters.AddWithValue("@nombreOriginal", archivo.FileName);
                cmd.Parameters.AddWithValue("@nombreAlmacenado", nombreAlmacenado);
                cmd.Parameters.AddWithValue("@ruta", rutaCompleta);
                cmd.Parameters.AddWithValue("@tipo", tipo);
                cmd.Parameters.AddWithValue("@ext", ext.TrimStart('.'));
                cmd.Parameters.AddWithValue("@tamano", archivo.Length);
                cmd.Parameters.AddWithValue("@mime", archivo.ContentType ?? "application/octet-stream");

                try
                {
                    await cmd.ExecuteNonQueryAsync();
                    subidos++;
                }
                catch (PostgresException pgEx) when (pgEx.Message.Contains("límite de 100"))
                {
                    System.IO.File.Delete(rutaCompleta);
                    return BadRequest(new { message = "Se alcanzó el límite de 100 archivos por garantía." });
                }
            }

            _logger.LogInformation("📂 {Subidos} archivo(s) subidos a garantía {GarantiaId}", subidos, garantiaId);
            return Ok(new { message = $"{subidos} archivo(s) subido(s) correctamente.", errores });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al subir archivos de garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error al subir archivos: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // LISTAR ARCHIVOS DE UNA GARANTÍA
    // ══════════════════════════════════════════════════════════

    [HttpGet("{garantiaId}")]
    public async Task<IActionResult> GetArchivos(Guid garantiaId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    am.id, am.nombre_original, am.nombre_almacenado,
                    am.tipo_archivo, am.extension, am.tamano_bytes,
                    am.mime_type, am.descripcion, am.creado_en,
                    u.nombre || ' ' || u.apellido as subido_por
                FROM archivos_multimedia am
                JOIN usuarios u ON u.id = am.subido_por
                WHERE am.garantia_id = @garantiaId
                ORDER BY am.creado_en DESC";

            var lista = new List<ArchivoDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new ArchivoDto
                {
                    Id = reader.GetGuid(0),
                    NombreOriginal = reader.GetString(1),
                    NombreAlmacenado = reader.GetString(2),
                    TipoArchivo = reader.GetString(3),
                    Extension = reader.GetString(4),
                    TamanoBytes = reader.GetInt64(5),
                    MimeType = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Descripcion = reader.IsDBNull(7) ? null : reader.GetString(7),
                    CreadoEn = reader.GetDateTime(8),
                    SubidoPor = reader.GetString(9)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al listar archivos de garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // DESCARGAR CARPETA COMPLETA (ZIP nombrado con N° OT)
    // ══════════════════════════════════════════════════════════

    [HttpGet("{garantiaId}/descargar-zip")]
    public async Task<IActionResult> DescargarZip(Guid garantiaId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // Obtener número OT para nombrar el ZIP
            var sqlOt = @"
                SELECT ot.numero_ot
                FROM garantias g
                JOIN ordenes_trabajo ot ON ot.id = g.ot_id
                WHERE g.id = @garantiaId";

            using var cmdOt = new NpgsqlCommand(sqlOt, connection);
            cmdOt.Parameters.AddWithValue("@garantiaId", garantiaId);
            var numeroOt = (string?)await cmdOt.ExecuteScalarAsync();

            if (string.IsNullOrEmpty(numeroOt))
                return NotFound(new { message = "Garantía no encontrada." });

            // Obtener rutas de archivos
            var sqlArchivos = "SELECT ruta_almacenamiento, nombre_original FROM archivos_multimedia WHERE garantia_id = @garantiaId";
            using var cmdA = new NpgsqlCommand(sqlArchivos, connection);
            cmdA.Parameters.AddWithValue("@garantiaId", garantiaId);

            var archivos = new List<(string ruta, string nombre)>();
            using var reader = await cmdA.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                archivos.Add((reader.GetString(0), reader.GetString(1)));

            if (archivos.Count == 0)
                return NotFound(new { message = "No hay archivos para descargar." });

            // Construir ZIP en memoria
            using var ms = new System.IO.MemoryStream();
            using (var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                foreach (var (ruta, nombre) in archivos)
                {
                    if (!System.IO.File.Exists(ruta)) continue;
                    var entry = archive.CreateEntry(nombre, System.IO.Compression.CompressionLevel.Fastest);
                    using var entryStream = entry.Open();
                    using var fileStream = System.IO.File.OpenRead(ruta);
                    await fileStream.CopyToAsync(entryStream);
                }
            }

            ms.Seek(0, System.IO.SeekOrigin.Begin);
            return File(ms.ToArray(), "application/zip", $"{numeroOt}.zip");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar ZIP para garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error al generar ZIP: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // ELIMINAR ARCHIVO
    // ══════════════════════════════════════════════════════════

    [HttpDelete("archivo/{archivoId}")]
    public async Task<IActionResult> EliminarArchivo(Guid archivoId, [FromQuery] Guid usuarioId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sqlSelect = "SELECT ruta_almacenamiento FROM archivos_multimedia WHERE id = @archivoId AND subido_por = @usuarioId";
            using var cmdS = new NpgsqlCommand(sqlSelect, connection);
            cmdS.Parameters.AddWithValue("@archivoId", archivoId);
            cmdS.Parameters.AddWithValue("@usuarioId", usuarioId);

            var ruta = (string?)await cmdS.ExecuteScalarAsync();
            if (string.IsNullOrEmpty(ruta))
                return NotFound(new { message = "Archivo no encontrado o no autorizado." });

            var sqlDelete = "DELETE FROM archivos_multimedia WHERE id = @archivoId";
            using var cmdD = new NpgsqlCommand(sqlDelete, connection);
            cmdD.Parameters.AddWithValue("@archivoId", archivoId);
            await cmdD.ExecuteNonQueryAsync();

            if (System.IO.File.Exists(ruta))
                System.IO.File.Delete(ruta);

            return Ok(new { message = "Archivo eliminado correctamente." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar archivo {ArchivoId}", archivoId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }
}

// ══════════════════════════════════════════════════════════
// DIAGNÓSTICOS CONTROLLER
// ══════════════════════════════════════════════════════════

[Route("api/[controller]")]
[ApiController]
public class DiagnosticosController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=garantias";
    private readonly ILogger<DiagnosticosController> _logger;

    public DiagnosticosController(ILogger<DiagnosticosController> logger)
    {
        _logger = logger;
    }

    [HttpGet("{garantiaId}")]
    public async Task<IActionResult> GetDiagnostico(Guid garantiaId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    d.id, d.analisis_danio, d.metodo_reparacion,
                    d.estado_aceite, d.solucion_aplicada,
                    d.requiere_repuestos, d.repuestos_detalle,
                    d.creado_en, d.actualizado_en,
                    u.nombre || ' ' || u.apellido as jefe_taller
                FROM diagnosticos d
                JOIN usuarios u ON u.id = d.jefe_taller_id
                WHERE d.garantia_id = @garantiaId";

            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound(new { message = "Diagnóstico no registrado aún." });

            return Ok(new DiagnosticoDto
            {
                Id = reader.GetGuid(0),
                AnalisisDanio = reader.GetString(1),
                MetodoReparacion = reader.GetString(2),
                EstadoAceite = reader.IsDBNull(3) ? null : reader.GetString(3),
                SolucionAplicada = reader.GetString(4),
                RequiereRepuestos = reader.GetBoolean(5),
                RepuestosDetalle = reader.IsDBNull(6) ? null : reader.GetString(6),
                CreadoEn = reader.GetDateTime(7),
                ActualizadoEn = reader.GetDateTime(8),
                JefeTaller = reader.GetString(9)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener diagnóstico de garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

    /// <summary>
    /// Crea o actualiza el diagnóstico del jefe de taller (UPSERT).
    /// </summary>
    [HttpPost("{garantiaId}")]
    public async Task<IActionResult> GuardarDiagnostico(Guid garantiaId, [FromBody] DiagnosticoRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                INSERT INTO diagnosticos
                    (garantia_id, jefe_taller_id, analisis_danio, metodo_reparacion,
                     estado_aceite, solucion_aplicada, requiere_repuestos, repuestos_detalle)
                VALUES
                    (@garantiaId, @jefeId, @analisis, @metodo,
                     @aceite, @solucion, @repuestos, @repuestosDetalle)
                ON CONFLICT (garantia_id) DO UPDATE SET
                    analisis_danio     = EXCLUDED.analisis_danio,
                    metodo_reparacion  = EXCLUDED.metodo_reparacion,
                    estado_aceite      = EXCLUDED.estado_aceite,
                    solucion_aplicada  = EXCLUDED.solucion_aplicada,
                    requiere_repuestos = EXCLUDED.requiere_repuestos,
                    repuestos_detalle  = EXCLUDED.repuestos_detalle,
                    actualizado_en     = NOW()";

            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);
            cmd.Parameters.AddWithValue("@jefeId", request.JefeTallerId);
            cmd.Parameters.AddWithValue("@analisis", request.AnalisisDanio);
            cmd.Parameters.AddWithValue("@metodo", request.MetodoReparacion);
            cmd.Parameters.AddWithValue("@aceite", string.IsNullOrEmpty(request.EstadoAceite) ? DBNull.Value : (object)request.EstadoAceite);
            cmd.Parameters.AddWithValue("@solucion", request.SolucionAplicada);
            cmd.Parameters.AddWithValue("@repuestos", request.RequiereRepuestos);
            cmd.Parameters.AddWithValue("@repuestosDetalle", string.IsNullOrEmpty(request.RepuestosDetalle) ? DBNull.Value : (object)request.RepuestosDetalle);

            await cmd.ExecuteNonQueryAsync();

            // Actualizar estado de la garantía a 'en_revision'
            var sqlEstado = @"
                UPDATE garantias
                SET estado          = 'en_revision',
                    jefe_taller_id  = @jefeId,
                    fecha_envio_jefe = COALESCE(fecha_envio_jefe, NOW()),
                    actualizado_en  = NOW()
                WHERE id = @garantiaId AND estado = 'pendiente_tecnico'";

            using var cmdEstado = new NpgsqlCommand(sqlEstado, connection);
            cmdEstado.Parameters.AddWithValue("@jefeId", request.JefeTallerId);
            cmdEstado.Parameters.AddWithValue("@garantiaId", garantiaId);
            await cmdEstado.ExecuteNonQueryAsync();

            _logger.LogInformation("📋 Diagnóstico guardado para garantía {GarantiaId}", garantiaId);
            return Ok(new { message = "Diagnóstico guardado correctamente." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar diagnóstico de garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }
}

// ══════════════════════════════════════════════════════════
// TRÁMITES SIMSCLOUD + RESPUESTAS FÁBRICA CONTROLLER
// ══════════════════════════════════════════════════════════

[Route("api/[controller]")]
[ApiController]
public class TramitesSimscloudController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=garantias";
    private readonly ILogger<TramitesSimscloudController> _logger;

    public TramitesSimscloudController(ILogger<TramitesSimscloudController> logger)
    {
        _logger = logger;
    }

    // ══════════════════════════════════════════════════════════
    // REGISTRAR ENVÍO A SIMSCLOUD
    // ══════════════════════════════════════════════════════════

    [HttpPost("{garantiaId}/enviar")]
    public async Task<IActionResult> RegistrarEnvioSimscloud(Guid garantiaId, [FromBody] EnvioSimscloudRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = await connection.BeginTransactionAsync();

            // Insertar trámite
            var sqlTramite = @"
                INSERT INTO tramites_simscloud
                    (garantia_id, encargado_id, numero_tramite_simscloud, estado_envio, observaciones)
                VALUES
                    (@garantiaId, @encargadoId, @numeroTramite, 'enviado', @obs)";

            using var cmdT = new NpgsqlCommand(sqlTramite, connection, transaction);
            cmdT.Parameters.AddWithValue("@garantiaId", garantiaId);
            cmdT.Parameters.AddWithValue("@encargadoId", request.EncargadoId);
            cmdT.Parameters.AddWithValue("@numeroTramite", string.IsNullOrEmpty(request.NumeroTramiteSimscloud) ? DBNull.Value : (object)request.NumeroTramiteSimscloud);
            cmdT.Parameters.AddWithValue("@obs", string.IsNullOrEmpty(request.Observaciones) ? DBNull.Value : (object)request.Observaciones);
            await cmdT.ExecuteNonQueryAsync();

            // Actualizar estado garantía
            var sqlGarantia = @"
                UPDATE garantias
                SET estado                    = 'enviada_simscloud',
                    encargado_id              = @encargadoId,
                    fecha_envio_simscloud     = NOW(),
                    actualizado_en            = NOW()
                WHERE id = @garantiaId";

            using var cmdG = new NpgsqlCommand(sqlGarantia, connection, transaction);
            cmdG.Parameters.AddWithValue("@encargadoId", request.EncargadoId);
            cmdG.Parameters.AddWithValue("@garantiaId", garantiaId);
            await cmdG.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            _logger.LogInformation("🚀 Garantía {GarantiaId} enviada a Simscloud", garantiaId);
            return Ok(new { message = "Trámite registrado y garantía marcada como enviada a Simscloud." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar envío a Simscloud para garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // REGISTRAR RESPUESTA DE FÁBRICA
    // ══════════════════════════════════════════════════════════

    /// <summary>
    /// El encargado registra si la fábrica aprobó o rechazó la garantía.
    /// Si es rechazada, se activa la función marcar_garantia_urgente() que
    /// la envía al jefe con color llamativo en primer lugar del listado.
    /// </summary>
    [HttpPost("{garantiaId}/respuesta-fabrica")]
    public async Task<IActionResult> RegistrarRespuestaFabrica(Guid garantiaId, [FromBody] RespuestaFabricaRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.Resultado == "rechazada" && string.IsNullOrWhiteSpace(request.MotivoRechazo))
            return BadRequest(new { message = "El motivo de rechazo es obligatorio cuando la fábrica rechaza." });

        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = await connection.BeginTransactionAsync();

            // Insertar respuesta
            var sqlResp = @"
                INSERT INTO respuestas_fabrica
                    (garantia_id, encargado_id, resultado, motivo_rechazo,
                     comentario_fabrica, codigo_respuesta, monto_cubierto, fecha_respuesta)
                VALUES
                    (@garantiaId, @encargadoId, @resultado::tipo_respuesta_fabrica,
                     @motivo, @comentario, @codigo, @monto, NOW())";

            using var cmdR = new NpgsqlCommand(sqlResp, connection, transaction);
            cmdR.Parameters.AddWithValue("@garantiaId", garantiaId);
            cmdR.Parameters.AddWithValue("@encargadoId", request.EncargadoId);
            cmdR.Parameters.AddWithValue("@resultado", request.Resultado);
            cmdR.Parameters.AddWithValue("@motivo", string.IsNullOrEmpty(request.MotivoRechazo) ? DBNull.Value : (object)request.MotivoRechazo);
            cmdR.Parameters.AddWithValue("@comentario", string.IsNullOrEmpty(request.ComentarioFabrica) ? DBNull.Value : (object)request.ComentarioFabrica);
            cmdR.Parameters.AddWithValue("@codigo", string.IsNullOrEmpty(request.CodigoRespuesta) ? DBNull.Value : (object)request.CodigoRespuesta);
            cmdR.Parameters.AddWithValue("@monto", request.MontoCubierto.HasValue ? (object)request.MontoCubierto.Value : DBNull.Value);
            await cmdR.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            // Acción según resultado
            if (request.Resultado == "aprobada")
            {
                var sqlAprobada = @"
                    UPDATE garantias
                    SET estado                     = 'aprobada',
                        fecha_respuesta_fabrica    = NOW(),
                        actualizado_en             = NOW()
                    WHERE id = @garantiaId";

                using var cmdA = new NpgsqlCommand(sqlAprobada, connection);
                cmdA.Parameters.AddWithValue("@garantiaId", garantiaId);
                await cmdA.ExecuteNonQueryAsync();

                _logger.LogInformation("✅ Garantía {GarantiaId} APROBADA por fábrica", garantiaId);
                return Ok(new { message = "Garantía aprobada por fábrica y registrada exitosamente." });
            }
            else
            {
                // Rechazada → activar función urgente (notifica al jefe automáticamente)
                var sqlUrgente = "SELECT marcar_garantia_urgente(@garantiaId, @encargadoId, @motivo)";
                using var cmdU = new NpgsqlCommand(sqlUrgente, connection);
                cmdU.Parameters.AddWithValue("@garantiaId", garantiaId);
                cmdU.Parameters.AddWithValue("@encargadoId", request.EncargadoId);
                cmdU.Parameters.AddWithValue("@motivo", request.MotivoRechazo ?? "Sin motivo especificado");
                await cmdU.ExecuteNonQueryAsync();

                _logger.LogWarning("⚠️ Garantía {GarantiaId} RECHAZADA por fábrica. Marcada como urgente.", garantiaId);
                return Ok(new { message = "Garantía rechazada registrada. El jefe de taller ha sido notificado como URGENTE." });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar respuesta de fábrica para garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

    // ══════════════════════════════════════════════════════════
    // HISTORIAL DE TRÁMITES DE UNA GARANTÍA
    // ══════════════════════════════════════════════════════════

    [HttpGet("{garantiaId}/historial")]
    public async Task<IActionResult> GetHistorialTramites(Guid garantiaId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    ts.id, ts.numero_tramite_simscloud, ts.fecha_envio,
                    ts.estado_envio, ts.observaciones,
                    rf.resultado, rf.motivo_rechazo, rf.comentario_fabrica,
                    rf.codigo_respuesta, rf.monto_cubierto, rf.fecha_respuesta,
                    u.nombre || ' ' || u.apellido as encargado
                FROM tramites_simscloud ts
                LEFT JOIN respuestas_fabrica rf ON rf.tramite_simscloud_id = ts.id
                JOIN usuarios u ON u.id = ts.encargado_id
                WHERE ts.garantia_id = @garantiaId
                ORDER BY ts.fecha_envio DESC";

            var lista = new List<TramiteDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@garantiaId", garantiaId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new TramiteDto
                {
                    Id = reader.GetGuid(0),
                    NumeroTramiteSimscloud = reader.IsDBNull(1) ? null : reader.GetString(1),
                    FechaEnvio = reader.GetDateTime(2),
                    EstadoEnvio = reader.GetString(3),
                    Observaciones = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ResultadoFabrica = reader.IsDBNull(5) ? null : reader.GetString(5),
                    MotivoRechazo = reader.IsDBNull(6) ? null : reader.GetString(6),
                    ComentarioFabrica = reader.IsDBNull(7) ? null : reader.GetString(7),
                    CodigoRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                    MontoCubierto = reader.IsDBNull(9) ? (decimal?)null : reader.GetDecimal(9),
                    FechaRespuestaFabrica = reader.IsDBNull(10) ? (DateTime?)null : reader.GetDateTime(10),
                    Encargado = reader.GetString(11)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener historial de trámites para garantía {GarantiaId}", garantiaId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }
}

// ══════════════════════════════════════════════════════════
// NOTIFICACIONES CONTROLLER
// ══════════════════════════════════════════════════════════

[Route("api/[controller]")]
[ApiController]
public class NotificacionesController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=garantias";
    private readonly ILogger<NotificacionesController> _logger;

    public NotificacionesController(ILogger<NotificacionesController> logger)
    {
        _logger = logger;
    }

    [HttpGet("{usuarioId}")]
    public async Task<IActionResult> GetNotificaciones(Guid usuarioId, [FromQuery] bool soloNoLeidas = false)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                SELECT
                    n.id, n.titulo, n.mensaje, n.estado,
                    n.es_urgente, n.creado_en, n.leida_en,
                    n.garantia_id,
                    ot.numero_ot,
                    em.nombre || ' ' || em.apellido as emisor
                FROM notificaciones n
                LEFT JOIN garantias g  ON g.id  = n.garantia_id
                LEFT JOIN ordenes_trabajo ot ON ot.id = g.ot_id
                LEFT JOIN usuarios em  ON em.id = n.emisor_id
                WHERE n.destinatario_id = @usuarioId
                  AND (@soloNoLeidas = FALSE OR n.estado = 'no_leida')
                ORDER BY n.es_urgente DESC, n.creado_en DESC";

            var lista = new List<NotificacionDto>();
            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
            cmd.Parameters.AddWithValue("@soloNoLeidas", soloNoLeidas);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new NotificacionDto
                {
                    Id = reader.GetGuid(0),
                    Titulo = reader.GetString(1),
                    Mensaje = reader.GetString(2),
                    Estado = reader.GetString(3),
                    EsUrgente = reader.GetBoolean(4),
                    CreadoEn = reader.GetDateTime(5),
                    LeidaEn = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                    GarantiaId = reader.IsDBNull(7) ? (Guid?)null : reader.GetGuid(7),
                    NumeroOt = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Emisor = reader.IsDBNull(9) ? null : reader.GetString(9)
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener notificaciones de usuario {UsuarioId}", usuarioId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

    [HttpPut("{notificacionId}/leer")]
    public async Task<IActionResult> MarcarLeida(Guid notificacionId, [FromQuery] Guid usuarioId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = @"
                UPDATE notificaciones
                SET estado   = 'leida',
                    leida_en = NOW()
                WHERE id              = @notificacionId
                  AND destinatario_id = @usuarioId";

            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@notificacionId", notificacionId);
            cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
                return NotFound(new { message = "Notificación no encontrada." });

            return Ok(new { message = "Notificación marcada como leída." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al marcar notificación {NotificacionId}", notificacionId);
            return StatusCode(500, new { message = $"Error: {ex.Message}" });
        }
    }

  

}

// ══════════════════════════════════════════════════════════
// MODELOS — DTOs de respuesta
// ══════════════════════════════════════════════════════════

public class OtTecnicoDto
{
    public string NumeroOt { get; set; }
    public Guid OtId { get; set; }
    public Guid GarantiaId { get; set; }
    public string Estado { get; set; }
    public bool EsUrgente { get; set; }
    public string Placa { get; set; }
    public string NumeroVin { get; set; }
    public string Cliente { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime ActualizadoEn { get; set; }
    public long TotalArchivos { get; set; }
}

public class GarantiaJefeDto
{
    public Guid GarantiaId { get; set; }
    public string NumeroOt { get; set; }
    public string Estado { get; set; }
    public bool EsUrgente { get; set; }
    public short Prioridad { get; set; }
    public string Placa { get; set; }
    public string NumeroVin { get; set; }
    public string Cliente { get; set; }
    public string Tecnico { get; set; }
    public DateTime FechaInicio { get; set; }
    public string? MotivoRechazo { get; set; }
    public string? UltimaRespuestaFabrica { get; set; }
    public long TotalArchivos { get; set; }
    public bool TieneDiagnostico { get; set; }
}

public class GarantiaEncargadoDto
{
    public Guid GarantiaId { get; set; }
    public string NumeroOt { get; set; }
    public string Estado { get; set; }
    public string Placa { get; set; }
    public string NumeroVin { get; set; }
    public string Cliente { get; set; }
    public DateTime? FechaFinalizacion { get; set; }
    public string? NumeroTramiteSimscloud { get; set; }
    public DateTime? FechaEnvioSimscloud { get; set; }
    public string? RespuestaFabrica { get; set; }
    public string? MotivoRechazo { get; set; }
}

public class GarantiaDetalleDto
{
    public Guid GarantiaId { get; set; }
    public string Estado { get; set; }
    public bool EsUrgente { get; set; }
    public short Prioridad { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaEnvioJefe { get; set; }
    public DateTime? FechaFinalizacion { get; set; }
    public DateTime? FechaEnvioSimscloud { get; set; }
    public DateTime? FechaRespuestaFabrica { get; set; }
    public string? ObservacionesTecnico { get; set; }
    public string NumeroOt { get; set; }
    public string TipoOt { get; set; }
    public DateTime FechaApertura { get; set; }
    public string? DescripcionOt { get; set; }
    public string Placa { get; set; }
    public string NumeroVin { get; set; }
    public string? Modelo { get; set; }
    public short? Anio { get; set; }
    public int? Kilometraje { get; set; }
    public string Cliente { get; set; }
    public string NumeroDocumentoCliente { get; set; }
    public string? TelefonoCliente { get; set; }
    public string? EmailCliente { get; set; }
    public string Taller { get; set; }
    public string Tecnico { get; set; }
    public string? JefeTaller { get; set; }
    public string? Encargado { get; set; }
}

public class ArchivoDto
{
    public Guid Id { get; set; }
    public string NombreOriginal { get; set; }
    public string NombreAlmacenado { get; set; }
    public string TipoArchivo { get; set; }
    public string Extension { get; set; }
    public long TamanoBytes { get; set; }
    public string? MimeType { get; set; }
    public string? Descripcion { get; set; }
    public DateTime CreadoEn { get; set; }
    public string SubidoPor { get; set; }
}

public class DiagnosticoDto
{
    public Guid Id { get; set; }
    public string AnalisisDanio { get; set; }
    public string MetodoReparacion { get; set; }
    public string? EstadoAceite { get; set; }
    public string SolucionAplicada { get; set; }
    public bool RequiereRepuestos { get; set; }
    public string? RepuestosDetalle { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime ActualizadoEn { get; set; }
    public string JefeTaller { get; set; }
}

public class HistorialEstadoDto
{
    public Guid Id { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; }
    public bool EsUrgente { get; set; }
    public string? Comentario { get; set; }
    public DateTime CreadoEn { get; set; }
    public string Usuario { get; set; }
    public string Rol { get; set; }
}

public class TramiteDto
{
    public Guid Id { get; set; }
    public string? NumeroTramiteSimscloud { get; set; }
    public DateTime FechaEnvio { get; set; }
    public string EstadoEnvio { get; set; }
    public string? Observaciones { get; set; }
    public string? ResultadoFabrica { get; set; }
    public string? MotivoRechazo { get; set; }
    public string? ComentarioFabrica { get; set; }
    public string? CodigoRespuesta { get; set; }
    public decimal? MontoCubierto { get; set; }
    public DateTime? FechaRespuestaFabrica { get; set; }
    public string Encargado { get; set; }
}

public class NotificacionDto
{
    public Guid Id { get; set; }
    public string Titulo { get; set; }
    public string Mensaje { get; set; }
    public string Estado { get; set; }
    public bool EsUrgente { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime? LeidaEn { get; set; }
    public Guid? GarantiaId { get; set; }
    public string? NumeroOt { get; set; }
    public string? Emisor { get; set; }
}

// ══════════════════════════════════════════════════════════
// MODELOS — Requests (entrada)
// ══════════════════════════════════════════════════════════

public class ObservacionRequest
{
    [Required] public Guid UsuarioId { get; set; }
    [Required] public string Observaciones { get; set; }
}

public class AccionUsuarioRequest
{
    [Required] public Guid UsuarioId { get; set; }
}

public class DiagnosticoRequest
{
    [Required] public Guid JefeTallerId { get; set; }
    [Required] public string AnalisisDanio { get; set; }
    [Required] public string MetodoReparacion { get; set; }
    public string? EstadoAceite { get; set; }
    [Required] public string SolucionAplicada { get; set; }
    public bool RequiereRepuestos { get; set; } = false;
    public string? RepuestosDetalle { get; set; }
}

public class EnvioSimscloudRequest
{
    [Required] public Guid EncargadoId { get; set; }
    public string? NumeroTramiteSimscloud { get; set; }
    public string? Observaciones { get; set; }
}

public class RespuestaFabricaRequest
{
    [Required] public Guid EncargadoId { get; set; }
    [Required] public string Resultado { get; set; }   // "aprobada" | "rechazada"
    public string? MotivoRechazo { get; set; }
    public string? ComentarioFabrica { get; set; }
    public string? CodigoRespuesta { get; set; }
    public decimal? MontoCubierto { get; set; }
}