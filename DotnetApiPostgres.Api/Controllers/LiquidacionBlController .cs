using OfficeOpenXml;
using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using System.Data;

namespace DotnetApiPostgres.Api.Controllers
{
    public class LiquidacionBlModel
    {
        [Required] public int Idinvoicebl { get; set; }
        [Required] public int Iddetalle { get; set; }
        public int Cantidad { get; set; }
        public string Unidad { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public DateTime? Fecha { get; set; }
        public string Extra { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;
        public int Usuario { get; set; }
        public List<IFormFile>? Images { get; set; }
    }

    public class ImgRepBlModel
    {
        public string Nombre { get; set; } = string.Empty;
        public string Ruta { get; set; } = string.Empty;
        public string TipoArchivo { get; set; } = string.Empty;
        public int Tamano { get; set; }
        public DateTime FechaCarga { get; set; }
        public int IdLiquidacionBl { get; set; }
    }

    public class LiquidacionBlModel1
    {
        public int Idinvoicebl { get; set; }
        public int Iddetalle { get; set; }
        public int Cantidad { get; set; }
        public string Unidad { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Estado2 { get; set; } = string.Empty;
        public string? Codvhcr { get; set; }
        public string? Observacion { get; set; }
        public DateTime? Fecha { get; set; }
        public string? Extra { get; set; }
        public string Ubicacion { get; set; }
        public string? Descripcionactualizada { get; set; }
        public string? caracteristica { get; set; }
        public int Usuario { get; set; }
        public List<IFormFile>? Images { get; set; }
    }

    public class ImageUploadModel
    {
        public int ItemId { get; set; }
        public IFormFile Image { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class LiquidacionBlController : ControllerBase
    {
        // FIX: connection strings vienen del appsettings.json, sin hardcodear
        private readonly string _connectionString;    // DefaultConnection (importaciones)
        private readonly string _oracleConnectionString; // OracleVHCR

        // ✅ Ruta física fija en el servidor IIS
        private readonly string UploadPathFisico = @"C:\inetpub\wwwroot\bodega\api\importaciones\invoicebl";

        public LiquidacionBlController(IWebHostEnvironment webHostEnvironment, IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta 'DefaultConnection' en ConnectionStrings");
            _oracleConnectionString = configuration.GetConnectionString("OracleVHCR")
                ?? throw new InvalidOperationException("Falta 'OracleVHCR' en ConnectionStrings");
        }

        // ============================================================
        // MÉTODO PRIVADO PARA GUARDAR IMAGEN - reutilizable
        // ============================================================
        // Ruta URL relativa que corresponde a UploadPathFisico en IIS
        private readonly string UploadPathUrl = "/bodega/api/importaciones/invoicebl";

        private async Task<(string fileName, string rutaBD)> GuardarImagenAsync(IFormFile image)
        {
            if (!Directory.Exists(UploadPathFisico))
                Directory.CreateDirectory(UploadPathFisico);

            string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(image.FileName);
            string filePath = Path.Combine(UploadPathFisico, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await image.CopyToAsync(stream);

            // rutaBD = ruta relativa completa para que el frontend pueda construir la URL
            string rutaBD = UploadPathUrl + "/" + fileName;
            return (fileName, rutaBD);
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private string DetermineContentType(string filename)
        {
            if (filename.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                filename.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) return "image/jpeg";
            if (filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return "image/png";
            if (filename.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return "image/gif";
            return "application/octet-stream";
        }

        private static bool ConvertToBoolean(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            return value.ToLower() switch
            {
                "true" => true,
                "1" => true,
                "yes" => true,
                "si" => true,
                "s" => true,
                "t" => true,
                _ => false
            };
        }

        private string ObtenerConsultaCodigoUbicacion() => @"
            SELECT ub.artl_articulo ARTICULO, ub.codiperc UBICACION
            FROM alm_ubicacion ub
            WHERE ub.secc_oficina = '002' AND ub.artl_articulo LIKE :P_ARTICULO
            AND SUBSTR(ub.artl_clase, 1, 2) NOT IN ('IV', 'S0', 'S9')
            FETCH FIRST 1 ROWS ONLY";

        private async Task<(string Articulo, string Ubicacion)?> ObtenerUbicacionOracleAsync(string codigoProducto, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto)) return null;
            try
            {
                await using var connection = new OracleConnection(_oracleConnectionString);
                await connection.OpenAsync(ct);
                await using var command = new OracleCommand(ObtenerConsultaCodigoUbicacion(), connection);
                command.Parameters.Add(new OracleParameter("P_ARTICULO", $"%{codigoProducto}%"));
                await using var reader = await command.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                    return (
                        Articulo: reader.IsDBNull(reader.GetOrdinal("ARTICULO")) ? null : reader.GetString("ARTICULO"),
                        Ubicacion: reader.IsDBNull(reader.GetOrdinal("UBICACION")) ? null : reader.GetString("UBICACION")
                    );
                return null;
            }
            catch { return null; }
        }

        // ============================================================
        // GET ALL
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var command = new NpgsqlCommand("SELECT * FROM liquidacionbl ORDER BY id", connection);
                using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "idinviocebl", reader["idinviocebl"] },
                        { "iddetalle", reader["iddetalle"] }, { "cantidad", reader["cantidad"] },
                        { "unidad", reader["unidad"] }, { "estado", reader["estado"] },
                        { "observacion", reader["observacion"] }, { "fecha", reader["fecha"] },
                        { "extra", reader["extra"] }, { "ubicacion", reader["ubicacion"] }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // GET BY ID
        // ============================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id,
            CancellationToken ct = default)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var command = new NpgsqlCommand("SELECT * FROM liquidacionbl WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                using var reader = await command.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                    return Ok(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "idinviocebl", reader["idinviocebl"] },
                        { "iddetalle", reader["iddetalle"] }, { "cantidad", reader["cantidad"] },
                        { "unidad", reader["unidad"] }, { "estado", reader["estado"] },
                        { "observacion", reader["observacion"] }, { "fecha", reader["fecha"] },
                        { "extra", reader["extra"] }, { "ubicacion", reader["ubicacion"] }
                    });
                return NotFound($"No se encontró el registro con ID: {id}");
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // GET VER/{id}
        // ============================================================
        [HttpGet("ver/{id}")]
        public async Task<IActionResult> GetDatabyId(int id,
            CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var command = new NpgsqlCommand(@"
                    SELECT b.id, b.invoiceblid, b.producto_id, b.codigo, b.descripcion, b.chino,
                        b.cantidad as cantidad_total, b.precio_unitario, b.total,
                        COALESCE(l.cantidad_liquidada, 0) as cantidad_liquidada,
                        (b.cantidad - COALESCE(l.cantidad_liquidada, 0)) as cantidad_pendiente,
                        CASE
                            WHEN COALESCE(l.cantidad_liquidada, 0) = 0 THEN 'Sin liquidar'
                            WHEN COALESCE(l.cantidad_liquidada, 0) < b.cantidad THEN 'Parcialmente liquidado'
                            ELSE 'Completamente liquidado'
                        END as estado_liquidacion
                    FROM invoicebl a
                    INNER JOIN detalleinvoicebl b ON b.invoiceblid = a.id
                    LEFT JOIN (
                        SELECT iddetalle, SUM(cantidad) as cantidad_liquidada
                        FROM liquidacionbl GROUP BY iddetalle
                    ) l ON l.iddetalle = b.id
                    WHERE b.invoiceblid = @id
                    AND (COALESCE(l.cantidad_liquidada, 0) < b.cantidad OR l.cantidad_liquidada IS NULL)
                    ORDER BY b.id", connection);
                command.Parameters.AddWithValue("id", id);
                using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "invoiceblid", reader["invoiceblid"] },
                        { "producto_id", reader["producto_id"] }, { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] }, { "chino", reader["chino"] },
                        { "cantidad_total", reader["cantidad_total"] }, { "precio_unitario", reader["precio_unitario"] },
                        { "total", reader["total"] }, { "cantidad_liquidada", reader["cantidad_liquidada"] },
                        { "cantidad_pendiente", reader["cantidad_pendiente"] },
                        { "estado_liquidacion", reader["estado_liquidacion"] },
                        { "porcentaje_completado", Math.Round(
                            (Convert.ToDecimal(reader["cantidad_liquidada"]) /
                             Convert.ToDecimal(reader["cantidad_total"])) * 100, 2) }
                    });
                return Ok(new { message = $"Items pendientes de liquidación para invoice {id}", total_items = result.Count, data = result });
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // GET VERDATA/{id}
        // ============================================================
        [HttpGet("verdata/{id}")]
        public async Task<IActionResult> GetDatabyIdData(int id, [FromQuery] string codigo = null,
            CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var command = new NpgsqlCommand(@"
                    SELECT b.id, b.invoiceblid, b.producto_id, b.codigo, b.descripcion, b.chino,
                        b.cantidad as cantidad_total, b.precio_unitario, b.total,
                        COALESCE(l.cantidad_liquidada, 0) as cantidad_liquidada,
                        (b.cantidad - COALESCE(l.cantidad_liquidada, 0)) as cantidad_pendiente,
                        CASE
                            WHEN COALESCE(l.cantidad_liquidada, 0) = 0 THEN 'Sin liquidar'
                            WHEN COALESCE(l.cantidad_liquidada, 0) < b.cantidad THEN 'Parcialmente liquidado'
                            ELSE 'Completamente liquidado'
                        END as estado_liquidacion
                    FROM invoicebl a
                    INNER JOIN detalleinvoicebl b ON b.invoiceblid = a.id
                    LEFT JOIN (
                        SELECT iddetalle, SUM(cantidad) as cantidad_liquidada
                        FROM liquidacionbl GROUP BY iddetalle
                    ) l ON l.iddetalle = b.id
                    WHERE b.id = @id
                    AND (COALESCE(l.cantidad_liquidada, 0) < b.cantidad OR l.cantidad_liquidada IS NULL)
                    ORDER BY b.id", connection);
                command.Parameters.AddWithValue("id", id);
                using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    decimal cantidadTotal = Convert.ToDecimal(reader["cantidad_total"]);
                    decimal cantidadLiquidada = Convert.ToDecimal(reader["cantidad_liquidada"]);
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "invoiceblid", reader["invoiceblid"] },
                        { "producto_id", reader["producto_id"] }, { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] }, { "chino", reader["chino"] },
                        { "cantidad_total", reader["cantidad_total"] }, { "precio_unitario", reader["precio_unitario"] },
                        { "total", reader["total"] }, { "cantidad_liquidada", reader["cantidad_liquidada"] },
                        { "cantidad_pendiente", reader["cantidad_pendiente"] },
                        { "estado_liquidacion", reader["estado_liquidacion"] },
                        { "porcentaje_completado", cantidadTotal > 0 ? Math.Round((cantidadLiquidada / cantidadTotal) * 100, 2) : 0 }
                    });
                }
                string mensaje = string.IsNullOrEmpty(codigo)
                    ? $"Items pendientes de liquidación para invoice BL {id}"
                    : $"Items pendientes de liquidación para invoice BL {id} con código {codigo}";
                return Ok(new { message = mensaje, total_items = result.Count, invoice_bl_id = id, codigo_filtro = codigo, data = result });
            }
            catch (Exception ex) { return BadRequest(new { error = "Error al procesar la solicitud", details = ex.Message }); }
        }

        // ============================================================
        // POST CREATE
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> Create([FromForm] LiquidacionBlModel model,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            int resultId = -1;
            bool hasExistingRecord = false;
            decimal newTotalQuantity = 0, maxQuantity = 0; await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {

                var maxQCmd = new NpgsqlCommand("SELECT cantidad FROM detalleinvoicebl WHERE id = @iddetalle", connection, transaction);
                maxQCmd.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                var maxQResult = await maxQCmd.ExecuteScalarAsync();
                if (maxQResult == null) return BadRequest("El iddetalle especificado no existe en detalleinvoicebl");
                maxQuantity = Convert.ToDecimal(maxQResult);

                var existCmd = new NpgsqlCommand("SELECT id, cantidad FROM liquidacionbl WHERE iddetalle = @iddetalle", connection, transaction);
                existCmd.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                var existReader = await existCmd.ExecuteReaderAsync();
                int existingId = -1; decimal existingQuantity = 0;
                if (await existReader.ReadAsync()) { hasExistingRecord = true; existingId = existReader.GetInt32("id"); existingQuantity = existReader.GetInt32("cantidad"); }
                await existReader.CloseAsync();

                newTotalQuantity = existingQuantity + model.Cantidad;

                if (hasExistingRecord)
                {
                    decimal cant = newTotalQuantity <= maxQuantity ? newTotalQuantity : maxQuantity;
                    var upd = new NpgsqlCommand("UPDATE liquidacionbl SET cantidad=@cantidad, unidad=@unidad, estado=@estado, observacion=@observacion, fecha=@fecha, extra=@extra, ubicacion=@ubicacion WHERE id=@id", connection, transaction);
                    upd.Parameters.AddWithValue("@cantidad", cant);
                    upd.Parameters.AddWithValue("@unidad", model.Unidad ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@observacion", model.Observacion ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@fecha", model.Fecha ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@extra", model.Extra ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@ubicacion", model.Ubicacion ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@id", existingId);
                    await upd.ExecuteNonQueryAsync();
                    resultId = existingId;
                    if (newTotalQuantity > maxQuantity)
                    {
                        var ext = new NpgsqlCommand("INSERT INTO blextras (idinvoicedetail, cantidad, estado, observacion, fecha, usuario) VALUES (@idinvoicedetail, @cantidad, @estado, @observacion, @fecha, @usuario)", connection, transaction);
                        ext.Parameters.AddWithValue("@idinvoicedetail", model.Iddetalle);
                        ext.Parameters.AddWithValue("@cantidad", newTotalQuantity - maxQuantity);
                        ext.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                        ext.Parameters.AddWithValue("@observacion", $"Exceso: original={existingQuantity}, agregada={model.Cantidad}, máx={maxQuantity}");
                        ext.Parameters.AddWithValue("@fecha", DateTime.UtcNow);
                        ext.Parameters.AddWithValue("@usuario", 1);
                        await ext.ExecuteNonQueryAsync();
                    }
                }
                else
                {
                    decimal cant = model.Cantidad <= maxQuantity ? model.Cantidad : maxQuantity;
                    var ins = new NpgsqlCommand("INSERT INTO liquidacionbl (idinviocebl, iddetalle, cantidad, unidad, estado, observacion, fecha, extra, usuario, ubicacion) VALUES (@idinvoicebl, @iddetalle, @cantidad, @unidad, @estado, @observacion, @fecha, @extra, @usuario, @ubicacion) RETURNING id", connection, transaction);
                    ins.Parameters.AddWithValue("@idinvoicebl", model.Idinvoicebl);
                    ins.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                    ins.Parameters.AddWithValue("@cantidad", cant);
                    ins.Parameters.AddWithValue("@unidad", model.Unidad ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@observacion", model.Observacion ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@fecha", model.Fecha ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@extra", model.Extra ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@usuario", model.Usuario);
                    ins.Parameters.AddWithValue("@ubicacion", model.Ubicacion ?? (object)DBNull.Value);
                    resultId = Convert.ToInt32(await ins.ExecuteScalarAsync());
                    if (model.Cantidad > maxQuantity)
                    {
                        var ext = new NpgsqlCommand("INSERT INTO blextras (idinvoicedetail, cantidad, estado, observacion, fecha, usuario) VALUES (@idinvoicedetail, @cantidad, @estado, @observacion, @fecha, @usuario)", connection, transaction);
                        ext.Parameters.AddWithValue("@idinvoicedetail", model.Iddetalle);
                        ext.Parameters.AddWithValue("@cantidad", model.Cantidad - maxQuantity);
                        ext.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                        ext.Parameters.AddWithValue("@observacion", $"Exceso inicial: solicitada={model.Cantidad}, máx={maxQuantity}");
                        ext.Parameters.AddWithValue("@fecha", DateTime.UtcNow);
                        ext.Parameters.AddWithValue("@usuario", model.Usuario);
                        await ext.ExecuteNonQueryAsync();
                    }
                }

                if (model.Images != null)
                    foreach (var image in model.Images)
                        if (image.Length > 0)
                        {
                            var (fileName, rutaBD) = await GuardarImagenAsync(image);
                            var imgCmd = new NpgsqlCommand("INSERT INTO imgrepbl (nombre, ruta, tipo_archivo, tamano, fecha_carga, idinvdetail) VALUES (@nombre, @ruta, @tipo_archivo, @tamano, @fecha_carga, @idinvdetail)", connection, transaction);
                            imgCmd.Parameters.AddWithValue("@nombre", fileName);
                            imgCmd.Parameters.AddWithValue("@ruta", rutaBD);
                            imgCmd.Parameters.AddWithValue("@tipo_archivo", image.ContentType);
                            imgCmd.Parameters.AddWithValue("@tamano", image.Length / 1024);
                            imgCmd.Parameters.AddWithValue("@fecha_carga", DateTime.UtcNow);
                            imgCmd.Parameters.AddWithValue("@idinvdetail", resultId);
                            await imgCmd.ExecuteNonQueryAsync();
                        }

                await transaction.CommitAsync();
                return Ok(new
                {
                    message = hasExistingRecord ? "Registro actualizado exitosamente" : "Registro creado exitosamente",
                    id = resultId,
                    cantidadTotal = newTotalQuantity <= maxQuantity ? newTotalQuantity : maxQuantity,
                    exceso = newTotalQuantity > maxQuantity ? newTotalQuantity - maxQuantity : 0
                });
            }
            catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al procesar el registro: {ex.Message}"); }
        }

        // ============================================================
        // POST BL
        // ============================================================
        // ============================================================
        // POST BL  — ENDPOINT CORREGIDO
        // ============================================================
        // CORRECCIONES APLICADAS:
        //   1. Nombres de parámetros SQL consistentes con el endpoint /imagen
        //      (@tipoarchivo, @fechacarga) y tamaño en bytes en lugar de KB
        //   2. Imágenes guardadas en disco ANTES de intentar el INSERT en BD,
        //      con rollback correcto si el INSERT falla
        //   3. Las imágenes físicas ya guardadas se eliminan si la transacción
        //      hace rollback (evita archivos huérfanos en disco)
        //   4. Detección explícita cuando no llegan imágenes (retorna advertencia
        //      en la respuesta para facilitar depuración desde el frontend)
        //   5. Validación de ContentType antes de guardar
        // ============================================================

        [HttpPost("bl")]
        public async Task<IActionResult> Create1([FromForm] LiquidacionBlModel1 model,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            int resultId = -1;
            bool hasExistingRecord = false;
            decimal newTotalQuantity = 0, maxQuantity = 0;

            var archivosFisicosGuardados = new List<string>(); await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {

                // ── 1. Validar que el detalle existe ────────────────────────────
                var maxQCmd = new NpgsqlCommand(
                    "SELECT cantidad FROM detalleinvoicebl WHERE id = @iddetalle",
                    connection, transaction);
                maxQCmd.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                var maxQResult = await maxQCmd.ExecuteScalarAsync();
                if (maxQResult == null)
                    return BadRequest("El iddetalle especificado no existe en detalleinvoicebl");
                maxQuantity = Convert.ToDecimal(maxQResult);

                // ── 2. Verificar si ya existe un registro para este detalle ──────
                var existCmd = new NpgsqlCommand(
                    "SELECT id, cantidad FROM liquidacionbl WHERE iddetalle = @iddetalle",
                    connection, transaction);
                existCmd.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                using var existReader = await existCmd.ExecuteReaderAsync();
                int existingId = -1;
                decimal existingQuantity = 0;
                if (await existReader.ReadAsync())
                {
                    hasExistingRecord = true;
                    existingId = existReader.GetInt32("id");
                    existingQuantity = existReader.GetDecimal("cantidad");
                }
                await existReader.CloseAsync();

                newTotalQuantity = existingQuantity + model.Cantidad;

                // ── 3a. UPDATE si ya existe ──────────────────────────────────────
                if (hasExistingRecord)
                {
                    decimal cant = newTotalQuantity <= maxQuantity ? newTotalQuantity : maxQuantity;

                    var upd = new NpgsqlCommand(@"
                UPDATE liquidacionbl
                SET cantidad               = @cantidad,
                    unidad                 = @unidad,
                    estado                 = @estado,
                    observacion            = @observacion,
                    fecha                  = @fecha,
                    extra                  = @extra,
                    ubicacion              = @ubicacion,
                    descripcionactualizada = @desactua,
                    caracteristicas        = @caracteristica
                WHERE id = @id",
                        connection, transaction);

                    upd.Parameters.AddWithValue("@cantidad", cant);
                    upd.Parameters.AddWithValue("@unidad", model.Unidad ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@observacion", model.Observacion ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@fecha", model.Fecha ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@extra", model.Extra ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@ubicacion", model.Ubicacion ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@desactua", model.Descripcionactualizada ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@caracteristica", model.caracteristica ?? (object)DBNull.Value);
                    upd.Parameters.AddWithValue("@id", existingId);
                    await upd.ExecuteNonQueryAsync();
                    resultId = existingId;

                    if (newTotalQuantity > maxQuantity)
                    {
                        var ext = new NpgsqlCommand(@"
                    INSERT INTO blextras
                        (idinvoicedetail, cantidad, estado, observacion, fecha, usuario)
                    VALUES
                        (@idinvoicedetail, @cantidad, @estado, @observacion, @fecha, @usuario)",
                            connection, transaction);
                        ext.Parameters.AddWithValue("@idinvoicedetail", model.Iddetalle);
                        ext.Parameters.AddWithValue("@cantidad", newTotalQuantity - maxQuantity);
                        ext.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                        ext.Parameters.AddWithValue("@observacion",
                            $"Exceso: original={existingQuantity}, agregada={model.Cantidad}, máx={maxQuantity}");
                        ext.Parameters.AddWithValue("@fecha", DateTime.UtcNow);
                        ext.Parameters.AddWithValue("@usuario", 1);
                        await ext.ExecuteNonQueryAsync();
                    }
                }
                // ── 3b. INSERT si no existe ──────────────────────────────────────
                else
                {
                    decimal cant = model.Cantidad <= maxQuantity ? model.Cantidad : maxQuantity;

                    var ins = new NpgsqlCommand(@"
                INSERT INTO liquidacionbl
                    (idinviocebl, iddetalle, cantidad, unidad, estado, observacion,
                     fecha, extra, usuario, ubicacion, descripcionactualizada,
                     caracteristicas, codvhcr, estado2)
                VALUES
                    (@idinvoicebl, @iddetalle, @cantidad, @unidad, @estado, @observacion,
                     @fecha, @extra, @usuario, @ubicacion, @desactua,
                     @caracteristica, @codvhcr, @estado2)
                RETURNING id",
                        connection, transaction);

                    ins.Parameters.AddWithValue("@idinvoicebl", model.Idinvoicebl);
                    ins.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                    ins.Parameters.AddWithValue("@cantidad", cant);
                    ins.Parameters.AddWithValue("@unidad", model.Unidad ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@observacion", model.Observacion ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@fecha", model.Fecha ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@extra", model.Extra ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@usuario", model.Usuario);
                    ins.Parameters.AddWithValue("@ubicacion", model.Ubicacion ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@desactua", model.Descripcionactualizada ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@caracteristica", model.caracteristica ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@codvhcr", model.Codvhcr ?? (object)DBNull.Value);
                    ins.Parameters.AddWithValue("@estado2", model.Estado2 ?? (object)DBNull.Value);
                    resultId = Convert.ToInt32(await ins.ExecuteScalarAsync());

                    if (model.Cantidad > maxQuantity)
                    {
                        var ext = new NpgsqlCommand(@"
                    INSERT INTO blextras
                        (idinvoicedetail, cantidad, estado, observacion, fecha, usuario)
                    VALUES
                        (@idinvoicedetail, @cantidad, @estado, @observacion, @fecha, @usuario)",
                            connection, transaction);
                        ext.Parameters.AddWithValue("@idinvoicedetail", model.Iddetalle);
                        ext.Parameters.AddWithValue("@cantidad", model.Cantidad - maxQuantity);
                        ext.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                        ext.Parameters.AddWithValue("@observacion",
                            $"Exceso inicial: solicitada={model.Cantidad}, máx={maxQuantity}");
                        ext.Parameters.AddWithValue("@fecha", DateTime.UtcNow);
                        ext.Parameters.AddWithValue("@usuario", model.Usuario);
                        await ext.ExecuteNonQueryAsync();
                    }
                }

                // ── 4. Guardar imágenes ──────────────────────────────────────────
                int imagenesGuardadas = 0;
                var imagenesErrores = new List<string>();

                if (model.Images != null && model.Images.Count > 0)
                {
                    foreach (var image in model.Images)
                    {
                        if (image == null || image.Length == 0) continue;

                        if (!image.ContentType.StartsWith("image/"))
                        {
                            imagenesErrores.Add($"'{image.FileName}' no es una imagen válida ({image.ContentType}).");
                            continue;
                        }

                        var (fileName, rutaBD) = await GuardarImagenAsync(image);
                        string rutaFisica = Path.Combine(UploadPathFisico, fileName);
                        archivosFisicosGuardados.Add(rutaFisica);

                        var imgCmd = new NpgsqlCommand(@"
                    INSERT INTO imgrepbl
                        (nombre, ruta, tipo_archivo, tamano, fecha_carga, idinvdetail)
                    VALUES
                        (@nombre, @ruta, @tipoarchivo, @tamano, @fechacarga, @idinvdetail)
                    RETURNING id",
                            connection, transaction);

                        imgCmd.Parameters.AddWithValue("@nombre", fileName);
                        imgCmd.Parameters.AddWithValue("@ruta", rutaBD);
                        imgCmd.Parameters.AddWithValue("@tipoarchivo", image.ContentType);
                        imgCmd.Parameters.AddWithValue("@tamano", (int)image.Length);
                        imgCmd.Parameters.AddWithValue("@fechacarga", DateTime.UtcNow);
                        // ✅ FIX PRINCIPAL: model.Iddetalle en lugar de resultId
                        // resultId  = ID del registro en liquidacionbl (incorrecto)
                        // model.Iddetalle = ID del detalle de la factura (correcto, igual que /imagen usa model.ItemId)
                        imgCmd.Parameters.AddWithValue("@idinvdetail", model.Iddetalle);

                        var newImageId = Convert.ToInt32(await imgCmd.ExecuteScalarAsync());
                        if (newImageId <= 0)
                            throw new Exception($"La imagen '{image.FileName}' no se insertó correctamente.");

                        imagenesGuardadas++;
                    }
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    message = hasExistingRecord ? "Registro actualizado exitosamente" : "Registro creado exitosamente",
                    id = resultId,
                    cantidadTotal = newTotalQuantity <= maxQuantity ? newTotalQuantity : maxQuantity,
                    exceso = newTotalQuantity > maxQuantity ? newTotalQuantity - maxQuantity : 0,
                    imagenesRecibidas = model.Images?.Count ?? 0,
                    imagenesGuardadas = imagenesGuardadas,
                    imagenesErrores = imagenesErrores.Count > 0 ? imagenesErrores : null
                });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();

                foreach (var rutaFisica in archivosFisicosGuardados)
                {
                    try { if (System.IO.File.Exists(rutaFisica)) System.IO.File.Delete(rutaFisica); }
                    catch { /* ignorar errores de limpieza */ }
                }

                return BadRequest($"Error al procesar el registro: {ex.Message}");
            }
        }


        // ============================================================
        // POST IMAGEN INDIVIDUAL
        // ============================================================
        [HttpPost("imagen")]
        public async Task<IActionResult> UploadImage([FromForm] ImageUploadModel model,
            CancellationToken ct = default)
        {
            if (model.Image == null || model.Image.Length == 0) return BadRequest("No se proporcionó ningún archivo de imagen.");
            if (model.ItemId <= 0) return BadRequest("El ID de liquidación no es válido."); await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                var (fileName, rutaBD) = await GuardarImagenAsync(model.Image);
                var imgCmd = new NpgsqlCommand("INSERT INTO imgrepbl (nombre, ruta, tipo_archivo, tamano, fecha_carga, idinvdetail) VALUES (@nombre, @ruta, @tipoarchivo, @tamano, @fechacarga, @idinvdetail) RETURNING id", connection, transaction);
                imgCmd.Parameters.AddWithValue("@nombre", fileName);
                imgCmd.Parameters.AddWithValue("@ruta", rutaBD);
                imgCmd.Parameters.AddWithValue("@tipoarchivo", model.Image.ContentType);
                imgCmd.Parameters.AddWithValue("@tamano", (int)model.Image.Length);
                imgCmd.Parameters.AddWithValue("@fechacarga", DateTime.UtcNow);
                imgCmd.Parameters.AddWithValue("@idinvdetail", model.ItemId);
                var newImageId = (int)await imgCmd.ExecuteScalarAsync();
                await transaction.CommitAsync();
                return Ok(new { message = "Imagen subida exitosamente", imagen = new { id = newImageId, url = fileName, nombreArchivo = fileName } });
            }
            catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al subir la imagen: {ex.Message}"); }
        }

        // ============================================================
        // GET IMAGEN
        // ============================================================
        [HttpGet("imagen/{nombreArchivo}")]
        public IActionResult GetImagenLiquidacionBl(string nombreArchivo)
        {
            var nombreSanitizado = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombreSanitizado)) return BadRequest("Nombre de archivo inválido.");
            var path = Path.Combine(UploadPathFisico, nombreSanitizado);
            if (!System.IO.File.Exists(path)) return NotFound($"Archivo no encontrado: {nombreSanitizado}");
            Response.Headers["ngrok-skip-browser-warning"] = "true";
            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return File(System.IO.File.OpenRead(path), DetermineContentType(nombreSanitizado));
        }

        // ============================================================
        // GET LISTAR IMÁGENES
        // ============================================================
        [HttpGet("liquidacionbl/imagenes/lista")]
        public IActionResult ListarImagenesDisponibles()
        {
            try
            {
                if (!Directory.Exists(UploadPathFisico)) return NotFound($"Directorio no encontrado: {UploadPathFisico}");
                var archivos = Directory.GetFiles(UploadPathFisico)
                    .Select(f => new
                    {
                        NombreArchivo = Path.GetFileName(f),
                        Tamaño = new FileInfo(f).Length,
                        Extension = Path.GetExtension(f),
                        FechaModificacion = System.IO.File.GetLastWriteTime(f)
                    }).ToList();
                return Ok(new { DirectorioBase = UploadPathFisico, TotalArchivos = archivos.Count, Archivos = archivos });
            }
            catch (Exception ex) { return StatusCode(500, $"Error al listar archivos: {ex.Message}"); }
        }

        // ============================================================
        // PUT UPDATE
        // ============================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromForm] LiquidacionBlModel model,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM liquidacionbl WHERE id = @id", connection, transaction);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0) { await transaction.RollbackAsync(); return NotFound($"No se encontró el registro con ID: {id}"); }
                var cmd = new NpgsqlCommand("UPDATE liquidacionbl SET idinviocebl=@idinvoicebl, iddetalle=@iddetalle, cantidad=@cantidad, unidad=@unidad, estado=@estado, observacion=@observacion, fecha=@fecha, extra=@extra WHERE id=@id", connection, transaction);
                cmd.Parameters.AddWithValue("@idinvoicebl", model.Idinvoicebl);
                cmd.Parameters.AddWithValue("@iddetalle", model.Iddetalle);
                cmd.Parameters.AddWithValue("@cantidad", model.Cantidad);
                cmd.Parameters.AddWithValue("@unidad", model.Unidad ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@estado", model.Estado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@observacion", model.Observacion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@fecha", model.Fecha ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@extra", model.Extra ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@id", id);
                await cmd.ExecuteNonQueryAsync();
                await transaction.CommitAsync();
                return Ok(new { message = "Registro actualizado exitosamente", id });
            }
            catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al actualizar el registro: {ex.Message}"); }
        }

        // ============================================================
        // PUT ACTUA/{id}
        // ============================================================
        public class UpdateLiquidacionModel
        {
            public string? descripcionActualizada { get; set; }
            public string? ubicacionf { get; set; }
            public int? cantverif { get; set; }
            public string? codigoVhcr { get; set; }
            public string? estado2 { get; set; }
            public string? observacion { get; set; }
        }

        [HttpPut("actua/{id}")]
        public async Task<IActionResult> UpdateTextData(int id, [FromBody] UpdateLiquidacionModel model,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM liquidacionbl WHERE id = @id", connection, transaction);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0) { await transaction.RollbackAsync(); return NotFound($"No se encontró el registro con ID: {id}"); }
                var cmd = new NpgsqlCommand("UPDATE liquidacionbl SET descripcionactualizada=@descripcionactualizada, ubicacionf=@ubicacionf, cantverif=@cantverif, codvhcr=@codigovhcr, estado2=@estado2, observacion=@observacion WHERE id=@id", connection, transaction);
                cmd.Parameters.AddWithValue("@descripcionactualizada", model.descripcionActualizada ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ubicacionf", model.ubicacionf ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@cantverif", model.cantverif ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@codigovhcr", model.codigoVhcr ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@estado2", model.estado2 ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@observacion", model.observacion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@id", id);
                await cmd.ExecuteNonQueryAsync();
                await transaction.CommitAsync();
                return Ok(new { message = "Registro actualizado exitosamente", id });
            }
            catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al actualizar el registro: {ex.Message}"); }
        }

        // ============================================================
        // DELETE
        // ============================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id,
            CancellationToken ct = default)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var chk = new NpgsqlCommand("SELECT COUNT(*) FROM liquidacionbl WHERE id = @id", connection);
                chk.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await chk.ExecuteScalarAsync()) == 0) return NotFound($"No se encontró el registro con ID: {id}");
                var delImg = new NpgsqlCommand("DELETE FROM imgrepbl WHERE idliquidacionbl = @id", connection);
                delImg.Parameters.AddWithValue("@id", id);
                await delImg.ExecuteNonQueryAsync();
                var del = new NpgsqlCommand("DELETE FROM liquidacionbl WHERE id = @id", connection);
                del.Parameters.AddWithValue("@id", id);
                return await del.ExecuteNonQueryAsync() > 0
                    ? Ok(new { message = "Registro eliminado exitosamente", id })
                    : BadRequest("No se pudo eliminar el registro");
            }
            catch (Exception ex) { return BadRequest($"Error al eliminar el registro: {ex.Message}"); }
        }

        // ============================================================
        // DTOs
        // ============================================================
        public class LiquidacionBlDetalleDto
        {
            public int IdLiquidacion { get; set; }
            public int IdDetalleBl { get; set; }
            public int Cantidad { get; set; }
            public int? CantidadVerificada { get; set; }
            public string Unidad { get; set; }
            public string Estado { get; set; }
            public string Estado2 { get; set; }
            public string Observacion { get; set; }
            public DateTime Fecha { get; set; }
            public bool Extra { get; set; }
            public string Ubicacion { get; set; }
            public int IdUsuario { get; set; }
            public string NombreUsuario { get; set; }
            public string Proveedor { get; set; }
            public int IdInvoiceBl { get; set; }
            public string InvoiceN { get; set; }
            public string BlNombre { get; set; }
            public string InvoiceBlNombre { get; set; }
            public string CodigoProducto { get; set; }
            public string? CodigoVhcr { get; set; }
            public string DescripcionEspanol { get; set; }
            public string? DescripcionActualizada { get; set; }
            public string? Ubicacionf { get; set; }
            public string ArticuloOracle { get; set; }
            public string UbicacionOracle { get; set; }
            public List<ImagenLiquidacionDto> Imagenes { get; set; }
        }

        public class ImagenLiquidacionDto
        {
            public int IdImagen { get; set; }
            public string Url { get; set; }
            public string NombreArchivo { get; set; }
        }

        // URL helper para imágenes
        private string BuildImageUrl(string nombreImagen) =>
            $"{Request.Scheme}://{Request.Host}/api/api/LiquidacionBl/imagen/{nombreImagen}";

        // ============================================================
        // GET ALL LIQUIDACIONES DETALLADAS
        // ============================================================
        [HttpGet("GetAllLiquidacionesDetalladas")]
        public async Task<ActionResult<IEnumerable<LiquidacionBlDetalleDto>>> GetAllLiquidacionesDetalladas(CancellationToken ct = default)
        {
            var liquidaciones = new List<LiquidacionBlDetalleDto>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var sql = @"SELECT lb.id AS IdLiquidacion, lb.iddetalle AS IdDetalleBl, lb.cantidad AS Cantidad,
                    lb.unidad AS Unidad, lb.estado AS Estado, lb.observacion AS Observacion,
                    lb.fecha AS Fecha, lb.extra AS Extra, lb.usuario AS IdUsuario, lb.ubicacion AS Ubtemp,
                    u.nombre_usuario AS NombreUsuario, ib.id AS IdInvoiceBl, inv.invoicen AS InvoiceN,
                    bl.nombre AS BlNombre, ib.invoicebl AS InvoiceBlNombre,
                    d.codigo AS CodigoProducto, d.descripcion AS DescripcionEspanol,
                    img.id AS IdImagen, img.ruta AS RutaImagen, img.nombre AS NombreImagen
                FROM liquidacionbl lb
                LEFT JOIN usuarios u ON lb.usuario = u.id
                LEFT JOIN bl bl ON lb.idinviocebl = bl.id
                LEFT JOIN invoicebl ib ON ib.id = lb.idinviocebl
                LEFT JOIN detalleinvoicebl d ON lb.iddetalle = d.id
                LEFT JOIN ordenescompra inv ON ib.ordenid = inv.orden_id
                LEFT JOIN imgrepbl img ON lb.id = img.idinvdetail
                ORDER BY bl.id;";
                await using var command = new NpgsqlCommand(sql, connection);
                await using var reader = await command.ExecuteReaderAsync(ct);
                var map = new Dictionary<int, LiquidacionBlDetalleDto>();
                while (await reader.ReadAsync(ct))
                {
                    var idLiq = reader.GetInt32("IdLiquidacion");
                    if (!map.TryGetValue(idLiq, out var liq))
                    {
                        liq = new LiquidacionBlDetalleDto
                        {
                            IdLiquidacion = idLiq,
                            IdDetalleBl = reader.GetInt32("IdDetalleBl"),
                            Cantidad = reader.GetInt32("Cantidad"),
                            Unidad = reader.GetString("Unidad"),
                            Estado = reader.GetString("Estado"),
                            Observacion = reader.IsDBNull("Observacion") ? null : reader.GetString("Observacion"),
                            Fecha = reader.GetDateTime("Fecha"),
                            Extra = ConvertToBoolean(reader.IsDBNull("Extra") ? null : reader.GetString("Extra")),
                            Ubicacion = reader.GetString("Ubtemp"),
                            IdUsuario = reader.GetInt32("IdUsuario"),
                            NombreUsuario = reader.IsDBNull("NombreUsuario") ? null : reader.GetString("NombreUsuario"),
                            IdInvoiceBl = reader.IsDBNull("IdInvoiceBl") ? 0 : reader.GetInt32("IdInvoiceBl"),
                            InvoiceN = reader.IsDBNull("InvoiceN") ? null : reader.GetString("InvoiceN"),
                            BlNombre = reader.IsDBNull("BlNombre") ? null : reader.GetString("BlNombre"),
                            InvoiceBlNombre = reader.IsDBNull("InvoiceBlNombre") ? null : reader.GetString("InvoiceBlNombre"),
                            CodigoProducto = reader.IsDBNull("CodigoProducto") ? null : reader.GetString("CodigoProducto"),
                            DescripcionEspanol = reader.IsDBNull("DescripcionEspanol") ? null : reader.GetString("DescripcionEspanol"),
                            Imagenes = new List<ImagenLiquidacionDto>()
                        };
                        map.Add(idLiq, liq); liquidaciones.Add(liq);
                    }
                    if (!reader.IsDBNull("IdImagen"))
                    {
                        var idImg = reader.GetInt32("IdImagen");
                        if (!liq.Imagenes.Any(i => i.IdImagen == idImg))
                            liq.Imagenes.Add(new ImagenLiquidacionDto
                            {
                                IdImagen = idImg,
                                NombreArchivo = reader.IsDBNull("NombreImagen") ? null : reader.GetString("NombreImagen"),
                                // ✅ URL correcta apuntando al endpoint de imágenes
                                Url = reader.IsDBNull("NombreImagen") ? null : BuildImageUrl(reader.GetString("NombreImagen"))
                            });
                    }
                }
            }
            catch (Exception ex) { return StatusCode(500, $"Error interno del servidor: {ex.Message}"); }
            if (!liquidaciones.Any()) return NotFound("No se encontraron liquidaciones con detalles.");
            return Ok(liquidaciones);
        }


        [HttpGet("GetAllLiquidacionesDetalladasnuevo")]
        public async Task<ActionResult<IEnumerable<LiquidacionBlDetalleDtonuevo>>> GetAllLiquidacionesDetalladasnuevo(CancellationToken ct = default)
        {
            var liquidaciones = new List<LiquidacionBlDetalleDtonuevo>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);

                var sql = @"
            SELECT
                lb.id                       AS IdLiquidacion,
                lb.iddetalle                AS IdDetalleBl,
                lb.cantidad                 AS Cantidad,
                lb.unidad                   AS Unidad,
                lb.estado                   AS Estado,
                lb.estado2                  AS Estado2,
                lb.observacion              AS Observacion,
                lb.fecha                    AS Fecha,
                lb.extra                    AS Extra,
                lb.ubicacion                AS Ubtemp,
                lb.codvhcr                  AS CodVhcr,
                lb.descripcionactualizada   AS Dactualizada,
                lb.caracteristicas          AS Caracteristica,
                lb.usuario                  AS IdUsuario,
                u.nombre_usuario            AS NombreUsuario,
                ib.id                       AS IdInvoiceBl,
                inv.invoicen                AS InvoiceN,
                bl.nombre                   AS BlNombre,
                ib.invoicebl                AS InvoiceBlNombre,
                d.codigo                    AS CodigoProducto,
                d.descripcion               AS DescripcionEspanol,
                img.id                      AS IdImagen,
                img.ruta                    AS RutaImagen,
                img.nombre                  AS NombreImagen
            FROM liquidacionbl lb
            LEFT JOIN usuarios          u   ON lb.usuario     = u.id
            LEFT JOIN bl                bl  ON lb.idinviocebl = bl.id
            LEFT JOIN invoicebl         ib  ON ib.id          = lb.idinviocebl
            LEFT JOIN detalleinvoicebl  d   ON lb.iddetalle   = d.id
            LEFT JOIN ordenescompra     inv ON ib.ordenid     = inv.orden_id
            LEFT JOIN imgrepbl          img ON lb.id          = img.idinvdetail
            ORDER BY lb.id;";

                await using var command = new NpgsqlCommand(sql, connection);
                await using var reader = await command.ExecuteReaderAsync(ct);

                var map = new Dictionary<int, LiquidacionBlDetalleDtonuevo>();

                while (await reader.ReadAsync(ct))
                {
                    var idLiq = reader.GetInt32("IdLiquidacion");

                    if (!map.TryGetValue(idLiq, out var liq))
                    {
                        liq = new LiquidacionBlDetalleDtonuevo
                        {
                            // liquidacionbl — todos los campos que NO son PK pueden ser null
                            IdLiquidacion = idLiq,
                            IdDetalleBl = reader.IsDBNull("IdDetalleBl") ? 0 : reader.GetInt32("IdDetalleBl"),
                            Cantidad = reader.IsDBNull("Cantidad") ? 0 : reader.GetInt32("Cantidad"),
                            Unidad = reader.IsDBNull("Unidad") ? null : reader.GetString("Unidad"),
                            Estado = reader.IsDBNull("Estado") ? null : reader.GetString("Estado"),
                            Estado2 = reader.IsDBNull("Estado2") ? null : reader.GetString("Estado2"),
                            Observacion = reader.IsDBNull("Observacion") ? null : reader.GetString("Observacion"),
                            Fecha = reader.IsDBNull("Fecha") ? null : reader.GetDateTime("Fecha"),         // timestamp nullable
                            Extra = reader.IsDBNull("Extra") ? null : ConvertToBoolean(reader.GetString("Extra")),
                            Ubicacion = reader.IsDBNull("Ubtemp") ? null : reader.GetString("Ubtemp"),
                            CodVhcr = reader.IsDBNull("CodVhcr") ? null : reader.GetString("CodVhcr"),
                            Dactualizada = reader.IsDBNull("Dactualizada") ? null : reader.GetString("Dactualizada"),
                            Caracteristica = reader.IsDBNull("Caracteristica") ? null : reader.GetString("Caracteristica"),
                            IdUsuario = reader.IsDBNull("IdUsuario") ? 0 : reader.GetInt32("IdUsuario"),        // integer nullable
                                                                                                                // LEFT JOINs — todos nullable
                            NombreUsuario = reader.IsDBNull("NombreUsuario") ? null : reader.GetString("NombreUsuario"),
                            IdInvoiceBl = reader.IsDBNull("IdInvoiceBl") ? 0 : reader.GetInt32("IdInvoiceBl"),
                            InvoiceN = reader.IsDBNull("InvoiceN") ? null : reader.GetString("InvoiceN"),
                            BlNombre = reader.IsDBNull("BlNombre") ? null : reader.GetString("BlNombre"),
                            InvoiceBlNombre = reader.IsDBNull("InvoiceBlNombre") ? null : reader.GetString("InvoiceBlNombre"),
                            CodigoProducto = reader.IsDBNull("CodigoProducto") ? null : reader.GetString("CodigoProducto"),
                            DescripcionEspanol = reader.IsDBNull("DescripcionEspanol") ? null : reader.GetString("DescripcionEspanol"),
                            Imagenes = new List<ImagenLiquidacionDto>()
                        };
                        map.Add(idLiq, liq);
                        liquidaciones.Add(liq);
                    }

                    if (!reader.IsDBNull("IdImagen"))
                    {
                        var idImg = reader.GetInt32("IdImagen");
                        if (!liq.Imagenes.Any(i => i.IdImagen == idImg))
                            liq.Imagenes.Add(new ImagenLiquidacionDto
                            {
                                IdImagen = idImg,
                                NombreArchivo = reader.IsDBNull("NombreImagen") ? null : reader.GetString("NombreImagen"),
                                Url = reader.IsDBNull("NombreImagen") ? null : BuildImageUrl(reader.GetString("NombreImagen"))
                            });
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error interno del servidor: {ex.Message}");
            }

            if (!liquidaciones.Any())
                return NotFound("No se encontraron liquidaciones con detalles.");

            return Ok(liquidaciones);
        }


        // ─── DTO actualizado ──────────────────────────────────────────────────────
        public class LiquidacionBlDetalleDtonuevo
        {
            public int IdLiquidacion { get; set; }
            public int IdDetalleBl { get; set; }
            public int Cantidad { get; set; }
            public string? Unidad { get; set; }
            public string? Estado { get; set; }
            public string? Estado2 { get; set; }
            public string? Observacion { get; set; }
            public DateTime? Fecha { get; set; }   // ← DateTime? (nullable)
            public bool? Extra { get; set; }
            public string? Ubicacion { get; set; }
            public string? CodVhcr { get; set; }
            public string? Dactualizada { get; set; }
            public string? Caracteristica { get; set; }
            public int IdUsuario { get; set; }
            public string? NombreUsuario { get; set; }
            public int IdInvoiceBl { get; set; }
            public string? InvoiceN { get; set; }
            public string? BlNombre { get; set; }
            public string? InvoiceBlNombre { get; set; }
            public string? CodigoProducto { get; set; }
            public string? DescripcionEspanol { get; set; }
            public List<ImagenLiquidacionDto> Imagenes { get; set; } = new();
        }


        // ============================================================
        // GET LIQUIDACIONES DETALLADAS 22/{id}
        // ============================================================
        [HttpGet("GetAllLiquidacionesDetalladas22/{id}")]
        public async Task<ActionResult<IEnumerable<LiquidacionBlDetalleDto>>> GetAllLiquidacionesDetalladas22(int id, CancellationToken ct = default)
        {
            var liquidaciones = new List<LiquidacionBlDetalleDto>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var sql = @"SELECT lb.id AS IdLiquidacion, lb.iddetalle AS IdDetalleBl, lb.cantidad AS Cantidad,
                    lb.unidad AS Unidad, lb.estado AS Estado, lb.estado2 AS Estado2, lb.observacion AS Observacion,
                    lb.fecha AS Fecha, lb.extra AS Extra, lb.usuario AS IdUsuario, lb.ubicacion AS Ubtemp,
                    lb.descripcionactualizada AS Desctemp, lb.ubicacionf AS Ubftemp, lb.codvhcr AS Codvhcr, lb.cantverif AS Cantverif,
                    u.nombre_usuario AS NombreUsuario, ib.id AS IdInvoiceBl, inv.invoicen AS InvoiceN,
                    bl.nombre AS BlNombre, ib.invoicebl AS InvoiceBlNombre,
                    d.codigo AS CodigoProducto, d.descripcion AS DescripcionEspanol,
                    img.id AS IdImagen, img.ruta AS RutaImagen, img.nombre AS NombreImagen
                FROM liquidacionbl lb
                INNER JOIN bl bl ON lb.idinviocebl = bl.id
                LEFT JOIN usuarios u ON lb.usuario = u.id
                LEFT JOIN invoicebl ib ON ib.idbl = bl.id
                LEFT JOIN detalleinvoicebl d ON lb.iddetalle = d.id
                LEFT JOIN ordenescompra inv ON ib.ordenid = inv.orden_id
                LEFT JOIN imgrepbl img ON d.id = img.idinvdetail
                WHERE bl.id = @blId ORDER BY lb.id;";
                await using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("blId", id);
                await using var reader = await command.ExecuteReaderAsync(ct);
                var map = new Dictionary<int, LiquidacionBlDetalleDto>();
                while (await reader.ReadAsync(ct))
                {
                    var idLiq = reader.GetInt32("IdLiquidacion");
                    if (!map.TryGetValue(idLiq, out var liq))
                    {
                        liq = new LiquidacionBlDetalleDto
                        {
                            IdLiquidacion = idLiq,
                            IdDetalleBl = reader.GetInt32("IdDetalleBl"),
                            Cantidad = reader.GetInt32("Cantidad"),
                            CantidadVerificada = reader.IsDBNull(reader.GetOrdinal("Cantverif")) ? 0 : reader.GetInt32("Cantverif"),
                            Unidad = reader.IsDBNull("Unidad") ? null : reader.GetString("Unidad"),
                            Estado = reader.IsDBNull("Estado") ? null : reader.GetString("Estado"),
                            Estado2 = reader.IsDBNull("Estado2") ? null : reader.GetString("Estado2"),
                            Observacion = reader.IsDBNull("Observacion") ? null : reader.GetString("Observacion"),
                            Fecha = reader.GetDateTime("Fecha"),
                            Extra = ConvertToBoolean(reader.IsDBNull("Extra") ? null : reader.GetString("Extra")),
                            Ubicacion = reader.IsDBNull("Ubtemp") ? null : reader.GetString("Ubtemp"),
                            DescripcionActualizada = reader.IsDBNull("Desctemp") ? null : reader.GetString("Desctemp"),
                            Ubicacionf = reader.IsDBNull("Ubftemp") ? null : reader.GetString("Ubftemp"),
                            CodigoVhcr = reader.IsDBNull("Codvhcr") ? null : reader.GetString("Codvhcr"),
                            IdUsuario = reader.GetInt32("IdUsuario"),
                            NombreUsuario = reader.IsDBNull("NombreUsuario") ? null : reader.GetString("NombreUsuario"),
                            IdInvoiceBl = reader.IsDBNull("IdInvoiceBl") ? 0 : reader.GetInt32("IdInvoiceBl"),
                            InvoiceN = reader.IsDBNull("InvoiceN") ? null : reader.GetString("InvoiceN"),
                            BlNombre = reader.IsDBNull("BlNombre") ? null : reader.GetString("BlNombre"),
                            InvoiceBlNombre = reader.IsDBNull("InvoiceBlNombre") ? null : reader.GetString("InvoiceBlNombre"),
                            CodigoProducto = reader.IsDBNull("CodigoProducto") ? null : reader.GetString("CodigoProducto"),
                            DescripcionEspanol = reader.IsDBNull("DescripcionEspanol") ? null : reader.GetString("DescripcionEspanol"),
                            Imagenes = new List<ImagenLiquidacionDto>()
                        };
                        map.Add(idLiq, liq); liquidaciones.Add(liq);
                    }
                    if (!reader.IsDBNull("IdImagen"))
                    {
                        var idImg = reader.GetInt32("IdImagen");
                        if (!liq.Imagenes.Any(i => i.IdImagen == idImg))
                            liq.Imagenes.Add(new ImagenLiquidacionDto
                            {
                                IdImagen = idImg,
                                NombreArchivo = reader.IsDBNull("NombreImagen") ? null : reader.GetString("NombreImagen"),
                                // ✅ URL correcta
                                Url = reader.IsDBNull("NombreImagen") ? null : BuildImageUrl(reader.GetString("NombreImagen"))
                            });
                    }
                }
            }
            catch (Exception ex) { return StatusCode(500, $"Error interno del servidor: {ex.Message}"); }
            if (!liquidaciones.Any()) return NotFound($"No se encontraron liquidaciones para el BL con ID: {id}.");
            return Ok(liquidaciones);
        }

        // ============================================================
        // GET LIQUIDACIONES DETALLADAS/{id}  (con Oracle)
        // ============================================================
        [HttpGet("GetAllLiquidacionesDetalladas/{id}")]
        public async Task<ActionResult<IEnumerable<LiquidacionBlDetalleDto>>> GetAllLiquidacionesDetalladas(int id, CancellationToken ct = default)
        {
            var liquidaciones = new List<LiquidacionBlDetalleDto>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var sql = @"SELECT lb.id AS IdLiquidacion, lb.iddetalle AS IdDetalleBl, lb.cantidad AS Cantidad,
                    lb.unidad AS Unidad, lb.estado AS Estado, lb.estado2 AS Estado2, lb.observacion AS Observacion,
                    lb.fecha AS Fecha, lb.extra AS Extra, lb.usuario AS IdUsuario, lb.ubicacion AS Ubtemp,
                    lb.descripcionactualizada AS Desctemp, lb.ubicacionf AS Ubftemp, lb.codvhcr AS Codvhcr, lb.cantverif AS Cantverif,
                    u.nombre_usuario AS NombreUsuario, ib.id AS IdInvoiceBl, inv.invoicen AS InvoiceN,
                    bl.nombre AS BlNombre, ib.invoicebl AS InvoiceBlNombre,
                    d.codigo AS CodigoProducto, d.descripcion AS DescripcionEspanol,
                    img.id AS IdImagen, img.ruta AS RutaImagen, img.nombre AS NombreImagen
                FROM liquidacionbl lb
                INNER JOIN bl bl ON lb.idinviocebl = bl.id
                LEFT JOIN usuarios u ON lb.usuario = u.id
                LEFT JOIN invoicebl ib ON ib.idbl = bl.id
                LEFT JOIN detalleinvoicebl d ON lb.iddetalle = d.id
                LEFT JOIN ordenescompra inv ON ib.ordenid = inv.orden_id
                LEFT JOIN imgrepbl img ON d.id = img.idinvdetail
                WHERE bl.id = @blId ORDER BY lb.id;";
                await using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("blId", id);
                await using var reader = await command.ExecuteReaderAsync(ct);
                var map = new Dictionary<int, LiquidacionBlDetalleDto>();
                while (await reader.ReadAsync(ct))
                {
                    var idLiq = reader.GetInt32("IdLiquidacion");
                    if (!map.TryGetValue(idLiq, out var liq))
                    {
                        liq = new LiquidacionBlDetalleDto
                        {
                            IdLiquidacion = idLiq,
                            IdDetalleBl = reader.GetInt32("IdDetalleBl"),
                            Cantidad = reader.GetInt32("Cantidad"),
                            CantidadVerificada = reader.IsDBNull(reader.GetOrdinal("Cantverif")) ? 0 : reader.GetInt32("Cantverif"),
                            Unidad = reader.IsDBNull("Unidad") ? null : reader.GetString("Unidad"),
                            Estado = reader.IsDBNull("Estado") ? null : reader.GetString("Estado"),
                            Estado2 = reader.IsDBNull("Estado2") ? null : reader.GetString("Estado2"),
                            Observacion = reader.IsDBNull("Observacion") ? null : reader.GetString("Observacion"),
                            Fecha = reader.GetDateTime("Fecha"),
                            Extra = ConvertToBoolean(reader.IsDBNull("Extra") ? null : reader.GetString("Extra")),
                            Ubicacion = reader.IsDBNull("Ubtemp") ? null : reader.GetString("Ubtemp"),
                            DescripcionActualizada = reader.IsDBNull("Desctemp") ? null : reader.GetString("Desctemp"),
                            Ubicacionf = reader.IsDBNull("Ubftemp") ? null : reader.GetString("Ubftemp"),
                            CodigoVhcr = reader.IsDBNull("Codvhcr") ? null : reader.GetString("Codvhcr"),
                            IdUsuario = reader.GetInt32("IdUsuario"),
                            NombreUsuario = reader.IsDBNull("NombreUsuario") ? null : reader.GetString("NombreUsuario"),
                            IdInvoiceBl = reader.IsDBNull("IdInvoiceBl") ? 0 : reader.GetInt32("IdInvoiceBl"),
                            InvoiceN = reader.IsDBNull("InvoiceN") ? null : reader.GetString("InvoiceN"),
                            BlNombre = reader.IsDBNull("BlNombre") ? null : reader.GetString("BlNombre"),
                            InvoiceBlNombre = reader.IsDBNull("InvoiceBlNombre") ? null : reader.GetString("InvoiceBlNombre"),
                            CodigoProducto = reader.IsDBNull("CodigoProducto") ? null : reader.GetString("CodigoProducto"),
                            DescripcionEspanol = reader.IsDBNull("DescripcionEspanol") ? null : reader.GetString("DescripcionEspanol"),
                            Imagenes = new List<ImagenLiquidacionDto>()
                        };
                        map.Add(idLiq, liq); liquidaciones.Add(liq);
                    }
                    if (!reader.IsDBNull("IdImagen"))
                    {
                        var idImg = reader.GetInt32("IdImagen");
                        if (!liq.Imagenes.Any(i => i.IdImagen == idImg))
                            liq.Imagenes.Add(new ImagenLiquidacionDto
                            {
                                IdImagen = idImg,
                                NombreArchivo = reader.IsDBNull("NombreImagen") ? null : reader.GetString("NombreImagen"),
                                // ✅ URL correcta
                                Url = reader.IsDBNull("NombreImagen") ? null : BuildImageUrl(reader.GetString("NombreImagen"))
                            });
                    }
                }

                // Enriquecer con Oracle
                var codigosUnicos = liquidaciones
                    .Where(l => !string.IsNullOrWhiteSpace(l.CodigoProducto))
                    .Select(l => l.CodigoProducto).Distinct().ToList();
                var resultadosOracle = await Task.WhenAll(
                    codigosUnicos.Select(async c => (Codigo: c, Datos: await ObtenerUbicacionOracleAsync(c))));
                var mapaOracle = resultadosOracle
                    .Where(r => r.Datos.HasValue)
                    .ToDictionary(r => r.Codigo, r => r.Datos!.Value);
                foreach (var liq in liquidaciones)
                    if (!string.IsNullOrWhiteSpace(liq.CodigoProducto) && mapaOracle.TryGetValue(liq.CodigoProducto, out var oraData))
                    { liq.ArticuloOracle = oraData.Articulo; liq.UbicacionOracle = oraData.Ubicacion; }
            }
            catch (Exception ex) { return StatusCode(500, $"Error interno del servidor: {ex.Message}"); }
            if (!liquidaciones.Any()) return NotFound($"No se encontraron liquidaciones para el BL con ID: {id}.");
            return Ok(liquidaciones);
        }

        // ============================================================
        // GET BUSCARCODIGO
        // ============================================================
        [HttpGet("buscarcodigo")]
        public async Task<IActionResult> BuscarPorCodigo([FromQuery] string codigo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return BadRequest("El parámetro 'codigo' es requerido.");
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var query = @"SELECT dib.*, ib.invoicebl AS invoicebl_nombre, ib.estado AS ibl_estado,
                    bl.nombre AS bl_nombre, bl.estado AS bl_estado,
                    lb.id AS liquidacionbl_id, lb.cantidad AS liquidacionbl_cantidad,
                    lb.estado AS liquidacionbl_estado, lb.observacion AS liquidacionbl_observacion,
                    lb.ubicacion AS liquidacionbl_ubicacion, lb.fecha AS liquidacionbl_fecha
                FROM detalleinvoicebl dib
                JOIN invoicebl ib ON dib.invoiceblid = ib.id
                LEFT JOIN bl bl ON ib.idbl = bl.id
                INNER JOIN liquidacionbl lb ON dib.id = lb.iddetalle
                WHERE dib.codigo = @codigo";
                var found = new List<object>();
                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    found.Add(new
                    {
                        id = reader["id"],
                        invoiceblid = reader["invoiceblid"],
                        producto_id = reader["producto_id"],
                        codigo = reader["codigo"],
                        descripcion = reader["descripcion"],
                        invoicebl_nombre = reader["invoicebl_nombre"],
                        invoicebl_estado = reader["ibl_estado"],
                        bl_nombre = reader.IsDBNull("bl_nombre") ? null : reader["bl_nombre"],
                        bl_estado = reader.IsDBNull("bl_estado") ? null : reader["bl_estado"],
                        liquidacionbl_id = reader.IsDBNull("liquidacionbl_id") ? (int?)null : reader.GetInt32("liquidacionbl_id"),
                        liquidacionbl_cantidad = reader.IsDBNull("liquidacionbl_cantidad") ? (int?)null : reader.GetInt32("liquidacionbl_cantidad"),
                        liquidacionbl_estado = reader.IsDBNull("liquidacionbl_estado") ? null : reader["liquidacionbl_estado"],
                        liquidacionbl_ubicacion = reader.IsDBNull("liquidacionbl_ubicacion") ? null : reader["liquidacionbl_ubicacion"],
                        liquidacionbl_observacion = reader.IsDBNull("liquidacionbl_observacion") ? null : reader["liquidacionbl_observacion"],
                        liquidacionbl_fecha = reader.IsDBNull("liquidacionbl_fecha") ? (DateTime?)null : reader.GetDateTime("liquidacionbl_fecha")
                    });
                if (found.Count == 0) return NotFound($"No se encontró el código '{codigo}'.");
                return Ok(found);
            }
            catch (Exception ex) { return StatusCode(500, $"Error al buscar el detalle por código: {ex.Message}"); }
        }

        // ============================================================
        // GET LIQUIDADOS / NO-LIQUIDADOS
        // ============================================================
        [HttpGet("liquidados")]
        public async Task<IActionResult> GetBlLiquidados(CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var cmd = new NpgsqlCommand(@"SELECT DISTINCT bl.id, bl.nombre, bl.estado, pro.nombre AS proveedor,
                    COUNT(liq.id) as total_liquidaciones, SUM(liq.cantidad) as cantidad_total_liquidada
                FROM bl
                INNER JOIN invoicebl ib ON bl.id = ib.idbl
                INNER JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid
                INNER JOIN liquidacionbl liq ON dib.id = liq.iddetalle
                LEFT JOIN ordenescompra inv ON ib.ordenid = inv.orden_id
                INNER JOIN cotizaciones cot ON inv.idcotizacion = cot.cotizacionid
                LEFT JOIN proveedores pro ON cot.proveedorid = pro.proveedor_id
                GROUP BY bl.id, bl.nombre, bl.estado, proveedor ORDER BY bl.id DESC", connection);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "nombre", reader["nombre"] }, { "proveedor", reader["proveedor"] },
                        { "estado", reader["estado"] }, { "total_liquidaciones", reader["total_liquidaciones"] },
                        { "cantidad_total_liquidada", reader["cantidad_total_liquidada"] }
                    });
                return result.Count == 0
                    ? Ok(new { message = "No se encontraron BL con liquidaciones registradas.", data = result })
                    : Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        [HttpGet("liquidados-simple")]
        public async Task<IActionResult> GetBlLiquidadosSimple(CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var cmd = new NpgsqlCommand(@"SELECT bl.id, bl.nombre, bl.estado FROM bl
                    WHERE EXISTS (SELECT 1 FROM liquidacionbl liq
                        INNER JOIN detalleinvoicebl dib ON liq.iddetalle = dib.id
                        INNER JOIN invoicebl ib ON dib.invoiceblid = ib.id
                        WHERE ib.idbl = bl.id)
                    ORDER BY bl.id DESC", connection);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object> { { "id", reader["id"] }, { "nombre", reader["nombre"] }, { "estado", reader["estado"] } });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        [HttpGet("liquidados-detallado")]
        public async Task<IActionResult> GetBlLiquidadosDetallado(CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var cmd = new NpgsqlCommand(@"SELECT DISTINCT bl.id, bl.nombre, bl.estado, ib.invoicebl, oc.invoicen,
                    COUNT(DISTINCT liq.idliquidacionbl) as total_liquidaciones, SUM(liq.cantidad) as cantidad_total_liquidada,
                    MIN(liq.fecha) as primera_liquidacion, MAX(liq.fecha) as ultima_liquidacion
                FROM bl INNER JOIN invoicebl ib ON bl.id = ib.idbl
                INNER JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid
                INNER JOIN liquidacionbl liq ON dib.id = liq.iddetalle
                INNER JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                GROUP BY bl.id, bl.nombre, bl.estado, ib.invoicebl, oc.invoicen ORDER BY bl.id DESC", connection);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "nombre", reader["nombre"] }, { "estado", reader["estado"] },
                        { "invoicebl", reader["invoicebl"] }, { "invoicen", reader["invoicen"] },
                        { "total_liquidaciones", reader["total_liquidaciones"] },
                        { "cantidad_total_liquidada", reader["cantidad_total_liquidada"] },
                        { "primera_liquidacion", reader["primera_liquidacion"] },
                        { "ultima_liquidacion", reader["ultima_liquidacion"] }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        [HttpGet("no-liquidados")]
        public async Task<IActionResult> GetBlNoLiquidados(CancellationToken ct = default)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                var cmd = new NpgsqlCommand(@"SELECT bl.id, bl.nombre, bl.estado, ib.invoicebl, oc.invoicen
                FROM bl INNER JOIN invoicebl ib ON bl.id = ib.idbl
                INNER JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                WHERE NOT EXISTS (SELECT 1 FROM liquidacionbl liq
                    INNER JOIN detalleinvoicebl dib ON liq.iddetalle = dib.id
                    INNER JOIN invoicebl ib2 ON dib.invoiceblid = ib2.id
                    WHERE ib2.idbl = bl.id)
                ORDER BY bl.id DESC", connection);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    result.Add(new Dictionary<string, object>
                    {
                        { "id", reader["id"] }, { "nombre", reader["nombre"] }, { "estado", reader["estado"] },
                        { "invoicebl", reader["invoicebl"] }, { "invoicen", reader["invoicen"] }
                    });
                return Ok(result);
            }
            catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
        }

        // ============================================================
        // EXCEL / BODEGA
        // ============================================================
        public class BodegaImportallExcelModel { [Required] public string Codigo { get; set; } = string.Empty; [Required] public string Descripcion { get; set; } = string.Empty; [Required][Range(0, int.MaxValue)] public int Cantidad { get; set; } public string? Ubicacion { get; set; } = string.Empty; public int? Reservado { get; set; } public int? Maximos { get; set; } public int? Minimos { get; set; } public string? Estado { get; set; } = "activo"; public int? IdUsuario { get; set; } }
        public class ExcelImportResultModel { public bool Success { get; set; } public string Message { get; set; } = string.Empty; public int TotalRows { get; set; } public int ProcessedRows { get; set; } public int SuccessfulRows { get; set; } public int ErrorRows { get; set; } public List<string> Errors { get; set; } = new List<string>(); public List<string> Warnings { get; set; } = new List<string>(); }
        public class BodegaItemModel { public string Codigo { get; set; } public string Descripcion { get; set; } public int Cantidad { get; set; } public string Ubicacion { get; set; } public string Ubicacionprovisional { get; set; } public int? Maximos { get; set; } public int? Minimos { get; set; } public string Estado { get; set; } public int? IdUsuario { get; set; } public DateTime Fecha { get; set; } public int Reservada { get; set; } }
        public class BodegaListResponse { public bool Success { get; set; } public string Message { get; set; } public int TotalRecords { get; set; } public List<BodegaItemModel> Items { get; set; } = new List<BodegaItemModel>(); }
        public class ReservaRequestModel { [Required] public string Codigo { get; set; } = string.Empty; [Required] public int Cantidad { get; set; } }
        public class BodegaItemUpdateModel { public string Codigo { get; set; } public string Ubicacion { get; set; } public string UbicacionProvisional { get; set; } public string Estado { get; set; } }

        [HttpPost("upload-excel")]
        public async Task<IActionResult> UploadExcelData(IFormFile excelFile,
            CancellationToken ct = default)
        {
            if (excelFile == null || excelFile.Length == 0) return BadRequest(new { message = "No se ha seleccionado ningún archivo Excel." });
            var allowedExtensions = new[] { ".xls", ".xlsx", ".xlsm" };
            if (!allowedExtensions.Contains(Path.GetExtension(excelFile.FileName).ToLowerInvariant()))
                return BadRequest(new { message = $"Solo se permiten archivos Excel: {string.Join(", ", allowedExtensions)}" });
            var result = new ExcelImportResultModel();
            var errores = new List<string>(); var warnings = new List<string>();
            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
                using var stream = new MemoryStream();
                await excelFile.CopyToAsync(stream); stream.Position = 0;
                using var package = new ExcelPackage(stream);
                var worksheet = package.Workbook.Worksheets[0];
                if (worksheet == null) return BadRequest(new { message = "El archivo Excel no contiene hojas válidas." });
                var rowCount = worksheet.Dimension?.Rows ?? 0;
                if (rowCount <= 1) return BadRequest(new { message = "El archivo Excel está vacío o solo contiene encabezados." });
                result.TotalRows = rowCount - 1;
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                await using var transaction = await connection.BeginTransactionAsync(ct);
                try
                {
                    for (int row = 2; row <= rowCount; row++)
                    {
                        result.ProcessedRows++;
                        try
                        {
                            var codigo = worksheet.Cells[row, 1].Value?.ToString()?.Trim();
                            var descripcion = worksheet.Cells[row, 2].Value?.ToString()?.Trim();
                            var cantidadStr = worksheet.Cells[row, 3].Value?.ToString()?.Trim();
                            var ubicacion = worksheet.Cells[row, 4].Value?.ToString()?.Trim() ?? "";
                            var reservadoStr = worksheet.Cells[row, 5].Value?.ToString()?.Trim();
                            var maximosStr = worksheet.Cells[row, 6].Value?.ToString()?.Trim();
                            var minimosStr = worksheet.Cells[row, 7].Value?.ToString()?.Trim();
                            var estado = worksheet.Cells[row, 8].Value?.ToString()?.Trim() ?? "activo";
                            if (string.IsNullOrWhiteSpace(codigo)) { errores.Add($"Fila {row}: El código es obligatorio."); result.ErrorRows++; continue; }
                            if (string.IsNullOrWhiteSpace(descripcion)) { errores.Add($"Fila {row}: La descripción es obligatoria."); result.ErrorRows++; continue; }
                            if (!int.TryParse(cantidadStr, out int cantidad) || cantidad < 0) { errores.Add($"Fila {row}: La cantidad debe ser un entero positivo."); result.ErrorRows++; continue; }
                            int reservado = 0;
                            if (!string.IsNullOrWhiteSpace(reservadoStr) && (!int.TryParse(reservadoStr, out reservado) || reservado < 0)) { errores.Add($"Fila {row}: El valor reservado debe ser un entero positivo."); result.ErrorRows++; continue; }
                            int? maximos = null; if (!string.IsNullOrWhiteSpace(maximosStr) && int.TryParse(maximosStr, out int maximosVal)) maximos = maximosVal;
                            int? minimos = null; if (!string.IsNullOrWhiteSpace(minimosStr) && int.TryParse(minimosStr, out int minimosVal)) minimos = minimosVal;
                            var chk = new NpgsqlCommand("SELECT COUNT(*) FROM bodegaimportall WHERE codigo = @codigo", connection, transaction);
                            chk.Parameters.AddWithValue("@codigo", codigo);
                            if (Convert.ToInt32(await chk.ExecuteScalarAsync()) > 0) { warnings.Add($"Fila {row}: El código '{codigo}' ya existe. Se omitió."); continue; }
                            var ins = new NpgsqlCommand("INSERT INTO bodegaimportall (codigo, cantidad, ubicacion, maximos, minimos, estado, idusuario, fecha, reservada, descripcion) VALUES (@codigo, @cantidad, @ubicacion, @maximos, @minimos, @estado, @idusuario, @fecha, @reservada, @descripcion)", connection, transaction);
                            ins.Parameters.AddWithValue("@codigo", codigo); ins.Parameters.AddWithValue("@cantidad", cantidad);
                            ins.Parameters.AddWithValue("@ubicacion", ubicacion); ins.Parameters.AddWithValue("@maximos", (object?)maximos ?? DBNull.Value);
                            ins.Parameters.AddWithValue("@minimos", (object?)minimos ?? DBNull.Value); ins.Parameters.AddWithValue("@estado", estado);
                            ins.Parameters.AddWithValue("@idusuario", DBNull.Value); ins.Parameters.AddWithValue("@fecha", DateTime.Now);
                            ins.Parameters.AddWithValue("@reservada", reservado); ins.Parameters.AddWithValue("@descripcion", descripcion);
                            await ins.ExecuteNonQueryAsync(); result.SuccessfulRows++;
                        }
                        catch (Exception rowEx) { errores.Add($"Fila {row}: Error - {rowEx.Message}"); result.ErrorRows++; }
                    }
                    if (result.SuccessfulRows > 0) { await transaction.CommitAsync(); result.Success = true; result.Message = $"Importación completada. {result.SuccessfulRows} registros insertados."; }
                    else { await transaction.RollbackAsync(); result.Success = false; result.Message = "No se insertó ningún registro."; }
                }
                catch (Exception transEx) { await transaction.RollbackAsync(); result.Success = false; result.Message = $"Error de transacción: {transEx.Message}"; errores.Add(transEx.Message); }
                result.Errors = errores; result.Warnings = warnings;
                return Ok(result);
            }
            catch (Exception ex) { result.Success = false; result.Message = $"Error al procesar el archivo: {ex.Message}"; result.Errors.Add(ex.Message); return BadRequest(result); }
        }

        [HttpGet("excel-template")]
        public IActionResult DownloadExcelTemplate()
        {
            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Plantilla Bodega");
                string[] headers = { "CODIGO", "DESCRIPCION", "CANTIDAD", "UBICACION", "RESERVADO", "MAXIMOS", "MINIMOS", "ESTADO" };
                for (int i = 0; i < headers.Length; i++) worksheet.Cells[1, i + 1].Value = headers[i];
                using (var range = worksheet.Cells[1, 1, 1, 8])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                }
                object[] sampleData = { "PROD001", "Producto de ejemplo", 100, "A1-B2", 10, 500, 50, "activo" };
                for (int i = 0; i < sampleData.Length; i++) worksheet.Cells[2, i + 1].Value = sampleData[i];
                worksheet.Cells.AutoFitColumns();
                return File(package.GetAsByteArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Plantilla_Bodega_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
            }
            catch (Exception ex) { return BadRequest($"Error al generar la plantilla: {ex.Message}"); }
        }

        [HttpGet("bodega-items")]
        public async Task<IActionResult> GetBodegaItems(CancellationToken ct = default)
        {
            var response = new BodegaListResponse();
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                await using var cmd = new NpgsqlCommand("SELECT codigo, cantidad, ubicacion, maximos, minimos, estado, idusuario, fecha, reservada, descripcion, ubicacionprovisional FROM bodegaimportall ORDER BY id DESC", connection);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    response.Items.Add(new BodegaItemModel
                    {
                        Codigo = reader.GetString("codigo"),
                        Cantidad = reader.GetInt32("cantidad"),
                        Ubicacion = reader.IsDBNull("ubicacion") ? "" : reader.GetString("ubicacion"),
                        Ubicacionprovisional = reader.IsDBNull("ubicacionprovisional") ? "" : reader.GetString("ubicacionprovisional"),
                        Maximos = reader.IsDBNull("maximos") ? null : reader.GetInt32("maximos"),
                        Minimos = reader.IsDBNull("minimos") ? null : reader.GetInt32("minimos"),
                        Estado = reader.IsDBNull("estado") ? "activo" : reader.GetString("estado"),
                        IdUsuario = reader.IsDBNull("idusuario") ? null : reader.GetInt32("idusuario"),
                        Fecha = reader.GetDateTime("fecha"),
                        Reservada = reader.GetInt32("reservada"),
                        Descripcion = reader.GetString("descripcion")
                    });
                response.TotalRecords = response.Items.Count; response.Success = true;
                response.Message = $"Se encontraron {response.TotalRecords} registros.";
                return Ok(response);
            }
            catch (Exception ex) { response.Success = false; response.Message = $"Error: {ex.Message}"; return BadRequest(response); }
        }

        [HttpGet("bodega-items/{codigo}")]
        public async Task<IActionResult> GetBodegaItemByCodigo(string codigo,
            CancellationToken ct = default)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync(ct);
                await using var cmd = new NpgsqlCommand("SELECT codigo, cantidad, ubicacion, maximos, minimos, estado, idusuario, fecha, reservada, descripcion FROM bodegaimportall WHERE codigo = @codigo", connection);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                    return Ok(new
                    {
                        Success = true,
                        Message = "Registro encontrado.",
                        Item = new BodegaItemModel
                        {
                            Codigo = reader.GetString("codigo"),
                            Cantidad = reader.GetInt32("cantidad"),
                            Ubicacion = reader.IsDBNull("ubicacion") ? "" : reader.GetString("ubicacion"),
                            Maximos = reader.IsDBNull("maximos") ? null : reader.GetInt32("maximos"),
                            Minimos = reader.IsDBNull("minimos") ? null : reader.GetInt32("minimos"),
                            Estado = reader.IsDBNull("estado") ? "activo" : reader.GetString("estado"),
                            IdUsuario = reader.IsDBNull("idusuario") ? null : reader.GetInt32("idusuario"),
                            Fecha = reader.GetDateTime("fecha"),
                            Reservada = reader.GetInt32("reservada"),
                            Descripcion = reader.GetString("descripcion")
                        }
                    });
                return NotFound(new { Success = false, Message = $"No se encontró ningún registro con el código '{codigo}'." });
            }
            catch (Exception ex) { return BadRequest(new { Success = false, Message = $"Error: {ex.Message}" }); }
        }

        [HttpPost("reservar")]
        public async Task<IActionResult> Reservar([FromBody] ReservaRequestModel request,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                var sel = new NpgsqlCommand("SELECT cantidad, reservada FROM bodegaimportall WHERE codigo = @codigo FOR UPDATE", connection, transaction);
                sel.Parameters.AddWithValue("@codigo", request.Codigo);
                using var reader = await sel.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct)) return NotFound(new { success = false, message = "El ítem no fue encontrado." });
                var cantTotal = reader.GetInt32(0); var cantReservada = reader.GetInt32(1);
                await reader.CloseAsync();
                var disponible = cantTotal - cantReservada;
                if (request.Cantidad <= 0 || request.Cantidad > disponible)
                { await transaction.RollbackAsync(); return BadRequest(new { success = false, message = $"Cantidad inválida. Disponible: {disponible}." }); }
                var upd = new NpgsqlCommand("UPDATE bodegaimportall SET reservada = reservada + @cantidad, fecha = NOW() WHERE codigo = @codigo", connection, transaction);
                upd.Parameters.AddWithValue("@cantidad", request.Cantidad);
                upd.Parameters.AddWithValue("@codigo", request.Codigo);
                await upd.ExecuteNonQueryAsync();
                await transaction.CommitAsync();
                return Ok(new { success = true, message = $"Se reservaron {request.Cantidad} unidades del ítem {request.Codigo}." });
            }
            catch (Exception ex) { await transaction.RollbackAsync(); return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}" }); }
        }

        [HttpPut("bodega/actualizar")]
        public async Task<IActionResult> UpdateBodegaItem([FromBody] BodegaItemUpdateModel request,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            try
            {
                var upd = new NpgsqlCommand("UPDATE bodegaimportall SET ubicacion=@ubicacion, ubicacionprovisional=@ubicacionProvisional, estado=@estado, fecha=NOW() WHERE codigo=@codigo", connection, transaction);
                upd.Parameters.AddWithValue("@ubicacion", request.Ubicacion ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@ubicacionProvisional", request.UbicacionProvisional ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@estado", request.Estado ?? (object)DBNull.Value);
                upd.Parameters.AddWithValue("@codigo", request.Codigo);
                var rows = await upd.ExecuteNonQueryAsync();
                if (rows == 0) { await transaction.RollbackAsync(); return NotFound(new { success = false, message = "El ítem no fue encontrado para actualizar." }); }
                await transaction.CommitAsync();
                return Ok(new { success = true, message = $"El ítem {request.Codigo} ha sido actualizado." });
            }
            catch (Exception ex) { await transaction.RollbackAsync(); return StatusCode(500, new { success = false, message = $"Error interno: {ex.Message}" }); }
        }

        // ============================================================
        // GET BUSCAR-COMPLETO
        // Busca un artículo por código (flexible: parcial, con/sin /)
        // y devuelve la cadena completa:
        //   cotización → orden → invoicebl → bl → detalle → liquidación → imágenes
        // ============================================================
        // AGREGAR dentro de LiquidacionBlController, antes del último "}"

        [HttpGet("buscar-completo")]
        public async Task<IActionResult> BuscarCompleto(
            [FromQuery] string codigo,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                return BadRequest(new { error = "El parámetro 'codigo' es requerido." });

            // Código base (parte antes del '/') para matching flexible
            // Ej: "WG9925720019/4" → codigoBase = "WG9925720019"
            var codigoBase = codigo.Contains('/')
                ? codigo.Substring(0, codigo.IndexOf('/')).Trim()
                : codigo.Trim();

            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync(ct);

                // ── 1. Query principal: toda la cadena de importación ───────────────
                // Matching flexible igual que ImagenesUnificadas:
                //   1. Exacto
                //   2. Oracle→BD prefix  (d.codigo = "WG9925720019",  búsqueda = "WG9925720019/4")
                //   3. BD→Oracle prefix  (d.codigo = "WG9925720019/4X", búsqueda = "WG9925720019/4")
                //   4. Código base       (parte antes del '/')
                const string sqlPrincipal = @"
            SELECT
                -- Detalle del artículo
                d.id                    AS detalle_id,
                d.codigo                AS codigo_articulo,
                d.descripcion           AS descripcion,
                d.chino                 AS descripcion_chino,
                d.cantidad              AS cantidad_total,
                d.precio_unitario       AS precio_unitario,
                d.total                 AS total_linea,

                -- Invoice BL
                ib.id                   AS invoicebl_id,
                ib.invoicebl            AS invoicebl_nombre,
                ib.estado               AS invoicebl_estado,
                ib.contenedor           AS contenedor,

                -- BL
                bl.id                   AS bl_id,
                bl.nombre               AS bl_nombre,
                bl.estado               AS bl_estado,

                -- Orden de compra
                oc.orden_id             AS orden_id,
                oc.invoicen             AS invoice_numero,

                -- Cotización
                cot.cotizacionid        AS cotizacion_id,

                -- Proveedor
                pro.proveedor_id        AS proveedor_id,
                pro.nombre              AS proveedor_nombre,

                -- Liquidación (si existe)
                lb.id                   AS liquidacion_id,
                lb.cantidad             AS cantidad_liquidada,
                lb.estado               AS liquidacion_estado,
                lb.ubicacion            AS ubicacion_temp,
                lb.ubicacionf           AS ubicacion_final,
                lb.descripcionactualizada AS descripcion_actualizada,
                lb.codvhcr              AS codigo_vhcr,
                lb.cantverif            AS cantidad_verificada,
                lb.estado2              AS estado2,
                lb.fecha                AS fecha_liquidacion,
                lb.observacion          AS observacion,
                u.nombre_usuario        AS usuario_nombre,

                -- Imagen (si existe)
                img.id                  AS imagen_id,
                img.nombre              AS imagen_nombre,
                img.ruta                AS imagen_ruta

            FROM detalleinvoicebl d
            INNER JOIN invoicebl ib  ON ib.id     = d.invoiceblid
            LEFT  JOIN bl bl         ON bl.id     = ib.idbl
            LEFT  JOIN ordenescompra oc  ON oc.orden_id = ib.ordenid
            LEFT  JOIN cotizaciones cot  ON cot.cotizacionid = oc.idcotizacion
            LEFT  JOIN proveedores pro   ON pro.proveedor_id = cot.proveedorid
            LEFT  JOIN liquidacionbl lb  ON lb.iddetalle = d.id
            LEFT  JOIN usuarios u        ON u.id = lb.usuario
            LEFT  JOIN imgrepbl img      ON img.idinvdetail = d.id

            WHERE (
                -- 1. Exacto
                UPPER(TRIM(d.codigo)) = UPPER(TRIM(@codigo))
                OR
                -- 2. La búsqueda contiene el código guardado como prefijo
                UPPER(TRIM(@codigo)) LIKE UPPER(TRIM(d.codigo)) || '%'
                OR
                -- 3. El código guardado contiene la búsqueda como prefijo
                UPPER(TRIM(d.codigo)) LIKE UPPER(TRIM(@codigo)) || '%'
                OR
                -- 4. Mismo código base (parte antes del '/')
                (
                    LENGTH(SPLIT_PART(UPPER(TRIM(d.codigo)), '/', 1)) >= 4
                    AND SPLIT_PART(UPPER(TRIM(d.codigo)), '/', 1) = UPPER(TRIM(@codigoBase))
                )
            )
            ORDER BY d.id, img.id";

                await using var cmd = new NpgsqlCommand(sqlPrincipal, conn);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                cmd.Parameters.AddWithValue("@codigoBase", codigoBase);

                // ── 2. Construir resultado agrupado ──────────────────────────────────
                // Estructura: por cada detalle_id → acumula imágenes (pueden ser varias)
                var mapaDetalles = new Dictionary<int, ArticuloCompletoDto>();

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    var detalleId = reader.GetInt32("detalle_id");

                    if (!mapaDetalles.TryGetValue(detalleId, out var dto))
                    {
                        dto = new ArticuloCompletoDto
                        {
                            // Artículo
                            DetalleId = detalleId,
                            CodigoArticulo = reader.IsDBNull("codigo_articulo") ? null : reader.GetString("codigo_articulo"),
                            Descripcion = reader.IsDBNull("descripcion") ? null : reader.GetString("descripcion"),
                            DescripcionChino = reader.IsDBNull("descripcion_chino") ? null : reader.GetString("descripcion_chino"),
                            CantidadTotal = reader.IsDBNull("cantidad_total") ? 0 : Convert.ToDecimal(reader["cantidad_total"]),
                            PrecioUnitario = reader.IsDBNull("precio_unitario") ? 0 : Convert.ToDecimal(reader["precio_unitario"]),
                            TotalLinea = reader.IsDBNull("total_linea") ? 0 : Convert.ToDecimal(reader["total_linea"]),

                            // InvoiceBL
                            InvoiceBlId = reader.IsDBNull("invoicebl_id") ? 0 : reader.GetInt32("invoicebl_id"),
                            InvoiceBlNombre = reader.IsDBNull("invoicebl_nombre") ? null : reader.GetString("invoicebl_nombre"),
                            InvoiceBlEstado = reader.IsDBNull("invoicebl_estado") ? null : reader.GetString("invoicebl_estado"),
                            Contenedor = reader.IsDBNull("contenedor") ? null : reader.GetString("contenedor"),

                            // BL
                            BlId = reader.IsDBNull("bl_id") ? (int?)null : reader.GetInt32("bl_id"),
                            BlNombre = reader.IsDBNull("bl_nombre") ? null : reader.GetString("bl_nombre"),
                            BlEstado = reader.IsDBNull("bl_estado") ? null : reader.GetString("bl_estado"),

                            // Orden
                            OrdenId = reader.IsDBNull("orden_id") ? (int?)null : reader.GetInt32("orden_id"),
                            InvoiceNumero = reader.IsDBNull("invoice_numero") ? null : reader.GetString("invoice_numero"),

                            // Cotización / Proveedor
                            CotizacionId = reader.IsDBNull("cotizacion_id") ? (int?)null : reader.GetInt32("cotizacion_id"),
                            ProveedorId = reader.IsDBNull("proveedor_id") ? (int?)null : reader.GetInt32("proveedor_id"),
                            ProveedorNombre = reader.IsDBNull("proveedor_nombre") ? null : reader.GetString("proveedor_nombre"),

                            // Liquidación
                            LiquidacionId = reader.IsDBNull("liquidacion_id") ? (int?)null : reader.GetInt32("liquidacion_id"),
                            CantidadLiquidada = reader.IsDBNull("cantidad_liquidada") ? (decimal?)null : Convert.ToDecimal(reader["cantidad_liquidada"]),
                            LiquidacionEstado = reader.IsDBNull("liquidacion_estado") ? null : reader.GetString("liquidacion_estado"),
                            UbicacionTemporal = reader.IsDBNull("ubicacion_temp") ? null : reader.GetString("ubicacion_temp"),
                            UbicacionFinal = reader.IsDBNull("ubicacion_final") ? null : reader.GetString("ubicacion_final"),
                            DescripcionActualizada = reader.IsDBNull("descripcion_actualizada") ? null : reader.GetString("descripcion_actualizada"),
                            CodigoVhcr = reader.IsDBNull("codigo_vhcr") ? null : reader.GetString("codigo_vhcr"),
                            CantidadVerificada = reader.IsDBNull("cantidad_verificada") ? (int?)null : reader.GetInt32("cantidad_verificada"),
                            Estado2 = reader.IsDBNull("estado2") ? null : reader.GetString("estado2"),
                            FechaLiquidacion = reader.IsDBNull("fecha_liquidacion") ? (DateTime?)null : reader.GetDateTime("fecha_liquidacion"),
                            Observacion = reader.IsDBNull("observacion") ? null : reader.GetString("observacion"),
                            UsuarioNombre = reader.IsDBNull("usuario_nombre") ? null : reader.GetString("usuario_nombre"),

                            Imagenes = new List<ImagenDto>()
                        };
                        mapaDetalles[detalleId] = dto;
                    }

                    // Agregar imagen si existe y no está duplicada
                    if (!reader.IsDBNull("imagen_id"))
                    {
                        var imgId = reader.GetInt32("imagen_id");
                        if (!dto.Imagenes.Any(i => i.Id == imgId))
                        {
                            var imgNombre = reader.IsDBNull("imagen_nombre") ? null : reader.GetString("imagen_nombre");
                            dto.Imagenes.Add(new ImagenDto
                            {
                                Id = imgId,
                                Nombre = imgNombre,
                                Url = string.IsNullOrWhiteSpace(imgNombre)
                                         ? null
                                         : $"{Request.Scheme}://{Request.Host}/api/api/LiquidacionBl/imagen/{imgNombre}"
                            });
                        }
                    }
                }

                var resultados = mapaDetalles.Values.ToList();

                if (!resultados.Any())
                    return NotFound(new
                    {
                        codigo,
                        codigoBase,
                        mensaje = "No se encontró ningún artículo con ese código en el sistema de importaciones."
                    });

                return Ok(new
                {
                    codigoBuscado = codigo,
                    codigoBase = codigoBase,
                    totalRegistros = resultados.Count,
                    resumen = new
                    {
                        codigosEncontrados = resultados.Select(r => r.CodigoArticulo).Distinct().ToList(),
                        totalImagenes = resultados.Sum(r => r.Imagenes.Count),
                        tieneImagenes = resultados.Any(r => r.Imagenes.Any()),
                        tieneInfoCompleta = resultados.Any(r => r.LiquidacionId.HasValue),
                        proveedores = resultados
                                                .Where(r => !string.IsNullOrEmpty(r.ProveedorNombre))
                                                .Select(r => r.ProveedorNombre).Distinct().ToList(),
                        invoicesbl = resultados
                                                .Where(r => !string.IsNullOrEmpty(r.InvoiceBlNombre))
                                                .Select(r => r.InvoiceBlNombre).Distinct().ToList(),
                        bls = resultados
                                                .Where(r => !string.IsNullOrEmpty(r.BlNombre))
                                                .Select(r => r.BlNombre).Distinct().ToList()
                    },
                    data = resultados
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Error interno del servidor.", detalle = ex.Message });
            }
        }

        // ── DTOs para BuscarCompleto ──────────────────────────────────────────────────
        public class ArticuloCompletoDto
        {
            // Artículo
            public int DetalleId { get; set; }
            public string? CodigoArticulo { get; set; }
            public string? Descripcion { get; set; }
            public string? DescripcionChino { get; set; }
            public decimal CantidadTotal { get; set; }
            public decimal PrecioUnitario { get; set; }
            public decimal TotalLinea { get; set; }

            // Invoice BL
            public int InvoiceBlId { get; set; }
            public string? InvoiceBlNombre { get; set; }
            public string? InvoiceBlEstado { get; set; }
            public string? Contenedor { get; set; }

            // BL
            public int? BlId { get; set; }
            public string? BlNombre { get; set; }
            public string? BlEstado { get; set; }

            // Orden de compra
            public int? OrdenId { get; set; }
            public string? InvoiceNumero { get; set; }

            // Cotización / Proveedor
            public int? CotizacionId { get; set; }
            public int? ProveedorId { get; set; }
            public string? ProveedorNombre { get; set; }

            // Liquidación
            public int? LiquidacionId { get; set; }
            public decimal? CantidadLiquidada { get; set; }
            public string? LiquidacionEstado { get; set; }
            public string? UbicacionTemporal { get; set; }
            public string? UbicacionFinal { get; set; }
            public string? DescripcionActualizada { get; set; }
            public string? CodigoVhcr { get; set; }
            public int? CantidadVerificada { get; set; }
            public string? Estado2 { get; set; }
            public DateTime? FechaLiquidacion { get; set; }
            public string? Observacion { get; set; }
            public string? UsuarioNombre { get; set; }

            // Imágenes
            public List<ImagenDto> Imagenes { get; set; } = new();
        }

        public class ImagenDto
        {
            public int Id { get; set; }
            public string? Nombre { get; set; }
            public string? Url { get; set; }
        }
    }
}