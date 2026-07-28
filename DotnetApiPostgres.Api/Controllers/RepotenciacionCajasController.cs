using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Threading.Tasks;
using System.Data;
using System.Text.Json;

namespace DotnetApiPostgres.Api.Controllers
{
    // ============================================================
    // MODELOS
    // ============================================================

    public class RepotenciacionCajaRequest
    {
        [Required] public string Agencia { get; set; } = string.Empty;
        [Required] public string Modelo { get; set; } = string.Empty;
        [Required] public string Serie { get; set; } = string.Empty;
        [Required] public string Cliente { get; set; } = string.Empty;
        [Required] public string OrdenTrabajo { get; set; } = string.Empty;
        [Required] public string GuiaRemision { get; set; } = string.Empty;
        public string? AgenciaDif { get; set; }
        public string? ModeloDif { get; set; }
        public string? SerieDif { get; set; }
        public string? ClienteDif { get; set; }
        public string? OrdenTrabajoDif { get; set; }
        public string? GuiaRemisionDif { get; set; }
        public string Estado { get; set; } = "PENDIENTE";
        public DateTime? FechaIngreso { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string? Observaciones { get; set; }
        public string? TutorialUrl { get; set; }
        [Required] public int UsuarioCrea { get; set; }
        public IFormFile? ImagenPlaca { get; set; }
        public List<IFormFile>? Fotografias { get; set; }
    }

    public class RepotenciacionImagenesRequest
    {
        [Required] public int RepotenciacionId { get; set; }
        public IFormFile? ImagenPlaca { get; set; }
        public List<IFormFile>? Fotografias { get; set; }
    }

    public class AsignarMecanicoRequest
    {
        [Required] public int MecanicoId { get; set; }
    }

    public class RecepcionRequest
    {
        [Required] public int RepotenciacionId { get; set; }
        [Required] public string FechaRecepcion { get; set; } = string.Empty;
        [Required] public int RecibidoPorId { get; set; }
        [Required] public string CondicionFisica { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class MecanicoDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class DesarmeRequest
    {
        [Required] public int MecanicoId { get; set; }
        public string? FechaInicio { get; set; }
        public string? FechaFin { get; set; }
        public string? Observaciones { get; set; }
        public List<PiezaRequest> PiezasEncontradas { get; set; } = new();
        public bool Finalizar { get; set; } = true;   // true por defecto = compatible con lo actual
        public List<ObservacionEvalDto>? ObservacionesEvaluacion { get; set; }
    }

    public class ObservacionEvalDto
    {
        public string Tipo { get; set; } = "";
        public string Etiqueta { get; set; } = "";
        public string? Descripcion { get; set; }
        public List<ObservacionImagenDto>? Imagenes { get; set; }
    }
    public class ObservacionImagenDto
    {
        public int? Id { get; set; }
        public string Url { get; set; } = "";
    }

    public class PiezaRequest
    {
        public string? Codigo { get; set; }
        [Required] public string Nombre { get; set; } = string.Empty;
        public string Estado { get; set; } = "BUENO";
        public string? Observaciones { get; set; }
        public bool RequiereReemplazo { get; set; } = false;
    }

    public class SolicitudRepuestosRequest
    {
        [Required] public int MecanicoId { get; set; }
        public string? Observaciones { get; set; }
        [Required] public List<RepuestoRequest> Repuestos { get; set; } = new();
    }

    public class RepuestoRequest
    {
        public string? Codigo { get; set; }
        [Required] public string Descripcion { get; set; } = string.Empty;
        public int CantidadSolicitada { get; set; } = 1;
        public string? Observaciones { get; set; }
    }

    public class ReparacionRequest
    {
        [Required] public int MecanicoId { get; set; }
        public string? FechaInicio { get; set; }
        public string? FechaFin { get; set; }
        public List<string> TrabajosRealizados { get; set; } = new();
        public string? Observaciones { get; set; }
        public bool PruebaFuncionamiento { get; set; } = false;
    }

    public class EntregaRequest
    {
        [Required] public int MecanicoId { get; set; }
        [Required] public string EntregadoA { get; set; } = string.Empty;
        public string? FechaEntrega { get; set; }
        public string? Observaciones { get; set; }
        public string? FirmaDigital { get; set; }
    }

    public class ImagenMovilRequest
    {
        [Required] public int MecanicoId { get; set; }
        [Required] public string Tipo { get; set; } = string.Empty;   // DESARME | REPARACION | ENTREGA
        public string? Descripcion { get; set; }
        [Required] public IFormFile Archivo { get; set; } = null!;
    }

    // DTOs de respuesta
    public class DesarmeDto
    {
        public int Id { get; set; }
        public int RepotenciacionId { get; set; }
        public int MecanicoId { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public string? Observaciones { get; set; }
        public List<PiezaDto> Piezas { get; set; } = new();
        public List<ImagenMovilDto> Imagenes { get; set; } = new();
    }

    public class PiezaDto
    {
        public int Id { get; set; }
        public string? Codigo { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
        public bool RequiereReemplazo { get; set; }
    }

    public class SolicitudRepuestosDto
    {
        public int Id { get; set; }
        public int RepotenciacionId { get; set; }
        public int MecanicoId { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime? FechaRespuesta { get; set; }
        public string? Observaciones { get; set; }
        public List<RepuestoDto> Repuestos { get; set; } = new();
    }

    public class RepuestoDto
    {
        public int Id { get; set; }
        public string? Codigo { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public int CantidadSolicitada { get; set; }
        public int? CantidadAprobada { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class ReparacionDto
    {
        public int Id { get; set; }
        public int RepotenciacionId { get; set; }
        public int MecanicoId { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public List<string> TrabajosRealizados { get; set; } = new();
        public string? Observaciones { get; set; }
        public bool PruebaFuncionamiento { get; set; }
        public List<ImagenMovilDto> Imagenes { get; set; } = new();
    }

    public class EntregaDto
    {
        public int Id { get; set; }
        public int RepotenciacionId { get; set; }
        public int MecanicoId { get; set; }
        public DateTime FechaEntrega { get; set; }
        public string EntregadoA { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
        public string? FirmaDigital { get; set; }
        public ImagenMovilDto? FotoEntrega { get; set; }
    }

    public class ImagenMovilDto
    {
        public int Id { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int Orden { get; set; }
        public DateTime FechaSubida { get; set; }
    }

    public class RecepcionRepotenciacionDto
    {
        public int Id { get; set; }
        public int RepotenciacionId { get; set; }
        public DateTime FechaRecepcion { get; set; }
        public int RecibidoPorId { get; set; }
        public string? RecibidoPorNombre { get; set; }
        public string CondicionFisica { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ImagenRepotenciacionDto> Imagenes { get; set; } = new();
    }

    public class RepotenciacionCajaDto
    {
        public int Id { get; set; }
        public string Agencia { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string OrdenTrabajo { get; set; } = string.Empty;
        public string GuiaRemision { get; set; } = string.Empty;
        public string? AgenciaDif { get; set; }
        public string? ModeloDif { get; set; }
        public string? SerieDif { get; set; }
        public string? ClienteDif { get; set; }
        public string? OrdenTrabajoDif { get; set; }
        public string? GuiaRemisionDif { get; set; }
        public string Estado { get; set; } = string.Empty;
        public DateTime? FechaIngreso { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string? Observaciones { get; set; }
        public string? TutorialUrl { get; set; }
        public int UsuarioCrea { get; set; }
        public string? UsuariocreaNombre { get; set; }
        public DateTime? FechaCreacion { get; set; }
        public DateTime? FechaActualizacion { get; set; }
        public int? MecanicoId { get; set; }
        public string? MecanicoNombre { get; set; }
        public DateTime? FechaAsignacion { get; set; }
        public RecepcionRepotenciacionDto? Recepcion { get; set; }
        public ImagenRepotenciacionDto? ImagenPlaca { get; set; }
        public List<ImagenRepotenciacionDto> Fotografias { get; set; } = new();
    }

    public class CambiarEstadoRequest
    {
        [Required] public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
    }

    public class ImagenRepotenciacionDto
    {
        public int Id { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public int Orden { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public int TamanioBytes { get; set; }
        public DateTime FechaSubida { get; set; }
    }

    public class AprobarRepuestosRequest
    {
        public string? Observaciones { get; set; }
        [Required] public List<RepuestoAprobacionItem> Repuestos { get; set; } = new();
    }

    public class RepuestoAprobacionItem
    {
        [Required] public int RepuestoId { get; set; }
        public int CantidadAprobada { get; set; }
        public string Estado { get; set; } = "APROBADO";   // APROBADO | RECHAZADO | PENDIENTE
        public string? Observaciones { get; set; }
    }

    public class DarDeBajaRequest
    {
        [Required] public int MecanicoId { get; set; }
        [Required] public string Motivo { get; set; } = string.Empty;
    }


    // ============================================================
    // CONTROLLER
    // ============================================================

    [Route("api/[controller]")]
    [ApiController]
    public class RepotenciacionCajasController : ControllerBase
    {
        private readonly string _connectionString =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";

        private readonly string _connectionString2 =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        private readonly string _uploadPathFisico =
            @"C:\inetpub\wwwroot\bodega\api\laboratorio\repotenciacion";

        private readonly string _uploadPathUrl =
            "/bodega/api/laboratorio/repotenciacion";

        public RepotenciacionCajasController(IWebHostEnvironment webHostEnvironment) { }

        // ============================================================
        // HELPERS
        // ============================================================

        private async Task<(string fileName, string rutaBD)> GuardarImagenAsync(IFormFile image)
        {
            if (!Directory.Exists(_uploadPathFisico))
                Directory.CreateDirectory(_uploadPathFisico);
            string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(image.FileName);
            string filePath = Path.Combine(_uploadPathFisico, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
                await image.CopyToAsync(stream);
            return (fileName, _uploadPathUrl + "/" + fileName);
        }

        private static string DetermineContentType(string filename)
        {
            if (filename.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                filename.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) return "image/jpeg";
            if (filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return "image/png";
            if (filename.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return "image/gif";
            if (filename.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)) return "image/webp";
            return "application/octet-stream";
        }

        private string BuildImageUrl(string nombreArchivo) =>
            $"{Request.Scheme}://{Request.Host}/api/api/RepotenciacionCajas/imagen/{nombreArchivo}";

        private static string? ValidarImagen(IFormFile file)
        {
            var allowed = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
            if (!Array.Exists(allowed, t => t == file.ContentType.ToLower()))
                return $"'{file.FileName}': solo se permiten JPG, PNG o WEBP.";
            if (file.Length > 5 * 1024 * 1024)
                return $"'{file.FileName}': supera los 5 MB.";
            return null;
        }

        // ============================================================
        // GET ALL  →  GET api/RepotenciacionCajas
        // Ahora incluye mecanico_id, fecha_asignacion y nombre del mecánico.
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetAll(
     [FromQuery] string? estado = null,
     [FromQuery] string? tipo = null,
     [FromQuery] string? busqueda = null,
     [FromQuery] DateTime? fechaDesde = null,
     [FromQuery] DateTime? fechaHasta = null)
        {
            NpgsqlConnection? conn1 = null;
            NpgsqlConnection? conn = null;
            try
            {
                // ── Diccionario id→nombre de TODOS los usuarios (importaciones) ────────
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();

                var nombresUsuarios = new Dictionary<int, string>();
                using var usuariosReader = await new NpgsqlCommand("SELECT id, nombre_usuario FROM usuarios", conn1)
                                               .ExecuteReaderAsync();
                while (await usuariosReader.ReadAsync())
                {
                    var uid = (int)usuariosReader.GetInt64(0);
                    var nombre = usuariosReader.IsDBNull(1) ? null : usuariosReader.GetString(1);
                    if (nombre != null) nombresUsuarios[uid] = nombre;
                }
                await usuariosReader.CloseAsync();
                await conn1.CloseAsync();

                // ── Consulta principal (laboratorio) ──────────────────────────────────
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var sql = @"
            SELECT
                r.id, r.agencia, r.modelo, r.serie, r.cliente,
                r.orden_trabajo, r.guia_remision,
                r.agencia_dif, r.modelo_dif, r.serie_dif, r.cliente_dif,
                r.orden_trabajo_dif, r.guia_remision_dif,
                r.estado::text, r.fecha_ingreso, r.fecha_entrega,
                r.observaciones, r.tutorial_url,
                r.usuario_crea,
                r.mecanico_id, r.fecha_asignacion,
                r.fecha_creacion, r.fecha_actualizacion,
                -- placa
                p.id AS placa_id, p.nombre_archivo_original AS placa_nombre,
                p.url_publica AS placa_url, p.ruta_archivo AS placa_ruta,
                p.mime_type AS placa_mime, p.tamanio_bytes AS placa_tamano,
                p.fecha_subida AS placa_fecha,
                -- recepción ── NUEVO
                rec.id               AS rec_id,
                rec.fecha_recepcion,
                rec.recibido_por_id,
                rec.recibido_por_nombre,
                rec.condicion_fisica,
                rec.observaciones    AS rec_observaciones,
                rec.created_at       AS rec_created_at
            FROM repotenciacion_cajas r
            LEFT JOIN repotenciacion_imagenes p
                ON p.repotenciacion_id = r.id AND p.tipo = 'PLACA'
            LEFT JOIN repotenciacion_recepciones rec
                ON rec.repotenciacion_id = r.id
            WHERE 1=1";

                var cmd = new NpgsqlCommand();
                cmd.Connection = conn;

                if (!string.IsNullOrWhiteSpace(estado))
                { sql += " AND r.estado::text = @estado"; cmd.Parameters.AddWithValue("@estado", estado.ToUpper()); }
                if (tipo == "CAJA") sql += " AND r.agencia_dif IS NULL";
                else if (tipo == "DIFERENCIAL") sql += " AND r.agencia_dif IS NOT NULL";
                if (!string.IsNullOrWhiteSpace(busqueda))
                {
                    sql += @" AND (r.agencia ILIKE @busqueda OR r.modelo ILIKE @busqueda OR
                           r.serie   ILIKE @busqueda OR r.cliente ILIKE @busqueda OR
                           r.orden_trabajo ILIKE @busqueda OR r.agencia_dif ILIKE @busqueda)";
                    cmd.Parameters.AddWithValue("@busqueda", $"%{busqueda}%");
                }
                if (fechaDesde.HasValue) { sql += " AND r.fecha_ingreso >= @fechaDesde"; cmd.Parameters.AddWithValue("@fechaDesde", fechaDesde.Value); }
                if (fechaHasta.HasValue) { sql += " AND r.fecha_ingreso <= @fechaHasta"; cmd.Parameters.AddWithValue("@fechaHasta", fechaHasta.Value); }

                sql += " ORDER BY r.fecha_creacion DESC";
                cmd.CommandText = sql;

                var reader = await cmd.ExecuteReaderAsync();
                var result = new List<RepotenciacionCajaDto>();

                while (await reader.ReadAsync())
                {
                    var usuarioCreaId = reader.GetInt32("usuario_crea");
                    var mecId = reader.IsDBNull(reader.GetOrdinal("mecanico_id"))
                                ? (int?)null : reader.GetInt32("mecanico_id");

                    var dto = new RepotenciacionCajaDto
                    {
                        Id = reader.GetInt32("id"),
                        Agencia = reader.GetString("agencia"),
                        Modelo = reader.GetString("modelo"),
                        Serie = reader.GetString("serie"),
                        Cliente = reader.GetString("cliente"),
                        OrdenTrabajo = reader.GetString("orden_trabajo"),
                        GuiaRemision = reader.GetString("guia_remision"),
                        AgenciaDif = reader.IsDBNull(reader.GetOrdinal("agencia_dif")) ? null : reader.GetString("agencia_dif"),
                        ModeloDif = reader.IsDBNull(reader.GetOrdinal("modelo_dif")) ? null : reader.GetString("modelo_dif"),
                        SerieDif = reader.IsDBNull(reader.GetOrdinal("serie_dif")) ? null : reader.GetString("serie_dif"),
                        ClienteDif = reader.IsDBNull(reader.GetOrdinal("cliente_dif")) ? null : reader.GetString("cliente_dif"),
                        OrdenTrabajoDif = reader.IsDBNull(reader.GetOrdinal("orden_trabajo_dif")) ? null : reader.GetString("orden_trabajo_dif"),
                        GuiaRemisionDif = reader.IsDBNull(reader.GetOrdinal("guia_remision_dif")) ? null : reader.GetString("guia_remision_dif"),
                        Estado = reader.GetString("estado"),
                        FechaIngreso = reader.IsDBNull(reader.GetOrdinal("fecha_ingreso")) ? null : reader.GetDateTime("fecha_ingreso"),
                        FechaEntrega = reader.IsDBNull(reader.GetOrdinal("fecha_entrega")) ? null : reader.GetDateTime("fecha_entrega"),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                        TutorialUrl = reader.IsDBNull(reader.GetOrdinal("tutorial_url")) ? null : reader.GetString("tutorial_url"),
                        UsuarioCrea = usuarioCreaId,
                        UsuariocreaNombre = nombresUsuarios.TryGetValue(usuarioCreaId, out var nomUsr) ? nomUsr : null,
                        MecanicoId = mecId,
                        MecanicoNombre = mecId.HasValue && nombresUsuarios.TryGetValue(mecId.Value, out var nomMec) ? nomMec : null,
                        FechaAsignacion = reader.IsDBNull(reader.GetOrdinal("fecha_asignacion")) ? null : reader.GetDateTime("fecha_asignacion"),
                        FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? null : reader.GetDateTime("fecha_creacion"),
                        FechaActualizacion = reader.IsDBNull(reader.GetOrdinal("fecha_actualizacion")) ? null : reader.GetDateTime("fecha_actualizacion"),
                    };

                    // ── Placa ──────────────────────────────────────────────────────────
                    if (!reader.IsDBNull(reader.GetOrdinal("placa_id")))
                        dto.ImagenPlaca = new ImagenRepotenciacionDto
                        {
                            Id = reader.GetInt32("placa_id"),
                            Tipo = "PLACA",
                            NombreArchivo = reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre"),
                            Url = BuildImageUrl(reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre")),
                            MimeType = reader.IsDBNull(reader.GetOrdinal("placa_mime")) ? "" : reader.GetString("placa_mime"),
                            TamanioBytes = reader.IsDBNull(reader.GetOrdinal("placa_tamano")) ? 0 : reader.GetInt32("placa_tamano"),
                            FechaSubida = reader.IsDBNull(reader.GetOrdinal("placa_fecha")) ? DateTime.MinValue : reader.GetDateTime("placa_fecha")
                        };

                    // ── Recepción ── NUEVO ─────────────────────────────────────────────
                    if (!reader.IsDBNull(reader.GetOrdinal("rec_id")))
                        dto.Recepcion = new RecepcionRepotenciacionDto
                        {
                            Id = reader.GetInt32("rec_id"),
                            RepotenciacionId = dto.Id,
                            FechaRecepcion = reader.GetDateTime("fecha_recepcion"),
                            RecibidoPorId = reader.GetInt32("recibido_por_id"),
                            RecibidoPorNombre = reader.IsDBNull(reader.GetOrdinal("recibido_por_nombre"))
                                                ? null : reader.GetString("recibido_por_nombre"),
                            CondicionFisica = reader.GetString("condicion_fisica"),
                            Observaciones = reader.IsDBNull(reader.GetOrdinal("rec_observaciones"))
                                                ? null : reader.GetString("rec_observaciones"),
                            CreatedAt = reader.GetDateTime("rec_created_at"),
                        };

                    result.Add(dto);
                }

                await reader.CloseAsync();
                await CargarFotografiasAsync(conn, result);

                return Ok(new { success = true, total = result.Count, data = result });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }

        // ───────────────────────────────────────────────────────────────────────────
        [HttpPost("{id}/dar-de-baja")]
        public async Task<IActionResult> DarDeBaja(int id, [FromBody] DarDeBajaRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (string.IsNullOrWhiteSpace(model.Motivo))
                return BadRequest(new { success = false, message = "El motivo de la baja es obligatorio." });

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                // Verificar que existe
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No existe la repotenciación {id}." }); }

                // Evitar dar de baja algo ya entregado
                var estCmd = new NpgsqlCommand("SELECT estado::text FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                estCmd.Parameters.AddWithValue("@id", id);
                var estadoActual = (await estCmd.ExecuteScalarAsync()) as string;
                if (estadoActual == "ENTREGADO" || estadoActual == "DADA_BAJA")
                { await tx.RollbackAsync(); return BadRequest(new { success = false, message = $"La caja ya está en estado {estadoActual}." }); }

                var nota = $"[BAJA {DateTime.Now:dd/MM/yyyy HH:mm} · mecánico {model.MecanicoId}] {model.Motivo}";

                var upd = new NpgsqlCommand(@"
            UPDATE repotenciacion_cajas SET
                estado              = 'DADA_BAJA'::estado_repotenciacion,
                observaciones       = COALESCE(observaciones || E'\n', '') || @nota,
                fecha_actualizacion = NOW()
            WHERE id = @id", conn, tx);
                upd.Parameters.AddWithValue("@nota", nota);
                upd.Parameters.AddWithValue("@id", id);
                await upd.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = "Caja dada de baja correctamente.",
                    repotenciacionId = id,
                    nuevoEstado = "DADA_BAJA"
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al dar de baja: {ex.Message}" });
            }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // GET MECÁNICOS  →  GET api/RepotenciacionCajas/mecanicos
        // ============================================================
        [HttpGet("mecanicos")]
        public async Task<IActionResult> GetMecanicos()
        {
            try
            {
                await using var conn1 = new NpgsqlConnection(_connectionString);
                await conn1.OpenAsync();

                var cmd = new NpgsqlCommand(
                    "SELECT idimportaciones, username, email FROM users WHERE rol2 = 'mecanico' AND status = 'activo' ORDER BY username",
                    conn1);
                await using var reader = await cmd.ExecuteReaderAsync();
                var mecanicos = new List<MecanicoDto>();

                while (await reader.ReadAsync())
                    mecanicos.Add(new MecanicoDto
                    {
                        Id = (int)reader.GetInt64(reader.GetOrdinal("idimportaciones")),
                        Nombre = reader.IsDBNull(reader.GetOrdinal("username")) ? "" : reader.GetString("username"),
                        Email = reader.IsDBNull(reader.GetOrdinal("email")) ? "" : reader.GetString("email"),
                    });

                return Ok(new { success = true, total = mecanicos.Count, data = mecanicos });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        // ============================================================
        // PUT ASIGNAR MECÁNICO  →  PUT api/RepotenciacionCajas/{id}/asignar-mecanico
        // Asigna mecánico y cambia estado a EN_PROCESO automáticamente.
        // ============================================================
        [HttpPut("{id}/asignar-mecanico")]
        public async Task<IActionResult> AsignarMecanico(int id, [FromBody] AsignarMecanicoRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            NpgsqlConnection? conn1 = null;
            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();

                var chkMec = new NpgsqlCommand(
                    "SELECT nombre_usuario FROM usuarios WHERE id = @id ", conn1);
                chkMec.Parameters.AddWithValue("@id", model.MecanicoId);
                var nombreMecanico = (await chkMec.ExecuteScalarAsync()) as string;

                if (nombreMecanico == null)
                    return NotFound(new { success = false, message = $"No existe el mecánico con ID: {model.MecanicoId}" });

                await conn1.CloseAsync();

                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No se encontró la repotenciación con ID: {id}" }); }

                var upd = new NpgsqlCommand(@"
                    UPDATE repotenciacion_cajas SET
                        mecanico_id      = @mecanicoId,
                        fecha_asignacion = NOW(),
                        estado           = 'EN_PROCESO'::estado_repotenciacion
                    WHERE id = @id", conn, tx);
                upd.Parameters.AddWithValue("@mecanicoId", model.MecanicoId);
                upd.Parameters.AddWithValue("@id", id);
                await upd.ExecuteNonQueryAsync();
                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Mecánico '{nombreMecanico}' asignado. Estado cambiado a EN PROCESO.",
                    repotenciacionId = id,
                    mecanicoId = model.MecanicoId,
                    mecanicoNombre = nombreMecanico
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al asignar mecánico: {ex.Message}" });
            }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }

        // ============================================================
        // POST RECEPCIÓN  →  POST api/RepotenciacionCajas/{id}/recepcion
        // Guarda la recepción en tabla dedicada y cambia estado a EN_PROCESO.
        // ============================================================
        // ============================================================
        // POST RECEPCIÓN  →  POST api/RepotenciacionCajas/{id}/recepcion
        // Guarda la recepción en tabla dedicada y cambia estado a RECIBIDA.
        // ============================================================
        [HttpPost("{id}/recepcion")]
        public async Task<IActionResult> RegistrarRecepcion(int id, [FromBody] RecepcionRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            NpgsqlConnection? conn1 = null;
            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                // Verificar quien recibe existe en importaciones
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();

                var chkUser = new NpgsqlCommand("SELECT nombre_usuario FROM usuarios WHERE id = @id", conn1);
                chkUser.Parameters.AddWithValue("@id", model.RecibidoPorId);
                var nombreRecibe = (await chkUser.ExecuteScalarAsync()) as string;

                if (nombreRecibe == null)
                    return NotFound(new { success = false, message = $"No existe el usuario con ID: {model.RecibidoPorId}" });

                await conn1.CloseAsync();

                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                // Verificar que existe la repotenciación
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No se encontró la repotenciación con ID: {id}" }); }

                // Verificar que no tenga ya una recepción
                var chkRec = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM repotenciacion_recepciones WHERE repotenciacion_id = @id", conn, tx);
                chkRec.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chkRec.ExecuteScalarAsync()) > 0)
                { await tx.RollbackAsync(); return BadRequest(new { success = false, message = "Esta repotenciación ya fue recepcionada en laboratorio." }); }

                // INSERT en repotenciacion_recepciones
                var ins = new NpgsqlCommand(@"
                    INSERT INTO repotenciacion_recepciones
                        (repotenciacion_id, fecha_recepcion, recibido_por_id,
                         recibido_por_nombre, condicion_fisica, observaciones)
                    VALUES
                        (@repId, @fechaRec, @recibidoId, @recibidoNombre, @condicion, @obs)
                    RETURNING id", conn, tx);

                ins.Parameters.AddWithValue("@repId", id);
                ins.Parameters.AddWithValue("@fechaRec", DateTime.Parse(model.FechaRecepcion));
                ins.Parameters.AddWithValue("@recibidoId", model.RecibidoPorId);
                ins.Parameters.AddWithValue("@recibidoNombre", nombreRecibe);
                ins.Parameters.AddWithValue("@condicion", model.CondicionFisica.ToUpper());
                ins.Parameters.AddWithValue("@obs", model.Observaciones ?? (object)DBNull.Value);

                int newRecepcionId = Convert.ToInt32(await ins.ExecuteScalarAsync());

                // Cambiar estado a RECIBIDA: la caja deja de estar "pendiente"
                // pero aún no tiene mecánico asignado (eso lo hace
                // /asignar-mecanico, que la pasa a EN_PROCESO).
                var upd = new NpgsqlCommand(@"
                    UPDATE repotenciacion_cajas SET
                        estado = 'RECIBIDA'::estado_repotenciacion,
                        fecha_actualizacion = NOW()
                    WHERE id = @id
                      AND estado::text = 'PENDIENTE'", conn, tx);
                upd.Parameters.AddWithValue("@id", id);
                await upd.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Recepción registrada. Recibido por: {nombreRecibe}.",
                    recepcionId = newRecepcionId,
                    repotenciacionId = id,
                    recibidoPor = nombreRecibe,
                    nuevoEstado = "RECIBIDA"
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al registrar recepción: {ex.Message}" });
            }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }


        // ============================================================
        // GET RECEPCIÓN  →  GET api/RepotenciacionCajas/{id}/recepcion
        // ============================================================
        [HttpGet("{id}/recepcion")]
        public async Task<IActionResult> GetRecepcion(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(@"
                    SELECT id, repotenciacion_id, fecha_recepcion,
                           recibido_por_id, recibido_por_nombre,
                           condicion_fisica, observaciones, created_at
                    FROM repotenciacion_recepciones
                    WHERE repotenciacion_id = @id LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@id", id);
                await using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound(new { success = false, message = "No hay recepción registrada para esta repotenciación." });

                var dto = new RecepcionRepotenciacionDto
                {
                    Id = reader.GetInt32("id"),
                    RepotenciacionId = reader.GetInt32("repotenciacion_id"),
                    FechaRecepcion = reader.GetDateTime("fecha_recepcion"),
                    RecibidoPorId = reader.GetInt32("recibido_por_id"),
                    RecibidoPorNombre = reader.IsDBNull(reader.GetOrdinal("recibido_por_nombre")) ? null : reader.GetString("recibido_por_nombre"),
                    CondicionFisica = reader.GetString("condicion_fisica"),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                    CreatedAt = reader.GetDateTime("created_at"),
                };

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        // ============================================================
        // GET BY ID  →  GET api/RepotenciacionCajas/{id}
        // Incluye recepción, mecánico y fotográfias en una sola llamada.
        // ============================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            NpgsqlConnection? conn1 = null;
            NpgsqlConnection? conn = null;
            try
            {
                // Paso 1: obtener usuario_crea y mecanico_id
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmdIds = new NpgsqlCommand(
                    "SELECT usuario_crea, mecanico_id FROM repotenciacion_cajas WHERE id = @id", conn);
                cmdIds.Parameters.AddWithValue("@id", id);
                await using var idsReader = await cmdIds.ExecuteReaderAsync();

                if (!await idsReader.ReadAsync())
                    return NotFound(new { success = false, message = $"No se encontró la repotenciación con ID: {id}" });

                int usuarioCreaId = idsReader.GetInt32("usuario_crea");
                int? mecanicoId = idsReader.IsDBNull(idsReader.GetOrdinal("mecanico_id"))
                                     ? null : idsReader.GetInt32("mecanico_id");
                await idsReader.CloseAsync();

                // Paso 2: resolver nombres desde importaciones (una sola consulta con IN)
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();

                var idsABuscar = mecanicoId.HasValue
                    ? $"({usuarioCreaId}, {mecanicoId.Value})"
                    : $"({usuarioCreaId})";

                string? nombreUsuario = null;
                string? nombreMecanico = null;

                using var nombresReader = await new NpgsqlCommand(
                    $"SELECT id, nombre_usuario FROM usuarios WHERE id IN {idsABuscar}", conn1)
                    .ExecuteReaderAsync();

                while (await nombresReader.ReadAsync())
                {
                    var uid = (int)nombresReader.GetInt64(0);
                    var nombre = nombresReader.IsDBNull(1) ? null : nombresReader.GetString(1);
                    if (uid == usuarioCreaId) nombreUsuario = nombre;
                    if (mecanicoId.HasValue && uid == mecanicoId.Value) nombreMecanico = nombre;
                }
                await nombresReader.CloseAsync();
                await conn1.CloseAsync();

                // Paso 3: detalle completo con JOIN a recepción
                var sql = @"
            SELECT
                r.id, r.agencia, r.modelo, r.serie, r.cliente,
                r.orden_trabajo, r.guia_remision,
                r.agencia_dif, r.modelo_dif, r.serie_dif, r.cliente_dif,
                r.orden_trabajo_dif, r.guia_remision_dif,
                r.estado::text, r.fecha_ingreso, r.fecha_entrega,
                r.observaciones, r.tutorial_url,
                r.usuario_crea,
                r.mecanico_id, r.fecha_asignacion,
                r.fecha_creacion, r.fecha_actualizacion,
                -- placa
                p.id AS placa_id, p.nombre_archivo_original AS placa_nombre,
                p.url_publica AS placa_url, p.ruta_archivo AS placa_ruta,
                p.mime_type AS placa_mime, p.tamanio_bytes AS placa_tamano,
                p.fecha_subida AS placa_fecha,
                -- recepción
                rec.id               AS rec_id,
                rec.fecha_recepcion,
                rec.recibido_por_id,
                rec.recibido_por_nombre,
                rec.condicion_fisica,
                rec.observaciones    AS rec_observaciones,
                rec.created_at       AS rec_created_at
            FROM repotenciacion_cajas r
            LEFT JOIN repotenciacion_imagenes p
                ON p.repotenciacion_id = r.id AND p.tipo = 'PLACA'
            LEFT JOIN repotenciacion_recepciones rec
                ON rec.repotenciacion_id = r.id
            WHERE r.id = @id";

                var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);
                var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound(new { success = false, message = $"No se encontró la repotenciación con ID: {id}" });

                var dto = new RepotenciacionCajaDto
                {
                    Id = reader.GetInt32("id"),
                    Agencia = reader.GetString("agencia"),
                    Modelo = reader.GetString("modelo"),
                    Serie = reader.GetString("serie"),
                    Cliente = reader.GetString("cliente"),
                    OrdenTrabajo = reader.GetString("orden_trabajo"),
                    GuiaRemision = reader.GetString("guia_remision"),
                    AgenciaDif = reader.IsDBNull(reader.GetOrdinal("agencia_dif")) ? null : reader.GetString("agencia_dif"),
                    ModeloDif = reader.IsDBNull(reader.GetOrdinal("modelo_dif")) ? null : reader.GetString("modelo_dif"),
                    SerieDif = reader.IsDBNull(reader.GetOrdinal("serie_dif")) ? null : reader.GetString("serie_dif"),
                    ClienteDif = reader.IsDBNull(reader.GetOrdinal("cliente_dif")) ? null : reader.GetString("cliente_dif"),
                    OrdenTrabajoDif = reader.IsDBNull(reader.GetOrdinal("orden_trabajo_dif")) ? null : reader.GetString("orden_trabajo_dif"),
                    GuiaRemisionDif = reader.IsDBNull(reader.GetOrdinal("guia_remision_dif")) ? null : reader.GetString("guia_remision_dif"),
                    Estado = reader.GetString("estado"),
                    FechaIngreso = reader.IsDBNull(reader.GetOrdinal("fecha_ingreso")) ? null : reader.GetDateTime("fecha_ingreso"),
                    FechaEntrega = reader.IsDBNull(reader.GetOrdinal("fecha_entrega")) ? null : reader.GetDateTime("fecha_entrega"),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                    TutorialUrl = reader.IsDBNull(reader.GetOrdinal("tutorial_url")) ? null : reader.GetString("tutorial_url"),
                    UsuarioCrea = usuarioCreaId,
                    UsuariocreaNombre = nombreUsuario,
                    MecanicoId = mecanicoId,
                    MecanicoNombre = nombreMecanico,
                    FechaAsignacion = reader.IsDBNull(reader.GetOrdinal("fecha_asignacion")) ? null : reader.GetDateTime("fecha_asignacion"),
                    FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? null : reader.GetDateTime("fecha_creacion"),
                    FechaActualizacion = reader.IsDBNull(reader.GetOrdinal("fecha_actualizacion")) ? null : reader.GetDateTime("fecha_actualizacion"),
                };

                // Placa
                if (!reader.IsDBNull(reader.GetOrdinal("placa_id")))
                    dto.ImagenPlaca = new ImagenRepotenciacionDto
                    {
                        Id = reader.GetInt32("placa_id"),
                        Tipo = "PLACA",
                        NombreArchivo = reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre"),
                        Url = BuildImageUrl(reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre")),
                        MimeType = reader.IsDBNull(reader.GetOrdinal("placa_mime")) ? "" : reader.GetString("placa_mime"),
                        TamanioBytes = reader.IsDBNull(reader.GetOrdinal("placa_tamano")) ? 0 : reader.GetInt32("placa_tamano"),
                        FechaSubida = reader.IsDBNull(reader.GetOrdinal("placa_fecha")) ? DateTime.MinValue : reader.GetDateTime("placa_fecha")
                    };

                // Recepción
                if (!reader.IsDBNull(reader.GetOrdinal("rec_id")))
                    dto.Recepcion = new RecepcionRepotenciacionDto
                    {
                        Id = reader.GetInt32("rec_id"),
                        RepotenciacionId = id,
                        FechaRecepcion = reader.GetDateTime("fecha_recepcion"),
                        RecibidoPorId = reader.GetInt32("recibido_por_id"),
                        RecibidoPorNombre = reader.IsDBNull(reader.GetOrdinal("recibido_por_nombre")) ? null : reader.GetString("recibido_por_nombre"),
                        CondicionFisica = reader.GetString("condicion_fisica"),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("rec_observaciones")) ? null : reader.GetString("rec_observaciones"),
                        CreatedAt = reader.GetDateTime("rec_created_at"),
                    };

                await reader.CloseAsync();

                // >>> NUEVO: las fotos de recepción viven en repotenciacion_imagenes_movil,
                // no en repotenciacion_imagenes (que solo tiene la PLACA). Sin esto, el
                // frontend nunca las recibe aunque ya estén guardadas en la BD.
                if (dto.Recepcion != null)
                {
                    var cmdFotosRecepcion = new NpgsqlCommand(@"
                SELECT id, nombre_archivo_original, ruta_archivo, fecha_subida
                FROM repotenciacion_imagenes_movil
                WHERE repotenciacion_id = @id AND tipo = 'RECEPCION'
                ORDER BY id ASC", conn);
                    cmdFotosRecepcion.Parameters.AddWithValue("@id", id);

                    await using var fotosReader = await cmdFotosRecepcion.ExecuteReaderAsync();
                    while (await fotosReader.ReadAsync())
                    {
                        var nombreArchivo = fotosReader.GetString(1);
                        dto.Recepcion.Imagenes.Add(new ImagenRepotenciacionDto
                        {
                            Id = fotosReader.GetInt32(0),
                            Tipo = "RECEPCION",
                            NombreArchivo = nombreArchivo,
                            Url = BuildImageUrl(nombreArchivo),
                            FechaSubida = fotosReader.GetDateTime(3)
                        });
                    }
                    await fotosReader.CloseAsync();
                }
                // <<< FIN NUEVO

                await CargarFotografiasAsync(conn, new List<RepotenciacionCajaDto> { dto });

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }


        // ============================================================
        // GET ESTADÍSTICAS  →  GET api/RepotenciacionCajas/estadisticas
        // ============================================================
        [HttpGet("estadisticas")]
        public async Task<IActionResult> GetEstadisticas()
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(@"
                    SELECT COUNT(*) AS total,
                        COUNT(*) FILTER (WHERE agencia_dif IS NULL)     AS cajas_cambio,
                        COUNT(*) FILTER (WHERE agencia_dif IS NOT NULL) AS diferenciales,
                        COUNT(*) FILTER (WHERE estado = 'PENDIENTE')    AS pendientes,
                        COUNT(*) FILTER (WHERE estado = 'EN_PROCESO')   AS en_proceso,
                        COUNT(*) FILTER (WHERE estado = 'COMPLETADO')   AS completados,
                        COUNT(*) FILTER (WHERE estado = 'ENTREGADO')    AS entregados
                    FROM repotenciacion_cajas", conn);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) return Ok(new { total = 0 });
                return Ok(new
                {
                    success = true,
                    total = reader.GetInt64(0),
                    cajasCambio = reader.GetInt64(1),
                    diferenciales = reader.GetInt64(2),
                    pendientes = reader.GetInt64(3),
                    enProceso = reader.GetInt64(4),
                    completados = reader.GetInt64(5),
                    entregados = reader.GetInt64(6)
                });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        // ============================================================
        // POST  →  POST api/RepotenciacionCajas
        // ============================================================
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Create([FromForm] RepotenciacionCajaRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (model.ImagenPlaca != null) { var e = ValidarImagen(model.ImagenPlaca); if (e != null) return BadRequest(new { success = false, message = e }); }
            if (model.Fotografias != null)
            {
                if (model.Fotografias.Count > 4) return BadRequest(new { success = false, message = "Máximo 4 fotografías." });
                foreach (var f in model.Fotografias) { var e = ValidarImagen(f); if (e != null) return BadRequest(new { success = false, message = e }); }
            }

            NpgsqlConnection? conn = null; NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var ins = new NpgsqlCommand(@"
                    INSERT INTO repotenciacion_cajas
                        (agencia, modelo, serie, cliente, orden_trabajo, guia_remision,
                         agencia_dif, modelo_dif, serie_dif, cliente_dif, orden_trabajo_dif, guia_remision_dif,
                         estado, fecha_ingreso, fecha_entrega, observaciones, tutorial_url, usuario_crea)
                    VALUES
                        (@agencia, @modelo, @serie, @cliente, @ordenTrabajo, @guiaRemision,
                         @agenciaDif, @modeloDif, @serieDif, @clienteDif, @ordenTrabajoDif, @guiaRemisionDif,
                         @estado::estado_repotenciacion, @fechaIngreso, @fechaEntrega, @observaciones, @tutorialUrl, @usuarioCrea)
                    RETURNING id", conn, tx);

                ins.Parameters.AddWithValue("@agencia", model.Agencia);
                ins.Parameters.AddWithValue("@modelo", model.Modelo);
                ins.Parameters.AddWithValue("@serie", model.Serie);
                ins.Parameters.AddWithValue("@cliente", model.Cliente);
                ins.Parameters.AddWithValue("@ordenTrabajo", model.OrdenTrabajo);
                ins.Parameters.AddWithValue("@guiaRemision", model.GuiaRemision);
                ins.Parameters.AddWithValue("@agenciaDif", model.AgenciaDif ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@modeloDif", model.ModeloDif ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@serieDif", model.SerieDif ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@clienteDif", model.ClienteDif ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@ordenTrabajoDif", model.OrdenTrabajoDif ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@guiaRemisionDif", model.GuiaRemisionDif ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@estado", model.Estado.ToUpper());
                ins.Parameters.AddWithValue("@fechaIngreso", model.FechaIngreso ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@fechaEntrega", model.FechaEntrega ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@observaciones", model.Observaciones ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@tutorialUrl", model.TutorialUrl ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@usuarioCrea", model.UsuarioCrea);

                int newId = Convert.ToInt32(await ins.ExecuteScalarAsync());
                if (model.ImagenPlaca != null && model.ImagenPlaca.Length > 0)
                    await InsertarImagenAsync(conn, tx, newId, model.ImagenPlaca, "PLACA", 1);
                if (model.Fotografias != null) { int orden = 1; foreach (var f in model.Fotografias) if (f.Length > 0) await InsertarImagenAsync(conn, tx, newId, f, "FOTOGRAFIA", orden++); }

                await tx.CommitAsync();
                return Ok(new { success = true, message = "Repotenciación creada exitosamente", id = newId });
            }
            catch (Exception ex) { if (tx != null) await tx.RollbackAsync(); return BadRequest(new { success = false, message = $"Error al crear: {ex.Message}" }); }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // GET POR USUARIO  →  GET api/RepotenciacionCajas/usuario/{usuarioId}
        // ============================================================
        [HttpGet("usuario/{usuarioId}")]
        public async Task<IActionResult> GetByUsuario(
            int usuarioId,
            [FromQuery] string? estado = null, [FromQuery] string? tipo = null,
            [FromQuery] string? busqueda = null,
            [FromQuery] DateTime? fechaDesde = null, [FromQuery] DateTime? fechaHasta = null)
        {
            NpgsqlConnection? conn1 = null; NpgsqlConnection? conn = null;
            try
            {
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();
                var userCheck = new NpgsqlCommand("SELECT id, nombre_usuario FROM usuarios WHERE id = @id", conn1);
                userCheck.Parameters.AddWithValue("@id", usuarioId);
                string? nombreUsuario = null;
                using var userReader = await userCheck.ExecuteReaderAsync();
                if (!await userReader.ReadAsync()) return NotFound(new { success = false, message = $"No existe el usuario con ID: {usuarioId}" });
                nombreUsuario = userReader.IsDBNull(1) ? null : userReader.GetString(1);
                await userReader.CloseAsync(); await conn1.CloseAsync();

                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var sql = @"
                    SELECT r.id, r.agencia, r.modelo, r.serie, r.cliente,
                        r.orden_trabajo, r.guia_remision,
                        r.agencia_dif, r.modelo_dif, r.serie_dif, r.cliente_dif,
                        r.orden_trabajo_dif, r.guia_remision_dif,
                        r.estado::text, r.fecha_ingreso, r.fecha_entrega,
                        r.observaciones, r.tutorial_url, r.usuario_crea,
                        r.mecanico_id, r.fecha_asignacion,
                        r.fecha_creacion, r.fecha_actualizacion,
                        p.id AS placa_id, p.nombre_archivo_original AS placa_nombre,
                        p.url_publica AS placa_url, p.ruta_archivo AS placa_ruta,
                        p.mime_type AS placa_mime, p.tamanio_bytes AS placa_tamano, p.fecha_subida AS placa_fecha
                    FROM repotenciacion_cajas r
                    LEFT JOIN repotenciacion_imagenes p ON p.repotenciacion_id = r.id AND p.tipo = 'PLACA'
                    WHERE r.usuario_crea = @usuarioId";

                var cmd = new NpgsqlCommand(); cmd.Connection = conn;
                cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

                if (!string.IsNullOrWhiteSpace(estado)) { sql += " AND r.estado::text = @estado"; cmd.Parameters.AddWithValue("@estado", estado.ToUpper()); }
                if (tipo == "CAJA") sql += " AND r.agencia_dif IS NULL";
                else if (tipo == "DIFERENCIAL") sql += " AND r.agencia_dif IS NOT NULL";
                if (!string.IsNullOrWhiteSpace(busqueda)) { sql += @" AND (r.agencia ILIKE @busqueda OR r.modelo ILIKE @busqueda OR r.serie ILIKE @busqueda OR r.cliente ILIKE @busqueda OR r.orden_trabajo ILIKE @busqueda OR r.agencia_dif ILIKE @busqueda)"; cmd.Parameters.AddWithValue("@busqueda", $"%{busqueda}%"); }
                if (fechaDesde.HasValue) { sql += " AND r.fecha_ingreso >= @fechaDesde"; cmd.Parameters.AddWithValue("@fechaDesde", fechaDesde.Value); }
                if (fechaHasta.HasValue) { sql += " AND r.fecha_ingreso <= @fechaHasta"; cmd.Parameters.AddWithValue("@fechaHasta", fechaHasta.Value); }
                sql += " ORDER BY r.fecha_creacion DESC";
                cmd.CommandText = sql;

                var reader = await cmd.ExecuteReaderAsync();
                var result = new List<RepotenciacionCajaDto>();

                while (await reader.ReadAsync())
                {
                    var mecId = reader.IsDBNull(reader.GetOrdinal("mecanico_id")) ? (int?)null : reader.GetInt32("mecanico_id");
                    var dto = new RepotenciacionCajaDto
                    {
                        Id = reader.GetInt32("id"),
                        Agencia = reader.GetString("agencia"),
                        Modelo = reader.GetString("modelo"),
                        Serie = reader.GetString("serie"),
                        Cliente = reader.GetString("cliente"),
                        OrdenTrabajo = reader.GetString("orden_trabajo"),
                        GuiaRemision = reader.GetString("guia_remision"),
                        AgenciaDif = reader.IsDBNull(reader.GetOrdinal("agencia_dif")) ? null : reader.GetString("agencia_dif"),
                        ModeloDif = reader.IsDBNull(reader.GetOrdinal("modelo_dif")) ? null : reader.GetString("modelo_dif"),
                        SerieDif = reader.IsDBNull(reader.GetOrdinal("serie_dif")) ? null : reader.GetString("serie_dif"),
                        ClienteDif = reader.IsDBNull(reader.GetOrdinal("cliente_dif")) ? null : reader.GetString("cliente_dif"),
                        OrdenTrabajoDif = reader.IsDBNull(reader.GetOrdinal("orden_trabajo_dif")) ? null : reader.GetString("orden_trabajo_dif"),
                        GuiaRemisionDif = reader.IsDBNull(reader.GetOrdinal("guia_remision_dif")) ? null : reader.GetString("guia_remision_dif"),
                        Estado = reader.GetString("estado"),
                        FechaIngreso = reader.IsDBNull(reader.GetOrdinal("fecha_ingreso")) ? null : reader.GetDateTime("fecha_ingreso"),
                        FechaEntrega = reader.IsDBNull(reader.GetOrdinal("fecha_entrega")) ? null : reader.GetDateTime("fecha_entrega"),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                        TutorialUrl = reader.IsDBNull(reader.GetOrdinal("tutorial_url")) ? null : reader.GetString("tutorial_url"),
                        UsuarioCrea = reader.GetInt32("usuario_crea"),
                        UsuariocreaNombre = nombreUsuario,
                        MecanicoId = mecId,
                        FechaAsignacion = reader.IsDBNull(reader.GetOrdinal("fecha_asignacion")) ? null : reader.GetDateTime("fecha_asignacion"),
                        FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? null : reader.GetDateTime("fecha_creacion"),
                        FechaActualizacion = reader.IsDBNull(reader.GetOrdinal("fecha_actualizacion")) ? null : reader.GetDateTime("fecha_actualizacion"),
                    };
                    if (!reader.IsDBNull(reader.GetOrdinal("placa_id")))
                        dto.ImagenPlaca = new ImagenRepotenciacionDto
                        {
                            Id = reader.GetInt32("placa_id"),
                            Tipo = "PLACA",
                            NombreArchivo = reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre"),
                            Url = BuildImageUrl(reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre")),
                            MimeType = reader.IsDBNull(reader.GetOrdinal("placa_mime")) ? "" : reader.GetString("placa_mime"),
                            TamanioBytes = reader.IsDBNull(reader.GetOrdinal("placa_tamano")) ? 0 : reader.GetInt32("placa_tamano"),
                            FechaSubida = reader.IsDBNull(reader.GetOrdinal("placa_fecha")) ? DateTime.MinValue : reader.GetDateTime("placa_fecha")
                        };
                    result.Add(dto);
                }

                await reader.CloseAsync();
                await CargarFotografiasAsync(conn, result);
                return Ok(new { success = true, usuarioId, usuarioNombre = nombreUsuario, total = result.Count, data = result });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }

        // ============================================================
        // PUT  →  PUT api/RepotenciacionCajas/{id}
        // ============================================================
        [HttpPut("{id}")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Update(int id, [FromForm] RepotenciacionCajaRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (model.ImagenPlaca != null) { var e = ValidarImagen(model.ImagenPlaca); if (e != null) return BadRequest(new { success = false, message = e }); }
            if (model.Fotografias != null)
            {
                if (model.Fotografias.Count > 4) return BadRequest(new { success = false, message = "Máximo 4 fotografías." });
                foreach (var f in model.Fotografias) { var e = ValidarImagen(f); if (e != null) return BadRequest(new { success = false, message = e }); }
            }

            NpgsqlConnection? conn = null; NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString); await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0) { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No se encontró ID: {id}" }); }

                var upd = new NpgsqlCommand(@"
                    UPDATE repotenciacion_cajas SET
                        agencia=@agencia, modelo=@modelo, serie=@serie, cliente=@cliente,
                        orden_trabajo=@ordenTrabajo, guia_remision=@guiaRemision,
                        agencia_dif=@agenciaDif, modelo_dif=@modeloDif, serie_dif=@serieDif,
                        cliente_dif=@clienteDif, orden_trabajo_dif=@ordenTrabajoDif, guia_remision_dif=@guiaRemisionDif,
                        estado=@estado::estado_repotenciacion,
                        fecha_ingreso=@fechaIngreso, fecha_entrega=@fechaEntrega,
                        observaciones=@observaciones, tutorial_url=@tutorialUrl
                    WHERE id=@id", conn, tx);
                upd.Parameters.AddWithValue("@agencia", model.Agencia);
                upd.Parameters.AddWithValue("@modelo", model.Modelo);
                upd.Parameters.AddWithValue("@serie", model.Serie);
                upd.Parameters.AddWithValue("@cliente", model.Cliente);
                upd.Parameters.AddWithValue("@ordenTrabajo", model.OrdenTrabajo);
                upd.Parameters.AddWithValue("@guiaRemision", model.GuiaRemision);
                upd.Parameters.AddWithValue("@agenciaDif", model.AgenciaDif ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@modeloDif", model.ModeloDif ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@serieDif", model.SerieDif ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@clienteDif", model.ClienteDif ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@ordenTrabajoDif", model.OrdenTrabajoDif ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@guiaRemisionDif", model.GuiaRemisionDif ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@estado", model.Estado.ToUpper());
                upd.Parameters.AddWithValue("@fechaIngreso", model.FechaIngreso ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@fechaEntrega", model.FechaEntrega ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@observaciones", model.Observaciones ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@tutorialUrl", model.TutorialUrl ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@id", id);
                await upd.ExecuteNonQueryAsync();

                if (model.ImagenPlaca != null && model.ImagenPlaca.Length > 0) { await EliminarImagenesTipoAsync(conn, tx, id, "PLACA"); await InsertarImagenAsync(conn, tx, id, model.ImagenPlaca, "PLACA", 1); }
                if (model.Fotografias != null && model.Fotografias.Count > 0) { await EliminarImagenesTipoAsync(conn, tx, id, "FOTOGRAFIA"); int orden = 1; foreach (var f in model.Fotografias) if (f.Length > 0) await InsertarImagenAsync(conn, tx, id, f, "FOTOGRAFIA", orden++); }

                await tx.CommitAsync();
                return Ok(new { success = true, message = "Repotenciación actualizada exitosamente", id });
            }
            catch (Exception ex) { if (tx != null) await tx.RollbackAsync(); return BadRequest(new { success = false, message = $"Error al actualizar: {ex.Message}" }); }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // POST IMÁGENES / GET IMAGEN / GET IMÁGENES / DELETE / DELETE IMAGEN
        // (sin cambios respecto a versión anterior)
        // ============================================================

        [HttpPost("imagenes")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> SubirImagenes([FromForm] RepotenciacionImagenesRequest model)
        {
            if (model.RepotenciacionId <= 0) return BadRequest(new { success = false, message = "ID inválido." });
            if (model.ImagenPlaca == null && (model.Fotografias == null || model.Fotografias.Count == 0)) return BadRequest(new { success = false, message = "Envíe al menos una imagen." });
            if (model.Fotografias != null && model.Fotografias.Count != 4) return BadRequest(new { success = false, message = "Debe enviar exactamente 4 fotografías." });
            if (model.ImagenPlaca != null) { var e = ValidarImagen(model.ImagenPlaca); if (e != null) return BadRequest(new { success = false, message = e }); }
            if (model.Fotografias != null) foreach (var f in model.Fotografias) { var e = ValidarImagen(f); if (e != null) return BadRequest(new { success = false, message = e }); }

            NpgsqlConnection? conn = null; NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString); await conn.OpenAsync();
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn);
                chk.Parameters.AddWithValue("@id", model.RepotenciacionId);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0) return NotFound(new { success = false, message = $"No existe la repotenciación {model.RepotenciacionId}." });
                tx = await conn.BeginTransactionAsync();
                if (model.ImagenPlaca != null && model.ImagenPlaca.Length > 0) { await EliminarImagenesTipoAsync(conn, tx, model.RepotenciacionId, "PLACA"); await InsertarImagenAsync(conn, tx, model.RepotenciacionId, model.ImagenPlaca, "PLACA", 1); }
                if (model.Fotografias != null && model.Fotografias.Count > 0) { await EliminarImagenesTipoAsync(conn, tx, model.RepotenciacionId, "FOTOGRAFIA"); int orden = 1; foreach (var f in model.Fotografias) if (f.Length > 0) await InsertarImagenAsync(conn, tx, model.RepotenciacionId, f, "FOTOGRAFIA", orden++); }
                await tx.CommitAsync();
                return Ok(new { success = true, message = "Imágenes subidas exitosamente.", repotenciacionId = model.RepotenciacionId });
            }
            catch (Exception ex) { if (tx != null) await tx.RollbackAsync(); return BadRequest(new { success = false, message = $"Error al subir imágenes: {ex.Message}" }); }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        [HttpGet("imagen/{nombreArchivo}")]
        public IActionResult GetImagen(string nombreArchivo)
        {
            var nombre = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombre)) return BadRequest("Nombre inválido.");
            var path = Path.Combine(_uploadPathFisico, nombre);
            if (!System.IO.File.Exists(path)) return NotFound($"Imagen no encontrada: {nombre}");
            Response.Headers["ngrok-skip-browser-warning"] = "true";
            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return File(System.IO.File.OpenRead(path), DetermineContentType(nombre));
        }

        [HttpGet("{id}/imagenes")]
        public async Task<IActionResult> GetImagenes(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString); await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(@"SELECT id, tipo::text, nombre_archivo_original, url_publica, ruta_archivo, mime_type, tamanio_bytes, orden, fecha_subida FROM repotenciacion_imagenes WHERE repotenciacion_id = @id ORDER BY tipo, orden", conn);
                cmd.Parameters.AddWithValue("@id", id);
                await using var reader = await cmd.ExecuteReaderAsync();
                var imagenes = new List<ImagenRepotenciacionDto>();
                while (await reader.ReadAsync())
                {
                    var nombre = reader.IsDBNull(reader.GetOrdinal("nombre_archivo_original")) ? "" : reader.GetString("nombre_archivo_original");
                    imagenes.Add(new ImagenRepotenciacionDto { Id = reader.GetInt32("id"), Tipo = reader.GetString("tipo"), NombreArchivo = nombre, Url = BuildImageUrl(nombre), MimeType = reader.IsDBNull(reader.GetOrdinal("mime_type")) ? "" : reader.GetString("mime_type"), TamanioBytes = reader.IsDBNull(reader.GetOrdinal("tamanio_bytes")) ? 0 : reader.GetInt32("tamanio_bytes"), Orden = reader.IsDBNull(reader.GetOrdinal("orden")) ? 0 : reader.GetInt16("orden"), FechaSubida = reader.GetDateTime("fecha_subida") });
                }
                return Ok(new { success = true, repotenciacionId = id, total = imagenes.Count, imagenPlaca = imagenes.Find(i => i.Tipo == "PLACA"), fotografias = imagenes.FindAll(i => i.Tipo == "FOTOGRAFIA") });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            NpgsqlConnection? conn = null; NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString); await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0) { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No se encontró ID: {id}" }); }
                var imgCmd = new NpgsqlCommand("SELECT nombre_archivo_original FROM repotenciacion_imagenes WHERE repotenciacion_id = @id", conn, tx);
                imgCmd.Parameters.AddWithValue("@id", id);
                var archivos = new List<string>();
                await using (var r = await imgCmd.ExecuteReaderAsync()) while (await r.ReadAsync()) if (!r.IsDBNull(0)) archivos.Add(r.GetString(0));
                var del = new NpgsqlCommand("DELETE FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                del.Parameters.AddWithValue("@id", id);
                await del.ExecuteNonQueryAsync();
                await tx.CommitAsync();
                foreach (var a in archivos) { var fp = Path.Combine(_uploadPathFisico, a); if (System.IO.File.Exists(fp)) System.IO.File.Delete(fp); }
                return Ok(new { success = true, message = "Repotenciación eliminada exitosamente.", id });
            }
            catch (Exception ex) { if (tx != null) await tx.RollbackAsync(); return BadRequest(new { success = false, message = $"Error al eliminar: {ex.Message}" }); }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        [HttpDelete("imagenes/{imagenId}")]
        public async Task<IActionResult> DeleteImagen(int imagenId)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString); await conn.OpenAsync();
                var sel = new NpgsqlCommand("SELECT nombre_archivo_original FROM repotenciacion_imagenes WHERE id = @id", conn);
                sel.Parameters.AddWithValue("@id", imagenId);
                var nombreArchivo = (await sel.ExecuteScalarAsync()) as string;
                if (nombreArchivo == null) return NotFound(new { success = false, message = $"No se encontró la imagen con ID: {imagenId}" });
                var del = new NpgsqlCommand("DELETE FROM repotenciacion_imagenes WHERE id = @id", conn);
                del.Parameters.AddWithValue("@id", imagenId);
                await del.ExecuteNonQueryAsync();
                var fp = Path.Combine(_uploadPathFisico, nombreArchivo);
                if (System.IO.File.Exists(fp)) System.IO.File.Delete(fp);
                return Ok(new { success = true, message = "Imagen eliminada exitosamente.", imagenId });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error al eliminar imagen: {ex.Message}" }); }
        }

        // ============================================================
        // HELPERS PRIVADOS DE BD
        // ============================================================

        private async Task InsertarImagenAsync(NpgsqlConnection conn, NpgsqlTransaction tx,
            int repotenciacionId, IFormFile image, string tipo, int orden)
        {
            var (fileName, rutaBD) = await GuardarImagenAsync(image);
            var cmd = new NpgsqlCommand(@"
                INSERT INTO repotenciacion_imagenes
                    (repotenciacion_id, tipo, ruta_archivo, url_publica, mime_type, nombre_archivo_original, tamanio_bytes, orden, fecha_subida)
                VALUES
                    (@repId, @tipo::tipo_imagen_repotenciacion, @ruta, @url, @mime, @nombre, @tamano, @orden, NOW())", conn, tx);
            cmd.Parameters.AddWithValue("@repId", repotenciacionId);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@ruta", rutaBD);
            cmd.Parameters.AddWithValue("@url", rutaBD);
            cmd.Parameters.AddWithValue("@mime", image.ContentType);
            cmd.Parameters.AddWithValue("@nombre", fileName);
            cmd.Parameters.AddWithValue("@tamano", (int)image.Length);
            cmd.Parameters.AddWithValue("@orden", orden);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task EliminarImagenesTipoAsync(NpgsqlConnection conn, NpgsqlTransaction tx,
            int repotenciacionId, string tipo)
        {
            var sel = new NpgsqlCommand(@"SELECT nombre_archivo_original FROM repotenciacion_imagenes WHERE repotenciacion_id = @id AND tipo::text = @tipo", conn, tx);
            sel.Parameters.AddWithValue("@id", repotenciacionId);
            sel.Parameters.AddWithValue("@tipo", tipo);
            var archivos = new List<string>();
            await using (var r = await sel.ExecuteReaderAsync()) while (await r.ReadAsync()) if (!r.IsDBNull(0)) archivos.Add(r.GetString(0));
            var del = new NpgsqlCommand(@"DELETE FROM repotenciacion_imagenes WHERE repotenciacion_id = @id AND tipo::text = @tipo", conn, tx);
            del.Parameters.AddWithValue("@id", repotenciacionId);
            del.Parameters.AddWithValue("@tipo", tipo);
            await del.ExecuteNonQueryAsync();
            foreach (var a in archivos) { var fp = Path.Combine(_uploadPathFisico, a); if (System.IO.File.Exists(fp)) System.IO.File.Delete(fp); }
        }

        private async Task CargarFotografiasAsync(NpgsqlConnection conn, List<RepotenciacionCajaDto> dtos)
        {
            if (dtos.Count == 0) return;
            var ids = string.Join(",", dtos.ConvertAll(d => d.Id));
            await using var cmd = new NpgsqlCommand($@"
                SELECT repotenciacion_id, id, nombre_archivo_original, mime_type, tamanio_bytes, orden, fecha_subida
                FROM repotenciacion_imagenes
                WHERE repotenciacion_id IN ({ids}) AND tipo = 'FOTOGRAFIA'
                ORDER BY repotenciacion_id, orden", conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            var map = new Dictionary<int, RepotenciacionCajaDto>();
            foreach (var d in dtos) map[d.Id] = d;
            while (await reader.ReadAsync())
            {
                var repId = reader.GetInt32("repotenciacion_id");
                var nombre = reader.IsDBNull(reader.GetOrdinal("nombre_archivo_original")) ? "" : reader.GetString("nombre_archivo_original");
                if (map.TryGetValue(repId, out var dto))
                    dto.Fotografias.Add(new ImagenRepotenciacionDto
                    {
                        Id = reader.GetInt32("id"),
                        Tipo = "FOTOGRAFIA",
                        NombreArchivo = nombre,
                        Url = BuildImageUrl(nombre),
                        MimeType = reader.IsDBNull(reader.GetOrdinal("mime_type")) ? "" : reader.GetString("mime_type"),
                        TamanioBytes = reader.IsDBNull(reader.GetOrdinal("tamanio_bytes")) ? 0 : reader.GetInt32("tamanio_bytes"),
                        Orden = reader.IsDBNull(reader.GetOrdinal("orden")) ? 0 : reader.GetInt16("orden"),
                        FechaSubida = reader.GetDateTime("fecha_subida")
                    });
            }
        }

        // ============================================================
        // GET TRABAJOS ASIGNADOS AL MECÁNICO
        // GET api/RepotenciacionCajas/mecanico/{mecanicoId}/asignadas
        // ============================================================
        [HttpGet("mecanico/{mecanicoId}/asignadas")]
        public async Task<IActionResult> GetAsignadasMecanico(
            int mecanicoId,
            [FromQuery] string? estado = null,
            [FromQuery] string? busqueda = null,
            [FromQuery] DateTime? fechaDesde = null,
            [FromQuery] DateTime? fechaHasta = null)
        {
            NpgsqlConnection? conn1 = null;
            NpgsqlConnection? conn = null;
            try
            {
                // Verificar que el mecánico existe
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();

                var chkMec = new NpgsqlCommand(
                    "SELECT nombre_usuario FROM usuarios WHERE id = @id", conn1);
                chkMec.Parameters.AddWithValue("@id", mecanicoId);
                var nombreMecanico = (await chkMec.ExecuteScalarAsync()) as string;

                if (nombreMecanico == null)
                    return NotFound(new { success = false, message = $"No existe el mecánico con ID: {mecanicoId}" });

                await conn1.CloseAsync();

                // Consulta principal
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var sql = @"
            SELECT
                r.id, r.agencia, r.modelo, r.serie, r.cliente,
                r.orden_trabajo, r.guia_remision,
                r.agencia_dif, r.modelo_dif, r.serie_dif, r.cliente_dif,
                r.orden_trabajo_dif, r.guia_remision_dif,
                r.estado::text, r.fecha_ingreso, r.fecha_entrega,
                r.observaciones, r.tutorial_url,
                r.usuario_crea,
                r.mecanico_id, r.fecha_asignacion,
                r.fecha_creacion, r.fecha_actualizacion,
                -- placa
                p.id AS placa_id, p.nombre_archivo_original AS placa_nombre,
                p.url_publica AS placa_url, p.ruta_archivo AS placa_ruta,
                p.mime_type AS placa_mime, p.tamanio_bytes AS placa_tamano,
                p.fecha_subida AS placa_fecha,
                -- recepción
                rec.id               AS rec_id,
                rec.fecha_recepcion,
                rec.recibido_por_id,
                rec.recibido_por_nombre,
                rec.condicion_fisica,
                rec.observaciones    AS rec_observaciones,
                rec.created_at       AS rec_created_at
            FROM repotenciacion_cajas r
            LEFT JOIN repotenciacion_imagenes p
                ON p.repotenciacion_id = r.id AND p.tipo = 'PLACA'
            LEFT JOIN repotenciacion_recepciones rec
                ON rec.repotenciacion_id = r.id
            WHERE r.mecanico_id = @mecanicoId";

                var cmd = new NpgsqlCommand();
                cmd.Connection = conn;
                cmd.Parameters.AddWithValue("@mecanicoId", mecanicoId);

                if (!string.IsNullOrWhiteSpace(estado))
                {
                    sql += " AND r.estado::text = @estado";
                    cmd.Parameters.AddWithValue("@estado", estado.ToUpper());
                }
                if (!string.IsNullOrWhiteSpace(busqueda))
                {
                    sql += @" AND (r.agencia ILIKE @busqueda OR r.modelo ILIKE @busqueda OR
                         r.serie ILIKE @busqueda OR r.cliente ILIKE @busqueda OR
                         r.orden_trabajo ILIKE @busqueda)";
                    cmd.Parameters.AddWithValue("@busqueda", $"%{busqueda}%");
                }
                if (fechaDesde.HasValue)
                {
                    sql += " AND r.fecha_ingreso >= @fechaDesde";
                    cmd.Parameters.AddWithValue("@fechaDesde", fechaDesde.Value);
                }
                if (fechaHasta.HasValue)
                {
                    sql += " AND r.fecha_ingreso <= @fechaHasta";
                    cmd.Parameters.AddWithValue("@fechaHasta", fechaHasta.Value);
                }

                sql += " ORDER BY r.fecha_asignacion DESC";
                cmd.CommandText = sql;

                var reader = await cmd.ExecuteReaderAsync();
                var result = new List<RepotenciacionCajaDto>();

                while (await reader.ReadAsync())
                {
                    var dto = new RepotenciacionCajaDto
                    {
                        Id = reader.GetInt32("id"),
                        Agencia = reader.GetString("agencia"),
                        Modelo = reader.GetString("modelo"),
                        Serie = reader.GetString("serie"),
                        Cliente = reader.GetString("cliente"),
                        OrdenTrabajo = reader.GetString("orden_trabajo"),
                        GuiaRemision = reader.GetString("guia_remision"),
                        AgenciaDif = reader.IsDBNull(reader.GetOrdinal("agencia_dif")) ? null : reader.GetString("agencia_dif"),
                        ModeloDif = reader.IsDBNull(reader.GetOrdinal("modelo_dif")) ? null : reader.GetString("modelo_dif"),
                        SerieDif = reader.IsDBNull(reader.GetOrdinal("serie_dif")) ? null : reader.GetString("serie_dif"),
                        ClienteDif = reader.IsDBNull(reader.GetOrdinal("cliente_dif")) ? null : reader.GetString("cliente_dif"),
                        OrdenTrabajoDif = reader.IsDBNull(reader.GetOrdinal("orden_trabajo_dif")) ? null : reader.GetString("orden_trabajo_dif"),
                        GuiaRemisionDif = reader.IsDBNull(reader.GetOrdinal("guia_remision_dif")) ? null : reader.GetString("guia_remision_dif"),
                        Estado = reader.GetString("estado"),
                        FechaIngreso = reader.IsDBNull(reader.GetOrdinal("fecha_ingreso")) ? null : reader.GetDateTime("fecha_ingreso"),
                        FechaEntrega = reader.IsDBNull(reader.GetOrdinal("fecha_entrega")) ? null : reader.GetDateTime("fecha_entrega"),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                        TutorialUrl = reader.IsDBNull(reader.GetOrdinal("tutorial_url")) ? null : reader.GetString("tutorial_url"),
                        UsuarioCrea = reader.GetInt32("usuario_crea"),
                        MecanicoId = mecanicoId,
                        MecanicoNombre = nombreMecanico,
                        FechaAsignacion = reader.IsDBNull(reader.GetOrdinal("fecha_asignacion")) ? null : reader.GetDateTime("fecha_asignacion"),
                        FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? null : reader.GetDateTime("fecha_creacion"),
                        FechaActualizacion = reader.IsDBNull(reader.GetOrdinal("fecha_actualizacion")) ? null : reader.GetDateTime("fecha_actualizacion"),
                    };

                    // Placa
                    if (!reader.IsDBNull(reader.GetOrdinal("placa_id")))
                        dto.ImagenPlaca = new ImagenRepotenciacionDto
                        {
                            Id = reader.GetInt32("placa_id"),
                            Tipo = "PLACA",
                            NombreArchivo = reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre"),
                            Url = BuildImageUrl(reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre")),
                            MimeType = reader.IsDBNull(reader.GetOrdinal("placa_mime")) ? "" : reader.GetString("placa_mime"),
                            TamanioBytes = reader.IsDBNull(reader.GetOrdinal("placa_tamano")) ? 0 : reader.GetInt32("placa_tamano"),
                            FechaSubida = reader.IsDBNull(reader.GetOrdinal("placa_fecha")) ? DateTime.MinValue : reader.GetDateTime("placa_fecha")
                        };

                    // Recepción
                    if (!reader.IsDBNull(reader.GetOrdinal("rec_id")))
                        dto.Recepcion = new RecepcionRepotenciacionDto
                        {
                            Id = reader.GetInt32("rec_id"),
                            RepotenciacionId = dto.Id,
                            FechaRecepcion = reader.GetDateTime("fecha_recepcion"),
                            RecibidoPorId = reader.GetInt32("recibido_por_id"),
                            RecibidoPorNombre = reader.IsDBNull(reader.GetOrdinal("recibido_por_nombre")) ? null : reader.GetString("recibido_por_nombre"),
                            CondicionFisica = reader.GetString("condicion_fisica"),
                            Observaciones = reader.IsDBNull(reader.GetOrdinal("rec_observaciones")) ? null : reader.GetString("rec_observaciones"),
                            CreatedAt = reader.GetDateTime("rec_created_at"),
                        };

                    result.Add(dto);
                }

                await reader.CloseAsync();
                await CargarFotografiasAsync(conn, result);

                return Ok(new
                {
                    success = true,
                    mecanicoId,
                    mecanicoNombre = nombreMecanico,
                    total = result.Count,
                    pendientes = result.Count(r => r.Estado == "PENDIENTE"),
                    enProceso = result.Count(r => r.Estado == "EN_PROCESO"),
                    completados = result.Count(r => r.Estado == "COMPLETADO"),
                    data = result
                });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }



        // ============================================================
        // PUT CAMBIAR ESTADO
        // PUT api/RepotenciacionCajas/{id}/estado
        // Body: { "estado": "COMPLETADO", "observaciones": "..." }
        // ============================================================
        [HttpPut("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] CambiarEstadoRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var chk = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                {
                    await tx.RollbackAsync();
                    return NotFound(new { success = false, message = $"No se encontró la repotenciación con ID: {id}" });
                }

                var upd = new NpgsqlCommand(@"
            UPDATE repotenciacion_cajas SET
                estado = @estado::estado_repotenciacion,
                observaciones = COALESCE(@observaciones, observaciones),
                fecha_actualizacion = NOW()
            WHERE id = @id", conn, tx);

                upd.Parameters.AddWithValue("@estado", model.Estado.ToUpper());
                upd.Parameters.AddWithValue("@observaciones", model.Observaciones ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@id", id);
                await upd.ExecuteNonQueryAsync();
                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Estado actualizado a {model.Estado.ToUpper()}.",
                    repotenciacionId = id,
                    nuevoEstado = model.Estado.ToUpper()
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al cambiar estado: {ex.Message}" });
            }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // GET ESTADÍSTICAS DEL MECÁNICO
        // GET api/RepotenciacionCajas/mecanico/{mecanicoId}/estadisticas
        // ============================================================
        [HttpGet("mecanico/{mecanicoId}/estadisticas")]
        public async Task<IActionResult> GetEstadisticasMecanico(int mecanicoId)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                await using var cmd = new NpgsqlCommand(@"
            SELECT
                COUNT(*)                                                    AS total,
                COUNT(*) FILTER (WHERE estado = 'PENDIENTE')               AS pendientes,
                COUNT(*) FILTER (WHERE estado = 'EN_PROCESO')              AS en_proceso,
                COUNT(*) FILTER (WHERE estado = 'COMPLETADO')              AS completados,
                COUNT(*) FILTER (WHERE estado = 'ENTREGADO')               AS entregados,
                COUNT(*) FILTER (WHERE agencia_dif IS NULL)                AS cajas_cambio,
                COUNT(*) FILTER (WHERE agencia_dif IS NOT NULL)            AS diferenciales
            FROM repotenciacion_cajas
            WHERE mecanico_id = @mecanicoId", conn);

                cmd.Parameters.AddWithValue("@mecanicoId", mecanicoId);
                await using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return Ok(new { success = true, total = 0 });

                return Ok(new
                {
                    success = true,
                    mecanicoId,
                    total = reader.GetInt64(0),
                    pendientes = reader.GetInt64(1),
                    enProceso = reader.GetInt64(2),
                    completados = reader.GetInt64(3),
                    entregados = reader.GetInt64(4),
                    cajasCambio = reader.GetInt64(5),
                    diferenciales = reader.GetInt64(6)
                });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }


        [HttpGet("{id}/detalle-movil")]
        public Task<IActionResult> GetDetalleMobil(int id) => GetById(id);

        // ============================================================
        // PUT ESTADO MÓVIL  →  PUT api/RepotenciacionCajas/{id}/estado-movil
        // Alias de CambiarEstado, compatible con el service Angular.
        // ============================================================
        [HttpPut("{id}/estado-movil")]
        public Task<IActionResult> CambiarEstadoMovil(int id, [FromBody] CambiarEstadoRequest model)
            => CambiarEstado(id, model);

        // ============================================================
        // POST IMAGEN MÓVIL  →  POST api/RepotenciacionCajas/{id}/imagenes-movil
        // Sube una imagen del flujo móvil (DESARME, REPARACION, ENTREGA).
        // ============================================================
        [HttpPost("{id}/imagenes-movil")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> SubirImagenMovil(int id, [FromForm] ImagenMovilRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var tiposPermitidos = new[] { "RECEPCION", "DESARME", "REPARACION", "ENTREGA" };
            if (!Array.Exists(tiposPermitidos, t => t == model.Tipo.ToUpper()))
                return BadRequest(new { success = false, message = "Tipo inválido. Use DESARME, REPARACION o ENTREGA." });

            var validacion = ValidarImagen(model.Archivo);
            if (validacion != null) return BadRequest(new { success = false, message = validacion });

            NpgsqlConnection? conn = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                // Verificar que existe la repotenciación
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                    return NotFound(new { success = false, message = $"No existe la repotenciación {id}." });

                var (fileName, rutaBD) = await GuardarImagenAsync(model.Archivo);

                // Calcular orden (siguiente disponible para ese tipo)
                var ordenCmd = new NpgsqlCommand(
                    "SELECT COALESCE(MAX(orden), 0) + 1 FROM repotenciacion_imagenes_movil WHERE repotenciacion_id = @id AND tipo::text = @tipo",
                    conn);
                ordenCmd.Parameters.AddWithValue("@id", id);
                ordenCmd.Parameters.AddWithValue("@tipo", model.Tipo.ToUpper());
                int orden = Convert.ToInt32(await ordenCmd.ExecuteScalarAsync());

                var ins = new NpgsqlCommand(@"
            INSERT INTO repotenciacion_imagenes_movil
                (repotenciacion_id, mecanico_id, tipo, nombre_archivo_original,
                 ruta_archivo, url_publica, mime_type, tamanio_bytes, descripcion, orden, fecha_subida)
            VALUES
                (@repId, @mecId, @tipo::tipo_imagen_movil, @nombre,
                 @ruta, @url, @mime, @tamano, @desc, @orden, NOW())
            RETURNING id", conn);

                ins.Parameters.AddWithValue("@repId", id);
                ins.Parameters.AddWithValue("@mecId", model.MecanicoId);
                ins.Parameters.AddWithValue("@tipo", model.Tipo.ToUpper());
                ins.Parameters.AddWithValue("@nombre", fileName);
                ins.Parameters.AddWithValue("@ruta", rutaBD);
                ins.Parameters.AddWithValue("@url", rutaBD);
                ins.Parameters.AddWithValue("@mime", model.Archivo.ContentType);
                ins.Parameters.AddWithValue("@tamano", (int)model.Archivo.Length);
                ins.Parameters.AddWithValue("@desc", model.Descripcion ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@orden", orden);

                int imagenId = Convert.ToInt32(await ins.ExecuteScalarAsync());

                return Ok(new
                {
                    success = true,
                    message = "Imagen subida correctamente.",
                    data = new
                    {
                        imagenId,
                        url = BuildImageUrl(fileName),
                        tipo = model.Tipo.ToUpper(),
                        repotenciacionId = id
                    }
                });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error al subir imagen: {ex.Message}" }); }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // POST DESARME  →  POST api/RepotenciacionCajas/{id}/desarme
        // Registra el inicio/fin del desarme con las piezas encontradas.
        // ============================================================
        // Requiere, arriba del archivo:
        //   using System.Text.Json;
        // (NpgsqlTypes se referencia calificado, no hace falta el using.)

        [HttpPost("{id}/desarme")]
        public async Task<IActionResult> RegistrarDesarme(int id, [FromBody] DesarmeRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                // Verificar repotenciación
                var chk = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                {
                    await tx.RollbackAsync();
                    return NotFound(new { success = false, message = $"No existe la repotenciación {id}." });
                }

                // ── Upsert cabecera del desarme ──────────────────────────────────────
                // Si ya existe un desarme para esta repotenciación, actualiza fecha_fin,
                // observaciones y las observaciones tipificadas. NO toca las piezas.
                //
                // finalizado:
                //   - model.Finalizar = false  → BORRADOR (guardar sin finalizar).
                //   - model.Finalizar = true   → FINALIZADO (dispara la decisión en la app).
                //   El "OR" del ON CONFLICT garantiza que, una vez finalizado, un
                //   borrador posterior NO lo devuelve a estado borrador.
                var upsert = new NpgsqlCommand(@"
    INSERT INTO repotenciacion_desarmes
        (repotenciacion_id, mecanico_id, fecha_inicio, fecha_fin,
         observaciones, finalizado, observaciones_evaluacion)
    VALUES
        (@repId, @mecId, @fechaInicio, @fechaFin,
         @obs, @finalizado, @obsEval)
    ON CONFLICT (repotenciacion_id) DO UPDATE SET
        fecha_fin                = COALESCE(EXCLUDED.fecha_fin, repotenciacion_desarmes.fecha_fin),
        observaciones            = COALESCE(EXCLUDED.observaciones, repotenciacion_desarmes.observaciones),
        observaciones_evaluacion = COALESCE(EXCLUDED.observaciones_evaluacion, repotenciacion_desarmes.observaciones_evaluacion),
        finalizado               = repotenciacion_desarmes.finalizado OR EXCLUDED.finalizado,
        updated_at               = NOW()
    RETURNING id", conn, tx);

                upsert.Parameters.AddWithValue("@repId", id);
                upsert.Parameters.AddWithValue("@mecId", model.MecanicoId);
                upsert.Parameters.AddWithValue("@fechaInicio",
                    string.IsNullOrWhiteSpace(model.FechaInicio)
                        ? (object)DateTime.UtcNow
                        : DateTime.Parse(model.FechaInicio));
                upsert.Parameters.AddWithValue("@fechaFin",
                    string.IsNullOrWhiteSpace(model.FechaFin)
                        ? (object)DBNull.Value
                        : DateTime.Parse(model.FechaFin));
                upsert.Parameters.AddWithValue("@obs",
                    model.Observaciones ?? (object)DBNull.Value);

                // NUEVO: borrador vs finalizado
                upsert.Parameters.AddWithValue("@finalizado", model.Finalizar);

                // NUEVO: observaciones tipificadas + fotos, como JSONB
                var obsEvalJson = (model.ObservacionesEvaluacion != null && model.ObservacionesEvaluacion.Count > 0)
                    ? JsonSerializer.Serialize(model.ObservacionesEvaluacion)
                    : null;
                upsert.Parameters.Add(new NpgsqlParameter("@obsEval", NpgsqlTypes.NpgsqlDbType.Jsonb)
                {
                    Value = (object?)obsEvalJson ?? DBNull.Value
                });

                int desarmeId = Convert.ToInt32(await upsert.ExecuteScalarAsync());

                // ── Acumular piezas (APPEND, no reemplazar) ──────────────────────────
                // Cada llamada AGREGA las piezas nuevas a las ya existentes.
                // Para evitar duplicados exactos (mismo código + nombre), se verifica
                // si ya existe una pieza idéntica antes de insertarla.
                int piezasAgregadas = 0;

                if (model.PiezasEncontradas != null && model.PiezasEncontradas.Count > 0)
                {
                    foreach (var pieza in model.PiezasEncontradas)
                    {
                        // Verificar si ya existe una pieza con el mismo código y nombre
                        // para evitar duplicados en llamadas repetidas con el mismo payload
                        if (!string.IsNullOrWhiteSpace(pieza.Codigo))
                        {
                            var dupCheck = new NpgsqlCommand(@"
                SELECT COUNT(*) FROM repotenciacion_piezas
                WHERE desarme_id = @desarmeId
                  AND codigo = @codigo
                  AND nombre = @nombre", conn, tx);
                            dupCheck.Parameters.AddWithValue("@desarmeId", desarmeId);
                            dupCheck.Parameters.AddWithValue("@codigo", pieza.Codigo);
                            dupCheck.Parameters.AddWithValue("@nombre", pieza.Nombre);

                            if (Convert.ToInt32(await dupCheck.ExecuteScalarAsync()) > 0)
                                continue; // ya existe, saltar
                        }

                        var insPieza = new NpgsqlCommand(@"
            INSERT INTO repotenciacion_piezas
                (desarme_id, codigo, nombre, estado, observaciones, requiere_reemplazo)
            VALUES
                (@desarmeId, @codigo, @nombre, @estado::estado_pieza, @obs, @requiere)",
                            conn, tx);

                        insPieza.Parameters.AddWithValue("@desarmeId", desarmeId);
                        insPieza.Parameters.AddWithValue("@codigo",
                            pieza.Codigo ?? (object)DBNull.Value);
                        insPieza.Parameters.AddWithValue("@nombre", pieza.Nombre);
                        insPieza.Parameters.AddWithValue("@estado", pieza.Estado.ToUpper());
                        insPieza.Parameters.AddWithValue("@obs",
                            pieza.Observaciones ?? (object)DBNull.Value);
                        insPieza.Parameters.AddWithValue("@requiere", pieza.RequiereReemplazo);

                        await insPieza.ExecuteNonQueryAsync();
                        piezasAgregadas++;
                    }
                }

                // ── Contar total de piezas acumuladas ────────────────────────────────
                var countCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM repotenciacion_piezas WHERE desarme_id = @desarmeId",
                    conn, tx);
                countCmd.Parameters.AddWithValue("@desarmeId", desarmeId);
                int totalPiezas = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

                // ── Cambiar estado a DESARMANDO ──────────────────────────────────────
                // No-op si ya está en DESARMANDO. Aplica tanto para borrador como para
                // finalizado: en ambos casos la caja ya está siendo desarmada.
                var updEstado = new NpgsqlCommand(@"
    UPDATE repotenciacion_cajas
    SET estado = 'DESARMANDO'::estado_repotenciacion,
        fecha_actualizacion = NOW()
    WHERE id = @id
      AND estado::text IN ('EN_PROCESO', 'ASIGNADO')", conn, tx);
                updEstado.Parameters.AddWithValue("@id", id);
                await updEstado.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = model.Finalizar
                        ? $"Desarme finalizado. {piezasAgregadas} pieza(s) nueva(s) agregada(s)."
                        : "Borrador de desarme guardado.",
                    desarmeId,
                    repotenciacionId = id,
                    finalizado = model.Finalizar,   // NUEVO: útil para la app
                    piezasAgregadas,
                    totalPiezas                     // cuántas hay en total ahora
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new
                {
                    success = false,
                    message = $"Error al registrar desarme: {ex.Message}"
                });
            }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
            }
        }

        // ============================================================
        // GET DESARME  →  GET api/RepotenciacionCajas/{id}/desarme
        // ============================================================
        [HttpGet("{id}/desarme")]
        public async Task<IActionResult> GetDesarme(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                // Obtener cabecera del desarme
                await using var cmd = new NpgsqlCommand(@"
            SELECT id, repotenciacion_id, mecanico_id, fecha_inicio, fecha_fin, observaciones
            FROM repotenciacion_desarmes
            WHERE repotenciacion_id = @id LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@id", id);
                await using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound(new { success = false, message = "No hay desarme registrado para esta repotenciación." });

                var dto = new DesarmeDto
                {
                    Id = reader.GetInt32("id"),
                    RepotenciacionId = reader.GetInt32("repotenciacion_id"),
                    MecanicoId = reader.GetInt32("mecanico_id"),
                    FechaInicio = reader.GetDateTime("fecha_inicio"),
                    FechaFin = reader.IsDBNull(reader.GetOrdinal("fecha_fin")) ? null : reader.GetDateTime("fecha_fin"),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                };
                int desarmeId = dto.Id;
                await reader.CloseAsync();

                // Piezas
                await using var piezasCmd = new NpgsqlCommand(@"
            SELECT id, codigo, nombre, estado::text, observaciones, requiere_reemplazo
            FROM repotenciacion_piezas WHERE desarme_id = @desarmeId ORDER BY id", conn);
                piezasCmd.Parameters.AddWithValue("@desarmeId", desarmeId);
                await using var piezasReader = await piezasCmd.ExecuteReaderAsync();
                while (await piezasReader.ReadAsync())
                    dto.Piezas.Add(new PiezaDto
                    {
                        Id = piezasReader.GetInt32("id"),
                        Codigo = piezasReader.IsDBNull(piezasReader.GetOrdinal("codigo")) ? null : piezasReader.GetString("codigo"),
                        Nombre = piezasReader.GetString("nombre"),
                        Estado = piezasReader.GetString("estado"),
                        Observaciones = piezasReader.IsDBNull(piezasReader.GetOrdinal("observaciones")) ? null : piezasReader.GetString("observaciones"),
                        RequiereReemplazo = piezasReader.GetBoolean("requiere_reemplazo"),
                    });
                await piezasReader.CloseAsync();

                // Imágenes de desarme
                await using var imgCmd = new NpgsqlCommand(@"
            SELECT id, nombre_archivo_original, descripcion, orden, fecha_subida
            FROM repotenciacion_imagenes_movil
            WHERE repotenciacion_id = @id AND tipo::text = 'DESARME'
            ORDER BY orden", conn);
                imgCmd.Parameters.AddWithValue("@id", id);
                await using var imgReader = await imgCmd.ExecuteReaderAsync();
                while (await imgReader.ReadAsync())
                {
                    var nombre = imgReader.IsDBNull(imgReader.GetOrdinal("nombre_archivo_original")) ? "" : imgReader.GetString("nombre_archivo_original");
                    dto.Imagenes.Add(new ImagenMovilDto
                    {
                        Id = imgReader.GetInt32("id"),
                        Tipo = "DESARME",
                        NombreArchivo = nombre,
                        Url = BuildImageUrl(nombre),
                        Descripcion = imgReader.IsDBNull(imgReader.GetOrdinal("descripcion")) ? null : imgReader.GetString("descripcion"),
                        Orden = imgReader.IsDBNull(imgReader.GetOrdinal("orden")) ? 0 : imgReader.GetInt16("orden"),
                        FechaSubida = imgReader.GetDateTime("fecha_subida"),
                    });
                }

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        // ============================================================
        // POST SOLICITUD REPUESTOS  →  POST api/RepotenciacionCajas/{id}/solicitud-repuestos
        // ============================================================
        // ============================================================
        // POST SOLICITUD REPUESTOS  →  POST api/RepotenciacionCajas/{id}/solicitud-repuestos
        // ============================================================
        [HttpPost("{id}/solicitud-repuestos")]
        public async Task<IActionResult> SolicitarRepuestos(int id, [FromBody] SolicitudRepuestosRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (model.Repuestos == null || model.Repuestos.Count == 0)
                return BadRequest(new { success = false, message = "Debe incluir al menos un repuesto." });

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No existe la repotenciación {id}." }); }

                // Cabecera (ahora con estado explícito)
                var insSolicitud = new NpgsqlCommand(@"
            INSERT INTO repotenciacion_solicitudes_repuestos
                (repotenciacion_id, mecanico_id, estado, observaciones)
            VALUES
                (@repId, @mecId, @estado::estado_solicitud, @obs)
            RETURNING id", conn, tx);
                insSolicitud.Parameters.AddWithValue("@repId", id);
                insSolicitud.Parameters.AddWithValue("@mecId", model.MecanicoId);
                insSolicitud.Parameters.AddWithValue("@estado", "PENDIENTE");
                insSolicitud.Parameters.AddWithValue("@obs", model.Observaciones ?? (object)DBNull.Value);
                int solicitudId = Convert.ToInt32(await insSolicitud.ExecuteScalarAsync());

                // Detalle (ahora con estado explícito)
                foreach (var r in model.Repuestos)
                {
                    var insRep = new NpgsqlCommand(@"
                INSERT INTO repotenciacion_repuestos
                    (solicitud_id, codigo, descripcion, cantidad_solicitada, observaciones, estado)
                VALUES
                    (@solId, @codigo, @desc, @cantidad, @obs, @estado::estado_repuesto)", conn, tx);
                    insRep.Parameters.AddWithValue("@solId", solicitudId);
                    insRep.Parameters.AddWithValue("@codigo", r.Codigo ?? (object)DBNull.Value);
                    insRep.Parameters.AddWithValue("@desc", r.Descripcion);
                    insRep.Parameters.AddWithValue("@cantidad", r.CantidadSolicitada);
                    insRep.Parameters.AddWithValue("@obs", r.Observaciones ?? (object)DBNull.Value);
                    insRep.Parameters.AddWithValue("@estado", "PENDIENTE");
                    await insRep.ExecuteNonQueryAsync();
                }

                var updEstado = new NpgsqlCommand(@"
            UPDATE repotenciacion_cajas SET
                estado = 'ESPERA_REPUESTOS'::estado_repotenciacion,
                fecha_actualizacion = NOW()
            WHERE id = @id", conn, tx);
                updEstado.Parameters.AddWithValue("@id", id);
                await updEstado.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Solicitud de {model.Repuestos.Count} repuesto(s) registrada.",
                    data = new { solicitudId, repotenciacionId = id }
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al solicitar repuestos: {ex.Message}" });
            }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // PUT APROBAR REPUESTOS  →  PUT api/RepotenciacionCajas/{id}/solicitud-repuestos/{solicitudId}/aprobar
        // Flujo admin: actualiza cantidad_aprobada + estado de cada repuesto,
        // recalcula el estado de la solicitud y devuelve la caja a REPARANDO.
        // ============================================================
        [HttpPut("{id}/solicitud-repuestos/{solicitudId}/aprobar")]
        public async Task<IActionResult> AprobarRepuestos(int id, int solicitudId, [FromBody] AprobarRepuestosRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (model.Repuestos == null || model.Repuestos.Count == 0)
                return BadRequest(new { success = false, message = "Debe incluir al menos un repuesto a aprobar." });

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                // Verificar que la solicitud existe y pertenece a la repotenciación
                var chk = new NpgsqlCommand(@"
            SELECT COUNT(*) FROM repotenciacion_solicitudes_repuestos
            WHERE id = @solId AND repotenciacion_id = @repId", conn, tx);
                chk.Parameters.AddWithValue("@solId", solicitudId);
                chk.Parameters.AddWithValue("@repId", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No existe la solicitud {solicitudId} para la repotenciación {id}." }); }

                // Actualizar cada repuesto
                foreach (var r in model.Repuestos)
                {
                    var upd = new NpgsqlCommand(@"
                UPDATE repotenciacion_repuestos SET
                    cantidad_aprobada = @cantAprobada,
                    estado            = @estado::estado_repuesto,
                    observaciones     = COALESCE(@obs, observaciones),
                    updated_at        = NOW()
                WHERE id = @repuestoId AND solicitud_id = @solId", conn, tx);
                    upd.Parameters.AddWithValue("@cantAprobada", r.CantidadAprobada);
                    upd.Parameters.AddWithValue("@estado", r.Estado.ToUpper());
                    upd.Parameters.AddWithValue("@obs", r.Observaciones ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@repuestoId", r.RepuestoId);
                    upd.Parameters.AddWithValue("@solId", solicitudId);
                    await upd.ExecuteNonQueryAsync();
                }

                // Recalcular estado global de la solicitud según sus repuestos
                var estadoCmd = new NpgsqlCommand(@"
            SELECT
                COUNT(*)                                     AS total,
                COUNT(*) FILTER (WHERE estado = 'APROBADO')  AS aprobados,
                COUNT(*) FILTER (WHERE estado = 'RECHAZADO') AS rechazados,
                COUNT(*) FILTER (WHERE estado = 'PENDIENTE') AS pendientes
            FROM repotenciacion_repuestos
            WHERE solicitud_id = @solId", conn, tx);
                estadoCmd.Parameters.AddWithValue("@solId", solicitudId);

                string estadoSolicitud = "PARCIAL";
                await using (var er = await estadoCmd.ExecuteReaderAsync())
                {
                    if (await er.ReadAsync())
                    {
                        long total = er.GetInt64(0), aprobados = er.GetInt64(1),
                             rechazados = er.GetInt64(2), pendientes = er.GetInt64(3);

                        if (pendientes > 0) estadoSolicitud = "PENDIENTE";
                        else if (aprobados == total) estadoSolicitud = "APROBADO";
                        else if (rechazados == total) estadoSolicitud = "RECHAZADO";
                        else estadoSolicitud = "PARCIAL";
                    }
                }

                // Actualizar cabecera de la solicitud
                var updSol = new NpgsqlCommand(@"
            UPDATE repotenciacion_solicitudes_repuestos SET
                estado          = @estado::estado_solicitud,
                fecha_respuesta = NOW(),
                observaciones   = COALESCE(@obs, observaciones)
            WHERE id = @solId", conn, tx);
                updSol.Parameters.AddWithValue("@estado", estadoSolicitud);
                updSol.Parameters.AddWithValue("@obs", model.Observaciones ?? (object)DBNull.Value);
                updSol.Parameters.AddWithValue("@solId", solicitudId);
                await updSol.ExecuteNonQueryAsync();

                // Si la solicitud quedó resuelta, regresar la caja a REPARANDO
                if (estadoSolicitud != "PENDIENTE")
                {
                    var updCaja = new NpgsqlCommand(@"
                UPDATE repotenciacion_cajas SET
                    estado = 'REPARANDO'::estado_repotenciacion,
                    fecha_actualizacion = NOW()
                WHERE id = @id
                  AND estado::text = 'ESPERA_REPUESTOS'", conn, tx);
                    updCaja.Parameters.AddWithValue("@id", id);
                    await updCaja.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Solicitud actualizada. Estado: {estadoSolicitud}.",
                    solicitudId,
                    repotenciacionId = id,
                    estadoSolicitud
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al aprobar repuestos: {ex.Message}" });
            }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }


        // ============================================================
        // GET DISPONIBLES  →  GET api/RepotenciacionCajas/disponibles
        // Cajas sin mecánico asignado (mecanico_id IS NULL).
        // ============================================================
        [HttpGet("disponibles")]
        public async Task<IActionResult> GetDisponibles(
            [FromQuery] string? busqueda = null,
            [FromQuery] string? tipo = null)
        {
            NpgsqlConnection? conn1 = null;
            NpgsqlConnection? conn = null;
            try
            {
                // Diccionario id→nombre (importaciones) para usuario_crea
                conn1 = new NpgsqlConnection(_connectionString2);
                await conn1.OpenAsync();
                var nombresUsuarios = new Dictionary<int, string>();
                using (var ur = await new NpgsqlCommand("SELECT id, nombre_usuario FROM usuarios", conn1).ExecuteReaderAsync())
                {
                    while (await ur.ReadAsync())
                    {
                        var uid = (int)ur.GetInt64(0);
                        if (!ur.IsDBNull(1)) nombresUsuarios[uid] = ur.GetString(1);
                    }
                }
                await conn1.CloseAsync();

                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var sql = @"
            SELECT
                r.id, r.agencia, r.modelo, r.serie, r.cliente,
                r.orden_trabajo, r.guia_remision,
                r.agencia_dif, r.modelo_dif, r.serie_dif, r.cliente_dif,
                r.orden_trabajo_dif, r.guia_remision_dif,
                r.estado::text, r.fecha_ingreso, r.fecha_entrega,
                r.observaciones, r.tutorial_url, r.usuario_crea,
                r.mecanico_id, r.fecha_asignacion,
                r.fecha_creacion, r.fecha_actualizacion,
                p.id AS placa_id, p.nombre_archivo_original AS placa_nombre,
                p.url_publica AS placa_url, p.ruta_archivo AS placa_ruta,
                p.mime_type AS placa_mime, p.tamanio_bytes AS placa_tamano,
                p.fecha_subida AS placa_fecha
            FROM repotenciacion_cajas r
            LEFT JOIN repotenciacion_imagenes p
                ON p.repotenciacion_id = r.id AND p.tipo = 'PLACA'
            WHERE r.mecanico_id IS NULL";

                var cmd = new NpgsqlCommand();
                cmd.Connection = conn;

                if (tipo == "CAJA") sql += " AND r.agencia_dif IS NULL";
                else if (tipo == "DIFERENCIAL") sql += " AND r.agencia_dif IS NOT NULL";
                if (!string.IsNullOrWhiteSpace(busqueda))
                {
                    sql += @" AND (r.agencia ILIKE @busqueda OR r.modelo ILIKE @busqueda OR
                       r.serie ILIKE @busqueda OR r.cliente ILIKE @busqueda OR
                       r.orden_trabajo ILIKE @busqueda OR r.agencia_dif ILIKE @busqueda)";
                    cmd.Parameters.AddWithValue("@busqueda", $"%{busqueda}%");
                }
                sql += " ORDER BY r.fecha_creacion DESC";
                cmd.CommandText = sql;

                var reader = await cmd.ExecuteReaderAsync();
                var result = new List<RepotenciacionCajaDto>();
                while (await reader.ReadAsync())
                {
                    var usuarioCreaId = reader.GetInt32("usuario_crea");
                    var dto = new RepotenciacionCajaDto
                    {
                        Id = reader.GetInt32("id"),
                        Agencia = reader.GetString("agencia"),
                        Modelo = reader.GetString("modelo"),
                        Serie = reader.GetString("serie"),
                        Cliente = reader.GetString("cliente"),
                        OrdenTrabajo = reader.GetString("orden_trabajo"),
                        GuiaRemision = reader.GetString("guia_remision"),
                        AgenciaDif = reader.IsDBNull(reader.GetOrdinal("agencia_dif")) ? null : reader.GetString("agencia_dif"),
                        ModeloDif = reader.IsDBNull(reader.GetOrdinal("modelo_dif")) ? null : reader.GetString("modelo_dif"),
                        SerieDif = reader.IsDBNull(reader.GetOrdinal("serie_dif")) ? null : reader.GetString("serie_dif"),
                        ClienteDif = reader.IsDBNull(reader.GetOrdinal("cliente_dif")) ? null : reader.GetString("cliente_dif"),
                        OrdenTrabajoDif = reader.IsDBNull(reader.GetOrdinal("orden_trabajo_dif")) ? null : reader.GetString("orden_trabajo_dif"),
                        GuiaRemisionDif = reader.IsDBNull(reader.GetOrdinal("guia_remision_dif")) ? null : reader.GetString("guia_remision_dif"),
                        Estado = reader.GetString("estado"),
                        FechaIngreso = reader.IsDBNull(reader.GetOrdinal("fecha_ingreso")) ? null : reader.GetDateTime("fecha_ingreso"),
                        FechaEntrega = reader.IsDBNull(reader.GetOrdinal("fecha_entrega")) ? null : reader.GetDateTime("fecha_entrega"),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                        TutorialUrl = reader.IsDBNull(reader.GetOrdinal("tutorial_url")) ? null : reader.GetString("tutorial_url"),
                        UsuarioCrea = usuarioCreaId,
                        UsuariocreaNombre = nombresUsuarios.TryGetValue(usuarioCreaId, out var nom) ? nom : null,
                        MecanicoId = null,
                        FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? null : reader.GetDateTime("fecha_creacion"),
                        FechaActualizacion = reader.IsDBNull(reader.GetOrdinal("fecha_actualizacion")) ? null : reader.GetDateTime("fecha_actualizacion"),
                    };

                    if (!reader.IsDBNull(reader.GetOrdinal("placa_id")))
                        dto.ImagenPlaca = new ImagenRepotenciacionDto
                        {
                            Id = reader.GetInt32("placa_id"),
                            Tipo = "PLACA",
                            NombreArchivo = reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre"),
                            Url = BuildImageUrl(reader.IsDBNull(reader.GetOrdinal("placa_nombre")) ? "" : reader.GetString("placa_nombre")),
                            MimeType = reader.IsDBNull(reader.GetOrdinal("placa_mime")) ? "" : reader.GetString("placa_mime"),
                            TamanioBytes = reader.IsDBNull(reader.GetOrdinal("placa_tamano")) ? 0 : reader.GetInt32("placa_tamano"),
                            FechaSubida = reader.IsDBNull(reader.GetOrdinal("placa_fecha")) ? DateTime.MinValue : reader.GetDateTime("placa_fecha")
                        };

                    result.Add(dto);
                }
                await reader.CloseAsync();
                await CargarFotografiasAsync(conn, result);

                return Ok(new { success = true, total = result.Count, data = result });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
                if (conn1 != null) { await conn1.CloseAsync(); conn1.Dispose(); }
            }
        }


        // ============================================================
        // GET SOLICITUDES REPUESTOS  →  GET api/RepotenciacionCajas/{id}/solicitud-repuestos
        // ============================================================
        [HttpGet("{id}/solicitud-repuestos")]
        public async Task<IActionResult> GetSolicitudesRepuestos(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(@"
            SELECT id, repotenciacion_id, mecanico_id, fecha_solicitud,
                   estado::text, fecha_respuesta, observaciones
            FROM repotenciacion_solicitudes_repuestos
            WHERE repotenciacion_id = @id
            ORDER BY fecha_solicitud DESC", conn);
                cmd.Parameters.AddWithValue("@id", id);
                await using var reader = await cmd.ExecuteReaderAsync();

                var solicitudes = new List<SolicitudRepuestosDto>();
                while (await reader.ReadAsync())
                    solicitudes.Add(new SolicitudRepuestosDto
                    {
                        Id = reader.GetInt32("id"),
                        RepotenciacionId = reader.GetInt32("repotenciacion_id"),
                        MecanicoId = reader.GetInt32("mecanico_id"),
                        FechaSolicitud = reader.GetDateTime("fecha_solicitud"),
                        Estado = reader.GetString("estado"),
                        FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecha_respuesta")) ? null : reader.GetDateTime("fecha_respuesta"),
                        Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                    });
                await reader.CloseAsync();

                // Cargar repuestos de cada solicitud
                if (solicitudes.Count > 0)
                {
                    var ids = string.Join(",", solicitudes.ConvertAll(s => s.Id));
                    await using var repCmd = new NpgsqlCommand($@"
                SELECT id, solicitud_id, codigo, descripcion,
                       cantidad_solicitada, cantidad_aprobada, estado::text, observaciones
                FROM repotenciacion_repuestos
                WHERE solicitud_id IN ({ids})
                ORDER BY solicitud_id, id", conn);
                    await using var repReader = await repCmd.ExecuteReaderAsync();
                    var map = new Dictionary<int, SolicitudRepuestosDto>();
                    foreach (var s in solicitudes) map[s.Id] = s;
                    while (await repReader.ReadAsync())
                    {
                        var solId = repReader.GetInt32("solicitud_id");
                        if (map.TryGetValue(solId, out var sol))
                            sol.Repuestos.Add(new RepuestoDto
                            {
                                Id = repReader.GetInt32("id"),
                                Codigo = repReader.IsDBNull(repReader.GetOrdinal("codigo")) ? null : repReader.GetString("codigo"),
                                Descripcion = repReader.GetString("descripcion"),
                                CantidadSolicitada = repReader.GetInt32("cantidad_solicitada"),
                                CantidadAprobada = repReader.IsDBNull(repReader.GetOrdinal("cantidad_aprobada")) ? null : repReader.GetInt32("cantidad_aprobada"),
                                Estado = repReader.GetString("estado"),
                                Observaciones = repReader.IsDBNull(repReader.GetOrdinal("observaciones")) ? null : repReader.GetString("observaciones"),
                            });
                    }
                }

                return Ok(new { success = true, total = solicitudes.Count, data = solicitudes });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        // ============================================================
        // POST REPARACIÓN  →  POST api/RepotenciacionCajas/{id}/reparacion
        // ============================================================
        [HttpPost("{id}/reparacion")]
        public async Task<IActionResult> RegistrarReparacion(int id, [FromBody] ReparacionRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No existe la repotenciación {id}." }); }

                // Upsert reparación
                var upsert = new NpgsqlCommand(@"
            INSERT INTO repotenciacion_reparaciones
                (repotenciacion_id, mecanico_id, fecha_inicio, fecha_fin,
                 trabajos_realizados, observaciones, prueba_funcionamiento)
            VALUES
                (@repId, @mecId, @fechaInicio, @fechaFin,
                 @trabajos, @obs, @prueba)
            ON CONFLICT (repotenciacion_id) DO UPDATE SET
                fecha_fin              = EXCLUDED.fecha_fin,
                trabajos_realizados    = EXCLUDED.trabajos_realizados,
                observaciones          = EXCLUDED.observaciones,
                prueba_funcionamiento  = EXCLUDED.prueba_funcionamiento,
                updated_at             = NOW()
            RETURNING id", conn, tx);

                upsert.Parameters.AddWithValue("@repId", id);
                upsert.Parameters.AddWithValue("@mecId", model.MecanicoId);
                upsert.Parameters.AddWithValue("@fechaInicio",
                    string.IsNullOrWhiteSpace(model.FechaInicio) ? (object)DateTime.UtcNow : DateTime.Parse(model.FechaInicio));
                upsert.Parameters.AddWithValue("@fechaFin",
                    string.IsNullOrWhiteSpace(model.FechaFin) ? (object)DBNull.Value : DateTime.Parse(model.FechaFin));
                upsert.Parameters.AddWithValue("@trabajos", model.TrabajosRealizados.ToArray());
                upsert.Parameters.AddWithValue("@obs", model.Observaciones ?? (object)DBNull.Value);
                upsert.Parameters.AddWithValue("@prueba", model.PruebaFuncionamiento);

                int reparacionId = Convert.ToInt32(await upsert.ExecuteScalarAsync());

                // Cambiar estado a REPARANDO
                var updEstado = new NpgsqlCommand(@"
            UPDATE repotenciacion_cajas SET
                estado = 'REPARANDO'::estado_repotenciacion,
                fecha_actualizacion = NOW()
            WHERE id = @id
              AND estado::text NOT IN ('COMPLETADO', 'ENTREGADO')", conn, tx);
                updEstado.Parameters.AddWithValue("@id", id);
                await updEstado.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = "Reparación registrada correctamente.",
                    reparacionId,
                    repotenciacionId = id
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al registrar reparación: {ex.Message}" });
            }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // GET REPARACIÓN  →  GET api/RepotenciacionCajas/{id}/reparacion
        // ============================================================
        [HttpGet("{id}/reparacion")]
        public async Task<IActionResult> GetReparacion(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(@"
            SELECT id, repotenciacion_id, mecanico_id, fecha_inicio, fecha_fin,
                   trabajos_realizados, observaciones, prueba_funcionamiento
            FROM repotenciacion_reparaciones
            WHERE repotenciacion_id = @id LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@id", id);
                await using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound(new { success = false, message = "No hay reparación registrada para esta repotenciación." });

                var trabajosArray = reader.IsDBNull(reader.GetOrdinal("trabajos_realizados"))
                    ? new string[0]
                    : (string[])reader.GetValue(reader.GetOrdinal("trabajos_realizados"));

                var dto = new ReparacionDto
                {
                    Id = reader.GetInt32("id"),
                    RepotenciacionId = reader.GetInt32("repotenciacion_id"),
                    MecanicoId = reader.GetInt32("mecanico_id"),
                    FechaInicio = reader.GetDateTime("fecha_inicio"),
                    FechaFin = reader.IsDBNull(reader.GetOrdinal("fecha_fin")) ? null : reader.GetDateTime("fecha_fin"),
                    TrabajosRealizados = new List<string>(trabajosArray),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                    PruebaFuncionamiento = reader.GetBoolean("prueba_funcionamiento"),
                };
                await reader.CloseAsync();

                // Imágenes de reparación
                await using var imgCmd = new NpgsqlCommand(@"
            SELECT id, nombre_archivo_original, descripcion, orden, fecha_subida
            FROM repotenciacion_imagenes_movil
            WHERE repotenciacion_id = @id AND tipo::text = 'REPARACION'
            ORDER BY orden", conn);
                imgCmd.Parameters.AddWithValue("@id", id);
                await using var imgReader = await imgCmd.ExecuteReaderAsync();
                while (await imgReader.ReadAsync())
                {
                    var nombre = imgReader.IsDBNull(imgReader.GetOrdinal("nombre_archivo_original")) ? "" : imgReader.GetString("nombre_archivo_original");
                    dto.Imagenes.Add(new ImagenMovilDto
                    {
                        Id = imgReader.GetInt32("id"),
                        Tipo = "REPARACION",
                        NombreArchivo = nombre,
                        Url = BuildImageUrl(nombre),
                        Descripcion = imgReader.IsDBNull(imgReader.GetOrdinal("descripcion")) ? null : imgReader.GetString("descripcion"),
                        Orden = imgReader.IsDBNull(imgReader.GetOrdinal("orden")) ? 0 : imgReader.GetInt16("orden"),
                        FechaSubida = imgReader.GetDateTime("fecha_subida"),
                    });
                }

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

        // ============================================================
        // POST ENTREGA  →  POST api/RepotenciacionCajas/{id}/entrega
        // Registra la entrega y cambia estado a ENTREGADO.
        // ============================================================
        [HttpPost("{id}/entrega")]
        public async Task<IActionResult> RegistrarEntrega(int id, [FromBody] EntregaRequest model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            NpgsqlConnection? conn = null;
            NpgsqlTransaction? tx = null;
            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM repotenciacion_cajas WHERE id = @id", conn, tx);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0)
                { await tx.RollbackAsync(); return NotFound(new { success = false, message = $"No existe la repotenciación {id}." }); }

                // Verificar que no tenga ya entrega
                var chkEntrega = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM repotenciacion_entregas WHERE repotenciacion_id = @id", conn, tx);
                chkEntrega.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chkEntrega.ExecuteScalarAsync()) > 0)
                { await tx.RollbackAsync(); return BadRequest(new { success = false, message = "Esta repotenciación ya fue entregada." }); }

                var ins = new NpgsqlCommand(@"
            INSERT INTO repotenciacion_entregas
                (repotenciacion_id, mecanico_id, fecha_entrega, entregado_a, observaciones, firma_digital)
            VALUES
                (@repId, @mecId, @fechaEntrega, @entregadoA, @obs, @firma)
            RETURNING id", conn, tx);

                ins.Parameters.AddWithValue("@repId", id);
                ins.Parameters.AddWithValue("@mecId", model.MecanicoId);
                ins.Parameters.AddWithValue("@fechaEntrega",
                    string.IsNullOrWhiteSpace(model.FechaEntrega) ? (object)DateTime.UtcNow : DateTime.Parse(model.FechaEntrega));
                ins.Parameters.AddWithValue("@entregadoA", model.EntregadoA);
                ins.Parameters.AddWithValue("@obs", model.Observaciones ?? (object)DBNull.Value);
                ins.Parameters.AddWithValue("@firma", model.FirmaDigital ?? (object)DBNull.Value);

                int entregaId = Convert.ToInt32(await ins.ExecuteScalarAsync());

                // Cambiar estado a ENTREGADO y guardar fecha_entrega en la caja
                var updEstado = new NpgsqlCommand(@"
            UPDATE repotenciacion_cajas SET
                estado              = 'ENTREGADO'::estado_repotenciacion,
                fecha_entrega       = @fechaEntrega,
                fecha_actualizacion = NOW()
            WHERE id = @id", conn, tx);
                updEstado.Parameters.AddWithValue("@fechaEntrega",
                    string.IsNullOrWhiteSpace(model.FechaEntrega) ? (object)DateTime.UtcNow : DateTime.Parse(model.FechaEntrega));
                updEstado.Parameters.AddWithValue("@id", id);
                await updEstado.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = $"Entrega registrada. Entregado a: {model.EntregadoA}.",
                    entregaId,
                    repotenciacionId = id
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, message = $"Error al registrar entrega: {ex.Message}" });
            }
            finally { if (conn != null) { await conn.CloseAsync(); conn.Dispose(); } }
        }

        // ============================================================
        // GET ENTREGA  →  GET api/RepotenciacionCajas/{id}/entrega
        // ============================================================
        [HttpGet("{id}/entrega")]
        public async Task<IActionResult> GetEntrega(int id)
        {
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new NpgsqlCommand(@"
            SELECT id, repotenciacion_id, mecanico_id, fecha_entrega,
                   entregado_a, observaciones, firma_digital, created_at
            FROM repotenciacion_entregas
            WHERE repotenciacion_id = @id LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@id", id);
                await using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound(new { success = false, message = "No hay entrega registrada para esta repotenciación." });

                var dto = new EntregaDto
                {
                    Id = reader.GetInt32("id"),
                    RepotenciacionId = reader.GetInt32("repotenciacion_id"),
                    MecanicoId = reader.GetInt32("mecanico_id"),
                    FechaEntrega = reader.GetDateTime("fecha_entrega"),
                    EntregadoA = reader.GetString("entregado_a"),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString("observaciones"),
                    FirmaDigital = reader.IsDBNull(reader.GetOrdinal("firma_digital")) ? null : reader.GetString("firma_digital"),
                };
                await reader.CloseAsync();

                // Foto de entrega (primera imagen tipo ENTREGA)
                await using var imgCmd = new NpgsqlCommand(@"
            SELECT id, nombre_archivo_original, descripcion, orden, fecha_subida
            FROM repotenciacion_imagenes_movil
            WHERE repotenciacion_id = @id AND tipo::text = 'ENTREGA'
            ORDER BY orden LIMIT 1", conn);
                imgCmd.Parameters.AddWithValue("@id", id);
                await using var imgReader = await imgCmd.ExecuteReaderAsync();
                if (await imgReader.ReadAsync())
                {
                    var nombre = imgReader.IsDBNull(imgReader.GetOrdinal("nombre_archivo_original")) ? "" : imgReader.GetString("nombre_archivo_original");
                    dto.FotoEntrega = new ImagenMovilDto
                    {
                        Id = imgReader.GetInt32("id"),
                        Tipo = "ENTREGA",
                        NombreArchivo = nombre,
                        Url = BuildImageUrl(nombre),
                        Descripcion = imgReader.IsDBNull(imgReader.GetOrdinal("descripcion")) ? null : imgReader.GetString("descripcion"),
                        Orden = imgReader.IsDBNull(imgReader.GetOrdinal("orden")) ? 0 : imgReader.GetInt16("orden"),
                        FechaSubida = imgReader.GetDateTime("fecha_subida"),
                    };
                }

                return Ok(new { success = true, data = dto });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = $"Error: {ex.Message}" }); }
        }

    }
}