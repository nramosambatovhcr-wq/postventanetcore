using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using NpgsqlTypes;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RepuestosDanadosvhcrController : ControllerBase
    {
        // ── Connection string con pool (igual que PedidosController) ──────────
        private readonly string _connectionString =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=repuestos_danados;" +
            "Include Error Detail=true;" +
            "Pooling=true;Minimum Pool Size=2;Maximum Pool Size=20;Timeout=15;Command Timeout=30";

        // ── Rutas RELATIVAS al ContentRootPath (igual que PedidosController) ──
        private readonly string _uploadPathBase = "RepuestosDanados";

        // ── IWebHostEnvironment inyectado para ContentRootPath ────────────────
        private readonly IWebHostEnvironment _env;

        public RepuestosDanadosvhcrController(IWebHostEnvironment env)
        {
            _env = env;
        }

        // =====================================================================
        // HELPERS DE RUTAS  (igual que PedidosController)
        // =====================================================================

        /// <summary>Convierte una ruta relativa a ruta física absoluta usando ContentRootPath.</summary>
        private string PhysicalPath(string relPath) =>
            Path.Combine(_env.ContentRootPath, relPath);

        // =====================================================================
        // HELPER CENTRAL DE CONEXIÓN (igual que PedidosController)
        // =====================================================================
        private async Task<NpgsqlConnection> GetOpenConnectionAsync()
        {
            var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            return conn;
        }

        // =====================================================================
        // HELPERS PRIVADOS
        // =====================================================================

        /// <summary>Devuelve la carpeta física organizada por severidad.</summary>
        private string GetFolderBySeveridad(string? severidad)
        {
            var rel = severidad?.ToLower() switch
            {
                "irreparable" => Path.Combine(_uploadPathBase, "Irreparable"),
                "grave" => Path.Combine(_uploadPathBase, "Grave"),
                "moderado" => Path.Combine(_uploadPathBase, "Moderado"),
                "leve" => Path.Combine(_uploadPathBase, "Leve"),
                _ => Path.Combine(_uploadPathBase, "General")
            };
            var full = PhysicalPath(rel);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
            return full;
        }

        /// <summary>Mapea todas las columnas de un NpgsqlDataReader a Dictionary.</summary>
        private static Dictionary<string, object?> ReaderToDict(NpgsqlDataReader r)
        {
            var dict = new Dictionary<string, object?>();
            for (int i = 0; i < r.FieldCount; i++)
                dict[r.GetName(i)] = r.IsDBNull(i) ? null : r.GetValue(i);
            return dict;
        }

        /// <summary>
        /// Crea un NpgsqlParameter con tipo explícito para evitar el error
        /// "42P08: could not determine data type of parameter $N" cuando el valor es NULL.
        /// </summary>
        private static NpgsqlParameter NullableParam(string name, NpgsqlDbType type, object? value)
            => new NpgsqlParameter(name, type) { Value = value ?? (object)DBNull.Value };

        /// <summary>
        /// Sirve un archivo desde una carpeta relativa al ContentRootPath.
        /// (igual que PedidosController.ServeFile)
        /// </summary>
        private IActionResult ServeFile(string relFolder, string nombreArchivo)
        {
            // Sanitizar para evitar path traversal
            var nombreSanitizado = Path.GetFileName(nombreArchivo);
            if (string.IsNullOrWhiteSpace(nombreSanitizado))
                return BadRequest("Nombre de archivo inválido.");

            var path = Path.Combine(PhysicalPath(relFolder), nombreSanitizado);
            if (!System.IO.File.Exists(path))
                return NotFound("Imagen no encontrada.");

            return PhysicalFile(Path.GetFullPath(path), GetContentType(nombreSanitizado));
        }

        private string GetContentType(string fileName) =>
            Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

        // =====================================================================
        // SERVIR IMÁGENES  (faltaba en la versión original)
        // GET /api/repuestosdanadosvhcr/imagen/{severidad}/{id}/{nombreArchivo}
        // Ejemplo: /api/repuestosdanadosvhcr/imagen/Grave/5/foto.jpg
        // =====================================================================
        [HttpGet("imagen/{severidad}/{id}/{nombreArchivo}")]
        public IActionResult GetImagen(string severidad, int id, string nombreArchivo)
        {
            var relFolder = Path.Combine(_uploadPathBase, severidad, id.ToString());
            return ServeFile(relFolder, nombreArchivo);
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr
        // Query params opcionales: agencia_id, estado, severidad, codigo_articulo
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? agencia_id = null,
            [FromQuery] string? estado = null,
            [FromQuery] string? severidad = null,
            [FromQuery] string? codigo_articulo = null)
        {
            var result = new List<Dictionary<string, object?>>();
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    SELECT  rd.*,
                            COUNT(rdi.id)         AS total_imagenes,
                            MIN(rdi.nombre_archivo) AS imagen_principal
                    FROM repuestos_danados rd
                    LEFT JOIN repuestos_danados_imagenes rdi ON rdi.repuesto_danado_id = rd.id
                    WHERE   (@agencia_id      IS NULL OR rd.agencia_id      = @agencia_id)
                      AND   (@estado          IS NULL OR rd.estado          = @estado)
                      AND   (@severidad       IS NULL OR rd.severidad       = @severidad)
                      AND   (@codigo_articulo IS NULL OR rd.codigo_articulo ILIKE @codigo_articulo)
                    GROUP BY rd.id
                    ORDER BY rd.fecha_registro DESC";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.Add(NullableParam("@agencia_id", NpgsqlDbType.Integer, agencia_id));
                cmd.Parameters.Add(NullableParam("@estado", NpgsqlDbType.Text, !string.IsNullOrEmpty(estado) ? estado : null));
                cmd.Parameters.Add(NullableParam("@severidad", NpgsqlDbType.Text, !string.IsNullOrEmpty(severidad) ? severidad : null));
                cmd.Parameters.Add(NullableParam("@codigo_articulo", NpgsqlDbType.Text, !string.IsNullOrEmpty(codigo_articulo) ? $"%{codigo_articulo}%" : null));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(ReaderToDict(reader));

                return Ok(new { success = true, total = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener registros", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/{id}
        // =====================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    SELECT  rd.*,
                            COUNT(rdi.id)           AS total_imagenes,
                            MIN(rdi.nombre_archivo) AS imagen_principal
                    FROM repuestos_danados rd
                    LEFT JOIN repuestos_danados_imagenes rdi ON rdi.repuesto_danado_id = rd.id
                    WHERE rd.id = @id
                    GROUP BY rd.id";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    return Ok(new { success = true, datos = ReaderToDict(reader) });

                return NotFound(new { success = false, mensaje = $"Registro con ID {id} no encontrado." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener registro", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/{id}/completo  (registro + imágenes anidadas)
        // =====================================================================
        [HttpGet("{id}/completo")]
        public async Task<IActionResult> GetCompleto(int id)
        {
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                // 1. Registro principal
                Dictionary<string, object?>? repuesto = null;
                using (var cmd = new NpgsqlCommand("SELECT * FROM repuestos_danados WHERE id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using var r = await cmd.ExecuteReaderAsync();
                    if (await r.ReadAsync())
                        repuesto = ReaderToDict(r);
                }

                if (repuesto == null)
                    return NotFound(new { success = false, mensaje = $"Registro con ID {id} no encontrado." });

                // 2. Imágenes asociadas
                var imagenes = new List<Dictionary<string, object?>>();
                using (var cmd = new NpgsqlCommand(
                    "SELECT * FROM repuestos_danados_imagenes WHERE repuesto_danado_id = @id ORDER BY fecha_subida ASC", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using var r = await cmd.ExecuteReaderAsync();
                    while (await r.ReadAsync())
                        imagenes.Add(ReaderToDict(r));
                }

                repuesto["imagenes"] = imagenes;
                return Ok(new { success = true, datos = repuesto });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener registro completo", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // POST /api/repuestosdanadosvhcr
        // =====================================================================
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RepuestoDanadoCreateRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.CodigoArticulo))
                return BadRequest(new { success = false, mensaje = "El código del artículo es obligatorio." });
            if (string.IsNullOrWhiteSpace(req.NombreArticulo))
                return BadRequest(new { success = false, mensaje = "El nombre del artículo es obligatorio." });
            if (string.IsNullOrWhiteSpace(req.TipoDano))
                return BadRequest(new { success = false, mensaje = "El tipo de daño es obligatorio." });
            if (string.IsNullOrWhiteSpace(req.Severidad))
                return BadRequest(new { success = false, mensaje = "La severidad es obligatoria." });
            if (string.IsNullOrWhiteSpace(req.DescripcionDano))
                return BadRequest(new { success = false, mensaje = "La descripción del daño es obligatoria." });

            var severidadesValidas = new[] { "Leve", "Moderado", "Grave", "Irreparable" };
            if (!severidadesValidas.Contains(req.Severidad))
                return BadRequest(new { success = false, mensaje = $"Severidad '{req.Severidad}' no válida. Use: {string.Join(", ", severidadesValidas)}" });

            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    INSERT INTO repuestos_danados (
                        agencia_id, codigo_articulo, nombre_articulo, descripcion,
                        numero_serie, unidad, tipo_dano, severidad, descripcion_dano,
                        ubicacion_dano, ubicacion_fisica, orden_trabajo, proveedor,
                        estado, accion_tomada, costo_promedio, costo_reparacion,
                        usuario_registro, observaciones
                    ) VALUES (
                        @agencia_id, @codigo_articulo, @nombre_articulo, @descripcion,
                        @numero_serie, @unidad, @tipo_dano, @severidad, @descripcion_dano,
                        @ubicacion_dano, @ubicacion_fisica, @orden_trabajo, @proveedor,
                        @estado, @accion_tomada, @costo_promedio, @costo_reparacion,
                        @usuario_registro, @observaciones
                    ) RETURNING id";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@agencia_id", req.AgenciaId);
                cmd.Parameters.AddWithValue("@codigo_articulo", req.CodigoArticulo);
                cmd.Parameters.AddWithValue("@nombre_articulo", req.NombreArticulo);
                cmd.Parameters.Add(NullableParam("@descripcion", NpgsqlDbType.Text, req.Descripcion));
                cmd.Parameters.Add(NullableParam("@numero_serie", NpgsqlDbType.Text, req.NumeroSerie));
                cmd.Parameters.Add(NullableParam("@unidad", NpgsqlDbType.Text, req.Unidad));
                cmd.Parameters.AddWithValue("@tipo_dano", req.TipoDano);
                cmd.Parameters.AddWithValue("@severidad", req.Severidad);
                cmd.Parameters.AddWithValue("@descripcion_dano", req.DescripcionDano);
                cmd.Parameters.Add(NullableParam("@ubicacion_dano", NpgsqlDbType.Text, req.UbicacionDano));
                cmd.Parameters.Add(NullableParam("@ubicacion_fisica", NpgsqlDbType.Text, req.UbicacionFisica));
                cmd.Parameters.Add(NullableParam("@orden_trabajo", NpgsqlDbType.Text, req.OrdenTrabajo));
                cmd.Parameters.Add(NullableParam("@proveedor", NpgsqlDbType.Text, req.Proveedor));
                cmd.Parameters.AddWithValue("@estado", req.Estado ?? "Pendiente");
                cmd.Parameters.Add(NullableParam("@accion_tomada", NpgsqlDbType.Text, req.AccionTomada));
                cmd.Parameters.Add(NullableParam("@costo_promedio", NpgsqlDbType.Numeric, req.CostoPromedio));
                cmd.Parameters.Add(NullableParam("@costo_reparacion", NpgsqlDbType.Numeric, req.CostoReparacion));
                cmd.Parameters.AddWithValue("@usuario_registro", req.UsuarioRegistro ?? "Sistema");
                cmd.Parameters.Add(NullableParam("@observaciones", NpgsqlDbType.Text, req.Observaciones));

                var newId = (int)(await cmd.ExecuteScalarAsync())!;
                return CreatedAtAction(nameof(GetById), new { id = newId },
                    new { success = true, id = newId, mensaje = "Repuesto dañado registrado correctamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al crear registro", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // PUT /api/repuestosdanadosvhcr/{id}
        // =====================================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] RepuestoDanadoUpdateRequest req)
        {
            var severidadesValidas = new[] { "Leve", "Moderado", "Grave", "Irreparable" };
            if (!string.IsNullOrEmpty(req.Severidad) && !severidadesValidas.Contains(req.Severidad))
                return BadRequest(new { success = false, mensaje = $"Severidad '{req.Severidad}' no válida." });

            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    UPDATE repuestos_danados SET
                        codigo_articulo     = COALESCE(@codigo_articulo,  codigo_articulo),
                        nombre_articulo     = COALESCE(@nombre_articulo,  nombre_articulo),
                        descripcion         = COALESCE(@descripcion,      descripcion),
                        numero_serie        = COALESCE(@numero_serie,     numero_serie),
                        unidad              = COALESCE(@unidad,           unidad),
                        tipo_dano           = COALESCE(@tipo_dano,        tipo_dano),
                        severidad           = COALESCE(@severidad,        severidad),
                        descripcion_dano    = COALESCE(@descripcion_dano, descripcion_dano),
                        ubicacion_dano      = COALESCE(@ubicacion_dano,   ubicacion_dano),
                        ubicacion_fisica    = COALESCE(@ubicacion_fisica, ubicacion_fisica),
                        orden_trabajo       = COALESCE(@orden_trabajo,    orden_trabajo),
                        proveedor           = COALESCE(@proveedor,        proveedor),
                        estado              = COALESCE(@estado,           estado),
                        accion_tomada       = COALESCE(@accion_tomada,    accion_tomada),
                        costo_promedio      = COALESCE(@costo_promedio,   costo_promedio),
                        costo_reparacion    = COALESCE(@costo_reparacion, costo_reparacion),
                        observaciones       = COALESCE(@observaciones,    observaciones),
                        usuario_actualiza   = @usuario_actualiza,
                        fecha_actualizacion = NOW()
                    WHERE id = @id";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.Add(NullableParam("@codigo_articulo", NpgsqlDbType.Text, req.CodigoArticulo));
                cmd.Parameters.Add(NullableParam("@nombre_articulo", NpgsqlDbType.Text, req.NombreArticulo));
                cmd.Parameters.Add(NullableParam("@descripcion", NpgsqlDbType.Text, req.Descripcion));
                cmd.Parameters.Add(NullableParam("@numero_serie", NpgsqlDbType.Text, req.NumeroSerie));
                cmd.Parameters.Add(NullableParam("@unidad", NpgsqlDbType.Text, req.Unidad));
                cmd.Parameters.Add(NullableParam("@tipo_dano", NpgsqlDbType.Text, req.TipoDano));
                cmd.Parameters.Add(NullableParam("@severidad", NpgsqlDbType.Text, req.Severidad));
                cmd.Parameters.Add(NullableParam("@descripcion_dano", NpgsqlDbType.Text, req.DescripcionDano));
                cmd.Parameters.Add(NullableParam("@ubicacion_dano", NpgsqlDbType.Text, req.UbicacionDano));
                cmd.Parameters.Add(NullableParam("@ubicacion_fisica", NpgsqlDbType.Text, req.UbicacionFisica));
                cmd.Parameters.Add(NullableParam("@orden_trabajo", NpgsqlDbType.Text, req.OrdenTrabajo));
                cmd.Parameters.Add(NullableParam("@proveedor", NpgsqlDbType.Text, req.Proveedor));
                cmd.Parameters.Add(NullableParam("@estado", NpgsqlDbType.Text, req.Estado));
                cmd.Parameters.Add(NullableParam("@accion_tomada", NpgsqlDbType.Text, req.AccionTomada));
                cmd.Parameters.Add(NullableParam("@costo_promedio", NpgsqlDbType.Numeric, req.CostoPromedio));
                cmd.Parameters.Add(NullableParam("@costo_reparacion", NpgsqlDbType.Numeric, req.CostoReparacion));
                cmd.Parameters.Add(NullableParam("@observaciones", NpgsqlDbType.Text, req.Observaciones));
                cmd.Parameters.Add(NullableParam("@usuario_actualiza", NpgsqlDbType.Text, req.UsuarioActualiza));

                int rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return NotFound(new { success = false, mensaje = $"Registro con ID {id} no encontrado." });

                return Ok(new { success = true, mensaje = "Registro actualizado correctamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al actualizar", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // PATCH /api/repuestosdanadosvhcr/{id}/estado
        // =====================================================================
        [HttpPatch("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] RepuestoDanadoEstadoUpdateRequest req)
        {
            var estadosValidos = new[] { "Pendiente", "En Revisión", "En Garantía", "Desechado", "Reparado", "Devuelto" };
            if (!estadosValidos.Contains(req.Estado))
                return BadRequest(new
                {
                    success = false,
                    mensaje = $"Estado '{req.Estado}' no es válido. Use: {string.Join(", ", estadosValidos)}"
                });

            try
            {
                await using var conn = await GetOpenConnectionAsync();

                using var cmd = new NpgsqlCommand(@"
                    UPDATE repuestos_danados
                    SET estado              = @estado,
                        usuario_actualiza   = @usuario,
                        fecha_actualizacion = NOW()
                    WHERE id = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@estado", req.Estado);
                cmd.Parameters.Add(NullableParam("@usuario", NpgsqlDbType.Text, req.Usuario));

                int rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return NotFound(new { success = false, mensaje = $"Registro con ID {id} no encontrado." });

                return Ok(new { success = true, mensaje = $"Estado actualizado a '{req.Estado}'." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al cambiar estado", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // DELETE /api/repuestosdanadosvhcr/{id}
        // =====================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                // Recuperar nombres de archivo antes de borrar (para limpiar disco)
                var archivos = new List<(string severidad, string nombre)>();
                using (var imgCmd = new NpgsqlCommand(@"
                    SELECT rdi.nombre_archivo, rd.severidad
                    FROM repuestos_danados_imagenes rdi
                    INNER JOIN repuestos_danados rd ON rd.id = rdi.repuesto_danado_id
                    WHERE rdi.repuesto_danado_id = @id", conn))
                {
                    imgCmd.Parameters.AddWithValue("@id", id);
                    using var rdr = await imgCmd.ExecuteReaderAsync();
                    while (await rdr.ReadAsync())
                        if (!rdr.IsDBNull(0))
                            archivos.Add((rdr.GetString(1), rdr.GetString(0)));
                }

                // Borrar registro (CASCADE elimina imágenes de la tabla)
                using var delCmd = new NpgsqlCommand("DELETE FROM repuestos_danados WHERE id = @id", conn);
                delCmd.Parameters.AddWithValue("@id", id);
                int rows = await delCmd.ExecuteNonQueryAsync();

                if (rows == 0)
                    return NotFound(new { success = false, mensaje = $"Registro con ID {id} no encontrado." });

                // Borrar archivos físicos usando ContentRootPath (igual que PedidosController)
                foreach (var (sev, nombre) in archivos)
                {
                    var nombreSanitizado = Path.GetFileName(nombre);
                    var fullPath = Path.Combine(
                        PhysicalPath(Path.Combine(_uploadPathBase, sev, id.ToString())),
                        nombreSanitizado);
                    if (System.IO.File.Exists(fullPath))
                        System.IO.File.Delete(fullPath);
                }

                return Ok(new { success = true, mensaje = "Registro e imágenes eliminados correctamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al eliminar", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/{id}/imagenes
        // =====================================================================
        [HttpGet("{id}/imagenes")]
        public async Task<IActionResult> GetImagenes(int id)
        {
            var result = new List<Dictionary<string, object?>>();
            try
            {
                await using var conn = await GetOpenConnectionAsync();
                using var cmd = new NpgsqlCommand(
                    "SELECT * FROM repuestos_danados_imagenes WHERE repuesto_danado_id = @id ORDER BY fecha_subida ASC", conn);
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(ReaderToDict(reader));

                return Ok(new { success = true, repuesto_id = id, total_imagenes = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener imágenes", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // POST /api/repuestosdanadosvhcr/imagenes   (multipart/form-data)
        // Usa transacción igual que PedidosController.SaveObservationImages
        // Guarda solo nombre_archivo en BD (no ruta física completa)
        // =====================================================================
        [HttpPost("imagenes")]
        public async Task<IActionResult> SubirImagenes(
            [FromForm] int repuestoDanadoId,
            [FromForm] string? usuarioSubida,
            IFormFileCollection imagenes)
        {
            if (imagenes == null || imagenes.Count == 0)
                return BadRequest(new { success = false, mensaje = "No se recibieron imágenes." });

            var mimePermitidos = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" };

            try
            {
                await using var conn = await GetOpenConnectionAsync();
                await using var transaction = await conn.BeginTransactionAsync();
                try
                {
                    // Verificar que el registro padre existe y obtener severidad
                    string? severidad = null;
                    using (var chkCmd = new NpgsqlCommand(
                        "SELECT severidad FROM repuestos_danados WHERE id = @id", conn, transaction))
                    {
                        chkCmd.Parameters.AddWithValue("@id", repuestoDanadoId);
                        var sev = await chkCmd.ExecuteScalarAsync();
                        if (sev == null || sev == DBNull.Value)
                        {
                            await transaction.RollbackAsync();
                            return NotFound(new { success = false, mensaje = $"Registro con ID {repuestoDanadoId} no encontrado." });
                        }
                        severidad = sev.ToString();
                    }

                    // Carpeta organizada: ContentRootPath/RepuestosDanados/Grave/5/
                    var subFolder = Path.Combine(GetFolderBySeveridad(severidad), repuestoDanadoId.ToString());
                    if (!Directory.Exists(subFolder)) Directory.CreateDirectory(subFolder);

                    var insertados = new List<object>();
                    var sqlImg = @"
                        INSERT INTO repuestos_danados_imagenes
                            (repuesto_danado_id, nombre_archivo, ruta_archivo,
                             tipo_mime, tamano_bytes, descripcion_imagen, usuario_subida)
                        VALUES
                            (@repuesto_danado_id, @nombre_archivo, @ruta_archivo,
                             @tipo_mime, @tamano_bytes, @descripcion_imagen, @usuario_subida)
                        RETURNING id";

                    for (int i = 0; i < imagenes.Count; i++)
                    {
                        var file = imagenes[i];
                        if (file.Length == 0) continue;

                        if (!mimePermitidos.Contains(file.ContentType))
                        {
                            await transaction.RollbackAsync();
                            return BadRequest(new { success = false, mensaje = $"Tipo de archivo no permitido: {file.ContentType}." });
                        }

                        // Solo el nombre único (igual que PedidosController — no ruta física en BD)
                        var ext = Path.GetExtension(file.FileName);
                        var fileName = Guid.NewGuid().ToString() + ext;
                        var filePath = Path.Combine(subFolder, fileName);

                        await using (var stream = new FileStream(filePath, FileMode.Create))
                            await file.CopyToAsync(stream);

                        var descripcion = Request.Form.TryGetValue($"descripcion_{i}", out var desc)
                            ? desc.ToString() : null;

                        using var cmd = new NpgsqlCommand(sqlImg, conn, transaction);
                        cmd.Parameters.AddWithValue("@repuesto_danado_id", repuestoDanadoId);
                        cmd.Parameters.AddWithValue("@nombre_archivo", file.FileName);    // nombre original
                        cmd.Parameters.AddWithValue("@ruta_archivo", fileName);         // solo el nombre único en BD
                        cmd.Parameters.AddWithValue("@tipo_mime", file.ContentType);
                        cmd.Parameters.AddWithValue("@tamano_bytes", (int)file.Length);
                        cmd.Parameters.Add(NullableParam("@descripcion_imagen", NpgsqlDbType.Text, descripcion));
                        cmd.Parameters.Add(NullableParam("@usuario_subida", NpgsqlDbType.Text, usuarioSubida));

                        var newId = (int)(await cmd.ExecuteScalarAsync())!;
                        insertados.Add(new { id = newId, nombre_original = file.FileName, archivo = fileName });
                    }

                    await transaction.CommitAsync();
                    return Ok(new
                    {
                        success = true,
                        mensaje = $"{insertados.Count} imagen(es) subida(s) correctamente.",
                        imagenes = insertados
                    });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Error en la transaccion: {ex.Message}", ex);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al subir imágenes", mensaje = ex.Message });
            }
        }


        // =====================================================================
        // DELETE /api/repuestosdanadosvhcr/imagenes/{imagenId}
        // =====================================================================
        [HttpDelete("imagenes/{imagenId}")]
        public async Task<IActionResult> EliminarImagen(int imagenId)
        {
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                string? nombreArchivo = null;
                string? severidad = null;
                int repuestoId = 0;

                using (var getCmd = new NpgsqlCommand(@"
                    SELECT rdi.ruta_archivo, rd.severidad, rd.id
                    FROM repuestos_danados_imagenes rdi
                    INNER JOIN repuestos_danados rd ON rd.id = rdi.repuesto_danado_id
                    WHERE rdi.id = @id", conn))
                {
                    getCmd.Parameters.AddWithValue("@id", imagenId);
                    using var r = await getCmd.ExecuteReaderAsync();
                    if (await r.ReadAsync())
                    {
                        nombreArchivo = r.IsDBNull(0) ? null : r.GetString(0);
                        severidad = r.IsDBNull(1) ? null : r.GetString(1);
                        repuestoId = r.GetInt32(2);
                    }
                }

                using var delCmd = new NpgsqlCommand(
                    "DELETE FROM repuestos_danados_imagenes WHERE id = @id", conn);
                delCmd.Parameters.AddWithValue("@id", imagenId);
                int rows = await delCmd.ExecuteNonQueryAsync();

                if (rows == 0)
                    return NotFound(new { success = false, mensaje = $"Imagen con ID {imagenId} no encontrada." });

                // Borrar archivo físico usando ContentRootPath (igual que PedidosController)
                if (!string.IsNullOrEmpty(nombreArchivo) && !string.IsNullOrEmpty(severidad))
                {
                    var nombreSanitizado = Path.GetFileName(nombreArchivo);
                    var fullPath = Path.Combine(
                        PhysicalPath(Path.Combine(_uploadPathBase, severidad, repuestoId.ToString())),
                        nombreSanitizado);
                    if (System.IO.File.Exists(fullPath))
                        System.IO.File.Delete(fullPath);
                }

                return Ok(new { success = true, mensaje = "Imagen eliminada correctamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al eliminar imagen", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/estadisticas?agencia_id=N
        // =====================================================================
        [HttpGet("estadisticas")]
        public async Task<IActionResult> GetEstadisticas([FromQuery] int? agencia_id = null)
        {
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    SELECT
                        COUNT(*)                                                         AS total_registros,
                        COUNT(*) FILTER (WHERE estado = 'Pendiente')                    AS pendientes,
                        COUNT(*) FILTER (WHERE estado = 'En Revisión')                  AS en_revision,
                        COUNT(*) FILTER (WHERE estado = 'En Garantía')                  AS en_garantia,
                        COUNT(*) FILTER (WHERE estado = 'Reparado')                     AS reparados,
                        COUNT(*) FILTER (WHERE estado = 'Desechado')                    AS desechados,
                        COUNT(*) FILTER (WHERE estado = 'Devuelto')                     AS devueltos,
                        COUNT(*) FILTER (WHERE severidad = 'Leve')                      AS leve,
                        COUNT(*) FILTER (WHERE severidad = 'Moderado')                  AS moderado,
                        COUNT(*) FILTER (WHERE severidad = 'Grave')                     AS grave,
                        COUNT(*) FILTER (WHERE severidad = 'Irreparable')               AS irreparable,
                        COALESCE(SUM(costo_promedio),   0)                              AS suma_costo_promedio,
                        COALESCE(SUM(costo_reparacion), 0)                              AS suma_costo_reparacion,
                        (SELECT COUNT(*) FROM repuestos_danados_imagenes rdi
                         INNER JOIN repuestos_danados rd2 ON rdi.repuesto_danado_id = rd2.id
                         WHERE (@agencia_id IS NULL OR rd2.agencia_id = @agencia_id))   AS total_imagenes
                    FROM repuestos_danados
                    WHERE (@agencia_id IS NULL OR agencia_id = @agencia_id)";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.Add(NullableParam("@agencia_id", NpgsqlDbType.Integer, agencia_id));

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    return Ok(new { success = true, agencia_filtrada = agencia_id, datos = ReaderToDict(reader) });

                return Ok(new { success = true, datos = new { } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener estadísticas", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/por-severidad?agencia_id=N
        // =====================================================================
        [HttpGet("por-severidad")]
        public async Task<IActionResult> GetPorSeveridad([FromQuery] int? agencia_id = null)
        {
            var result = new List<Dictionary<string, object?>>();
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    SELECT
                        severidad,
                        COUNT(*)                           AS cantidad,
                        COALESCE(SUM(costo_promedio),   0) AS suma_costo_promedio,
                        COALESCE(SUM(costo_reparacion), 0) AS suma_costo_reparacion
                    FROM repuestos_danados
                    WHERE (@agencia_id IS NULL OR agencia_id = @agencia_id)
                    GROUP BY severidad
                    ORDER BY
                        CASE severidad
                            WHEN 'Irreparable' THEN 1
                            WHEN 'Grave'       THEN 2
                            WHEN 'Moderado'    THEN 3
                            WHEN 'Leve'        THEN 4
                        END";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.Add(NullableParam("@agencia_id", NpgsqlDbType.Integer, agencia_id));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(ReaderToDict(reader));

                return Ok(new { success = true, agencia_filtrada = agencia_id, datos = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener reporte por severidad", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/resumen-estados?agencia_id=N
        // =====================================================================
        [HttpGet("resumen-estados")]
        public async Task<IActionResult> ResumenEstados([FromQuery] int? agencia_id = null)
        {
            var result = new List<Dictionary<string, object?>>();
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
                    SELECT
                        estado,
                        severidad,
                        COUNT(*)                           AS total,
                        COALESCE(SUM(costo_promedio),   0) AS costo_total_promedio,
                        COALESCE(SUM(costo_reparacion), 0) AS costo_total_reparacion
                    FROM repuestos_danados
                    WHERE (@agencia_id IS NULL OR agencia_id = @agencia_id)
                    GROUP BY estado, severidad
                    ORDER BY estado, severidad";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.Add(NullableParam("@agencia_id", NpgsqlDbType.Integer, agencia_id));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(ReaderToDict(reader));

                return Ok(new { success = true, agencia_filtrada = agencia_id, datos = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener resumen de estados", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/tipos-dano
        // =====================================================================
        [HttpGet("tipos-dano")]
        public async Task<IActionResult> GetTiposDano()
        {
            var result = new List<Dictionary<string, object?>>();
            try
            {
                await using var conn = await GetOpenConnectionAsync();
                using var cmd = new NpgsqlCommand(
                    "SELECT * FROM tipos_dano WHERE activo = TRUE ORDER BY nombre", conn);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(ReaderToDict(reader));

                return Ok(new { success = true, datos = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al obtener tipos de daño", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // GET /api/repuestosdanadosvhcr/por-proveedor/{proveedor}
        // Ejemplo: /api/repuestosdanadosvhcr/por-proveedor/ProveedorXYZ
        // =====================================================================
        [HttpGet("por-proveedor/{proveedor}")]
        public async Task<IActionResult> GetPorProveedor(string proveedor)
        {
            if (string.IsNullOrWhiteSpace(proveedor))
                return BadRequest(new { success = false, mensaje = "El proveedor es obligatorio." });

            var result = new List<Dictionary<string, object?>>();
            try
            {
                await using var conn = await GetOpenConnectionAsync();

                var sql = @"
            SELECT *
            FROM repuestos_danados
            WHERE proveedor ILIKE @proveedor
            ORDER BY fecha_registro DESC";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.Add(NullableParam("@proveedor", NpgsqlDbType.Text, $"%{proveedor}%"));

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    result.Add(ReaderToDict(reader));

                if (result.Count == 0)
                    return NotFound(new { success = false, mensaje = $"No se encontraron registros para el proveedor '{proveedor}'." });

                return Ok(new { success = true, proveedor, total = result.Count, datos = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = "Error al consultar por proveedor", mensaje = ex.Message });
            }
        }

        // =====================================================================
        // PATCH /api/repuestosdanadosvhcr/{id}/descuento
        // Actualiza el descuento de UN solo repuesto
        // Body: { "descuento": 15.5, "usuario": "juan" }
        // =====================================================================
        [HttpPatch("{id}/descuento")]
        public async Task<IActionResult> ActualizarDescuento(
            int id, [FromBody] DescuentoUpdateRequest req)
        {
            if (req.Descuento < 0 || req.Descuento > 100)
                return BadRequest(new
                {
                    success = false,
                    mensaje = "El descuento debe estar entre 0 y 100."
                });

            try
            {
                await using var conn = await GetOpenConnectionAsync();

                using var cmd = new NpgsqlCommand(@"
            UPDATE repuestos_danados
            SET descuento           = @descuento,
                usuario_actualiza   = @usuario,
                fecha_actualizacion = NOW()
            WHERE id = @id", conn);

                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.Add(NullableParam("@descuento", NpgsqlDbType.Numeric, req.Descuento));
                cmd.Parameters.Add(NullableParam("@usuario", NpgsqlDbType.Text, req.Usuario));

                int rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return NotFound(new
                    {
                        success = false,
                        mensaje = $"Registro con ID {id} no encontrado."
                    });

                return Ok(new
                {
                    success = true,
                    id,
                    descuento = req.Descuento,
                    mensaje = $"Descuento actualizado a {req.Descuento}%."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    error = "Error al actualizar descuento",
                    mensaje = ex.Message
                });
            }
        }

        // =====================================================================
        // PATCH /api/repuestosdanadosvhcr/descuentos/lote
        // Actualiza el descuento de VARIOS repuestos en una sola llamada
        // Body: { "items": [{ "id": 1, "descuento": 10 }, { "id": 2, "descuento": 15 }], "usuario": "juan" }
        // =====================================================================
        [HttpPatch("descuentos/lote")]
        public async Task<IActionResult> ActualizarDescuentosLote(
            [FromBody] DescuentoLoteRequest req)
        {
            if (req.Items == null || req.Items.Count == 0)
                return BadRequest(new { success = false, mensaje = "No se enviaron ítems." });

            var invalidos = req.Items.Where(i => i.Descuento < 0 || i.Descuento > 100).ToList();
            if (invalidos.Any())
                return BadRequest(new
                {
                    success = false,
                    mensaje = "Algunos descuentos están fuera del rango 0–100.",
                    ids_invalidos = invalidos.Select(i => i.Id)
                });

            try
            {
                await using var conn = await GetOpenConnectionAsync();
                await using var transaction = await conn.BeginTransactionAsync();

                try
                {
                    int totalActualizados = 0;

                    foreach (var item in req.Items)
                    {
                        using var cmd = new NpgsqlCommand(@"
                    UPDATE repuestos_danados
                    SET descuento           = @descuento,
                        usuario_actualiza   = @usuario,
                        fecha_actualizacion = NOW()
                    WHERE id = @id", conn, transaction);

                        cmd.Parameters.AddWithValue("@id", item.Id);
                        cmd.Parameters.Add(NullableParam("@descuento", NpgsqlDbType.Numeric, item.Descuento));
                        cmd.Parameters.Add(NullableParam("@usuario", NpgsqlDbType.Text, req.Usuario));

                        totalActualizados += await cmd.ExecuteNonQueryAsync();
                    }

                    await transaction.CommitAsync();

                    return Ok(new
                    {
                        success = true,
                        total_enviados = req.Items.Count,
                        total_actualizados = totalActualizados,
                        mensaje = $"{totalActualizados} descuento(s) guardado(s) correctamente."
                    });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new Exception($"Error en la transacción: {ex.Message}", ex);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    error = "Error al guardar descuentos en lote",
                    mensaje = ex.Message
                });
            }
        }
    }

    // ================================================================
    // REQUEST / DTO MODELS
    // ================================================================

    public class RepuestoDanadoCreateRequest
    {
        public int AgenciaId { get; set; }
        public string CodigoArticulo { get; set; } = string.Empty;
        public string NombreArticulo { get; set; } = string.Empty;
        public string TipoDano { get; set; } = string.Empty;
        public string Severidad { get; set; } = string.Empty;
        public string DescripcionDano { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? NumeroSerie { get; set; }
        public string? Unidad { get; set; }
        public string? UbicacionDano { get; set; }
        public string? UbicacionFisica { get; set; }
        public string? OrdenTrabajo { get; set; }
        public string? Proveedor { get; set; }
        public string? Estado { get; set; }
        public string? AccionTomada { get; set; }
        public decimal? CostoPromedio { get; set; }
        public decimal? CostoReparacion { get; set; }
        public string? UsuarioRegistro { get; set; }
        public string? Observaciones { get; set; }
    }

    public class RepuestoDanadoUpdateRequest
    {
        public string? CodigoArticulo { get; set; }
        public string? NombreArticulo { get; set; }
        public string? Descripcion { get; set; }
        public string? NumeroSerie { get; set; }
        public string? Unidad { get; set; }
        public string? TipoDano { get; set; }
        public string? Severidad { get; set; }
        public string? DescripcionDano { get; set; }
        public string? UbicacionDano { get; set; }
        public string? UbicacionFisica { get; set; }
        public string? OrdenTrabajo { get; set; }
        public string? Proveedor { get; set; }
        public string? Estado { get; set; }
        public string? AccionTomada { get; set; }
        public decimal? CostoPromedio { get; set; }
        public decimal? CostoReparacion { get; set; }
        public string? UsuarioActualiza { get; set; }
        public string? Observaciones { get; set; }
    }

    public class RepuestoDanadoEstadoUpdateRequest
    {
        public string Estado { get; set; } = string.Empty;
        public string? Usuario { get; set; }
    }

    public class DescuentoUpdateRequest
    {
        public decimal Descuento { get; set; }
        public string? Usuario { get; set; }
    }

    public class DescuentoItemRequest
    {
        public int Id { get; set; }
        public decimal Descuento { get; set; }
    }

    public class DescuentoLoteRequest
    {
        public List<DescuentoItemRequest> Items { get; set; } = new();
        public string? Usuario { get; set; }
    }
}