using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConjuntosArmadosController : ControllerBase
    {
        private readonly string _connectionString =
            "Host=localhost;Username=postgres;Password=Vehi2025;Database=repuestosvhcr";

        // ── Rutas físicas ────────────────────────────────────────────────────
        private readonly string _uploadPathBase;
        private readonly string _cajaCambioPath;
        private readonly string _motoresPath;
        private readonly string _frontalesPath;
        private readonly string _diferencialesPath;
        private readonly string _cabinasPath;
        private readonly string _conjuntoPath;

        public ConjuntosArmadosController()
        {
            _uploadPathBase = Path.Combine(Directory.GetCurrentDirectory(), "ConjuntosArmados");
            _cajaCambioPath = Path.Combine(_uploadPathBase, "CajasCambio");
            _motoresPath = Path.Combine(_uploadPathBase, "Motores");
            _frontalesPath = Path.Combine(_uploadPathBase, "Frontales");
            _diferencialesPath = Path.Combine(_uploadPathBase, "Diferenciales");
            _cabinasPath = Path.Combine(_uploadPathBase, "Cabinas");
            _conjuntoPath = Path.Combine(_uploadPathBase, "General");

            foreach (var dir in new[]
            {
                _uploadPathBase, _cajaCambioPath, _motoresPath,
                _frontalesPath,  _diferencialesPath, _cabinasPath, _conjuntoPath
            })
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // HELPERS PRIVADOS
        // ────────────────────────────────────────────────────────────────────

        private string GetPathForComponente(string tipo) => tipo?.ToLower() switch
        {
            "caja_cambio" => _cajaCambioPath,
            "motor" => _motoresPath,
            "frontal" => _frontalesPath,
            "diferencial" => _diferencialesPath,
            "cabina" => _cabinasPath,
            _ => _conjuntoPath
        };

        private string GetFolderName(string tipo) => tipo?.ToLower() switch
        {
            "caja_cambio" => "CajasCambio",
            "motor" => "Motores",
            "frontal" => "Frontales",
            "diferencial" => "Diferenciales",
            "cabina" => "Cabinas",
            _ => "General"
        };

        private string ContentType(string filename)
        {
            var ext = Path.GetExtension(filename).ToLowerInvariant();
            return ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }

        private static object N(NpgsqlDataReader r, string col)
            => r[col] is DBNull ? null : r[col];

        // ════════════════════════════════════════════════════════════════════
        // ✅ FIX: Convierte string vacío o inválido a DBNull para fechas.
        //    Angular envía "" cuando el usuario no completa el campo,
        //    lo que rompe la deserialización de DateOnly? en .NET.
        // ════════════════════════════════════════════════════════════════════
        private static object ParseFecha(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return DBNull.Value;
            return DateOnly.TryParse(valor, out var fecha) ? fecha : DBNull.Value;
        }

        // ════════════════════════════════════════════════════════════════════
        // GET  /api/conjuntos-armados
        // Lista todos los conjuntos con el resumen de sus componentes
        // ════════════════════════════════════════════════════════════════════
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    SELECT
                        ca.id, ca.codigo, ca.descripcion, ca.observacion, ca.fecha_registro,

                        cc.id                AS caja_id,
                        cc.model             AS caja_model,
                        cc.serial_no         AS caja_serial,
                        cc.codigo_vhcr       AS caja_vhcr,

                        mo.id                AS motor_id,
                        mo.model             AS motor_model,
                        mo.serial_no         AS motor_serial,
                        mo.codigo_vhcr       AS motor_vhcr,

                        fr.id                AS frontal_id,
                        fr.type              AS frontal_type,
                        fr.assy_no           AS frontal_assy,

                        di.id                AS diferencial_id,
                        di.type_funda,
                        di.type_huevo,

                        cab.id               AS cabina_id,
                        cab.descripcion      AS cabina_descripcion,
                        cab.color            AS cabina_color,

                        img.url_imagen       AS imagen_principal
                    FROM conjunto_armado ca
                    LEFT JOIN caja_cambio   cc  ON cc.conjunto_armado_id  = ca.id
                    LEFT JOIN motor         mo  ON mo.conjunto_armado_id  = ca.id
                    LEFT JOIN frontal       fr  ON fr.conjunto_armado_id  = ca.id
                    LEFT JOIN diferencial   di  ON di.conjunto_armado_id  = ca.id
                    LEFT JOIN cabina        cab ON cab.conjunto_armado_id = ca.id
                    LEFT JOIN LATERAL (
                        SELECT url_imagen FROM imagenes_conjuntos
                        WHERE conjunto_armado_id = ca.id
                          AND es_principal = TRUE AND activo = TRUE
                        ORDER BY id_imagen ASC LIMIT 1
                    ) img ON TRUE
                    ORDER BY ca.fecha_registro DESC", conn);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["id"] = reader["id"],
                        ["codigo"] = reader["codigo"],
                        ["descripcion"] = N(reader, "descripcion"),
                        ["observacion"] = N(reader, "observacion"),
                        ["fecha_registro"] = reader["fecha_registro"],
                        ["imagen_principal"] = N(reader, "imagen_principal"),

                        ["caja_id"] = N(reader, "caja_id"),
                        ["caja_model"] = N(reader, "caja_model"),
                        ["caja_serial"] = N(reader, "caja_serial"),
                        ["caja_vhcr"] = N(reader, "caja_vhcr"),

                        ["motor_id"] = N(reader, "motor_id"),
                        ["motor_model"] = N(reader, "motor_model"),
                        ["motor_serial"] = N(reader, "motor_serial"),
                        ["motor_vhcr"] = N(reader, "motor_vhcr"),

                        ["frontal_id"] = N(reader, "frontal_id"),
                        ["frontal_type"] = N(reader, "frontal_type"),
                        ["frontal_assy"] = N(reader, "frontal_assy"),

                        ["diferencial_id"] = N(reader, "diferencial_id"),
                        ["type_funda"] = N(reader, "type_funda"),
                        ["type_huevo"] = N(reader, "type_huevo"),

                        ["cabina_id"] = N(reader, "cabina_id"),
                        ["cabina_descripcion"] = N(reader, "cabina_descripcion"),
                        ["cabina_color"] = N(reader, "cabina_color"),
                    });
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // GET  /api/conjuntos-armados/{id}
        // ════════════════════════════════════════════════════════════════════
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmdCA = new NpgsqlCommand(
                    "SELECT * FROM conjunto_armado WHERE id = @id", conn);
                cmdCA.Parameters.AddWithValue("@id", id);

                Dictionary<string, object> conjunto = null;
                using (var r = await cmdCA.ExecuteReaderAsync())
                {
                    if (!await r.ReadAsync())
                        return NotFound(new { success = false, msg = "Conjunto no encontrado" });

                    conjunto = new Dictionary<string, object>
                    {
                        ["id"] = r["id"],
                        ["codigo"] = r["codigo"],
                        ["descripcion"] = N(r, "descripcion"),
                        ["observacion"] = N(r, "observacion"),
                        ["fecha_registro"] = r["fecha_registro"],
                        ["fecha_actualizacion"] = r["fecha_actualizacion"],
                    };
                }

                async Task<Dictionary<string, object>> ReadComponente(string sql)
                {
                    var c = new NpgsqlCommand(sql, conn);
                    c.Parameters.AddWithValue("@cid", id);
                    using var r = await c.ExecuteReaderAsync();
                    if (!await r.ReadAsync()) return null;
                    var d = new Dictionary<string, object>();
                    for (int i = 0; i < r.FieldCount; i++)
                        d[r.GetName(i)] = r[i] is DBNull ? null : r[i];
                    return d;
                }

                conjunto["caja_cambio"] = await ReadComponente("SELECT * FROM caja_cambio   WHERE conjunto_armado_id=@cid");
                conjunto["motor"] = await ReadComponente("SELECT * FROM motor          WHERE conjunto_armado_id=@cid");
                conjunto["frontal"] = await ReadComponente("SELECT * FROM frontal        WHERE conjunto_armado_id=@cid");
                conjunto["diferencial"] = await ReadComponente("SELECT * FROM diferencial    WHERE conjunto_armado_id=@cid");
                conjunto["cabina"] = await ReadComponente("SELECT * FROM cabina         WHERE conjunto_armado_id=@cid");

                var cmdImg = new NpgsqlCommand(@"
                    SELECT id_imagen, componente_tipo, componente_id,
                           nombre_archivo, nombre_original, url_imagen,
                           tipo_imagen, descripcion, orden, es_principal, fecha_subida
                    FROM imagenes_conjuntos
                    WHERE conjunto_armado_id = @id AND activo = TRUE
                    ORDER BY componente_tipo, es_principal DESC, orden ASC", conn);
                cmdImg.Parameters.AddWithValue("@id", id);

                var imagenes = new Dictionary<string, List<object>>();
                using (var r = await cmdImg.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                    {
                        var tipo = r["componente_tipo"].ToString();
                        if (!imagenes.ContainsKey(tipo))
                            imagenes[tipo] = new List<object>();

                        imagenes[tipo].Add(new
                        {
                            id_imagen = r["id_imagen"],
                            componente_id = N(r, "componente_id"),
                            nombre_archivo = r["nombre_archivo"],
                            nombre_original = r["nombre_original"],
                            url_imagen = r["url_imagen"],
                            url_completa = $"/api/conjuntos-armados/imagen/archivo/{r["nombre_archivo"]}",
                            tipo_imagen = r["tipo_imagen"],
                            descripcion = N(r, "descripcion"),
                            orden = r["orden"],
                            es_principal = r["es_principal"],
                            fecha_subida = r["fecha_subida"],
                        });
                    }
                }
                conjunto["imagenes"] = imagenes;

                return Ok(new { success = true, data = conjunto });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // GET  /api/conjuntos-armados/buscar?termino=
        // ════════════════════════════════════════════════════════════════════
        [HttpGet("buscar")]
        public async Task<IActionResult> Buscar([FromQuery] string termino)
        {
            var result = new List<Dictionary<string, object>>();
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    SELECT ca.id, ca.codigo, ca.descripcion,
                           cc.model AS caja_model, cc.serial_no AS caja_serial,
                           mo.model AS motor_model, mo.serial_no AS motor_serial,
                           cab.descripcion AS cabina_descripcion, cab.color
                    FROM conjunto_armado ca
                    LEFT JOIN caja_cambio cc  ON cc.conjunto_armado_id  = ca.id
                    LEFT JOIN motor       mo  ON mo.conjunto_armado_id  = ca.id
                    LEFT JOIN cabina      cab ON cab.conjunto_armado_id = ca.id
                    WHERE ca.codigo        ILIKE @t
                       OR ca.descripcion   ILIKE @t
                       OR cc.serial_no     ILIKE @t
                       OR cc.codigo_vhcr   ILIKE @t
                       OR mo.serial_no     ILIKE @t
                       OR mo.codigo_vhcr   ILIKE @t
                       OR cab.numero_serie ILIKE @t
                    ORDER BY ca.fecha_registro DESC", conn);

                cmd.Parameters.AddWithValue("@t", $"%{termino}%");

                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    result.Add(new Dictionary<string, object>
                    {
                        ["id"] = r["id"],
                        ["codigo"] = r["codigo"],
                        ["descripcion"] = N(r, "descripcion"),
                        ["caja_model"] = N(r, "caja_model"),
                        ["caja_serial"] = N(r, "caja_serial"),
                        ["motor_model"] = N(r, "motor_model"),
                        ["motor_serial"] = N(r, "motor_serial"),
                        ["cabina_descripcion"] = N(r, "cabina_descripcion"),
                        ["cabina_color"] = N(r, "color"),
                    });
                }

                return Ok(new { success = true, data = result, count = result.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // POST  /api/conjuntos-armados
        // ════════════════════════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ConjuntoCreateRequest req)
        {
            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            using var tx = await conn.BeginTransactionAsync();

            try
            {
                var cmdCA = new NpgsqlCommand(@"
                    INSERT INTO conjunto_armado (codigo, descripcion, observacion)
                    VALUES (@codigo, @descripcion, @observacion)
                    RETURNING id", conn, tx);

                cmdCA.Parameters.AddWithValue("@codigo", req.Codigo);
                cmdCA.Parameters.AddWithValue("@descripcion", (object)req.Descripcion ?? DBNull.Value);
                cmdCA.Parameters.AddWithValue("@observacion", (object)req.Observacion ?? DBNull.Value);

                var conjuntoId = (Guid)await cmdCA.ExecuteScalarAsync();

                if (req.CajaCambio != null) await InsertCajaCambio(conn, tx, conjuntoId, req.CajaCambio);
                if (req.Motor != null) await InsertMotor(conn, tx, conjuntoId, req.Motor);
                if (req.Frontal != null) await InsertFrontal(conn, tx, conjuntoId, req.Frontal);
                if (req.Diferencial != null) await InsertDiferencial(conn, tx, conjuntoId, req.Diferencial);
                if (req.Cabina != null) await InsertCabina(conn, tx, conjuntoId, req.Cabina);

                await tx.CommitAsync();

                return CreatedAtAction(nameof(GetById), new { id = conjuntoId },
                    new { success = true, msg = "Conjunto armado creado exitosamente", id = conjuntoId });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/{id}
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] ConjuntoUpdateRequest req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE conjunto_armado
                       SET codigo       = @codigo,
                           descripcion  = @descripcion,
                           observacion  = @observacion
                     WHERE id = @id
                    RETURNING id", conn);

                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@codigo", req.Codigo);
                cmd.Parameters.AddWithValue("@descripcion", (object)req.Descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@observacion", (object)req.Observacion ?? DBNull.Value);

                var result = await cmd.ExecuteScalarAsync();
                if (result == null)
                    return NotFound(new { success = false, msg = "Conjunto no encontrado" });

                return Ok(new { success = true, msg = "Conjunto actualizado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/{id}/caja-cambio
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("{id}/caja-cambio")]
        public async Task<IActionResult> UpdateCajaCambio(Guid id, [FromBody] CajaCambioRequest req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE caja_cambio SET
                        origen                   = @origen,
                        destino                  = @destino,
                        fecha_ingreso            = @fecha_ingreso,
                        fecha_salida             = @fecha_salida,
                        observacion              = @observacion,
                        codigo_vhcr              = @codigo_vhcr,
                        descripcion              = @descripcion,
                        model                    = @model,
                        serial_no                = @serial_no,
                        customer_no              = @customer_no,
                        input_torque             = @input_torque,
                        oil_capacity             = @oil_capacity,
                        retardador_parts_list_no = @retardador_parts_list_no,
                        retardador_serial_no     = @retardador_serial_no,
                        medida_volumen           = @medida_volumen,
                        medida_peso              = @medida_peso,
                        unidad_aplica            = @unidad_aplica
                    WHERE conjunto_armado_id = @id
                    RETURNING id", conn);

                AddCajaCambioParams(cmd, id, req);
                var result = await cmd.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Caja de cambio no encontrada para este conjunto" });

                return Ok(new { success = true, msg = "Caja de cambio actualizada" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/{id}/motor
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("{id}/motor")]
        public async Task<IActionResult> UpdateMotor(Guid id, [FromBody] MotorRequest req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE motor SET
                        origen         = @origen,
                        destino        = @destino,
                        fecha_ingreso  = @fecha_ingreso,
                        fecha_salida   = @fecha_salida,
                        observacion    = @observacion,
                        codigo_vhcr    = @codigo_vhcr,
                        descripcion    = @descripcion,
                        model          = @model,
                        serial_no      = @serial_no,
                        medida_volumen = @medida_volumen,
                        medida_peso    = @medida_peso,
                        unidad_aplica  = @unidad_aplica
                    WHERE conjunto_armado_id = @id
                    RETURNING id", conn);

                AddMotorParams(cmd, id, req);
                var result = await cmd.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Motor no encontrado para este conjunto" });

                return Ok(new { success = true, msg = "Motor actualizado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/{id}/frontal
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("{id}/frontal")]
        public async Task<IActionResult> UpdateFrontal(Guid id, [FromBody] FrontalRequest1 req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE frontal SET
                        origen         = @origen,
                        destino        = @destino,
                        fecha_ingreso  = @fecha_ingreso,
                        fecha_salida   = @fecha_salida,
                        observacion    = @observacion,
                        codigo_vhcr    = @codigo_vhcr,
                        descripcion    = @descripcion,
                        type           = @type,
                        assy_no        = @assy_no,
                        jour_no        = @jour_no,
                        medida_volumen = @medida_volumen,
                        medida_peso    = @medida_peso,
                        unidad_aplica  = @unidad_aplica
                    WHERE conjunto_armado_id = @id
                    RETURNING id", conn);

                AddFrontalParams(cmd, id, req);
                var result = await cmd.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Frontal no encontrado para este conjunto" });

                return Ok(new { success = true, msg = "Frontal actualizado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/{id}/diferencial
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("{id}/diferencial")]
        public async Task<IActionResult> UpdateDiferencial(Guid id, [FromBody] DiferencialRequest1 req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE diferencial SET
                        origen         = @origen,
                        destino        = @destino,
                        fecha_ingreso  = @fecha_ingreso,
                        fecha_salida   = @fecha_salida,
                        observacion    = @observacion,
                        codigo_vhcr    = @codigo_vhcr,
                        descripcion    = @descripcion,
                        type_funda     = @type_funda,
                        assy_no_funda  = @assy_no_funda,
                        jour_no_funda  = @jour_no_funda,
                        type_huevo     = @type_huevo,
                        assy_no_huevo  = @assy_no_huevo,
                        jour_no_huevo  = @jour_no_huevo,
                        medida_volumen = @medida_volumen,
                        medida_peso    = @medida_peso,
                        unidad_aplica  = @unidad_aplica
                    WHERE conjunto_armado_id = @id
                    RETURNING id", conn);

                AddDiferencialParams(cmd, id, req);
                var result = await cmd.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Diferencial no encontrado para este conjunto" });

                return Ok(new { success = true, msg = "Diferencial actualizado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/{id}/cabina
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("{id}/cabina")]
        public async Task<IActionResult> UpdateCabina(Guid id, [FromBody] CabinaRequest1 req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE cabina SET
                        origen                = @origen,
                        destino               = @destino,
                        fecha_ingreso         = @fecha_ingreso,
                        fecha_salida          = @fecha_salida,
                        observacion           = @observacion,
                        codigo_vhcr           = @codigo_vhcr,
                        descripcion           = @descripcion,
                        numero_producto       = @numero_producto,
                        departamento_cuerpo   = @departamento_cuerpo,
                        numero_serie          = @numero_serie,
                        parts_list_no         = @parts_list_no,
                        color                 = @color,
                        configuracion_especial= @configuracion_especial,
                        tiempo_sin_conexion   = @tiempo_sin_conexion,
                        medida_volumen        = @medida_volumen,
                        medida_peso           = @medida_peso,
                        unidad_aplica         = @unidad_aplica
                    WHERE conjunto_armado_id = @id
                    RETURNING id", conn);

                AddCabinaParams(cmd, id, req);
                var result = await cmd.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { success = false, msg = "Cabina no encontrada para este conjunto" });

                return Ok(new { success = true, msg = "Cabina actualizada" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // DELETE  /api/conjuntos-armados/{id}
        // ════════════════════════════════════════════════════════════════════
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(
                    "DELETE FROM conjunto_armado WHERE id = @id RETURNING id", conn);
                cmd.Parameters.AddWithValue("@id", id);

                var result = await cmd.ExecuteScalarAsync();
                if (result == null)
                    return NotFound(new { success = false, msg = "Conjunto no encontrado" });

                return Ok(new { success = true, msg = "Conjunto eliminado exitosamente" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // POST  /api/conjuntos-armados/upload-imagen/{componenteTipo}/{conjuntoId}
        // ════════════════════════════════════════════════════════════════════
        [HttpPost("upload-imagen/{componenteTipo}/{conjuntoId}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(100 * 1024 * 1024)]
        public async Task<IActionResult> UploadImagen(
            string componenteTipo,
            Guid conjuntoId,
            [FromForm] List<IFormFile> files,
            [FromForm] string? componenteIdStr = null,
            [FromForm] string tipoImagen = "general")
        {
            if (files == null || !files.Any() || files.All(f => f.Length == 0))
                return BadRequest(new { success = false, msg = "No se han proporcionado archivos" });

            var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tiff" };
            const long maxBytes = 10L * 1024 * 1024;

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExt.Contains(ext))
                    return BadRequest(new { success = false, msg = $"Tipo no permitido: {file.FileName}" });
                if (file.Length > maxBytes)
                    return BadRequest(new { success = false, msg = $"Archivo muy grande: {file.FileName}. Máximo 10 MB" });
            }

            Guid? componenteId = null;
            if (!string.IsNullOrEmpty(componenteIdStr) && Guid.TryParse(componenteIdStr, out var cid))
                componenteId = cid;

            string uploadPath = GetPathForComponente(componenteTipo);
            NpgsqlConnection conn = null;
            NpgsqlTransaction tx = null;
            var uploadedFiles = new List<object>();
            var savedPaths = new List<string>();

            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                foreach (var file in files)
                {
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                    string filePath = Path.Combine(uploadPath, fileName);
                    string relPath = $"ConjuntosArmados/{GetFolderName(componenteTipo)}/{fileName}";

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);
                    savedPaths.Add(filePath);

                    var countCmd = new NpgsqlCommand(@"
                        SELECT COUNT(*) FROM imagenes_conjuntos
                        WHERE conjunto_armado_id = @cjid
                          AND componente_tipo = @tipo::componente_tipo_enum
                          AND COALESCE(componente_id::text,'') = COALESCE(@compid::text,'')
                          AND activo = TRUE", conn, tx);
                    countCmd.Parameters.AddWithValue("@cjid", conjuntoId);
                    countCmd.Parameters.AddWithValue("@tipo", componenteTipo);
                    countCmd.Parameters.AddWithValue("@compid", (object)componenteId ?? DBNull.Value);
                    var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
                    bool esPrincipal = (count == 0 && uploadedFiles.Count == 0);

                    var cmd = new NpgsqlCommand(@"
                        INSERT INTO imagenes_conjuntos (
                            conjunto_armado_id, componente_tipo, componente_id,
                            nombre_archivo, nombre_original, url_imagen, ruta_almacenamiento,
                            tipo_archivo, extension, tamanio_bytes, tamanio_mb,
                            tipo_imagen, orden, es_principal, usuario_subida, fecha_subida
                        ) VALUES (
                            @cjid, @tipo::componente_tipo_enum, @compid,
                            @nombre, @original, @url, @ruta,
                            @mime, @ext, @bytes, @mb,
                            @tipo_img, @orden, @principal, 'sistema', NOW()
                        ) RETURNING id_imagen", conn, tx);

                    cmd.Parameters.AddWithValue("@cjid", conjuntoId);
                    cmd.Parameters.AddWithValue("@tipo", componenteTipo);
                    cmd.Parameters.AddWithValue("@compid", (object)componenteId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@nombre", fileName);
                    cmd.Parameters.AddWithValue("@original", file.FileName);
                    cmd.Parameters.AddWithValue("@url", $"/api/conjuntos-armados/imagen/archivo/{fileName}");
                    cmd.Parameters.AddWithValue("@ruta", filePath);
                    cmd.Parameters.AddWithValue("@mime", file.ContentType);
                    cmd.Parameters.AddWithValue("@ext", Path.GetExtension(file.FileName).ToLowerInvariant());
                    cmd.Parameters.AddWithValue("@bytes", (int)file.Length);
                    cmd.Parameters.AddWithValue("@mb", Math.Round(file.Length / (1024.0 * 1024.0), 2));
                    cmd.Parameters.AddWithValue("@tipo_img", tipoImagen);
                    cmd.Parameters.AddWithValue("@orden", uploadedFiles.Count);
                    cmd.Parameters.AddWithValue("@principal", esPrincipal);

                    var idImagen = await cmd.ExecuteScalarAsync();
                    uploadedFiles.Add(new
                    {
                        id_imagen = idImagen,
                        nombre_archivo = fileName,
                        nombre_original = file.FileName,
                        url = $"/api/conjuntos-armados/imagen/archivo/{fileName}",
                        es_principal = esPrincipal,
                        tamanio_kb = file.Length / 1024
                    });
                }

                await tx.CommitAsync();

                return Ok(new
                {
                    success = true,
                    msg = $"{uploadedFiles.Count} imagen(es) subida(s) exitosamente",
                    conjunto_id = conjuntoId,
                    componente = componenteTipo,
                    imagenes = uploadedFiles
                });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                foreach (var p in savedPaths)
                    if (System.IO.File.Exists(p)) System.IO.File.Delete(p);

                return StatusCode(500, new { success = false, msg = $"Error: {ex.Message}" });
            }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // GET  /api/conjuntos-armados/{id}/imagenes
        // ════════════════════════════════════════════════════════════════════
        [HttpGet("{id}/imagenes")]
        public async Task<IActionResult> GetImagenes(Guid id)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    SELECT id_imagen, componente_tipo, componente_id,
                           nombre_archivo, nombre_original, url_imagen,
                           tipo_imagen, descripcion, orden, es_principal,
                           tamanio_bytes, fecha_subida
                    FROM imagenes_conjuntos
                    WHERE conjunto_armado_id = @id AND activo = TRUE
                    ORDER BY componente_tipo, es_principal DESC, orden ASC", conn);
                cmd.Parameters.AddWithValue("@id", id);

                var lista = new List<object>();
                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    lista.Add(new
                    {
                        id_imagen = r["id_imagen"],
                        componente_tipo = r["componente_tipo"].ToString(),
                        componente_id = N(r, "componente_id"),
                        nombre_archivo = r["nombre_archivo"],
                        nombre_original = r["nombre_original"],
                        url_imagen = r["url_imagen"],
                        url_completa = $"/api/conjuntos-armados/imagen/archivo/{r["nombre_archivo"]}",
                        tipo_imagen = r["tipo_imagen"],
                        descripcion = N(r, "descripcion"),
                        orden = r["orden"],
                        es_principal = r["es_principal"],
                        tamanio_bytes = r["tamanio_bytes"],
                        fecha_subida = r["fecha_subida"],
                    });
                }

                return Ok(new { success = true, data = lista, count = lista.Count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/imagen/{idImagen}/principal
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("imagen/{idImagen}/principal")]
        public async Task<IActionResult> SetPrincipal(int idImagen)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE imagenes_conjuntos
                       SET es_principal = TRUE
                     WHERE id_imagen = @id AND activo = TRUE
                    RETURNING conjunto_armado_id", conn);
                cmd.Parameters.AddWithValue("@id", idImagen);

                var result = await cmd.ExecuteScalarAsync();
                if (result == null)
                    return NotFound(new { success = false, msg = "Imagen no encontrada" });

                return Ok(new { success = true, msg = "Imagen principal actualizada" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // PUT  /api/conjuntos-armados/imagen/{idImagen}/orden
        // ════════════════════════════════════════════════════════════════════
        [HttpPut("imagen/{idImagen}/orden")]
        public async Task<IActionResult> UpdateOrden(int idImagen, [FromBody] OrdenImagenRequest req)
        {
            try
            {
                using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                var cmd = new NpgsqlCommand(@"
                    UPDATE imagenes_conjuntos SET orden = @orden
                    WHERE id_imagen = @id
                    RETURNING id_imagen", conn);
                cmd.Parameters.AddWithValue("@id", idImagen);
                cmd.Parameters.AddWithValue("@orden", req.Orden);

                var result = await cmd.ExecuteScalarAsync();
                if (result == null)
                    return NotFound(new { success = false, msg = "Imagen no encontrada" });

                return Ok(new { success = true, msg = "Orden actualizado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // DELETE  /api/conjuntos-armados/imagen/{idImagen}
        // ════════════════════════════════════════════════════════════════════
        [HttpDelete("imagen/{idImagen}")]
        public async Task<IActionResult> DeleteImagen(int idImagen)
        {
            NpgsqlConnection conn = null;
            NpgsqlTransaction tx = null;
            string rutaFisica = null;

            try
            {
                conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();
                tx = await conn.BeginTransactionAsync();

                var getRuta = new NpgsqlCommand(
                    "SELECT ruta_almacenamiento, conjunto_armado_id, componente_tipo " +
                    "FROM imagenes_conjuntos WHERE id_imagen = @id FOR UPDATE", conn, tx);
                getRuta.Parameters.AddWithValue("@id", idImagen);

                string conjuntoIdStr = null;
                string componenteTipo = null;

                using (var r = await getRuta.ExecuteReaderAsync())
                {
                    if (!await r.ReadAsync())
                    {
                        await tx.RollbackAsync();
                        return NotFound(new { success = false, msg = "Imagen no encontrada" });
                    }
                    rutaFisica = r["ruta_almacenamiento"].ToString();
                    conjuntoIdStr = r["conjunto_armado_id"].ToString();
                    componenteTipo = r["componente_tipo"].ToString();
                }

                var delCmd = new NpgsqlCommand(@"
                    UPDATE imagenes_conjuntos
                       SET activo = FALSE
                     WHERE id_imagen = @id
                    RETURNING es_principal, conjunto_armado_id, componente_tipo", conn, tx);
                delCmd.Parameters.AddWithValue("@id", idImagen);

                bool eraPrincipal = false;
                using (var r = await delCmd.ExecuteReaderAsync())
                {
                    if (await r.ReadAsync())
                        eraPrincipal = (bool)r["es_principal"];
                }

                if (eraPrincipal && !string.IsNullOrEmpty(conjuntoIdStr))
                {
                    var promoCmd = new NpgsqlCommand(@"
                        UPDATE imagenes_conjuntos SET es_principal = TRUE
                        WHERE id_imagen = (
                            SELECT id_imagen FROM imagenes_conjuntos
                            WHERE conjunto_armado_id = @cjid::uuid
                              AND componente_tipo     = @tipo::componente_tipo_enum
                              AND activo = TRUE
                            ORDER BY orden ASC, fecha_subida ASC LIMIT 1
                        )", conn, tx);
                    promoCmd.Parameters.AddWithValue("@cjid", conjuntoIdStr);
                    promoCmd.Parameters.AddWithValue("@tipo", componenteTipo);
                    await promoCmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();

                if (!string.IsNullOrEmpty(rutaFisica) && System.IO.File.Exists(rutaFisica))
                {
                    try { System.IO.File.Delete(rutaFisica); }
                    catch (Exception fe) { Console.WriteLine($"No se pudo borrar archivo: {fe.Message}"); }
                }

                return Ok(new { success = true, msg = "Imagen eliminada exitosamente" });
            }
            catch (Exception ex)
            {
                if (tx != null) await tx.RollbackAsync();
                return BadRequest(new { success = false, msg = $"Error: {ex.Message}" });
            }
            finally
            {
                if (conn != null) { await conn.CloseAsync(); conn.Dispose(); }
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // GET  /api/conjuntos-armados/imagen/archivo/{filename}
        // ════════════════════════════════════════════════════════════════════
        [HttpGet("imagen/archivo/{filename}")]
        [ResponseCache(Duration = 86400)]
        public IActionResult GetImagenArchivo(string filename)
        {
            if (filename.Contains("..") || filename.Contains("/") || filename.Contains("\\"))
                return BadRequest(new { success = false, msg = "Nombre de archivo inválido" });

            var paths = new[]
            {
                Path.Combine(_cajaCambioPath,    filename),
                Path.Combine(_motoresPath,       filename),
                Path.Combine(_frontalesPath,     filename),
                Path.Combine(_diferencialesPath, filename),
                Path.Combine(_cabinasPath,       filename),
                Path.Combine(_conjuntoPath,      filename),
            };

            var path = paths.FirstOrDefault(p => System.IO.File.Exists(p));
            if (path == null)
                return NotFound(new { success = false, msg = "Imagen no encontrada" });

            try
            {
                var stream = System.IO.File.OpenRead(path);
                Response.Headers.Append("Cache-Control", "public, max-age=86400");
                Response.Headers.Append("Access-Control-Allow-Origin", "*");
                return File(stream, ContentType(filename), enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, msg = $"Error al leer imagen: {ex.Message}" });
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // MÉTODOS PRIVADOS DE INSERCIÓN
        // ════════════════════════════════════════════════════════════════════

        private async Task InsertCajaCambio(NpgsqlConnection conn, NpgsqlTransaction tx, Guid conjuntoId, CajaCambioRequest r)
        {
            var cmd = new NpgsqlCommand(@"
                INSERT INTO caja_cambio (
                    conjunto_armado_id, origen, destino, fecha_ingreso, fecha_salida, observacion,
                    codigo_vhcr, descripcion, model, serial_no, customer_no,
                    input_torque, oil_capacity, retardador_parts_list_no, retardador_serial_no,
                    medida_volumen, medida_peso, unidad_aplica
                ) VALUES (
                    @id, @origen, @destino, @fecha_ingreso, @fecha_salida, @observacion,
                    @codigo_vhcr, @descripcion, @model, @serial_no, @customer_no,
                    @input_torque, @oil_capacity, @retardador_parts_list_no, @retardador_serial_no,
                    @medida_volumen, @medida_peso, @unidad_aplica
                )", conn, tx);
            AddCajaCambioParams(cmd, conjuntoId, r);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task InsertMotor(NpgsqlConnection conn, NpgsqlTransaction tx, Guid conjuntoId, MotorRequest r)
        {
            var cmd = new NpgsqlCommand(@"
                INSERT INTO motor (
                    conjunto_armado_id, origen, destino, fecha_ingreso, fecha_salida, observacion,
                    codigo_vhcr, descripcion, model, serial_no, medida_volumen, medida_peso, unidad_aplica
                ) VALUES (
                    @id, @origen, @destino, @fecha_ingreso, @fecha_salida, @observacion,
                    @codigo_vhcr, @descripcion, @model, @serial_no, @medida_volumen, @medida_peso, @unidad_aplica
                )", conn, tx);
            AddMotorParams(cmd, conjuntoId, r);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task InsertFrontal(NpgsqlConnection conn, NpgsqlTransaction tx, Guid conjuntoId, FrontalRequest1 r)
        {
            var cmd = new NpgsqlCommand(@"
                INSERT INTO frontal (
                    conjunto_armado_id, origen, destino, fecha_ingreso, fecha_salida, observacion,
                    codigo_vhcr, descripcion, type, assy_no, jour_no,
                    medida_volumen, medida_peso, unidad_aplica
                ) VALUES (
                    @id, @origen, @destino, @fecha_ingreso, @fecha_salida, @observacion,
                    @codigo_vhcr, @descripcion, @type, @assy_no, @jour_no,
                    @medida_volumen, @medida_peso, @unidad_aplica
                )", conn, tx);
            AddFrontalParams(cmd, conjuntoId, r);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task InsertDiferencial(NpgsqlConnection conn, NpgsqlTransaction tx, Guid conjuntoId, DiferencialRequest1 r)
        {
            var cmd = new NpgsqlCommand(@"
                INSERT INTO diferencial (
                    conjunto_armado_id, origen, destino, fecha_ingreso, fecha_salida, observacion,
                    codigo_vhcr, descripcion,
                    type_funda, assy_no_funda, jour_no_funda,
                    type_huevo, assy_no_huevo, jour_no_huevo,
                    medida_volumen, medida_peso, unidad_aplica
                ) VALUES (
                    @id, @origen, @destino, @fecha_ingreso, @fecha_salida, @observacion,
                    @codigo_vhcr, @descripcion,
                    @type_funda, @assy_no_funda, @jour_no_funda,
                    @type_huevo, @assy_no_huevo, @jour_no_huevo,
                    @medida_volumen, @medida_peso, @unidad_aplica
                )", conn, tx);
            AddDiferencialParams(cmd, conjuntoId, r);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task InsertCabina(NpgsqlConnection conn, NpgsqlTransaction tx, Guid conjuntoId, CabinaRequest1 r)
        {
            var cmd = new NpgsqlCommand(@"
                INSERT INTO cabina (
                    conjunto_armado_id, origen, destino, fecha_ingreso, fecha_salida, observacion,
                    codigo_vhcr, descripcion, numero_producto, departamento_cuerpo,
                    numero_serie, parts_list_no, color, configuracion_especial,
                    tiempo_sin_conexion, medida_volumen, medida_peso, unidad_aplica
                ) VALUES (
                    @id, @origen, @destino, @fecha_ingreso, @fecha_salida, @observacion,
                    @codigo_vhcr, @descripcion, @numero_producto, @departamento_cuerpo,
                    @numero_serie, @parts_list_no, @color, @configuracion_especial,
                    @tiempo_sin_conexion, @medida_volumen, @medida_peso, @unidad_aplica
                )", conn, tx);
            AddCabinaParams(cmd, conjuntoId, r);
            await cmd.ExecuteNonQueryAsync();
        }

        // ════════════════════════════════════════════════════════════════════
        // MÉTODOS PRIVADOS DE PARÁMETROS
        // ✅ FIX: se usa ParseFecha() en lugar de (object)r.FechaIngreso ?? DBNull.Value
        //    para tolerar strings vacíos "" que llegan desde Angular
        // ════════════════════════════════════════════════════════════════════

        private void AddCajaCambioParams(NpgsqlCommand cmd, Guid id, CajaCambioRequest r)
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@origen", (object)r.Origen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@destino", (object)r.Destino ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@fecha_ingreso", ParseFecha(r.FechaIngreso));  // ✅ FIX
            cmd.Parameters.AddWithValue("@fecha_salida", ParseFecha(r.FechaSalida));   // ✅ FIX
            cmd.Parameters.AddWithValue("@observacion", (object)r.Observacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@codigo_vhcr", (object)r.CodigoVhcr ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@descripcion", (object)r.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@model", (object)r.Model ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@serial_no", (object)r.SerialNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@customer_no", (object)r.CustomerNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@input_torque", (object)r.InputTorque ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@oil_capacity", (object)r.OilCapacity ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@retardador_parts_list_no", (object)r.RetardadorPartsListNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@retardador_serial_no", (object)r.RetardadorSerialNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_volumen", (object)r.MedidaVolumen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_peso", (object)r.MedidaPeso ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@unidad_aplica", (object)r.UnidadAplica ?? DBNull.Value);
        }

        private void AddMotorParams(NpgsqlCommand cmd, Guid id, MotorRequest r)
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@origen", (object)r.Origen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@destino", (object)r.Destino ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@fecha_ingreso", ParseFecha(r.FechaIngreso));  // ✅ FIX
            cmd.Parameters.AddWithValue("@fecha_salida", ParseFecha(r.FechaSalida));   // ✅ FIX
            cmd.Parameters.AddWithValue("@observacion", (object)r.Observacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@codigo_vhcr", (object)r.CodigoVhcr ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@descripcion", (object)r.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@model", (object)r.Model ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@serial_no", (object)r.SerialNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_volumen", (object)r.MedidaVolumen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_peso", (object)r.MedidaPeso ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@unidad_aplica", (object)r.UnidadAplica ?? DBNull.Value);
        }

        private void AddFrontalParams(NpgsqlCommand cmd, Guid id, FrontalRequest1 r)
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@origen", (object)r.Origen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@destino", (object)r.Destino ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@fecha_ingreso", ParseFecha(r.FechaIngreso));  // ✅ FIX
            cmd.Parameters.AddWithValue("@fecha_salida", ParseFecha(r.FechaSalida));   // ✅ FIX
            cmd.Parameters.AddWithValue("@observacion", (object)r.Observacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@codigo_vhcr", (object)r.CodigoVhcr ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@descripcion", (object)r.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@type", (object)r.Type ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@assy_no", (object)r.AssyNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@jour_no", (object)r.JourNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_volumen", (object)r.MedidaVolumen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_peso", (object)r.MedidaPeso ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@unidad_aplica", (object)r.UnidadAplica ?? DBNull.Value);
        }

        private void AddDiferencialParams(NpgsqlCommand cmd, Guid id, DiferencialRequest1 r)
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@origen", (object)r.Origen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@destino", (object)r.Destino ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@fecha_ingreso", ParseFecha(r.FechaIngreso));  // ✅ FIX
            cmd.Parameters.AddWithValue("@fecha_salida", ParseFecha(r.FechaSalida));   // ✅ FIX
            cmd.Parameters.AddWithValue("@observacion", (object)r.Observacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@codigo_vhcr", (object)r.CodigoVhcr ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@descripcion", (object)r.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@type_funda", (object)r.TypeFunda ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@assy_no_funda", (object)r.AssyNoFunda ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@jour_no_funda", (object)r.JourNoFunda ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@type_huevo", (object)r.TypeHuevo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@assy_no_huevo", (object)r.AssyNoHuevo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@jour_no_huevo", (object)r.JourNoHuevo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_volumen", (object)r.MedidaVolumen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_peso", (object)r.MedidaPeso ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@unidad_aplica", (object)r.UnidadAplica ?? DBNull.Value);
        }

        private void AddCabinaParams(NpgsqlCommand cmd, Guid id, CabinaRequest1 r)
        {
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@origen", (object)r.Origen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@destino", (object)r.Destino ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@fecha_ingreso", ParseFecha(r.FechaIngreso));  // ✅ FIX
            cmd.Parameters.AddWithValue("@fecha_salida", ParseFecha(r.FechaSalida));   // ✅ FIX
            cmd.Parameters.AddWithValue("@observacion", (object)r.Observacion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@codigo_vhcr", (object)r.CodigoVhcr ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@descripcion", (object)r.Descripcion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@numero_producto", (object)r.NumeroProducto ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@departamento_cuerpo", (object)r.DepartamentoCuerpo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@numero_serie", (object)r.NumeroSerie ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@parts_list_no", (object)r.PartsListNo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@color", (object)r.Color ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@configuracion_especial", (object)r.ConfiguracionEspecial ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@tiempo_sin_conexion", (object)r.TiempoSinConexion ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_volumen", (object)r.MedidaVolumen ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@medida_peso", (object)r.MedidaPeso ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@unidad_aplica", (object)r.UnidadAplica ?? DBNull.Value);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // CLASES DE REQUEST (DTOs)
    // ════════════════════════════════════════════════════════════════════════

    public abstract class ComponenteBaseRequest
    {
        public string? Origen { get; set; }
        public string? Destino { get; set; }

        // ✅ FIX: cambiado de DateOnly? a string? para aceptar "" desde Angular
        //    El parseo real ocurre en ParseFecha() dentro de los métodos AddXxxParams
        public string? FechaIngreso { get; set; }
        public string? FechaSalida { get; set; }

        public string? Observacion { get; set; }
        public string? CodigoVhcr { get; set; }
        public string? Descripcion { get; set; }
        public string? MedidaVolumen { get; set; }
        public string? MedidaPeso { get; set; }
        public string? UnidadAplica { get; set; }
    }

    public class ConjuntoCreateRequest
    {
        public string Codigo { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Observacion { get; set; }

        public CajaCambioRequest? CajaCambio { get; set; }
        public MotorRequest? Motor { get; set; }
        public FrontalRequest1? Frontal { get; set; }
        public DiferencialRequest1? Diferencial { get; set; }
        public CabinaRequest1? Cabina { get; set; }
    }

    public class ConjuntoUpdateRequest
    {
        public string Codigo { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Observacion { get; set; }
    }

    public class CajaCambioRequest : ComponenteBaseRequest
    {
        public string? Model { get; set; }
        public string? SerialNo { get; set; }
        public string? CustomerNo { get; set; }
        public string? InputTorque { get; set; }
        public string? OilCapacity { get; set; }
        public string? RetardadorPartsListNo { get; set; }
        public string? RetardadorSerialNo { get; set; }
    }

    public class MotorRequest : ComponenteBaseRequest
    {
        public string? Model { get; set; }
        public string? SerialNo { get; set; }
    }

    public class FrontalRequest1 : ComponenteBaseRequest
    {
        public string? Type { get; set; }
        public string? AssyNo { get; set; }
        public string? JourNo { get; set; }
    }

    public class DiferencialRequest1 : ComponenteBaseRequest
    {
        public string? TypeFunda { get; set; }
        public string? AssyNoFunda { get; set; }
        public string? JourNoFunda { get; set; }
        public string? TypeHuevo { get; set; }
        public string? AssyNoHuevo { get; set; }
        public string? JourNoHuevo { get; set; }
    }

    public class CabinaRequest1 : ComponenteBaseRequest
    {
        public string? NumeroProducto { get; set; }
        public string? DepartamentoCuerpo { get; set; }
        public string? NumeroSerie { get; set; }
        public string? PartsListNo { get; set; }
        public string? Color { get; set; }
        public string? ConfiguracionEspecial { get; set; }
        public string? TiempoSinConexion { get; set; }
    }

    public class OrdenImagenRequest
    {
        public int Orden { get; set; }
    }
}