using Microsoft.AspNetCore.Mvc;
using Npgsql;
using OfficeOpenXml;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EquivalentesController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        private readonly string _oracleConnectionString = "Data Source=192.168.2.42:1521/VHCR;User Id=NRAMOS;Password=NRAMOS;";

        // ← Nueva cadena para VW_MAESTRO_PARTES (PEDIDOS_USER)
        private readonly string _oraclePedidosConnectionString = "Data Source=192.168.2.42:1521/VHCR;User Id=PEDIDOS_USER;Password=PEDIDOSUSER2026;Pooling=false;Connection Timeout=30;";

        // ─────────────────────────────────────────────────────────────────────────
        // GET: api/equivalentes
        // ─────────────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = new List<Dictionary<string, object>>();

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var cmd = new NpgsqlCommand(@"
                SELECT id, codsistema, codoriginal, chino, descripcion,
                       codigo1, codigo2, codigo3, codigo4, codigo5,
                       codigo6, codigo7, codigo8, codigo9, codigo10,
                       desc_actualizada_oracle, usuario, clase
                FROM equivalentes
                ORDER BY id", connection);

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object>
                {
                    { "id",                    reader["id"] },
                    { "codsistema",            reader["codsistema"] },
                    { "codoriginal",           reader["codoriginal"] },
                    { "chino",                 reader["chino"] },
                    { "descripcion",           reader["descripcion"] },
                    { "codigo1",               reader["codigo1"] },
                    { "codigo2",               reader["codigo2"] },
                    { "codigo3",               reader["codigo3"] },
                    { "codigo4",               reader["codigo4"] },
                    { "codigo5",               reader["codigo5"] },
                    { "codigo6",               reader["codigo6"] },
                    { "codigo7",               reader["codigo7"] },
                    { "codigo8",               reader["codigo8"] },
                    { "codigo9",               reader["codigo9"] },
                    { "codigo10",              reader["codigo10"] },
                    { "descActualizadaOracle", reader["desc_actualizada_oracle"] },
                    { "usuario",               reader["usuario"] },
                    { "clase",                 reader["clase"] }
                };
                result.Add(row);
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET: api/equivalentes/lista-equivalentes
        // ─────────────────────────────────────────────────────────────────────────
        [HttpGet("lista-equivalentes")]
        public async Task<IActionResult> GetListaEquivalentes()
        {
            var filas = new List<(int id, string codsistema, string codoriginal,
                                  string descripcion,
                                  string c1, string c2, string c3, string c4, string c5)>();

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var cmd = new NpgsqlCommand(
                "SELECT id, codsistema, codoriginal, descripcion, " +
                "codigo1, codigo2, codigo3, codigo4, codigo5 " +
                "FROM equivalentes ORDER BY id", connection);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                filas.Add((
                    id: Convert.ToInt32(reader["id"]),
                    codsistema: reader["codsistema"]?.ToString()?.Trim() ?? "",
                    codoriginal: reader["codoriginal"]?.ToString()?.Trim() ?? "",
                    descripcion: reader["descripcion"]?.ToString()?.Trim() ?? "",
                    c1: reader["codigo1"]?.ToString()?.Trim() ?? "",
                    c2: reader["codigo2"]?.ToString()?.Trim() ?? "",
                    c3: reader["codigo3"]?.ToString()?.Trim() ?? "",
                    c4: reader["codigo4"]?.ToString()?.Trim() ?? "",
                    c5: reader["codigo5"]?.ToString()?.Trim() ?? ""
                ));
            }

            var codigosUsadosGlobal = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<object>();

            foreach (var fila in filas)
            {
                if (codigosUsadosGlobal.Contains(fila.codsistema)) continue;
                codigosUsadosGlobal.Add(fila.codsistema);

                var equivalentes = new[] { fila.codoriginal, fila.c1, fila.c2, fila.c3, fila.c4, fila.c5 }
                    .Where(c => !string.IsNullOrEmpty(c))
                    .Where(c => !c.Equals(fila.codsistema, StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                equivalentes.ForEach(c => codigosUsadosGlobal.Add(c));

                result.Add(new
                {
                    id = fila.id,
                    codsistema = fila.codsistema,
                    descripcion = fila.descripcion,
                    equivalentes
                });
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET: api/equivalentes/lista-equivalentes1
        // ─────────────────────────────────────────────────────────────────────────
        [HttpGet("lista-equivalentes1")]
        public async Task<IActionResult> GetListaEquivalentes1()
        {
            var filas = new List<(int id, string codsistema, string codoriginal,
                                  string descripcion,
                                  string c1, string c2, string c3, string c4, string c5)>();

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var cmd = new NpgsqlCommand(
                "SELECT id, codsistema, codoriginal, descripcion, " +
                "codigo1, codigo2, codigo3, codigo4, codigo5 " +
                "FROM equivalentes ORDER BY id", connection);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                filas.Add((
                    id: Convert.ToInt32(reader["id"]),
                    codsistema: reader["codsistema"]?.ToString()?.Trim() ?? "",
                    codoriginal: reader["codoriginal"]?.ToString()?.Trim() ?? "",
                    descripcion: reader["descripcion"]?.ToString()?.Trim() ?? "",
                    c1: reader["codigo1"]?.ToString()?.Trim() ?? "",
                    c2: reader["codigo2"]?.ToString()?.Trim() ?? "",
                    c3: reader["codigo3"]?.ToString()?.Trim() ?? "",
                    c4: reader["codigo4"]?.ToString()?.Trim() ?? "",
                    c5: reader["codigo5"]?.ToString()?.Trim() ?? ""
                ));
            }

            var codigosUsadosGlobal = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<object>();

            foreach (var fila in filas)
            {
                if (codigosUsadosGlobal.Contains(fila.codsistema)) continue;
                codigosUsadosGlobal.Add(fila.codsistema);

                var equivalentes = new[] { fila.codoriginal, fila.c1, fila.c2, fila.c3, fila.c4, fila.c5 }
                    .Where(c => !string.IsNullOrEmpty(c))
                    .Where(c => !c.Equals(fila.codsistema, StringComparison.OrdinalIgnoreCase))
                    .Where(c => !codigosUsadosGlobal.Contains(c))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                equivalentes.ForEach(c => codigosUsadosGlobal.Add(c));

                result.Add(new
                {
                    id = fila.id,
                    codsistema = fila.codsistema,
                    descripcion = fila.descripcion,
                    equivalentes
                });
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET: api/equivalentes/filter
        // ─────────────────────────────────────────────────────────────────────────
        [HttpGet("filter")]
        public async Task<IActionResult> GetFiltered([FromQuery] string q = "")
        {
            var result = new List<Dictionary<string, object>>();

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var where = string.IsNullOrWhiteSpace(q)
                ? ""
                : @"WHERE (
                 LOWER(codsistema)  LIKE @term OR
                 LOWER(codoriginal) LIKE @term OR
                 LOWER(chino)       LIKE @term OR
                 LOWER(descripcion) LIKE @term OR
                 LOWER(codigo1)     LIKE @term OR
                 LOWER(codigo2)     LIKE @term OR
                 LOWER(codigo3)     LIKE @term OR
                 LOWER(codigo4)     LIKE @term OR
                 LOWER(codigo5)     LIKE @term
            )";

            var sql = $"SELECT * FROM equivalentes {where} ORDER BY id";
            using var cmd = new NpgsqlCommand(sql, connection);

            if (!string.IsNullOrWhiteSpace(q))
                cmd.Parameters.AddWithValue("term", $"%{q.ToLower()}%");

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                result.Add(new Dictionary<string, object>
                {
                    { "id",          reader["id"] },
                    { "codsistema",  reader["codsistema"] },
                    { "codoriginal", reader["codoriginal"] },
                    { "chino",       reader["chino"] },
                    { "descripcion", reader["descripcion"] },
                    { "codigo1",     reader["codigo1"] },
                    { "codigo2",     reader["codigo2"] },
                    { "codigo3",     reader["codigo3"] },
                    { "codigo4",     reader["codigo4"] },
                    { "codigo5",     reader["codigo5"] },
                    { "clase",       reader["clase"] }
                });
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────────
        // GET: api/equivalentes/5
        // ─────────────────────────────────────────────────────────────────────────
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var cmd = new NpgsqlCommand("SELECT * FROM equivalentes WHERE id = @id", connection);
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object>
                {
                    { "id",          reader["id"] },
                    { "codsistema",  reader["codsistema"] },
                    { "codoriginal", reader["codoriginal"] },
                    { "chino",       reader["chino"] },
                    { "descripcion", reader["descripcion"] },
                    { "codigo1",     reader["codigo1"] },
                    { "codigo2",     reader["codigo2"] },
                    { "codigo3",     reader["codigo3"] },
                    { "codigo4",     reader["codigo4"] },
                    { "codigo5",     reader["codigo5"] },
                    { "clase",       reader["clase"] }
                };
                return Ok(row);
            }

            return NotFound("Equivalente no encontrado.");
        }

        // ─────────────────────────────────────────────────────────────────────────
        // POST: api/equivalentes
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EquivalenteDto dto)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            if (string.IsNullOrWhiteSpace(dto.Codsistema))
                return BadRequest(new { success = false, message = "El campo Codsistema es obligatorio." });

            using var dupCmd = new NpgsqlCommand(
                "SELECT COUNT(*) FROM equivalentes WHERE codsistema = @sys AND codoriginal = @orig", connection);
            dupCmd.Parameters.AddWithValue("@sys", dto.Codsistema);
            dupCmd.Parameters.AddWithValue("@orig", dto.Codoriginal);

            if (Convert.ToInt32(await dupCmd.ExecuteScalarAsync()) > 0)
                return Conflict(new { success = false, message = "Ya existe un equivalente con esa combinación de códigos" });

            using var insCmd = new NpgsqlCommand(@"
                INSERT INTO equivalentes (codoriginal, codsistema, chino, descripcion,
                                          codigo1, codigo2, codigo3, codigo4, codigo5)
                VALUES (@orig, @sys, @chn, @desc, @c1, @c2, @c3, @c4, @c5)
                RETURNING id;", connection);

            insCmd.Parameters.AddWithValue("@orig", dto.Codoriginal);
            insCmd.Parameters.AddWithValue("@sys", dto.Codsistema);
            insCmd.Parameters.AddWithValue("@chn", dto.Chino);
            insCmd.Parameters.AddWithValue("@desc", dto.Descripcion ?? (object)DBNull.Value);
            insCmd.Parameters.AddWithValue("@c1", dto.Codigo1 ?? (object)DBNull.Value);
            insCmd.Parameters.AddWithValue("@c2", dto.Codigo2 ?? (object)DBNull.Value);
            insCmd.Parameters.AddWithValue("@c3", dto.Codigo3 ?? (object)DBNull.Value);
            insCmd.Parameters.AddWithValue("@c4", dto.Codigo4 ?? (object)DBNull.Value);
            insCmd.Parameters.AddWithValue("@c5", dto.Codigo5 ?? (object)DBNull.Value);

            var newId = await insCmd.ExecuteScalarAsync();
            return CreatedAtAction(nameof(Create), new { success = true, message = "Creado correctamente", id = newId });
        }

        // ─────────────────────────────────────────────────────────────────────────
        // PUT: api/equivalentes/5
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] EquivalenteDto dto)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM equivalentes WHERE id = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", id);
            if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                return NotFound(new { success = false, message = "Equivalente no encontrado" });

            var dupCmd = new NpgsqlCommand(@"
                SELECT COUNT(*) FROM equivalentes
                WHERE codsistema = @codsistema AND codoriginal = @codoriginal AND chino = @chino AND id != @id",
                connection);
            dupCmd.Parameters.AddWithValue("@codsistema", dto.Codsistema);
            dupCmd.Parameters.AddWithValue("@codoriginal", dto.Codoriginal);
            dupCmd.Parameters.AddWithValue("@chino", dto.Chino);
            dupCmd.Parameters.AddWithValue("@id", id);
            if (Convert.ToInt32(await dupCmd.ExecuteScalarAsync()) > 0)
                return Conflict(new { success = false, message = "Ya existe un equivalente con esa combinación de códigos" });

            var updateCmd = new NpgsqlCommand(@"
                UPDATE equivalentes
                SET codsistema  = @codsistema,
                    codoriginal = @codoriginal,
                    chino       = @chino,
                    descripcion = @descripcion,
                    codigo1     = @codigo1,
                    codigo2     = @codigo2,
                    codigo3     = @codigo3,
                    codigo4     = @codigo4,
                    codigo5     = @codigo5
                WHERE id = @id", connection);

            updateCmd.Parameters.AddWithValue("@id", id);
            updateCmd.Parameters.AddWithValue("@codsistema", dto.Codsistema);
            updateCmd.Parameters.AddWithValue("@codoriginal", dto.Codoriginal);
            updateCmd.Parameters.AddWithValue("@chino", dto.Chino);
            updateCmd.Parameters.AddWithValue("@descripcion", dto.Descripcion);
            updateCmd.Parameters.AddWithValue("@codigo1", dto.Codigo1 ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@codigo2", dto.Codigo2 ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@codigo3", dto.Codigo3 ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@codigo4", dto.Codigo4 ?? (object)DBNull.Value);
            updateCmd.Parameters.AddWithValue("@codigo5", dto.Codigo5 ?? (object)DBNull.Value);

            await updateCmd.ExecuteNonQueryAsync();
            return Ok(new { success = true, message = "Actualizado correctamente" });
        }

        // ─────────────────────────────────────────────────────────────────────────
        // DELETE: api/equivalentes/5
        // ─────────────────────────────────────────────────────────────────────────
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new NpgsqlCommand("DELETE FROM equivalentes WHERE id = @id", connection);
            cmd.Parameters.AddWithValue("@id", id);
            int rows = await cmd.ExecuteNonQueryAsync();
            return rows > 0 ? Ok("Eliminado correctamente") : NotFound("Equivalente no encontrado.");
        }

        // ─────────────────────────────────────────────────────────────────────────
        // POST: api/equivalentes/carga-masiva1  (solo PostgreSQL, sin Oracle)
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPost("carga-masiva1")]
        public async Task<IActionResult> CargaMasiva1([FromForm] IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                return BadRequest(new { message = "No se ha seleccionado ningún archivo." });

            var allowed = new[] { ".xlsx", ".xls", ".xlsm", ".xlsb" };
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                return BadRequest(new { message = $"Solo se permiten archivos Excel: {string.Join(", ", allowed)}" });

            var temp = Path.GetTempFileName();
            await using (var fs = new FileStream(temp, FileMode.Create))
                await archivo.CopyToAsync(fs);

            var inserted = 0;
            var skipped = new List<string>();
            var errors = new List<string>();

            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("tu-empresa");
                using var pkg = new ExcelPackage(temp);
                var ws = pkg.Workbook.Worksheets.FirstOrDefault();
                if (ws == null) return BadRequest(new { message = "El archivo no tiene hojas." });

                var rows = ws.Dimension?.Rows ?? 0;
                if (rows <= 1) return BadRequest(new { message = "No hay datos para procesar." });

                const int colCodOrig = 1, colCodSist = 2, colChino = 3, colDesc = 4;
                const int col1 = 5, col2 = 6, col3 = 7, col4 = 8, col5 = 9;

                await using var con = new NpgsqlConnection(_connectionString);
                await con.OpenAsync();

                for (int r = 2; r <= rows; r++)
                {
                    try
                    {
                        var codorig = ws.Cells[r, colCodOrig].Text?.Trim() ?? "";
                        var codsist = ws.Cells[r, colCodSist].Text?.Trim() ?? "";
                        var chino = ws.Cells[r, colChino].Text?.Trim() ?? "";
                        var desc = ws.Cells[r, colDesc].Text?.Trim() ?? "";
                        var c1 = ws.Cells[r, col1].Text?.Trim() ?? "";
                        var c2 = ws.Cells[r, col2].Text?.Trim() ?? "";
                        var c3 = ws.Cells[r, col3].Text?.Trim() ?? "";
                        var c4 = ws.Cells[r, col4].Text?.Trim() ?? "";
                        var c5 = ws.Cells[r, col5].Text?.Trim() ?? "";

                        if (string.IsNullOrWhiteSpace(codsist))
                        {
                            skipped.Add($"Fila {r}: campos obligatorios vacíos");
                            continue;
                        }

                        using var cmdDup = new NpgsqlCommand(
                            "SELECT COUNT(*) FROM equivalentes WHERE codsistema = @sys", con);
                        cmdDup.Parameters.AddWithValue("@sys", codsist);
                        if (Convert.ToInt32(await cmdDup.ExecuteScalarAsync()) > 0)
                        {
                            skipped.Add($"Fila {r}: ya existe codsistema='{codsist}'");
                            continue;
                        }

                        using var cmdIns = new NpgsqlCommand(@"
                            INSERT INTO equivalentes (codoriginal, codsistema, chino, descripcion,
                                                      codigo1, codigo2, codigo3, codigo4, codigo5)
                            VALUES (@codorig, @codsist, @chino, @desc, @c1, @c2, @c3, @c4, @c5)", con);

                        cmdIns.Parameters.AddWithValue("@codorig", codorig);
                        cmdIns.Parameters.AddWithValue("@codsist", codsist);
                        cmdIns.Parameters.AddWithValue("@chino", chino);
                        cmdIns.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(desc) ? DBNull.Value : desc);
                        cmdIns.Parameters.AddWithValue("@c1", string.IsNullOrWhiteSpace(c1) ? DBNull.Value : c1);
                        cmdIns.Parameters.AddWithValue("@c2", string.IsNullOrWhiteSpace(c2) ? DBNull.Value : c2);
                        cmdIns.Parameters.AddWithValue("@c3", string.IsNullOrWhiteSpace(c3) ? DBNull.Value : c3);
                        cmdIns.Parameters.AddWithValue("@c4", string.IsNullOrWhiteSpace(c4) ? DBNull.Value : c4);
                        cmdIns.Parameters.AddWithValue("@c5", string.IsNullOrWhiteSpace(c5) ? DBNull.Value : c5);
                        await cmdIns.ExecuteNonQueryAsync();
                        inserted++;
                    }
                    catch (Exception ex) { errors.Add($"Fila {r}: {ex.Message}"); }
                }

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado. {inserted} insertados, {skipped.Count} omitidos, {errors.Count} errores.",
                    summary = new { inserted, skipped = skipped.Count, errors = errors.Count },
                    skippedRecords = skipped,
                    errorDetails = errors
                });
            }
            catch (Exception ex) { return StatusCode(500, new { message = $"Error procesando Excel: {ex.Message}" }); }
            finally { System.IO.File.Delete(temp); }
        }

        // ─────────────────────────────────────────────────────────────────────────
        // POST: api/equivalentes/carga-masiva2  (versión intermedia)
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPost("carga-masiva2")]
        public async Task<IActionResult> CargaMasiva2([FromForm] IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                return BadRequest(new { message = "No se ha seleccionado ningún archivo." });

            var allowed = new[] { ".xlsx", ".xls", ".xlsm", ".xlsb" };
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                return BadRequest(new { message = $"Solo se permiten archivos Excel: {string.Join(", ", allowed)}" });

            var temp = Path.GetTempFileName();
            await using (var fs = new FileStream(temp, FileMode.Create))
                await archivo.CopyToAsync(fs);

            var affected = 0;
            var skipped = new List<string>();
            var errors = new List<string>();

            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("tu-empresa");
                using var pkg = new ExcelPackage(temp);
                var ws = pkg.Workbook.Worksheets.FirstOrDefault();
                if (ws == null) return BadRequest(new { message = "El archivo no tiene hojas." });

                var rows = ws.Dimension?.Rows ?? 0;
                if (rows <= 1) return BadRequest(new { message = "No hay datos para procesar." });

                const int colCodOrig = 1, colCodSist = 2, colChino = 3, colDesc = 4;
                const int col1 = 5, col2 = 6, col3 = 7, col4 = 8, col5 = 9;

                var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int r = 2; r <= rows; r++)
                {
                    var c = ws.Cells[r, colCodSist].Text?.Trim();
                    if (!string.IsNullOrWhiteSpace(c)) codigos.Add(c);
                }

                var descOracle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (codigos.Any())
                {
                    await using var oraConn = new OracleConnection(_oracleConnectionString);
                    await oraConn.OpenAsync();
                    const string oraSql = "SELECT articulo, TRIM(nombre) FROM alm_articulos WHERE articulo = ANY(:arts)";
                    await using var oraCmd = new OracleCommand(oraSql, oraConn);
                    oraCmd.Parameters.Add(new OracleParameter("arts", codigos.ToArray()));
                    await using var rd = await oraCmd.ExecuteReaderAsync();
                    while (await rd.ReadAsync())
                        descOracle[rd.GetString(0)] = rd.GetString(1);
                }

                await using var pgConn = new NpgsqlConnection(_connectionString);
                await pgConn.OpenAsync();

                for (int r = 2; r <= rows; r++)
                {
                    try
                    {
                        var codorig = ws.Cells[r, colCodOrig].Text?.Trim() ?? "";
                        var codsist = ws.Cells[r, colCodSist].Text?.Trim() ?? "";
                        var chino = ws.Cells[r, colChino].Text?.Trim() ?? "";
                        var desc = ws.Cells[r, colDesc].Text?.Trim() ?? "";
                        var c1 = ws.Cells[r, col1].Text?.Trim() ?? "";
                        var c2 = ws.Cells[r, col2].Text?.Trim() ?? "";
                        var c3 = ws.Cells[r, col3].Text?.Trim() ?? "";
                        var c4 = ws.Cells[r, col4].Text?.Trim() ?? "";
                        var c5 = ws.Cells[r, col5].Text?.Trim() ?? "";

                        if (string.IsNullOrWhiteSpace(codsist))
                        {
                            skipped.Add($"Fila {r}: código sistema vacío");
                            continue;
                        }

                        var descFinal = descOracle.TryGetValue(codsist, out var oraDesc) ? oraDesc : desc;

                        const string selBySist = @"
SELECT id, codoriginal, chino, descripcion,
       codigo1, codigo2, codigo3, codigo4, codigo5
FROM   equivalentes WHERE TRIM(codsistema) = TRIM(@codsist) LIMIT 1";
                        await using var cmdSelSist = new NpgsqlCommand(selBySist, pgConn);
                        cmdSelSist.Parameters.AddWithValue("@codsist", codsist);
                        await using var readerSist = await cmdSelSist.ExecuteReaderAsync();

                        bool existeSist = await readerSist.ReadAsync();
                        int? idExistente = null;
                        string?[] actuales = { null, null, null, null, null };

                        if (existeSist)
                        {
                            idExistente = readerSist.GetInt32(0);
                            for (int i = 0; i < 5; i++)
                                actuales[i] = readerSist.IsDBNull(4 + i) ? null : readerSist.GetString(4 + i);
                        }
                        await readerSist.CloseAsync();

                        if (!existeSist)
                        {
                            var codigosNuevos = new[] { c1, c2, c3, c4, c5 }
                                .Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).ToList();

                            if (codigosNuevos.Any())
                            {
                                const string selByCode = @"
SELECT id, codigo1, codigo2, codigo3, codigo4, codigo5 FROM equivalentes
WHERE TRIM(codigo1) = ANY(@codes) OR TRIM(codigo2) = ANY(@codes) OR TRIM(codigo3) = ANY(@codes)
   OR TRIM(codigo4) = ANY(@codes) OR TRIM(codigo5) = ANY(@codes) LIMIT 1";
                                await using var cmdSelCode = new NpgsqlCommand(selByCode, pgConn);
                                cmdSelCode.Parameters.AddWithValue("@codes", codigosNuevos);
                                await using var readerCode = await cmdSelCode.ExecuteReaderAsync();
                                if (await readerCode.ReadAsync())
                                {
                                    idExistente = readerCode.GetInt32(0);
                                    for (int i = 0; i < 5; i++)
                                        actuales[i] = readerCode.IsDBNull(1 + i) ? null : readerCode.GetString(1 + i);
                                    existeSist = true;
                                }
                                await readerCode.CloseAsync();
                            }
                        }

                        if (existeSist && idExistente.HasValue)
                        {
                            var nuevos = new[] { c1, c2, c3, c4, c5 }
                                .Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim())
                                .Except(actuales.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()))
                                .ToList();

                            if (!nuevos.Any()) { skipped.Add($"Fila {r}: todos los códigos ya están registrados"); continue; }

                            for (int i = 0; i < 5 && nuevos.Any(); i++)
                                if (string.IsNullOrWhiteSpace(actuales[i])) { actuales[i] = nuevos.First(); nuevos.RemoveAt(0); }

                            const string upd = @"
UPDATE equivalentes SET descripcion = @desc,
    codigo1 = @c1, codigo2 = @c2, codigo3 = @c3, codigo4 = @c4, codigo5 = @c5
WHERE id = @id";
                            await using var cmdUpd = new NpgsqlCommand(upd, pgConn);
                            cmdUpd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(descFinal) ? DBNull.Value : descFinal);
                            for (int i = 0; i < 5; i++)
                                cmdUpd.Parameters.AddWithValue($"@c{i + 1}", string.IsNullOrWhiteSpace(actuales[i]) ? DBNull.Value : actuales[i]);
                            cmdUpd.Parameters.AddWithValue("@id", idExistente.Value);
                            await cmdUpd.ExecuteNonQueryAsync();
                            affected++;
                        }
                        else
                        {
                            const string ins = @"
INSERT INTO equivalentes (codoriginal, codsistema, chino, descripcion, codigo1, codigo2, codigo3, codigo4, codigo5)
VALUES (@codorig, @codsist, @chino, @desc, @c1, @c2, @c3, @c4, @c5)";
                            await using var cmdIns = new NpgsqlCommand(ins, pgConn);
                            cmdIns.Parameters.AddWithValue("@codorig", codorig);
                            cmdIns.Parameters.AddWithValue("@codsist", codsist);
                            cmdIns.Parameters.AddWithValue("@chino", chino);
                            cmdIns.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(descFinal) ? DBNull.Value : descFinal);
                            cmdIns.Parameters.AddWithValue("@c1", string.IsNullOrWhiteSpace(c1) ? DBNull.Value : c1);
                            cmdIns.Parameters.AddWithValue("@c2", string.IsNullOrWhiteSpace(c2) ? DBNull.Value : c2);
                            cmdIns.Parameters.AddWithValue("@c3", string.IsNullOrWhiteSpace(c3) ? DBNull.Value : c3);
                            cmdIns.Parameters.AddWithValue("@c4", string.IsNullOrWhiteSpace(c4) ? DBNull.Value : c4);
                            cmdIns.Parameters.AddWithValue("@c5", string.IsNullOrWhiteSpace(c5) ? DBNull.Value : c5);
                            await cmdIns.ExecuteNonQueryAsync();
                            affected++;
                        }
                    }
                    catch (Exception ex) { errors.Add($"Fila {r}: {ex.Message}"); }
                }

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado. {affected} filas afectadas, {skipped.Count} omitidas, {errors.Count} errores.",
                    summary = new { total = affected, skipped = skipped.Count, errors = errors.Count },
                    skippedRecords = skipped,
                    errorDetails = errors
                });
            }
            catch (Exception ex) { return StatusCode(500, new { message = $"Error procesando Excel: {ex.Message}" }); }
            finally { System.IO.File.Delete(temp); }
        }

        // ─────────────────────────────────────────────────────────────────────────
        // POST: api/equivalentes/carga-masiva
        // Obtiene descripción de alm_articulos (NRAMOS) y CLASE_ID de
        // VW_MAESTRO_PARTES (PEDIDOS_USER). Ambas se guardan en PostgreSQL.
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPost("carga-masiva")]
        public async Task<IActionResult> CargaMasiva([FromForm] IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                return BadRequest(new { message = "No se ha seleccionado ningún archivo." });

            var allowed = new[] { ".xlsx", ".xls", ".xlsm", ".xlsb" };
            var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                return BadRequest(new { message = $"Solo se permiten archivos Excel: {string.Join(", ", allowed)}" });

            var temp = Path.GetTempFileName();
            await using (var fs = new FileStream(temp, FileMode.Create))
                await archivo.CopyToAsync(fs);

            var affected = 0;
            var skipped = new List<string>();
            var errors = new List<string>();
            var sinDescOracle = new List<string>();

            try
            {
                ExcelPackage.License.SetNonCommercialOrganization("tu-empresa");
                using var pkg = new ExcelPackage(temp);
                var ws = pkg.Workbook.Worksheets.FirstOrDefault();
                if (ws == null) return BadRequest(new { message = "El archivo no tiene hojas." });

                var rows = ws.Dimension?.Rows ?? 0;
                if (rows <= 1) return BadRequest(new { message = "No hay datos para procesar." });

                const int colCodOrig = 1, colCodSist = 2, colChino = 3, colDesc = 4;
                const int col1 = 5, col2 = 6, col3 = 7, col4 = 8, col5 = 9;

                // 1. Recolectar todos los codsistema del Excel
                var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int r = 2; r <= rows; r++)
                {
                    var c = ws.Cells[r, colCodSist].Text?.Trim();
                    if (!string.IsNullOrWhiteSpace(c)) codigos.Add(c);
                }

                var descOracle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var claseOracle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                if (codigos.Any())
                {
                    const int chunkSize = 1000;
                    var codigosList = codigos.ToList();

                    // ── 2. Descripciones desde alm_articulos (NRAMOS) ─────────────
                    await using var oraConnDesc = new OracleConnection(_oracleConnectionString);
                    await oraConnDesc.OpenAsync();

                    for (int i = 0; i < codigosList.Count; i += chunkSize)
                    {
                        var chunk = codigosList.Skip(i).Take(chunkSize).ToList();
                        var placeholders = string.Join(",", chunk.Select((_, idx) => $":p{idx}"));
                        var sql = $"SELECT articulo, TRIM(nombre) FROM alm_articulos WHERE articulo IN ({placeholders})";
                        await using var cmd = new OracleCommand(sql, oraConnDesc);
                        for (int j = 0; j < chunk.Count; j++)
                            cmd.Parameters.Add($":p{j}", OracleDbType.Varchar2).Value = chunk[j];
                        await using var rd = await cmd.ExecuteReaderAsync();
                        while (await rd.ReadAsync())
                            descOracle[rd.GetString(0)] = rd.GetString(1);
                    }
                    Console.WriteLine($"🔍 Oracle (desc) devolvió {descOracle.Count} descripciones.");

                    // ── 3. CLASE_ID desde VW_MAESTRO_PARTES (PEDIDOS_USER) ─────────
                    await using var oraConnClase = new OracleConnection(_oraclePedidosConnectionString);
                    await oraConnClase.OpenAsync();

                    for (int i = 0; i < codigosList.Count; i += chunkSize)
                    {
                        var chunk = codigosList.Skip(i).Take(chunkSize).ToList();
                        var placeholders = string.Join(",", chunk.Select((_, idx) => $":p{idx}"));
                        var sql = $"SELECT ARTICULO, CLASE_ID FROM VW_MAESTRO_PARTES WHERE ARTICULO IN ({placeholders})";
                        await using var cmd = new OracleCommand(sql, oraConnClase);
                        for (int j = 0; j < chunk.Count; j++)
                            cmd.Parameters.Add($":p{j}", OracleDbType.Varchar2).Value = chunk[j];
                        await using var rd = await cmd.ExecuteReaderAsync();
                        while (await rd.ReadAsync())
                            if (!rd.IsDBNull(1))
                                claseOracle[rd.GetString(0)] = rd.GetString(1);
                    }
                    Console.WriteLine($"🔍 Oracle (clase) devolvió {claseOracle.Count} clases.");
                }

                await using var pgConn = new NpgsqlConnection(_connectionString);
                await pgConn.OpenAsync();

                for (int r = 2; r <= rows; r++)
                {
                    try
                    {
                        var codorig = ws.Cells[r, colCodOrig].Text?.Trim() ?? "";
                        var codsist = ws.Cells[r, colCodSist].Text?.Trim() ?? "";
                        var chino = ws.Cells[r, colChino].Text?.Trim() ?? "";
                        var desc = ws.Cells[r, colDesc].Text?.Trim() ?? "";
                        var c1 = ws.Cells[r, col1].Text?.Trim() ?? "";
                        var c2 = ws.Cells[r, col2].Text?.Trim() ?? "";
                        var c3 = ws.Cells[r, col3].Text?.Trim() ?? "";
                        var c4 = ws.Cells[r, col4].Text?.Trim() ?? "";
                        var c5 = ws.Cells[r, col5].Text?.Trim() ?? "";

                        if (string.IsNullOrWhiteSpace(codsist))
                        {
                            skipped.Add($"Fila {r}: código sistema vacío");
                            continue;
                        }

                        descOracle.TryGetValue(codsist, out var oraDesc);
                        var descFinal = !string.IsNullOrWhiteSpace(oraDesc) ? oraDesc : desc;
                        bool descActualizadaOracle = !string.IsNullOrWhiteSpace(oraDesc);

                        claseOracle.TryGetValue(codsist, out var claseId);  // null → no encontrado

                        Console.WriteLine($"🧪 Fila {r}: codsistema='{codsist}', oraDesc='{oraDesc ?? "NULL"}', claseId='{claseId ?? "NULL"}'");

                        if (!descActualizadaOracle)
                            sinDescOracle.Add($"Fila {r}: codsistema={codsist}");

                        // ── Buscar por codsistema ──────────────────────────────────
                        const string selBySist = @"
SELECT id, codoriginal, chino, descripcion,
       codigo1, codigo2, codigo3, codigo4, codigo5,
       desc_actualizada_oracle
FROM   equivalentes WHERE TRIM(codsistema) = TRIM(@codsist) LIMIT 1";
                        await using var cmdSelSist = new NpgsqlCommand(selBySist, pgConn);
                        cmdSelSist.Parameters.AddWithValue("@codsist", codsist);
                        await using var readerSist = await cmdSelSist.ExecuteReaderAsync();

                        bool existeSist = await readerSist.ReadAsync();
                        int? idExistente = null;
                        string?[] actuales = { null, null, null, null, null };
                        bool flagActual = false;

                        if (existeSist)
                        {
                            idExistente = readerSist.GetInt32(0);
                            for (int i = 0; i < 5; i++)
                                actuales[i] = readerSist.IsDBNull(4 + i) ? null : readerSist.GetString(4 + i);
                            flagActual = readerSist.GetBoolean(9);
                        }
                        await readerSist.CloseAsync();

                        // ── Si no existe por codsistema, buscar por código ─────────
                        if (!existeSist)
                        {
                            var codigosNuevos = new[] { c1, c2, c3, c4, c5 }
                                .Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).ToList();

                            if (codigosNuevos.Any())
                            {
                                const string selByCode = @"
SELECT id, codigo1, codigo2, codigo3, codigo4, codigo5 FROM equivalentes
WHERE TRIM(codigo1) = ANY(@codes) OR TRIM(codigo2) = ANY(@codes) OR TRIM(codigo3) = ANY(@codes)
   OR TRIM(codigo4) = ANY(@codes) OR TRIM(codigo5) = ANY(@codes) LIMIT 1";
                                await using var cmdSelCode = new NpgsqlCommand(selByCode, pgConn);
                                cmdSelCode.Parameters.AddWithValue("@codes", codigosNuevos);
                                await using var readerCode = await cmdSelCode.ExecuteReaderAsync();
                                if (await readerCode.ReadAsync())
                                {
                                    idExistente = readerCode.GetInt32(0);
                                    for (int i = 0; i < 5; i++)
                                        actuales[i] = readerCode.IsDBNull(1 + i) ? null : readerCode.GetString(1 + i);
                                    existeSist = true;
                                }
                                await readerCode.CloseAsync();
                            }
                        }

                        // ── Actualizar registro existente ──────────────────────────
                        if (existeSist && idExistente.HasValue)
                        {
                            var nuevos = new[] { c1, c2, c3, c4, c5 }
                                .Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim())
                                .Except(actuales.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()))
                                .ToList();

                            if (!nuevos.Any()) { skipped.Add($"Fila {r}: todos los códigos ya están registrados"); continue; }

                            for (int i = 0; i < 5 && nuevos.Any(); i++)
                                if (string.IsNullOrWhiteSpace(actuales[i])) { actuales[i] = nuevos.First(); nuevos.RemoveAt(0); }

                            bool nuevoFlag = descActualizadaOracle || flagActual;

                            // COALESCE(@clase, clase): si Oracle no devolvió clase, conserva la actual
                            const string upd = @"
UPDATE equivalentes
SET descripcion             = @desc,
    codigo1 = @c1, codigo2 = @c2, codigo3 = @c3, codigo4 = @c4, codigo5 = @c5,
    desc_actualizada_oracle = @flag,
    clase                   = COALESCE(@clase, clase)
WHERE id = @id";
                            await using var cmdUpd = new NpgsqlCommand(upd, pgConn);
                            cmdUpd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(descFinal) ? DBNull.Value : descFinal);
                            cmdUpd.Parameters.AddWithValue("@c1", string.IsNullOrWhiteSpace(actuales[0]) ? DBNull.Value : actuales[0]);
                            cmdUpd.Parameters.AddWithValue("@c2", string.IsNullOrWhiteSpace(actuales[1]) ? DBNull.Value : actuales[1]);
                            cmdUpd.Parameters.AddWithValue("@c3", string.IsNullOrWhiteSpace(actuales[2]) ? DBNull.Value : actuales[2]);
                            cmdUpd.Parameters.AddWithValue("@c4", string.IsNullOrWhiteSpace(actuales[3]) ? DBNull.Value : actuales[3]);
                            cmdUpd.Parameters.AddWithValue("@c5", string.IsNullOrWhiteSpace(actuales[4]) ? DBNull.Value : actuales[4]);
                            cmdUpd.Parameters.AddWithValue("@flag", nuevoFlag);
                            cmdUpd.Parameters.AddWithValue("@clase", string.IsNullOrWhiteSpace(claseId) ? DBNull.Value : claseId);
                            cmdUpd.Parameters.AddWithValue("@id", idExistente.Value);
                            await cmdUpd.ExecuteNonQueryAsync();
                            affected++;
                        }
                        else
                        {
                            // ── Insertar nuevo ─────────────────────────────────────
                            const string ins = @"
INSERT INTO equivalentes
    (codoriginal, codsistema, chino, descripcion,
     codigo1, codigo2, codigo3, codigo4, codigo5,
     desc_actualizada_oracle, clase)
VALUES
    (@codorig, @codsist, @chino, @desc,
     @c1, @c2, @c3, @c4, @c5,
     @flag, @clase)";
                            await using var cmdIns = new NpgsqlCommand(ins, pgConn);
                            cmdIns.Parameters.AddWithValue("@codorig", codorig);
                            cmdIns.Parameters.AddWithValue("@codsist", codsist);
                            cmdIns.Parameters.AddWithValue("@chino", chino);
                            cmdIns.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(descFinal) ? DBNull.Value : descFinal);
                            cmdIns.Parameters.AddWithValue("@c1", string.IsNullOrWhiteSpace(c1) ? DBNull.Value : c1);
                            cmdIns.Parameters.AddWithValue("@c2", string.IsNullOrWhiteSpace(c2) ? DBNull.Value : c2);
                            cmdIns.Parameters.AddWithValue("@c3", string.IsNullOrWhiteSpace(c3) ? DBNull.Value : c3);
                            cmdIns.Parameters.AddWithValue("@c4", string.IsNullOrWhiteSpace(c4) ? DBNull.Value : c4);
                            cmdIns.Parameters.AddWithValue("@c5", string.IsNullOrWhiteSpace(c5) ? DBNull.Value : c5);
                            cmdIns.Parameters.AddWithValue("@flag", descActualizadaOracle);
                            cmdIns.Parameters.AddWithValue("@clase", string.IsNullOrWhiteSpace(claseId) ? DBNull.Value : claseId);
                            await cmdIns.ExecuteNonQueryAsync();
                            affected++;
                        }
                    }
                    catch (Exception ex) { errors.Add($"Fila {r}: {ex.Message}"); }
                }

                return Ok(new
                {
                    success = true,
                    message = $"Proceso completado. {affected} filas afectadas, {skipped.Count} omitidas, {errors.Count} errores.",
                    summary = new { total = affected, skipped = skipped.Count, errors = errors.Count },
                    skippedRecords = skipped,
                    errorDetails = errors,
                    sinDescOracle
                });
            }
            catch (Exception ex) { return StatusCode(500, new { message = $"Error procesando Excel: {ex.Message}" }); }
            finally { System.IO.File.Delete(temp); }
        }

        // ─────────────────────────────────────────────────────────────────────────
        // POST: api/equivalentes/sincronizar-clases
        // FASE 1 – Rellena `clase` desde VW_MAESTRO_PARTES (Oracle PEDIDOS_USER).
        // FASE 2 – Para los que Oracle no devolvió clase, busca si alguno de sus
        //          códigos equivalentes (codoriginal, codigo1-10) ya tiene clase
        //          en PostgreSQL y la copia.
        // Por defecto solo procesa registros con clase = NULL.
        // Con ?forzar=true re-sincroniza todos los registros.
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPost("sincronizar-clases")]
        public async Task<IActionResult> SincronizarClases([FromQuery] bool forzar = false)
        {
            var updatedOracle = 0;
            var updatedPropagado = 0;
            var sinClase = new List<string>();
            var errors = new List<string>();

            try
            {
                await using var pgConn = new NpgsqlConnection(_connectionString);
                await pgConn.OpenAsync();

                // ── Cargar todos los registros relevantes desde PostgreSQL ─────────
                // Necesitamos: id, codsistema, codoriginal, codigo1-10, clase actual
                var filtro = forzar
                    ? "WHERE codsistema IS NOT NULL AND TRIM(codsistema) <> ''"
                    : "WHERE (clase IS NULL OR TRIM(clase) = '') AND codsistema IS NOT NULL AND TRIM(codsistema) <> ''";

                const string selSql = @"
SELECT id,
       TRIM(codsistema)  AS codsistema,
       TRIM(codoriginal) AS codoriginal,
       TRIM(codigo1)  AS c1,  TRIM(codigo2)  AS c2,  TRIM(codigo3)  AS c3,
       TRIM(codigo4)  AS c4,  TRIM(codigo5)  AS c5,  TRIM(codigo6)  AS c6,
       TRIM(codigo7)  AS c7,  TRIM(codigo8)  AS c8,  TRIM(codigo9)  AS c9,
       TRIM(codigo10) AS c10
FROM equivalentes";

                await using var cmdSel = new NpgsqlCommand($"{selSql} {filtro}", pgConn);
                await using var rdrSel = await cmdSel.ExecuteReaderAsync();

                // id → (codsistema, todos los códigos equivalentes)
                var registros = new List<(int id, string codsistema, List<string> todosLosCodigos)>();

                while (await rdrSel.ReadAsync())
                {
                    var id = rdrSel.GetInt32(0);
                    var codsist = rdrSel.GetString(1);
                    var codigos = new List<string>();

                    for (int col = 2; col <= 12; col++)   // codoriginal + c1..c10
                        if (!rdrSel.IsDBNull(col))
                        {
                            var v = rdrSel.GetString(col);
                            if (!string.IsNullOrWhiteSpace(v)) codigos.Add(v);
                        }

                    registros.Add((id, codsist, codigos));
                }
                await rdrSel.CloseAsync();

                if (!registros.Any())
                    return Ok(new { success = true, message = "No hay registros pendientes de sincronización.", updated = 0 });

                // ── FASE 1: Consultar VW_MAESTRO_PARTES por chunks de 1000 ─────────
                var claseOracle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var codigosList = registros.Select(r => r.codsistema).Distinct().ToList();

                await using var oraConn = new OracleConnection(_oraclePedidosConnectionString);
                await oraConn.OpenAsync();

                const int chunkSize = 1000;
                for (int i = 0; i < codigosList.Count; i += chunkSize)
                {
                    var chunk = codigosList.Skip(i).Take(chunkSize).ToList();
                    var placeholders = string.Join(",", chunk.Select((_, idx) => $":p{idx}"));
                    var sql = $"SELECT ARTICULO, CLASE_ID FROM VW_MAESTRO_PARTES WHERE ARTICULO IN ({placeholders})";

                    await using var cmd = new OracleCommand(sql, oraConn);
                    for (int j = 0; j < chunk.Count; j++)
                        cmd.Parameters.Add($":p{j}", OracleDbType.Varchar2).Value = chunk[j];

                    await using var rd = await cmd.ExecuteReaderAsync();
                    while (await rd.ReadAsync())
                        if (!rd.IsDBNull(1))
                            claseOracle[rd.GetString(0)] = rd.GetString(1);
                }
                Console.WriteLine($"🔍 Oracle (fase 1) devolvió {claseOracle.Count} clases para {codigosList.Count} códigos.");

                // ── Mapa código→clase ya guardada en PostgreSQL (para fase 2) ───────
                // Cargamos TODO: codsistema→clase donde clase no sea null
                var clasePg = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                const string selClasesPg = @"
SELECT TRIM(codsistema), TRIM(clase)
FROM   equivalentes
WHERE  clase IS NOT NULL AND TRIM(clase) <> ''
  AND  codsistema IS NOT NULL AND TRIM(codsistema) <> ''";

                await using var cmdClasesPg = new NpgsqlCommand(selClasesPg, pgConn);
                await using var rdrClasesPg = await cmdClasesPg.ExecuteReaderAsync();
                while (await rdrClasesPg.ReadAsync())
                    clasePg[rdrClasesPg.GetString(0)] = rdrClasesPg.GetString(1);
                await rdrClasesPg.CloseAsync();

                Console.WriteLine($"🗄️  PostgreSQL tiene {clasePg.Count} registros con clase ya asignada.");

                // ── Aplicar fase 1 y fase 2 ───────────────────────────────────────
                const string updSql = "UPDATE equivalentes SET clase = @clase WHERE id = @id";

                foreach (var (id, codsistema, todosLosCodigos) in registros)
                {
                    try
                    {
                        string? claseId = null;

                        // FASE 1: ¿Oracle conoce este codsistema?
                        if (claseOracle.TryGetValue(codsistema, out var claseOra) && !string.IsNullOrWhiteSpace(claseOra))
                        {
                            claseId = claseOra;
                        }
                        else
                        {
                            // FASE 2: ¿alguno de sus equivalentes ya tiene clase en PG?
                            foreach (var cod in todosLosCodigos)
                            {
                                // Buscar primero si ese código es codsistema de otro registro con clase
                                if (clasePg.TryGetValue(cod, out var claseProp) && !string.IsNullOrWhiteSpace(claseProp))
                                {
                                    claseId = claseProp;
                                    Console.WriteLine($"📋 Propagando clase '{claseId}' desde equivalente '{cod}' → codsistema='{codsistema}'");
                                    break;
                                }
                                // También buscar si ese código está en Oracle directamente
                                if (claseOracle.TryGetValue(cod, out var claseEquiv) && !string.IsNullOrWhiteSpace(claseEquiv))
                                {
                                    claseId = claseEquiv;
                                    Console.WriteLine($"🔗 Clase '{claseId}' obtenida de equivalente Oracle '{cod}' → codsistema='{codsistema}'");
                                    break;
                                }
                            }
                        }

                        if (string.IsNullOrWhiteSpace(claseId))
                        {
                            sinClase.Add(codsistema);
                            continue;
                        }

                        await using var cmdUpd = new NpgsqlCommand(updSql, pgConn);
                        cmdUpd.Parameters.AddWithValue("@clase", claseId);
                        cmdUpd.Parameters.AddWithValue("@id", id);
                        await cmdUpd.ExecuteNonQueryAsync();

                        // Actualizar el mapa local para que otros registros puedan
                        // propagarse desde este en la misma pasada
                        clasePg[codsistema] = claseId;

                        if (claseOracle.ContainsKey(codsistema))
                            updatedOracle++;
                        else
                            updatedPropagado++;
                    }
                    catch (Exception ex) { errors.Add($"id={id} ({codsistema}): {ex.Message}"); }
                }

                var totalUpdated = updatedOracle + updatedPropagado;
                return Ok(new
                {
                    success = true,
                    message = $"Sincronización completada. {totalUpdated} actualizados " +
                               $"({updatedOracle} desde Oracle, {updatedPropagado} propagados de equivalentes), " +
                               $"{sinClase.Count} sin clase, {errors.Count} errores.",
                    summary = new
                    {
                        totalUpdated,
                        updatedDesdeOracle = updatedOracle,
                        updatedPorPropagacion = updatedPropagado,
                        sinClase = sinClase.Count,
                        errors = errors.Count
                    },
                    sinClaseEnOracle = sinClase,
                    errorDetails = errors
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error en sincronización: {ex.Message}" });
            }
        }

        private static int GetCol(IReadOnlyDictionary<string, int> headers, params string[] keys)
        {
            foreach (var k in keys)
                if (headers.TryGetValue(k, out var c)) return c;
            return -1;
        }
    }

    public class EquivalenteDto
    {
        public string Codsistema { get; set; }
        public string Codoriginal { get; set; }
        public string Chino { get; set; }
        public string Descripcion { get; set; }
        public string Codigo1 { get; set; }
        public string Codigo2 { get; set; }
        public string Codigo3 { get; set; }
        public string Codigo4 { get; set; }
        public string Codigo5 { get; set; }
    }

    public class EquivalenteInsertDto
    {
        public string Codsistema { get; set; }
        public string Codoriginal { get; set; }
        public string Chino { get; set; }
        public string Descripcion { get; set; }
        public string NuevoCodigo { get; set; }
    }
}