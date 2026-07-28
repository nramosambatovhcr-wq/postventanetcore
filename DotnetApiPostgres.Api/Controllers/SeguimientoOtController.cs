using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Data;
using System.Text.Json;

namespace DotnetApiPostgres.Api.Controllers
{
    // ==========================================================================
    // DTOs / Modelos de Seguimiento de OT (incluidos aquí mismo, sin archivo aparte)
    // ==========================================================================

    /// <summary>Fila de la tabla de control grt_seguimiento_ot (lectura), con la última observación.</summary>
    public class SeguimientoOtDto
    {
        public int Id { get; set; }
        public string NumeroOrden { get; set; } = string.Empty;
        public string? OficinaId { get; set; }
        public string? OficinaNombre { get; set; }
        public string? ClienteNombre { get; set; }
        public string? Chasis { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaSolicitud { get; set; }
        public string? UsuarioCreacion { get; set; }
        public string UsuarioRegistro { get; set; } = string.Empty;
        public bool RecienAparece { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaActualizacion { get; set; }

        // ⭐️ Última observación registrada para esta OT (si existe)
        public string? UltimaObservacion { get; set; }
        public string? UltimaObservacionUsuario { get; set; }
        public DateTime? UltimaObservacionFecha { get; set; }

        public List<ImagenObservacionDto> UltimaObservacionImagenes { get; set; } = new();
    }

    /// <summary>Una OT tal como llega desde Angular para sincronizar (registrar si no existe).</summary>
    public class SincronizarOtRequest
    {
        public string NumeroOrden { get; set; } = string.Empty;
        public string? OficinaId { get; set; }
        public string? OficinaNombre { get; set; }
        public string? ClienteNombre { get; set; }
        public string? Chasis { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaSolicitud { get; set; }
        public string? UsuarioCreacion { get; set; }
    }

    /// <summary>Payload del lote completo que se sincroniza en cada carga de pendientes.</summary>
    public class SincronizarLoteRequest
    {
        /// <summary>Usuario logueado en la app (viene de tu servicio de autenticación).</summary>
        public string UsuarioRegistro { get; set; } = string.Empty;
        public List<SincronizarOtRequest> Ordenes { get; set; } = new();
    }

    /// <summary>Resultado de la sincronización: cuántas eran nuevas, cuántas ya existían, y cuáles "recién aparecen".</summary>
    public class SincronizarResultado
    {
        public int TotalRecibidas { get; set; }
        public int NuevasRegistradas { get; set; }
        public int YaExistian { get; set; }
        public List<string> NumerosRecienAparecen { get; set; } = new();
    }

    // ⭐️ [NUEVO] Imagen de evidencia adjunta a una observación
    public class ImagenObservacionDto
    {
        public int Id { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public DateTime? FechaSubida { get; set; }
    }

    /// <summary>Una observación/anotación sobre una OT.</summary>
    public class ObservacionDto
    {
        public int Id { get; set; }
        public string NumeroOrden { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public string Usuario { get; set; } = string.Empty;
        public DateTime FechaObservacion { get; set; }

        // ⭐️ [NUEVO] Imágenes de evidencia de esta observación (puede estar vacío)
        public List<ImagenObservacionDto> Imagenes { get; set; } = new();
    }

    /// <summary>Payload para registrar una nueva observación (endpoint JSON original, sin imágenes).</summary>
    public class NuevaObservacionRequest
    {
        public string Observacion { get; set; } = string.Empty;
        public string Usuario { get; set; } = string.Empty;
    }

    // ==========================================================================
    // Controller
    // ==========================================================================

    [ApiController]
    [Route("api/[controller]")]
    public class SeguimientoOtController : ControllerBase
    {
        private readonly string _connectionString;
        private readonly IConfiguration _configuration;

        public SeguimientoOtController(IConfiguration configuration)
        {
            _configuration = configuration;
            // ⚠️ Usa el MISMO nombre de connection string que ya tienes configurado
            // en appsettings.json para tus otros controllers de PostgreSQL
            // (ej. "PostgresConnection", "DefaultConnection", etc.)
            _connectionString = configuration.GetConnectionString("PostgresConnection")
                ?? throw new InvalidOperationException("Cadena de conexión 'PostgresConnection' no configurada.");
        }

        // ---------- Helpers de lectura segura (mismo patrón SafeString/SafeDecimal que usas en el resto del proyecto) ----------

        private static string? SafeString(NpgsqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static DateTime? SafeDateTime(NpgsqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (DateTime?)null : reader.GetDateTime(ordinal);
        }

        private static bool SafeBool(NpgsqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return !reader.IsDBNull(ordinal) && reader.GetBoolean(ordinal);
        }

        // ⭐️ [NUEVO] Carpeta física donde se guardan las evidencias de las observaciones.
        // Configúrala en appsettings.json:
        //   "RutaEvidenciasObservaciones": "C:\\Archivos\\grt_observaciones"
        // Si no está configurada, usa una carpeta junto al ejecutable.
        private string ObtenerRutaEvidencias()
        {
            var ruta = _configuration["RutaEvidenciasObservaciones"]
                       ?? Path.Combine(AppContext.BaseDirectory, "evidencias_observaciones");
            Directory.CreateDirectory(ruta); // idempotente: no falla si ya existe
            return ruta;
        }

        // ============================================================================
        // POST api/seguimientoot/sincronizar
        //
        // Recibe el lote de OTs pendientes que se acaban de cargar en pantalla.
        // Por cada una:
        //   - Si numero_orden NO existe en grt_seguimiento_ot -> la INSERTA.
        //       Si fecha_solicitud (del origen) no coincide con la fecha de HOY (el corte),
        //       se marca recien_aparece = true: es una OT vieja que recién detectamos.
        //   - Si numero_orden YA existe -> NO se vuelve a guardar (no se duplica),
        //       solo se actualiza fecha_actualizacion (para saber "última vez vista").
        // ============================================================================
        [HttpPost("sincronizar")]
        public async Task<ActionResult<SincronizarResultado>> Sincronizar([FromBody] SincronizarLoteRequest request)
        {
            if (request?.Ordenes == null || request.Ordenes.Count == 0)
            {
                return Ok(new SincronizarResultado());
            }

            if (string.IsNullOrWhiteSpace(request.UsuarioRegistro))
            {
                return BadRequest("UsuarioRegistro es requerido.");
            }

            var resultado = new SincronizarResultado { TotalRecibidas = request.Ordenes.Count };
            var hoy = DateTime.Today;

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            foreach (var orden in request.Ordenes)
            {
                if (string.IsNullOrWhiteSpace(orden.NumeroOrden)) continue;

                // "Recién aparece": solo tiene sentido evaluarlo si la OT es nueva en el control
                // (se calcula antes del INSERT; si ya existía, este valor se descarta).
                bool recienAparece = orden.FechaSolicitud.HasValue && orden.FechaSolicitud.Value.Date != hoy;

                // Truco de Postgres: "xmax = 0" es true cuando la fila la puso el INSERT
                // (fila nueva) y false cuando la tocó el UPDATE del ON CONFLICT (ya existía).
                const string sql = @"
                    INSERT INTO grt_seguimiento_ot
                        (numero_orden, oficina_id, oficina_nombre, cliente_nombre, chasis, estado,
                         fecha_solicitud, usuario_creacion, usuario_registro, recien_aparece,
                         fecha_registro, fecha_actualizacion)
                    VALUES
                        (@numeroOrden, @oficinaId, @oficinaNombre, @clienteNombre, @chasis, @estado,
                         @fechaSolicitud, @usuarioCreacion, @usuarioRegistro, @recienAparece,
                         now(), now())
                    ON CONFLICT (numero_orden) DO UPDATE
                        SET fecha_actualizacion = now()
                    RETURNING (xmax = 0) AS es_nueva;";

                await using var cmd = new NpgsqlCommand(sql, connection);
                cmd.CommandType = CommandType.Text;
                cmd.Parameters.Add(new NpgsqlParameter("numeroOrden", orden.NumeroOrden));
                cmd.Parameters.Add(new NpgsqlParameter("oficinaId", (object?)orden.OficinaId ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("oficinaNombre", (object?)orden.OficinaNombre ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("clienteNombre", (object?)orden.ClienteNombre ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("chasis", (object?)orden.Chasis ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("estado", (object?)orden.Estado ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("fechaSolicitud", (object?)orden.FechaSolicitud ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("usuarioCreacion", (object?)orden.UsuarioCreacion ?? DBNull.Value));
                cmd.Parameters.Add(new NpgsqlParameter("usuarioRegistro", request.UsuarioRegistro));
                cmd.Parameters.Add(new NpgsqlParameter("recienAparece", recienAparece));

                var esNueva = (bool)(await cmd.ExecuteScalarAsync() ?? false);

                if (esNueva)
                {
                    resultado.NuevasRegistradas++;
                    if (recienAparece)
                    {
                        resultado.NumerosRecienAparecen.Add(orden.NumeroOrden!);
                    }
                }
                else
                {
                    resultado.YaExistian++;
                }
            }

            return Ok(resultado);
        }

        // ============================================================================
        // GET api/seguimientoot?oficina=...&recienAparece=true
        // ============================================================================
        // ============================================================================
        // GET api/seguimientoot?oficina=...&recienAparece=true
        //
        // ⭐️ [MODIFICADO] El LATERAL ahora también agrega (como JSON) las imágenes de
        // evidencia de la última observación, para que Angular pueda pintar las
        // miniaturas directamente en la columna de la tabla sin llamadas extra.
        // ============================================================================
        [HttpGet]
        public async Task<ActionResult<List<SeguimientoOtDto>>> ObtenerTodos(
            [FromQuery] string? oficina = null,
            [FromQuery] bool? recienAparece = null)
        {
            var resultado = new List<SeguimientoOtDto>();

            // LEFT JOIN LATERAL trae, por cada OT, solo su observación más reciente
            // (si tiene alguna). Si no tiene ninguna, los campos quedan NULL.
            // El subquery de imagenes_json arma un array JSON con las evidencias de ESA
            // observación; '[]' si no tiene ninguna.
            const string sql = @"
        SELECT g.id, g.numero_orden, g.oficina_id, g.oficina_nombre, g.cliente_nombre, g.chasis, g.estado,
               g.fecha_solicitud, g.usuario_creacion, g.usuario_registro, g.recien_aparece,
               g.fecha_registro, g.fecha_actualizacion,
               obs.observacion       AS ultima_observacion,
               obs.usuario           AS ultima_observacion_usuario,
               obs.fecha_observacion AS ultima_observacion_fecha,
               obs.imagenes_json     AS ultima_observacion_imagenes
        FROM grt_seguimiento_ot g
        LEFT JOIN LATERAL (
            SELECT o.observacion, o.usuario, o.fecha_observacion,
                   COALESCE(
                       (SELECT json_agg(json_build_object(
                                   'id', i.id,
                                   'nombreArchivo', i.nombre_archivo,
                                   'fechaSubida', i.fecha_subida)
                               ORDER BY i.id)
                        FROM grt_seguimiento_obs_imagenes i
                        WHERE i.observacion_id = o.id),
                       '[]'::json
                   )::text AS imagenes_json
            FROM grt_seguimiento_observaciones o
            WHERE o.numero_orden = g.numero_orden
            ORDER BY o.fecha_observacion DESC, o.id DESC
            LIMIT 1
        ) obs ON true
        WHERE (@oficina::varchar IS NULL OR g.oficina_id = @oficina)
          AND (@recienAparece::boolean IS NULL OR g.recien_aparece = @recienAparece)
        ORDER BY g.fecha_registro DESC;";

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.Add(new NpgsqlParameter("oficina", (object?)oficina ?? DBNull.Value));
            cmd.Parameters.Add(new NpgsqlParameter("recienAparece", (object?)recienAparece ?? DBNull.Value));

            var opcionesJson = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var dto = new SeguimientoOtDto
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    NumeroOrden = reader.GetString(reader.GetOrdinal("numero_orden")),
                    OficinaId = SafeString(reader, "oficina_id"),
                    OficinaNombre = SafeString(reader, "oficina_nombre"),
                    ClienteNombre = SafeString(reader, "cliente_nombre"),
                    Chasis = SafeString(reader, "chasis"),
                    Estado = SafeString(reader, "estado"),
                    FechaSolicitud = SafeDateTime(reader, "fecha_solicitud"),
                    UsuarioCreacion = SafeString(reader, "usuario_creacion"),
                    UsuarioRegistro = reader.GetString(reader.GetOrdinal("usuario_registro")),
                    RecienAparece = SafeBool(reader, "recien_aparece"),
                    FechaRegistro = reader.GetDateTime(reader.GetOrdinal("fecha_registro")),
                    FechaActualizacion = reader.GetDateTime(reader.GetOrdinal("fecha_actualizacion")),
                    UltimaObservacion = SafeString(reader, "ultima_observacion"),
                    UltimaObservacionUsuario = SafeString(reader, "ultima_observacion_usuario"),
                    UltimaObservacionFecha = SafeDateTime(reader, "ultima_observacion_fecha")
                };

                // ⭐️ [NUEVO] Deserializar el array JSON de evidencias de la última observación
                var imagenesJson = SafeString(reader, "ultima_observacion_imagenes");
                if (!string.IsNullOrWhiteSpace(imagenesJson))
                {
                    try
                    {
                        dto.UltimaObservacionImagenes =
                            JsonSerializer.Deserialize<List<ImagenObservacionDto>>(imagenesJson, opcionesJson)
                            ?? new List<ImagenObservacionDto>();
                    }
                    catch
                    {
                        dto.UltimaObservacionImagenes = new List<ImagenObservacionDto>();
                    }
                }

                resultado.Add(dto);
            }

            return Ok(resultado);
        }

        // ============================================================================
        // POST api/seguimientoot/{numeroOrden}/observaciones
        //
        // ⭐️ Control de acceso: solo el usuario 'fmoya' puede registrar observaciones.
        // Esta validación va también en el backend (no solo ocultando el botón en Angular)
        // para que nadie pueda registrar observaciones llamando al endpoint directamente.
        //
        // [NOTA] Endpoint JSON original SIN imágenes. Se conserva por compatibilidad,
        // pero el front ahora usa "observaciones-con-imagenes" (que también funciona
        // sin adjuntos).
        // ============================================================================
        [HttpPost("{numeroOrden}/observaciones")]
        public async Task<ActionResult<ObservacionDto>> AgregarObservacion(
            string numeroOrden, [FromBody] NuevaObservacionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Observacion))
                return BadRequest("La observación no puede estar vacía.");

            if (string.IsNullOrWhiteSpace(request.Usuario))
                return BadRequest("El usuario es requerido.");

            if (!string.Equals(request.Usuario, "fmoya", StringComparison.OrdinalIgnoreCase))
                return StatusCode(403, "Solo el usuario fmoya puede registrar observaciones.");

            const string sql = @"
                INSERT INTO grt_seguimiento_observaciones (numero_orden, observacion, usuario, fecha_observacion)
                VALUES (@numeroOrden, @observacion, @usuario, now())
                RETURNING id, numero_orden, observacion, usuario, fecha_observacion;";

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.Add(new NpgsqlParameter("numeroOrden", numeroOrden));
            cmd.Parameters.Add(new NpgsqlParameter("observacion", request.Observacion));
            cmd.Parameters.Add(new NpgsqlParameter("usuario", request.Usuario));

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Ok(new ObservacionDto
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    NumeroOrden = reader.GetString(reader.GetOrdinal("numero_orden")),
                    Observacion = reader.GetString(reader.GetOrdinal("observacion")),
                    Usuario = reader.GetString(reader.GetOrdinal("usuario")),
                    FechaObservacion = reader.GetDateTime(reader.GetOrdinal("fecha_observacion"))
                });
            }

            return StatusCode(500, "No se pudo registrar la observación.");
        }

        // ============================================================================
        // ⭐️ [NUEVO] POST api/seguimientoot/{numeroOrden}/observaciones-con-imagenes
        //
        // Registra una observación junto con sus imágenes de evidencia en una sola
        // petición multipart/form-data (campos: observacion, usuario, imagenes[]).
        // Si no se adjuntan imágenes funciona igual que el endpoint JSON original.
        //
        // Todo se guarda dentro de una transacción: si falla el registro de alguna
        // imagen, se hace rollback de la observación y se borran los archivos que
        // alcanzaron a escribirse en disco (no quedan huérfanos).
        //
        // ⭐️ Mismo control de acceso: solo 'fmoya' puede registrar.
        // ============================================================================
        [HttpPost("{numeroOrden}/observaciones-con-imagenes")]
        [RequestSizeLimit(30_000_000)] // ~30 MB total por request (5 imágenes x 5 MB + texto)
        public async Task<ActionResult<ObservacionDto>> AgregarObservacionConImagenes(
     string numeroOrden,
     [FromForm] string observacion,
     [FromForm] string usuario,
     [FromForm] List<IFormFile>? imagenes)
        {
            if (string.IsNullOrWhiteSpace(observacion))
                return BadRequest("La observación no puede estar vacía.");

            if (string.IsNullOrWhiteSpace(usuario))
                return BadRequest("El usuario es requerido.");

            if (!string.Equals(usuario, "fmoya", StringComparison.OrdinalIgnoreCase))
                return StatusCode(403, "Solo el usuario fmoya puede registrar observaciones.");

            // Validación de las imágenes: solo tipos de imagen, máx. 5, máx. 5 MB c/u
            imagenes ??= new List<IFormFile>();
            if (imagenes.Count > 5)
                return BadRequest("Máximo 5 imágenes por observación.");

            var tiposPermitidos = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };
            foreach (var img in imagenes)
            {
                if (!tiposPermitidos.Contains(img.ContentType))
                    return BadRequest($"Tipo de archivo no permitido: {img.FileName}. Solo se aceptan imágenes (JPG, PNG, WEBP, GIF).");
                if (img.Length > 5 * 1024 * 1024)
                    return BadRequest($"La imagen {img.FileName} supera el máximo de 5 MB.");
            }

            var archivosGuardados = new List<string>(); // para limpiar el disco si algo falla

            try
            {
                // Ruta de evidencias: dentro del try para que cualquier fallo
                // (config faltante, carpeta inaccesible) devuelva el mensaje real
                var rutaBase = ObtenerRutaEvidencias();
                Directory.CreateDirectory(rutaBase); // idempotente: no falla si ya existe

                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                await using var transaction = await connection.BeginTransactionAsync();

                try
                {
                    // 1) Insertar la observación (misma tabla de siempre)
                    int observacionId;
                    DateTime fechaObservacion;
                    await using (var cmd = new NpgsqlCommand(@"
                INSERT INTO grt_seguimiento_observaciones (numero_orden, observacion, usuario, fecha_observacion)
                VALUES (@numeroOrden, @observacion, @usuario, now())
                RETURNING id, fecha_observacion;", connection, transaction))
                    {
                        cmd.Parameters.Add(new NpgsqlParameter("numeroOrden", numeroOrden));
                        cmd.Parameters.Add(new NpgsqlParameter("observacion", observacion.Trim()));
                        cmd.Parameters.Add(new NpgsqlParameter("usuario", usuario));

                        await using var reader = await cmd.ExecuteReaderAsync();
                        await reader.ReadAsync();
                        observacionId = reader.GetInt32(0);
                        fechaObservacion = reader.GetDateTime(1);
                    }

                    // 2) Guardar cada imagen en disco + registrar en grt_seguimiento_obs_imagenes
                    var imagenesDto = new List<ImagenObservacionDto>();
                    foreach (var img in imagenes)
                    {
                        var extension = Path.GetExtension(img.FileName);
                        var nombreFisico = $"obs_{observacionId}_{Guid.NewGuid():N}{extension}";
                        var rutaFisica = Path.Combine(rutaBase, nombreFisico);

                        await using (var stream = System.IO.File.Create(rutaFisica))
                        {
                            await img.CopyToAsync(stream);
                        }
                        archivosGuardados.Add(rutaFisica);

                        await using var cmdImg = new NpgsqlCommand(@"
                    INSERT INTO grt_seguimiento_obs_imagenes
                        (observacion_id, nombre_archivo, ruta_archivo, content_type, tamano_bytes)
                    VALUES (@obsId, @nombre, @ruta, @tipo, @tamano)
                    RETURNING id, fecha_subida;", connection, transaction);
                        cmdImg.Parameters.Add(new NpgsqlParameter("obsId", observacionId));
                        cmdImg.Parameters.Add(new NpgsqlParameter("nombre", img.FileName));
                        cmdImg.Parameters.Add(new NpgsqlParameter("ruta", rutaFisica));
                        cmdImg.Parameters.Add(new NpgsqlParameter("tipo", img.ContentType));
                        cmdImg.Parameters.Add(new NpgsqlParameter("tamano", img.Length));

                        await using var readerImg = await cmdImg.ExecuteReaderAsync();
                        await readerImg.ReadAsync();
                        imagenesDto.Add(new ImagenObservacionDto
                        {
                            Id = readerImg.GetInt32(0),
                            NombreArchivo = img.FileName,
                            FechaSubida = readerImg.GetDateTime(1)
                        });
                    }

                    await transaction.CommitAsync();

                    // Respuesta con la misma forma de ObservacionDto (el front la inserta al histórico)
                    return Ok(new ObservacionDto
                    {
                        Id = observacionId,
                        NumeroOrden = numeroOrden,
                        Observacion = observacion.Trim(),
                        Usuario = usuario,
                        FechaObservacion = fechaObservacion,
                        Imagenes = imagenesDto
                    });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw; // lo captura el catch externo con el mensaje completo
                }
            }
            catch (Exception ex)
            {
                // Limpieza: borrar los archivos que alcanzaron a escribirse antes del fallo
                foreach (var archivo in archivosGuardados)
                {
                    try { System.IO.File.Delete(archivo); } catch { /* ignorar */ }
                }

                // TEMPORAL: ex.ToString() incluye tipo, inner exception y stack trace.
                // Cuando encuentres la causa, vuelve a ex.Message para no exponer detalles internos.
                return StatusCode(500, $"Error al guardar la observación con evidencias: {ex}");
            }
        }

        // ============================================================================
        // ⭐️ [NUEVO] GET api/seguimientoot/observaciones/imagenes/{imagenId}
        //
        // Sirve el binario de una imagen de evidencia. El front usa esta URL
        // directamente en el [src] de las miniaturas y del lightbox.
        // ============================================================================
        [HttpGet("observaciones/imagenes/{imagenId:int}")]
        public async Task<IActionResult> ObtenerImagenObservacion(int imagenId)
        {
            const string sql = @"
                SELECT ruta_archivo, content_type
                FROM grt_seguimiento_obs_imagenes
                WHERE id = @imagenId;";

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.Add(new NpgsqlParameter("imagenId", imagenId));

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound();

            var ruta = reader.GetString(0);
            var contentType = reader.IsDBNull(1) ? "image/jpeg" : reader.GetString(1);

            if (!System.IO.File.Exists(ruta))
                return NotFound("El archivo físico ya no existe en el servidor.");

            var bytes = await System.IO.File.ReadAllBytesAsync(ruta);
            return File(bytes, contentType);
        }

        // ============================================================================
        // GET api/seguimientoot/{numeroOrden}/observaciones
        //
        // ⭐️ [MODIFICADO] Ahora cada observación incluye su lista de imágenes de
        // evidencia. Se resuelven en 2 consultas (observaciones + todas sus imágenes),
        // sin N+1.
        // ============================================================================
        [HttpGet("{numeroOrden}/observaciones")]
        public async Task<ActionResult<List<ObservacionDto>>> ObtenerObservaciones(string numeroOrden)
        {
            var resultado = new List<ObservacionDto>();
            var indicePorId = new Dictionary<int, ObservacionDto>();

            const string sql = @"
                SELECT id, numero_orden, observacion, usuario, fecha_observacion
                FROM grt_seguimiento_observaciones
                WHERE numero_orden = @numeroOrden
                ORDER BY fecha_observacion DESC;";

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using (var cmd = new NpgsqlCommand(sql, connection))
            {
                cmd.Parameters.Add(new NpgsqlParameter("numeroOrden", numeroOrden));

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var obs = new ObservacionDto
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("id")),
                        NumeroOrden = reader.GetString(reader.GetOrdinal("numero_orden")),
                        Observacion = reader.GetString(reader.GetOrdinal("observacion")),
                        Usuario = reader.GetString(reader.GetOrdinal("usuario")),
                        FechaObservacion = reader.GetDateTime(reader.GetOrdinal("fecha_observacion"))
                    };
                    resultado.Add(obs);
                    indicePorId[obs.Id] = obs;
                }
            }

            // ⭐️ [NUEVO] Imágenes de todas las observaciones de esta OT en una sola consulta
            if (resultado.Count > 0)
            {
                const string sqlImagenes = @"
                    SELECT i.id, i.observacion_id, i.nombre_archivo, i.fecha_subida
                    FROM grt_seguimiento_obs_imagenes i
                    JOIN grt_seguimiento_observaciones o ON o.id = i.observacion_id
                    WHERE o.numero_orden = @numeroOrden
                    ORDER BY i.id;";

                await using var cmdImagenes = new NpgsqlCommand(sqlImagenes, connection);
                cmdImagenes.Parameters.Add(new NpgsqlParameter("numeroOrden", numeroOrden));

                await using var readerImagenes = await cmdImagenes.ExecuteReaderAsync();
                while (await readerImagenes.ReadAsync())
                {
                    var observacionId = readerImagenes.GetInt32(1);
                    if (indicePorId.TryGetValue(observacionId, out var obs))
                    {
                        obs.Imagenes.Add(new ImagenObservacionDto
                        {
                            Id = readerImagenes.GetInt32(0),
                            NombreArchivo = readerImagenes.GetString(2),
                            FechaSubida = readerImagenes.GetDateTime(3)
                        });
                    }
                }
            }

            return Ok(resultado);
        }
    }
}