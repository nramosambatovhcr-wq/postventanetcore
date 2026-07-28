using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models.Subca;
using System.ComponentModel.DataAnnotations;
using System; // Added for Exception
using System.Text.Json;
using System.ComponentModel;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Linq; // Added for FirstOrDefault
using Oracle.ManagedDataAccess.Client; // Necesario para validar contra VW_MAESTRO_PARTES

[Route("api/[controller]")]
[ApiController]
public class InvoiceblController : ControllerBase
{
    // String de conexión a la base de datos PostgreSQL
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

    // Connection string de Oracle (maestro de partes) — inyectada vía IConfiguration
    private readonly string _oracleConnectionString;

    public InvoiceblController(IConfiguration configuration)
    {
        _oracleConnectionString = configuration.GetConnectionString("OraclePedidos")
            ?? throw new InvalidOperationException(
                "Falta 'OraclePedidos' en ConnectionStrings del appsettings.json");
    }

    // Modelo para el detalle de la factura (detalleinvoicebl)
    public class DetalleInvoicebl
    {
        public int? Id { get; set; } // Nullable para inserciones
        public int InvoiceblId { get; set; }
        public int? Producto_Id { get; set; }
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Chino { get; set; }
        public int Cantidad { get; set; }
        public decimal Precio_Unitario { get; set; }
        public decimal Total { get; set; }
    }

    // GET: Obtener todos los registros de la tabla 'detalleinvoicebl'
    [HttpGet]
    public async Task<IActionResult> GetData()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT b.* FROM invoicebl a, detalleinvoicebl b where b.invoiceblid = a.id ORDER BY b.id", connection); // Cambiado a b.id para ordenar por el ID del detalle
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "invoiceblid", reader["invoiceblid"] },
                                { "producto_id", reader["producto_id"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "chino", reader["chino"] },
                                { "cantidad", reader["cantidad"] },
                                { "precio_unitario", reader["precio_unitario"] },
                                { "total", reader["total"] }
                            };
                        result.Add(row);
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }

    [HttpGet("ver/{id}")]
    public async Task<IActionResult> GetDatabyId(int id)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT b.* FROM invoicebl a, detalleinvoicebl b where b.invoiceblid = a.id and b.invoiceblid=@id ORDER BY b.id", connection); // Cambiado a b.id para ordenar por el ID del detalle
                command.Parameters.AddWithValue("id", id);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "invoiceblid", reader["invoiceblid"] },
                                { "producto_id", reader["producto_id"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "chino", reader["chino"] },
                                { "cantidad", reader["cantidad"] },
                                { "precio_unitario", reader["precio_unitario"] },
                                { "total", reader["total"] }
                            };
                        result.Add(row);
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }

    [HttpGet("verdeta/{id}")]
    public async Task<IActionResult> GetDatabyIdpart(int id)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT b.* FROM invoicebl a, detalleinvoicebl b where b.invoiceblid = a.id and b.id=@id ORDER BY b.id", connection); // Cambiado a b.id para ordenar por el ID del detalle
                command.Parameters.AddWithValue("id", id);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "id", reader["id"] },
                                { "invoiceblid", reader["invoiceblid"] },
                                { "producto_id", reader["producto_id"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "chino", reader["chino"] },
                                { "cantidad", reader["cantidad"] },
                                { "precio_unitario", reader["precio_unitario"] },
                                { "total", reader["total"] }
                            };
                        result.Add(row);
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }


    // POST: Insertar un nuevo registro en 'detalleinvoicebl'
    [HttpPost]
    public async Task<IActionResult> InsertData([FromBody] DetalleInvoicebl detalle)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(
                    "INSERT INTO detalleinvoicebl (invoiceblid, producto_id, codigo, descripcion, chino, cantidad, precio_unitario, total) " +
                    "VALUES (@invoiceblid, @producto_id, @codigo, @descripcion, @chino, @cantidad, @precio_unitario,  @total) RETURNING id", connection);

                command.Parameters.AddWithValue("invoiceblid", detalle.InvoiceblId);
                command.Parameters.AddWithValue("producto_id", detalle.Producto_Id ?? (object)DBNull.Value); // Manejar nulos para 'producto_id'
                command.Parameters.AddWithValue("codigo", detalle.Codigo);
                command.Parameters.AddWithValue("descripcion", detalle.Descripcion);
                command.Parameters.AddWithValue("chino", detalle.Chino ?? (object)DBNull.Value); // Manejar nulos para 'chino' si es posible
                command.Parameters.AddWithValue("cantidad", detalle.Cantidad);
                command.Parameters.AddWithValue("precio_unitario", detalle.Precio_Unitario);

                command.Parameters.AddWithValue("total", detalle.Total);

                int newId = (int)await command.ExecuteScalarAsync(); // Obtener el ID generado por IDENTITY
                detalle.Id = newId; // Asignar el ID al objeto para devolverlo

                return StatusCode(201, detalle); // 201 Created
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al insertar: {ex.Message}");
        }
    }

    // PUT: Actualizar un registro existente en 'detalleinvoicebl'
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateData(int id, [FromBody] DetalleInvoicebl detalle)
    {
        if (id != detalle.Id)
        {
            return BadRequest("El ID de la URL no coincide con el ID del cuerpo de la solicitud.");
        }

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(
                    "UPDATE detalleinvoicebl SET " +
                    "invoiceblid = @invoiceblid, " +
                    "producto_id = @producto_id, " +
                    "codigo = @codigo, " +
                    "descripcion = @descripcion, " +
                    "chino = @chino, " +
                    "cantidad = @cantidad, " +
                    "precio_unitario = @precio_unitario, " +

                    "total = @total " +
                    "WHERE id = @id", connection);

                command.Parameters.AddWithValue("invoiceblid", detalle.InvoiceblId);
                command.Parameters.AddWithValue("producto_id", detalle.Producto_Id ?? (object)DBNull.Value); // Manejar nulos para 'producto_id'
                command.Parameters.AddWithValue("codigo", detalle.Codigo);
                command.Parameters.AddWithValue("descripcion", detalle.Descripcion);
                command.Parameters.AddWithValue("chino", detalle.Chino ?? (object)DBNull.Value); // Manejar nulos para 'chino' si es posible
                command.Parameters.AddWithValue("cantidad", detalle.Cantidad);
                command.Parameters.AddWithValue("precio_unitario", detalle.Precio_Unitario);

                command.Parameters.AddWithValue("total", detalle.Total);
                command.Parameters.AddWithValue("id", id);

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return NotFound($"No se encontró ningún detalle de factura con el ID: {id}");
                }

                return Ok(detalle);
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al actualizar: {ex.Message}");
        }
    }


    private int ParseInt(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        // Remove any common thousand separators and trim
        value = value.Replace(",", "").Replace(".", "").Trim();

        if (int.TryParse(value, out int result))
        {
            return result;
        }
        return 0; // Return 0 if parsing fails
    }

    private decimal ParseDecimal(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0.00M;

        // Remove currency symbols and trim
        value = value.Replace("$", "").Replace("€", "").Replace("₡", "").Trim();

        // Attempt to parse using InvariantCulture (e.g., "123.45")
        if (decimal.TryParse(value, NumberStyles.Currency | NumberStyles.Number, CultureInfo.InvariantCulture, out decimal result))
        {
            return result;
        }

        // Fallback to CurrentCulture (e.g., "123,45" in some locales that use comma as decimal separator)
        if (decimal.TryParse(value, NumberStyles.Currency | NumberStyles.Number, CultureInfo.CurrentCulture, out result))
        {
            return result;
        }

        // If all parsing attempts fail, return 0.00M
        return 0.00M;
    }

    [HttpPost("uploadexcel")]
    public async Task<IActionResult> UploadExcel(IFormFile excelFile)
    {
        if (excelFile == null || excelFile.Length == 0)
            return BadRequest("No se ha seleccionado ningún archivo.");

        if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase) &&
            !Path.GetExtension(excelFile.FileName).Equals(".xls", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Formato de archivo no válido. Solo se permiten archivos .xlsx y .xls.");

        var results = new List<object>();
        int successCount = 0;
        int failedCount = 0;

        try
        {
            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

            using var stream = new MemoryStream();
            await excelFile.CopyToAsync(stream);
            using var package = new ExcelPackage(stream);

            var worksheet = package.Workbook.Worksheets
                .FirstOrDefault(ws => ws.Name.Equals("Detalle BL", StringComparison.OrdinalIgnoreCase) ||
                                      ws.Name.Equals("Detalle Invoice BL", StringComparison.OrdinalIgnoreCase))
                ?? package.Workbook.Worksheets.FirstOrDefault();

            if (worksheet == null || worksheet.Dimension == null)
                return BadRequest("No se encontró la hoja 'Detalle BL' o la hoja está vacía.");

            var colMap = new Dictionary<string, int>();
            for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
            {
                var cellValue = worksheet.Cells[1, col].Value?.ToString();
                if (!string.IsNullOrWhiteSpace(cellValue))
                {
                    var normalized = Regex.Replace(cellValue.Trim(), @"\s+", "_").ToUpperInvariant();
                    colMap[normalized] = col;
                }
            }

            var expectedExcelCols = new Dictionary<string, string>
        {
            { "BL",                  "BL" },
            { "ORDEN",               "ORDEN" },
            { "REF.",                "REF." },
            { "CODIGO",              "CODIGO" },
            { "DESCRIPCION_ESPAÑOL", "DESCRIPCION ESPAÑOL" },
            { "CHINO",               "CHINO" },
            { "QTY",                 "QTY" },
            { "UNIT_FOB",            "UNIT FOB" },
            { "TOTAL_FOB",           "TOTAL FOB" }
        };

            var missingCols = expectedExcelCols
                .Where(kvp => !colMap.ContainsKey(kvp.Key))
                .Select(kvp => kvp.Value)
                .ToList();

            if (missingCols.Any())
                return BadRequest($"Columnas obligatorias no encontradas: {string.Join(", ", missingCols)}.");

            var filasLeidas = new List<(int rowNum, Dictionary<string, string> row, string codeNew, string codigoVhcr)>();

            for (int rowNum = 2; rowNum <= worksheet.Dimension.End.Row; rowNum++)
            {
                bool isEmpty = true;
                for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
                {
                    if (!string.IsNullOrWhiteSpace(worksheet.Cells[rowNum, col].Value?.ToString()))
                    { isEmpty = false; break; }
                }
                if (isEmpty) continue;

                var row = new Dictionary<string, string>();
                foreach (var kvp in colMap)
                    row[kvp.Key] = worksheet.Cells[rowNum, kvp.Value]?.Value?.ToString()?.Trim();

                string codeNew = colMap.ContainsKey("CODE_NEW") ? row.GetValueOrDefault("CODE_NEW") : null;
                string codigoVhcr = colMap.ContainsKey("CODIGOVHCR") ? row.GetValueOrDefault("CODIGOVHCR") : null;
                filasLeidas.Add((rowNum, row, codeNew, codigoVhcr));
            }

            var todosLosCodigos = new List<string>();
            foreach (var f in filasLeidas)
            {
                var c = f.row.GetValueOrDefault("CODIGO");
                if (!string.IsNullOrWhiteSpace(c)) todosLosCodigos.Add(c);
                if (!string.IsNullOrWhiteSpace(f.codeNew)) todosLosCodigos.Add(f.codeNew);
                if (!string.IsNullOrWhiteSpace(f.codigoVhcr)) todosLosCodigos.Add(f.codigoVhcr);
            }
            var codigosValidos = await ValidarCodigosEnMaestroPartes(todosLosCodigos);

            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            NpgsqlTransaction transaction = null;

            try
            {
                transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);

                foreach (var f in filasLeidas)
                {
                    int rowNum = f.rowNum;
                    bool rowOk = false;
                    string rowError = "";

                    try
                    {
                        var row = f.row;

                        string blName = row.GetValueOrDefault("BL");
                        if (string.IsNullOrWhiteSpace(blName))
                            throw new Exception("La columna 'BL' no puede estar vacía.");

                        int? blId = await GetOrCreateBlId(connection, transaction, blName);
                        if (!blId.HasValue)
                            throw new Exception($"No se pudo obtener o crear el BL '{blName}'.");

                        string ordenInvoice = row.GetValueOrDefault("ORDEN");
                        if (string.IsNullOrWhiteSpace(ordenInvoice))
                            throw new Exception("La columna 'ORDEN' no puede estar vacía.");

                        int? ordenId = await GetOrdenCompraId(connection, transaction, ordenInvoice);
                        if (!ordenId.HasValue)
                            throw new Exception($"Orden de Compra '{ordenInvoice}' no encontrada en el sistema.");

                        string invoiceRef = row.GetValueOrDefault("REF.");
                        if (string.IsNullOrWhiteSpace(invoiceRef)) invoiceRef = ordenInvoice;

                        int invoiceBlId = await GetOrCreateInvoiceblId(connection, transaction, invoiceRef, ordenId.Value, blId.Value);

                        string codigo = row.GetValueOrDefault("CODIGO");
                        string codeNew = f.codeNew;
                        string codigoVhcr = f.codigoVhcr;

                        var detalle = new DetalleInvoicebl1
                        {
                            InvoiceblId = invoiceBlId,
                            Producto_Id = null,
                            Codigo = codigo,
                            Descripcion = row.GetValueOrDefault("DESCRIPCION_ESPAÑOL"),
                            Chino = row.GetValueOrDefault("CHINO"),
                            Cantidad = (int)ParseDecimalWithProperFormat(row.GetValueOrDefault("QTY")),
                            Precio_Unitario = ParseDecimalWithProperFormat(row.GetValueOrDefault("UNIT_FOB")),
                            Total = ParseDecimalWithProperFormat(row.GetValueOrDefault("TOTAL_FOB"))
                        };

                        if (string.IsNullOrWhiteSpace(detalle.Codigo) ||
                            string.IsNullOrWhiteSpace(detalle.Descripcion) ||
                            detalle.Cantidad <= 0 || detalle.Precio_Unitario < 0 ||
                            detalle.Total < 0 || detalle.InvoiceblId <= 0)
                            throw new Exception("Datos incompletos o inválidos (Código, Descripción, Cantidad, Precio Unitario o Total).");

                        bool codigoValidado = !string.IsNullOrWhiteSpace(codigo) && codigosValidos.Contains(codigo.Trim().ToUpper());
                        bool codeNewValidado = !string.IsNullOrWhiteSpace(codeNew) && codigosValidos.Contains(codeNew.Trim().ToUpper());
                        bool codigoVhcrValidado = !string.IsNullOrWhiteSpace(codigoVhcr) && codigosValidos.Contains(codigoVhcr.Trim().ToUpper());

                        var cmdCheck = new NpgsqlCommand(@"
                        SELECT id, cantidad, precio_unitario
                        FROM detalleinvoicebl
                        WHERE invoiceblid = @invoiceblid
                          AND UPPER(TRIM(codigo)) = UPPER(TRIM(@codigo))
                        LIMIT 1",
                            connection, transaction);
                        cmdCheck.Parameters.AddWithValue("invoiceblid", invoiceBlId);
                        cmdCheck.Parameters.AddWithValue("codigo", codigo ?? string.Empty);

                        int? existingId = null;
                        int cantExistente = 0;
                        decimal fobExistente = 0m;

                        using (var reader = await cmdCheck.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                existingId = reader.GetInt32(0);
                                cantExistente = Convert.ToInt32(reader.GetValue(1));
                                fobExistente = Convert.ToDecimal(reader.GetValue(2));
                            }
                        }

                        var cmdOrden = new NpgsqlCommand(@"
                        SELECT cantidad
                        FROM detalleordencompra
                        WHERE orden_id = @ordenId
                          AND UPPER(TRIM(codigo)) = UPPER(TRIM(@codigo))
                        LIMIT 1",
                            connection, transaction);
                        cmdOrden.Parameters.AddWithValue("ordenId", ordenId.Value);
                        cmdOrden.Parameters.AddWithValue("codigo", codigo ?? string.Empty);

                        var cantSolObj = await cmdOrden.ExecuteScalarAsync();
                        bool noPertenece = cantSolObj == null || cantSolObj == DBNull.Value;
                        int cantSolicitada = noPertenece ? 0 : Convert.ToInt32(cantSolObj);

                        int cantNueva = detalle.Cantidad;
                        int cantTotal = cantExistente + cantNueva;
                        decimal fobPromedio = cantTotal > 0
                            ? Math.Round((cantExistente * fobExistente + cantNueva * detalle.Precio_Unitario) / cantTotal, 4)
                            : detalle.Precio_Unitario;
                        decimal totalNuevo = Math.Round(cantTotal * fobPromedio, 4);

                        bool excedeCantidad = !noPertenece && cantTotal > cantSolicitada;
                        string alerta = noPertenece
                            ? $"Código '{codigo}' no pertenece a la orden {ordenId.Value}."
                            : excedeCantidad
                                ? $"Excede cantidad: solicitado={cantSolicitada}, existente={cantExistente}, nueva={cantNueva}, total={cantTotal}."
                                : null;

                        if (existingId.HasValue)
                        {
                            // ── UPDATE: suma cantidad, promedia FOB, marca es_consolidado = true ──
                            var cmdUpdate = new NpgsqlCommand(@"
                            UPDATE detalleinvoicebl SET
                                cantidad            = @cantTotal,
                                precio_unitario     = @fobPromedio,
                                total               = @totalNuevo,
                                code_new            = COALESCE(NULLIF(@codeNew,    ''), code_new),
                                codigovhcr          = COALESCE(NULLIF(@codigoVhcr, ''), codigovhcr),
                                codigo_validado     = codigo_validado     OR @codigoValidado,
                                code_new_validado   = code_new_validado   OR @codeNewValidado,
                                codigovhcr_validado = codigovhcr_validado OR @codigoVhcrValidado,
                                no_pertenece_orden  = @noPertenece,
                                excede_cantidad     = @excedeCantidad,
                                alerta_detalle      = @alerta,
                                es_consolidado      = true
                            WHERE id = @id",
                                connection, transaction);

                            cmdUpdate.Parameters.AddWithValue("cantTotal", cantTotal);
                            cmdUpdate.Parameters.AddWithValue("fobPromedio", fobPromedio);
                            cmdUpdate.Parameters.AddWithValue("totalNuevo", totalNuevo);
                            cmdUpdate.Parameters.AddWithValue("codeNew", string.IsNullOrWhiteSpace(codeNew) ? string.Empty : codeNew);
                            cmdUpdate.Parameters.AddWithValue("codigoVhcr", string.IsNullOrWhiteSpace(codigoVhcr) ? string.Empty : codigoVhcr);
                            cmdUpdate.Parameters.AddWithValue("codigoValidado", codigoValidado);
                            cmdUpdate.Parameters.AddWithValue("codeNewValidado", codeNewValidado);
                            cmdUpdate.Parameters.AddWithValue("codigoVhcrValidado", codigoVhcrValidado);
                            cmdUpdate.Parameters.AddWithValue("noPertenece", noPertenece);
                            cmdUpdate.Parameters.AddWithValue("excedeCantidad", excedeCantidad);
                            cmdUpdate.Parameters.AddWithValue("alerta", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);
                            cmdUpdate.Parameters.AddWithValue("id", existingId.Value);

                            await cmdUpdate.ExecuteNonQueryAsync();
                        }
                        else
                        {
                            // ── INSERT: es_consolidado = false (primera vez) ──────
                            var cmd = new NpgsqlCommand(
                                "INSERT INTO detalleinvoicebl " +
                                "(invoiceblid, producto_id, codigo, descripcion, chino, cantidad, precio_unitario, total, code_new, codigovhcr, " +
                                "codigo_validado, code_new_validado, codigovhcr_validado, no_pertenece_orden, excede_cantidad, alerta_detalle, es_consolidado) " +
                                "VALUES (@invoiceblid, @producto_id, @codigo, @descripcion, @chino, @cantidad, @precio_unitario, @total, @code_new, @codigovhcr, " +
                                "@codigo_validado, @code_new_validado, @codigovhcr_validado, @no_pertenece_orden, @excede_cantidad, @alerta_detalle, @es_consolidado)",
                                connection, transaction);

                            cmd.Parameters.AddWithValue("invoiceblid", detalle.InvoiceblId);
                            cmd.Parameters.AddWithValue("producto_id", detalle.Producto_Id ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("codigo", detalle.Codigo ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("descripcion", detalle.Descripcion ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("chino", detalle.Chino ?? (object)DBNull.Value);
                            cmd.Parameters.AddWithValue("cantidad", cantTotal);
                            cmd.Parameters.AddWithValue("precio_unitario", fobPromedio);
                            cmd.Parameters.AddWithValue("total", totalNuevo);
                            cmd.Parameters.AddWithValue("code_new", string.IsNullOrWhiteSpace(codeNew) ? DBNull.Value : (object)codeNew);
                            cmd.Parameters.AddWithValue("codigovhcr", string.IsNullOrWhiteSpace(codigoVhcr) ? DBNull.Value : (object)codigoVhcr);
                            cmd.Parameters.AddWithValue("codigo_validado", codigoValidado);
                            cmd.Parameters.AddWithValue("code_new_validado", codeNewValidado);
                            cmd.Parameters.AddWithValue("codigovhcr_validado", codigoVhcrValidado);
                            cmd.Parameters.AddWithValue("no_pertenece_orden", noPertenece);
                            cmd.Parameters.AddWithValue("excede_cantidad", excedeCantidad);
                            cmd.Parameters.AddWithValue("alerta_detalle", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);
                            cmd.Parameters.AddWithValue("es_consolidado", false);

                            await cmd.ExecuteNonQueryAsync();
                        }

                        successCount++;
                        rowOk = true;

                        results.Add(new
                        {
                            row = rowNum,
                            status = "success",
                            accion = existingId.HasValue ? "consolidado" : "insertado",
                            no_pertenece = noPertenece,
                            excede_cantidad = excedeCantidad,
                            alerta = alerta,
                            message = existingId.HasValue
                                ? "Consolidado: cantidad sumada y FOB promediado."
                                : "Registro insertado correctamente."
                        });
                    }
                    catch (Exception ex)
                    {
                        failedCount++;
                        rowError = ex.Message;
                        Console.WriteLine($"Error fila {rowNum}: {ex.Message}");

                        results.Add(new
                        {
                            row = rowNum,
                            status = "error",
                            accion = "ninguna",
                            message = rowError
                        });
                    }
                }

                if (connection.State == ConnectionState.Open && transaction?.Connection != null)
                    await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                if (transaction?.Connection != null) await transaction.RollbackAsync();
                Console.WriteLine($"FATAL: {ex.Message}");
                return StatusCode(500, new { message = $"Error grave. Transacción revertida: {ex.Message}" });
            }

            return Ok(new { success = successCount, failed = failedCount, details = results });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"UNHANDLED: {ex.Message}");
            return StatusCode(500, new { message = $"Error interno del servidor: {ex.Message}" });
        }
    }


    // ── GetOrCreateInvoiceblId — sin cambios ────────────────────────────────────
    private async Task<int> GetOrCreateInvoiceblId(NpgsqlConnection connection, NpgsqlTransaction transaction, string invoiceblRef, int ordenId, int blId)
    {
        int? invoiceblId = null;

        using (var command = new NpgsqlCommand(
            "SELECT id FROM invoicebl WHERE invoicebl = @invoiceblRef AND ordenid = @ordenId AND idbl = @blId",
            connection, transaction))
        {
            command.Parameters.AddWithValue("invoiceblRef", invoiceblRef);
            command.Parameters.AddWithValue("ordenId", ordenId);
            command.Parameters.AddWithValue("blId", blId);

            var result = await command.ExecuteScalarAsync();
            if (result != null && result != DBNull.Value)
                invoiceblId = Convert.ToInt32(result);
        }

        if (!invoiceblId.HasValue)
        {
            string blNameFromDb;
            using (var blCommand = new NpgsqlCommand("SELECT nombre FROM bl WHERE id = @id", connection, transaction))
            {
                blCommand.Parameters.AddWithValue("id", blId);
                blNameFromDb = (await blCommand.ExecuteScalarAsync())?.ToString();
                if (string.IsNullOrWhiteSpace(blNameFromDb))
                    throw new Exception($"Error interno: No se encontró el nombre del BL para el ID {blId}.");
            }

            using (var command = new NpgsqlCommand(
                "INSERT INTO invoicebl (ordenid, invoicebl, bl, contenedor, liquidacion, estado, idbl) " +
                "VALUES (@ordenid, @invoicebl_name, @bl_name, @contenedor, @liquidacion, @estado, @idbl) RETURNING id",
                connection, transaction))
            {
                command.Parameters.AddWithValue("ordenid", ordenId);
                command.Parameters.AddWithValue("invoicebl_name", invoiceblRef);
                command.Parameters.AddWithValue("bl_name", blNameFromDb);
                command.Parameters.AddWithValue("contenedor", DBNull.Value);
                command.Parameters.AddWithValue("liquidacion", DBNull.Value);
                command.Parameters.AddWithValue("estado", "Pendiente");
                command.Parameters.AddWithValue("idbl", blId);

                var newInvoiceBlId = await command.ExecuteScalarAsync();
                if (newInvoiceBlId == null || newInvoiceBlId == DBNull.Value)
                    throw new Exception("No se pudo insertar el nuevo InvoiceBL.");

                invoiceblId = Convert.ToInt32(newInvoiceBlId);
            }
        }

        return invoiceblId.Value;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Validación de códigos contra Oracle VW_MAESTRO_PARTES
    // Recibe una lista de códigos (puede tener duplicados/vacíos) y devuelve
    // el conjunto de los que SÍ existen como ARTICULO en el maestro de partes.
    // Se hace en una sola consulta con IN (en lotes de 900 por límite de Oracle).
    // ═══════════════════════════════════════════════════════════════════════
    private async Task<HashSet<string>> ValidarCodigosEnMaestroPartes(IEnumerable<string> codigos)
    {
        var validos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var codigosLimpios = codigos
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (codigosLimpios.Count == 0)
            return validos;

        try
        {
            using var conn = new OracleConnection(_oracleConnectionString);
            await conn.OpenAsync();

            // Oracle limita el IN a 1000 elementos; se procesa en lotes de 900 por seguridad.
            const int loteSize = 900;
            foreach (var lote in codigosLimpios
                .Select((codigo, index) => new { codigo, index })
                .GroupBy(x => x.index / loteSize)
                .Select(g => g.Select(x => x.codigo).ToList()))
            {
                var paramNames = lote.Select((c, i) => $":P_COD{i}").ToList();
                var sql = $@"
                    SELECT ARTICULO
                    FROM VW_MAESTRO_PARTES
                    WHERE ARTICULO IN ({string.Join(",", paramNames)})";

                using var cmd = new OracleCommand(sql, conn)
                {
                    CommandTimeout = 120,
                    BindByName = true
                };

                for (int i = 0; i < lote.Count; i++)
                {
                    cmd.Parameters.Add(new OracleParameter($"P_COD{i}", OracleDbType.Varchar2)
                    {
                        Value = lote[i]
                    });
                }

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    validos.Add(reader.GetString(0));
                }
            }
        }
        catch (Exception ex)
        {
            // No se bloquea la importación si Oracle falla; las filas quedan
            // marcadas como "no validado" y el proceso continúa normalmente.
            Console.WriteLine($"Error validando códigos en Oracle (VW_MAESTRO_PARTES): {ex.Message}");
        }

        return validos;
    }


    [HttpPost("uploadexcel-bybl")]
    public async Task<IActionResult> UploadExcelByBl([FromQuery] string blName, IFormFile excelFile)
    {
        if (string.IsNullOrWhiteSpace(blName))
            return BadRequest("El parámetro 'blName' es obligatorio.");

        if (excelFile == null || excelFile.Length == 0)
            return BadRequest("No se ha seleccionado ningún archivo.");

        if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase) &&
            !Path.GetExtension(excelFile.FileName).Equals(".xls", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Formato de archivo no válido. Solo se permiten archivos .xlsx y .xls.");

        var results = new List<object>();
        int successCount = 0;
        int failedCount = 0;

        try
        {
            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");

            using (var stream = new MemoryStream())
            {
                await excelFile.CopyToAsync(stream);
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets
                        .FirstOrDefault(ws => ws.Name.Equals("Detalle BL", StringComparison.OrdinalIgnoreCase) ||
                                              ws.Name.Equals("Detalle Invoice BL", StringComparison.OrdinalIgnoreCase))
                        ?? package.Workbook.Worksheets.FirstOrDefault();

                    if (worksheet == null || worksheet.Dimension == null)
                        return BadRequest("No se encontró la hoja 'Detalle BL' o la hoja está vacía.");

                    var colMap = new Dictionary<string, int>();
                    for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
                    {
                        var cellValue = worksheet.Cells[1, col].Value?.ToString();
                        if (!string.IsNullOrWhiteSpace(cellValue))
                        {
                            var normalized = Regex.Replace(cellValue.Trim(), @"\s+", "_").ToUpperInvariant();
                            colMap[normalized] = col;
                        }
                    }

                    var expectedCols = new Dictionary<string, string>
                {
                    { "ORDEN",               "ORDEN" },
                    { "REF.",                "REF." },
                    { "CODIGO",              "CODIGO" },
                    { "DESCRIPCION_ESPAÑOL", "DESCRIPCION ESPAÑOL" },
                    { "CHINO",               "CHINO" },
                    { "QTY",                 "QTY" },
                    { "UNIT_FOB",            "UNIT FOB" },
                    { "TOTAL_FOB",           "TOTAL FOB" }
                };

                    var missingCols = expectedCols
                        .Where(kvp => !colMap.ContainsKey(kvp.Key))
                        .Select(kvp => kvp.Value)
                        .ToList();

                    if (missingCols.Any())
                        return BadRequest($"Columnas obligatorias no encontradas: {string.Join(", ", missingCols)}.");

                    var filasLeidas = new List<(int rowNum, Dictionary<string, string> row, string codeNew, string codigoVhcr)>();

                    for (int rowNum = 2; rowNum <= worksheet.Dimension.End.Row; rowNum++)
                    {
                        bool isEmpty = true;
                        for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
                        {
                            if (!string.IsNullOrWhiteSpace(worksheet.Cells[rowNum, col].Value?.ToString()))
                            { isEmpty = false; break; }
                        }
                        if (isEmpty) continue;

                        var row = new Dictionary<string, string>();
                        foreach (var kvp in colMap)
                            row[kvp.Key] = worksheet.Cells[rowNum, kvp.Value]?.Value?.ToString()?.Trim();

                        string codeNew = colMap.ContainsKey("CODE_NEW") ? row.GetValueOrDefault("CODE_NEW") : null;
                        string codigoVhcr = colMap.ContainsKey("CODIGOVHCR") ? row.GetValueOrDefault("CODIGOVHCR") : null;
                        filasLeidas.Add((rowNum, row, codeNew, codigoVhcr));
                    }

                    var todosLosCodigos = new List<string>();
                    foreach (var f in filasLeidas)
                    {
                        var c = f.row.GetValueOrDefault("CODIGO");
                        if (!string.IsNullOrWhiteSpace(c)) todosLosCodigos.Add(c);
                        if (!string.IsNullOrWhiteSpace(f.codeNew)) todosLosCodigos.Add(f.codeNew);
                        if (!string.IsNullOrWhiteSpace(f.codigoVhcr)) todosLosCodigos.Add(f.codigoVhcr);
                    }
                    var codigosValidos = await ValidarCodigosEnMaestroPartes(todosLosCodigos);

                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();
                        NpgsqlTransaction transaction = null;

                        try
                        {
                            transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);

                            int? blId = await GetOrCreateBlId(connection, transaction, blName.Trim());
                            if (!blId.HasValue)
                                return BadRequest($"No se pudo obtener o crear el BL '{blName}'.");

                            foreach (var f in filasLeidas)
                            {
                                int rowNum = f.rowNum;
                                bool rowOk = false;
                                string rowError = "";

                                try
                                {
                                    var row = f.row;

                                    string ordenInvoice = row.GetValueOrDefault("ORDEN");
                                    if (string.IsNullOrWhiteSpace(ordenInvoice))
                                        throw new Exception("La columna 'ORDEN' no puede estar vacía.");

                                    int? ordenId = await GetOrdenCompraId(connection, transaction, ordenInvoice);
                                    if (!ordenId.HasValue)
                                        throw new Exception($"Orden de Compra '{ordenInvoice}' no encontrada en el sistema.");

                                    string invoiceRef = row.GetValueOrDefault("REF.");
                                    if (string.IsNullOrWhiteSpace(invoiceRef)) invoiceRef = ordenInvoice;

                                    int invoiceBlId = await GetOrCreateInvoiceblId(connection, transaction, invoiceRef, ordenId.Value, blId.Value);

                                    string codigo = row.GetValueOrDefault("CODIGO");
                                    string codeNew = f.codeNew;
                                    string codigoVhcr = f.codigoVhcr;

                                    var detalle = new DetalleInvoicebl1
                                    {
                                        InvoiceblId = invoiceBlId,
                                        Producto_Id = null,
                                        Codigo = codigo,
                                        Descripcion = row.GetValueOrDefault("DESCRIPCION_ESPAÑOL"),
                                        Chino = row.GetValueOrDefault("CHINO"),
                                        Cantidad = (int)ParseDecimalWithProperFormat(row.GetValueOrDefault("QTY")),
                                        Precio_Unitario = ParseDecimalWithProperFormat(row.GetValueOrDefault("UNIT_FOB")),
                                        Total = ParseDecimalWithProperFormat(row.GetValueOrDefault("TOTAL_FOB"))
                                    };

                                    if (string.IsNullOrWhiteSpace(detalle.Codigo) ||
                                        string.IsNullOrWhiteSpace(detalle.Descripcion) ||
                                        detalle.Cantidad <= 0 || detalle.Precio_Unitario < 0 ||
                                        detalle.Total < 0 || detalle.InvoiceblId <= 0)
                                        throw new Exception("Datos incompletos o inválidos (Código, Descripción, Cantidad, Precio Unitario o Total).");

                                    bool codigoValidado = !string.IsNullOrWhiteSpace(codigo) && codigosValidos.Contains(codigo.Trim().ToUpper());
                                    bool codeNewValidado = !string.IsNullOrWhiteSpace(codeNew) && codigosValidos.Contains(codeNew.Trim().ToUpper());
                                    bool codigoVhcrValidado = !string.IsNullOrWhiteSpace(codigoVhcr) && codigosValidos.Contains(codigoVhcr.Trim().ToUpper());

                                    var cmdCheck = new NpgsqlCommand(@"
                                    SELECT id, cantidad, precio_unitario
                                    FROM detalleinvoicebl
                                    WHERE invoiceblid = @invoiceblid
                                      AND UPPER(TRIM(codigo)) = UPPER(TRIM(@codigo))
                                    LIMIT 1",
                                        connection, transaction);
                                    cmdCheck.Parameters.AddWithValue("invoiceblid", invoiceBlId);
                                    cmdCheck.Parameters.AddWithValue("codigo", codigo ?? string.Empty);

                                    int? existingId = null;
                                    int cantExistente = 0;
                                    decimal fobExistente = 0m;

                                    using (var reader = await cmdCheck.ExecuteReaderAsync())
                                    {
                                        if (await reader.ReadAsync())
                                        {
                                            existingId = reader.GetInt32(0);
                                            cantExistente = Convert.ToInt32(reader.GetValue(1));
                                            fobExistente = Convert.ToDecimal(reader.GetValue(2));
                                        }
                                    }

                                    var cmdOrden = new NpgsqlCommand(@"
                                    SELECT cantidad
                                    FROM detalleordencompra
                                    WHERE orden_id = @ordenId
                                      AND UPPER(TRIM(codigo)) = UPPER(TRIM(@codigo))
                                    LIMIT 1",
                                        connection, transaction);
                                    cmdOrden.Parameters.AddWithValue("ordenId", ordenId.Value);
                                    cmdOrden.Parameters.AddWithValue("codigo", codigo ?? string.Empty);

                                    var cantSolObj = await cmdOrden.ExecuteScalarAsync();
                                    bool noPertenece = cantSolObj == null || cantSolObj == DBNull.Value;
                                    int cantSolicitada = noPertenece ? 0 : Convert.ToInt32(cantSolObj);

                                    int cantNueva = detalle.Cantidad;
                                    int cantTotal = cantExistente + cantNueva;
                                    decimal fobPromedio = cantTotal > 0
                                        ? Math.Round((cantExistente * fobExistente + cantNueva * detalle.Precio_Unitario) / cantTotal, 4)
                                        : detalle.Precio_Unitario;
                                    decimal totalNuevo = Math.Round(cantTotal * fobPromedio, 4);

                                    bool excedeCantidad = !noPertenece && cantTotal > cantSolicitada;
                                    string alerta = noPertenece
                                        ? $"Código '{codigo}' no pertenece a la orden {ordenId.Value}."
                                        : excedeCantidad
                                            ? $"Excede cantidad: solicitado={cantSolicitada}, existente={cantExistente}, nueva={cantNueva}, total={cantTotal}."
                                            : null;

                                    if (existingId.HasValue)
                                    {
                                        // ── UPDATE: suma cantidad, promedia FOB, marca es_consolidado = true ──
                                        var cmdUpdate = new NpgsqlCommand(@"
                                        UPDATE detalleinvoicebl SET
                                            cantidad            = @cantTotal,
                                            precio_unitario     = @fobPromedio,
                                            total               = @totalNuevo,
                                            code_new            = COALESCE(NULLIF(@codeNew,    ''), code_new),
                                            codigovhcr          = COALESCE(NULLIF(@codigoVhcr, ''), codigovhcr),
                                            codigo_validado     = codigo_validado     OR @codigoValidado,
                                            code_new_validado   = code_new_validado   OR @codeNewValidado,
                                            codigovhcr_validado = codigovhcr_validado OR @codigoVhcrValidado,
                                            no_pertenece_orden  = @noPertenece,
                                            excede_cantidad     = @excedeCantidad,
                                            alerta_detalle      = @alerta,
                                            es_consolidado      = true
                                        WHERE id = @id",
                                            connection, transaction);

                                        cmdUpdate.Parameters.AddWithValue("cantTotal", cantTotal);
                                        cmdUpdate.Parameters.AddWithValue("fobPromedio", fobPromedio);
                                        cmdUpdate.Parameters.AddWithValue("totalNuevo", totalNuevo);
                                        cmdUpdate.Parameters.AddWithValue("codeNew", string.IsNullOrWhiteSpace(codeNew) ? string.Empty : codeNew);
                                        cmdUpdate.Parameters.AddWithValue("codigoVhcr", string.IsNullOrWhiteSpace(codigoVhcr) ? string.Empty : codigoVhcr);
                                        cmdUpdate.Parameters.AddWithValue("codigoValidado", codigoValidado);
                                        cmdUpdate.Parameters.AddWithValue("codeNewValidado", codeNewValidado);
                                        cmdUpdate.Parameters.AddWithValue("codigoVhcrValidado", codigoVhcrValidado);
                                        cmdUpdate.Parameters.AddWithValue("noPertenece", noPertenece);
                                        cmdUpdate.Parameters.AddWithValue("excedeCantidad", excedeCantidad);
                                        cmdUpdate.Parameters.AddWithValue("alerta", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);
                                        cmdUpdate.Parameters.AddWithValue("id", existingId.Value);

                                        await cmdUpdate.ExecuteNonQueryAsync();
                                    }
                                    else
                                    {
                                        // ── INSERT: es_consolidado = false (primera vez) ──
                                        var cmd = new NpgsqlCommand(
                                            "INSERT INTO detalleinvoicebl " +
                                            "(invoiceblid, producto_id, codigo, descripcion, chino, cantidad, precio_unitario, total, code_new, codigovhcr, " +
                                            "codigo_validado, code_new_validado, codigovhcr_validado, no_pertenece_orden, excede_cantidad, alerta_detalle, es_consolidado) " +
                                            "VALUES (@invoiceblid, @producto_id, @codigo, @descripcion, @chino, @cantidad, @precio_unitario, @total, @code_new, @codigovhcr, " +
                                            "@codigo_validado, @code_new_validado, @codigovhcr_validado, @no_pertenece_orden, @excede_cantidad, @alerta_detalle, @es_consolidado)",
                                            connection, transaction);

                                        cmd.Parameters.AddWithValue("invoiceblid", detalle.InvoiceblId);
                                        cmd.Parameters.AddWithValue("producto_id", detalle.Producto_Id ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("codigo", detalle.Codigo ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("descripcion", detalle.Descripcion ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("chino", detalle.Chino ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("cantidad", cantTotal);
                                        cmd.Parameters.AddWithValue("precio_unitario", fobPromedio);
                                        cmd.Parameters.AddWithValue("total", totalNuevo);
                                        cmd.Parameters.AddWithValue("code_new", string.IsNullOrWhiteSpace(codeNew) ? DBNull.Value : (object)codeNew);
                                        cmd.Parameters.AddWithValue("codigovhcr", string.IsNullOrWhiteSpace(codigoVhcr) ? DBNull.Value : (object)codigoVhcr);
                                        cmd.Parameters.AddWithValue("codigo_validado", codigoValidado);
                                        cmd.Parameters.AddWithValue("code_new_validado", codeNewValidado);
                                        cmd.Parameters.AddWithValue("codigovhcr_validado", codigoVhcrValidado);
                                        cmd.Parameters.AddWithValue("no_pertenece_orden", noPertenece);
                                        cmd.Parameters.AddWithValue("excede_cantidad", excedeCantidad);
                                        cmd.Parameters.AddWithValue("alerta_detalle", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);
                                        cmd.Parameters.AddWithValue("es_consolidado", false);

                                        await cmd.ExecuteNonQueryAsync();
                                    }

                                    successCount++;
                                    rowOk = true;

                                    results.Add(new
                                    {
                                        row = rowNum,
                                        status = "success",
                                        accion = existingId.HasValue ? "consolidado" : "insertado",
                                        no_pertenece = noPertenece,
                                        excede_cantidad = excedeCantidad,
                                        alerta = alerta,
                                        message = existingId.HasValue
                                            ? "Consolidado: cantidad sumada y FOB promediado."
                                            : "Registro insertado correctamente."
                                    });
                                }
                                catch (Exception ex)
                                {
                                    failedCount++;
                                    rowError = ex.Message;
                                    Console.WriteLine($"Error fila {rowNum}: {ex.Message}");

                                    results.Add(new
                                    {
                                        row = rowNum,
                                        status = "error",
                                        accion = "ninguna",
                                        message = rowError
                                    });
                                }
                            }

                            if (connection.State == ConnectionState.Open && transaction?.Connection != null)
                                await transaction.CommitAsync();
                        }
                        catch (Exception ex)
                        {
                            if (transaction?.Connection != null) await transaction.RollbackAsync();
                            Console.WriteLine($"FATAL: {ex.Message}");
                            return StatusCode(500, new { message = $"Error grave. Transacción revertida: {ex.Message}" });
                        }
                    }
                }
            }

            return Ok(new { success = successCount, failed = failedCount, details = results });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"UNHANDLED: {ex.Message}");
            return StatusCode(500, new { message = $"Error interno del servidor: {ex.Message}" });
        }
    }


    [HttpPost("comparar-invoicebl-con-orden")]
    public async Task<IActionResult> CompararInvoiceblConOrden([FromQuery] string blName)
    {
        if (string.IsNullOrWhiteSpace(blName))
            return BadRequest("El parámetro 'blName' es obligatorio.");

        var results = new List<object>();
        int updatedCount = 0;
        int unchangedCount = 0;
        int errorCount = 0;

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                int? blId = await GetBlIdByName(connection, blName.Trim());
                if (!blId.HasValue)
                    return BadRequest($"No se encontró el BL '{blName}'.");

                var detalles = new List<DetalleInvoiceblComparacion>();

                var cmdGet = new NpgsqlCommand(@"
        SELECT d.id, d.invoiceblid, d.codigo, d.code_new, d.codigovhcr, 
               d.cantidad, d.precio_unitario, d.total, d.descripcion, d.chino,
               d.no_pertenece_orden, d.excede_cantidad, d.alerta_detalle,
               d.codigo_validado, d.code_new_validado, d.codigovhcr_validado,
               i.ordenid
        FROM detalleinvoicebl d
        INNER JOIN invoicebl i ON d.invoiceblid = i.id
        WHERE i.idbl = @blId",
                    connection);
                cmdGet.Parameters.AddWithValue("blId", blId.Value);

                using (var reader = await cmdGet.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        detalles.Add(new DetalleInvoiceblComparacion
                        {
                            Id = reader.GetInt32(0),
                            InvoiceblId = reader.GetInt32(1),
                            Codigo = reader.IsDBNull(2) ? null : reader.GetString(2),
                            CodeNew = reader.IsDBNull(3) ? null : reader.GetString(3),
                            CodigoVhcr = reader.IsDBNull(4) ? null : reader.GetString(4),
                            Cantidad = reader.IsDBNull(5) ? 0 : Convert.ToInt64(reader.GetValue(5)),
                            PrecioUnitario = reader.IsDBNull(6) ? 0m : Convert.ToDecimal(reader.GetValue(6)),
                            Total = reader.IsDBNull(7) ? 0m : Convert.ToDecimal(reader.GetValue(7)),
                            Descripcion = reader.IsDBNull(8) ? null : reader.GetString(8),
                            Chino = reader.IsDBNull(9) ? null : reader.GetString(9),
                            NoPerteneceOrden = reader.IsDBNull(10) ? false : reader.GetBoolean(10),
                            ExcedeCantidad = reader.IsDBNull(11) ? false : reader.GetBoolean(11),
                            AlertaDetalle = reader.IsDBNull(12) ? null : reader.GetString(12),
                            CodigoValidado = reader.IsDBNull(13) ? false : reader.GetBoolean(13),
                            CodeNewValidado = reader.IsDBNull(14) ? false : reader.GetBoolean(14),
                            CodigoVhcrValidado = reader.IsDBNull(15) ? false : reader.GetBoolean(15),
                            OrdenId = reader.IsDBNull(16) ? (int?)null : reader.GetInt32(16)
                        });
                    }
                }

                if (!detalles.Any())
                    return Ok(new { message = "No se encontraron registros para comparar.", blName, blId = blId.Value });

                // ═══════════════════════════════════════════════════════
                // Cargar UNA sola vez los códigos de cada orden involucrada:
                // codigo, code_new y codigovhcr de detalleordencompra.
                // Mapa: ordenId -> (código normalizado -> cantidad solicitada acumulada)
                // ═══════════════════════════════════════════════════════
                // ═══════════════════════════════════════════════════════
                // Cargar UNA sola vez los códigos de cada orden involucrada:
                // codigo, equivalent_code y codigovhcr de detalleordencompra.
                // Mapa: ordenId -> (código normalizado -> cantidad solicitada acumulada)
                // ═══════════════════════════════════════════════════════
                var ordenIds = detalles
                    .Where(d => d.OrdenId.HasValue)
                    .Select(d => d.OrdenId.Value)
                    .Distinct()
                    .ToList();

                var codigosPorOrden = new Dictionary<int, Dictionary<string, long>>();

                foreach (var ordenId in ordenIds)
                {
                    var mapa = new Dictionary<string, long>();

                    var cmdOrden = new NpgsqlCommand(@"
SELECT codigo, equivalent_code, codigovhcr, COALESCE(cantidad, 0) AS cantidad
FROM detalleordencompra
WHERE orden_id = @ordenId",
                        connection);
                    cmdOrden.Parameters.AddWithValue("ordenId", ordenId);

                    using (var readerOrden = await cmdOrden.ExecuteReaderAsync())
                    {
                        while (await readerOrden.ReadAsync())
                        {
                            long cant = Convert.ToInt64(readerOrden.GetValue(3));

                            for (int col = 0; col <= 2; col++)
                            {
                                if (readerOrden.IsDBNull(col)) continue;
                                string key = NormalizarCodigo(readerOrden.GetString(col));
                                if (key == null) continue;

                                if (mapa.ContainsKey(key))
                                    mapa[key] += cant;
                                else
                                    mapa[key] = cant;
                            }
                        }
                    }

                    codigosPorOrden[ordenId] = mapa;
                }

                using (var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        foreach (var det in detalles)
                        {
                            if (!det.OrdenId.HasValue)
                            {
                                errorCount++;
                                results.Add(new
                                {
                                    id = det.Id,
                                    invoiceblid = det.InvoiceblId,
                                    codigo = det.Codigo,
                                    status = "error",
                                    message = "El invoicebl no tiene ordenid asignado; no se puede comparar contra la orden."
                                });
                                continue;
                            }

                            string savepointName = $"sp_row_{det.Id}";
                            transaction.Save(savepointName);

                            try
                            {
                                var mapaOrden = codigosPorOrden[det.OrdenId.Value];

                                // ═══════════════════════════════════════════
                                // Cada código del invoicebl se busca contra
                                // TODOS los códigos de la orden (codigo,
                                // code_new, codigovhcr). Basta un match.
                                // ═══════════════════════════════════════════
                                var (codigoValidado, cantCodigo) = BuscarEnMapa(mapaOrden, det.Codigo);
                                var (codeNewValidado, cantCodeNew) = BuscarEnMapa(mapaOrden, det.CodeNew);
                                var (codigoVhcrValidado, cantCodigoVhcr) = BuscarEnMapa(mapaOrden, det.CodigoVhcr);

                                bool noPertenece = !(codigoValidado || codeNewValidado || codigoVhcrValidado);

                                // Cantidad solicitada: el máximo entre los códigos que sí matchearon,
                                // para no duplicar si dos códigos apuntan al mismo renglón de la orden.
                                long cantSolicitada = new[] { cantCodigo, cantCodeNew, cantCodigoVhcr }.Max();

                                bool excedeCantidad = !noPertenece && det.Cantidad > cantSolicitada;

                                string alerta = null;
                                if (noPertenece)
                                {
                                    alerta = $"Código '{det.Codigo}' / Code New '{det.CodeNew}' / VHCR '{det.CodigoVhcr}' no pertenece a la orden {det.OrdenId.Value}.";
                                }
                                else if (excedeCantidad)
                                {
                                    alerta = $"Excede cantidad: solicitado={cantSolicitada}, actual={det.Cantidad}.";
                                }

                                bool cambio =
                                    det.NoPerteneceOrden != noPertenece ||
                                    det.ExcedeCantidad != excedeCantidad ||
                                    det.CodigoValidado != codigoValidado ||
                                    det.CodeNewValidado != codeNewValidado ||
                                    det.CodigoVhcrValidado != codigoVhcrValidado ||
                                    (det.AlertaDetalle ?? "") != (alerta ?? "");

                                if (cambio)
                                {
                                    var cmdUpdate = new NpgsqlCommand(@"
                            UPDATE detalleinvoicebl SET
                                codigo_validado      = @codigoValidado,
                                code_new_validado    = @codeNewValidado,
                                codigovhcr_validado  = @codigoVhcrValidado,
                                no_pertenece_orden   = @noPertenece,
                                excede_cantidad      = @excedeCantidad,
                                alerta_detalle       = @alerta
                            WHERE id = @id",
                                        connection, transaction);

                                    cmdUpdate.Parameters.AddWithValue("codigoValidado", codigoValidado);
                                    cmdUpdate.Parameters.AddWithValue("codeNewValidado", codeNewValidado);
                                    cmdUpdate.Parameters.AddWithValue("codigoVhcrValidado", codigoVhcrValidado);
                                    cmdUpdate.Parameters.AddWithValue("noPertenece", noPertenece);
                                    cmdUpdate.Parameters.AddWithValue("excedeCantidad", excedeCantidad);
                                    cmdUpdate.Parameters.AddWithValue("alerta", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);
                                    cmdUpdate.Parameters.AddWithValue("id", det.Id);

                                    await cmdUpdate.ExecuteNonQueryAsync();
                                    updatedCount++;

                                    results.Add(new
                                    {
                                        id = det.Id,
                                        invoiceblid = det.InvoiceblId,
                                        codigo = det.Codigo,
                                        code_new = det.CodeNew,
                                        codigovhcr = det.CodigoVhcr,
                                        status = "actualizado",
                                        no_pertenece = noPertenece,
                                        excede_cantidad = excedeCantidad,
                                        cantidad_solicitada = cantSolicitada,
                                        codigo_validado = codigoValidado,
                                        code_new_validado = codeNewValidado,
                                        codigovhcr_validado = codigoVhcrValidado,
                                        alerta = alerta
                                    });
                                }
                                else
                                {
                                    unchangedCount++;
                                }
                            }
                            catch (Exception ex)
                            {
                                transaction.Rollback(savepointName);
                                errorCount++;
                                results.Add(new
                                {
                                    id = det.Id,
                                    invoiceblid = det.InvoiceblId,
                                    codigo = det.Codigo,
                                    status = "error",
                                    message = ex.Message
                                });
                            }
                        }

                        await transaction.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        Console.WriteLine($"FATAL: {ex.Message}");
                        return StatusCode(500, new { message = $"Error grave. Transacción revertida: {ex.Message}" });
                    }
                }

                return Ok(new
                {
                    blName,
                    blId = blId.Value,
                    total = detalles.Count,
                    actualizados = updatedCount,
                    sin_cambios = unchangedCount,
                    errores = errorCount,
                    details = results
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"UNHANDLED: {ex.Message}");
            return StatusCode(500, new { message = $"Error interno del servidor: {ex.Message}" });
        }
    }

    /// <summary>
    /// Normaliza un código para comparación exacta: quita espacios y pasa a mayúsculas.
    /// </summary>
    private static string NormalizarCodigo(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        return codigo.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Busca un código del invoicebl en el mapa de códigos de la orden
    /// (que ya incluye codigo, code_new y codigovhcr de detalleordencompra).
    /// Devuelve si se encontró y la cantidad solicitada en la orden para ese código.
    /// </summary>
    private static (bool encontrado, long cantidad) BuscarEnMapa(Dictionary<string, long> mapaOrden, string codigo)
    {
        var key = NormalizarCodigo(codigo);
        if (key == null) return (false, 0);

        return mapaOrden.TryGetValue(key, out long cantidad)
            ? (true, cantidad)
            : (false, 0);
    }

    private class DetalleInvoiceblComparacion
    {
        public int Id { get; set; }
        public int InvoiceblId { get; set; }
        public string Codigo { get; set; }
        public string CodeNew { get; set; }
        public string CodigoVhcr { get; set; }
        public long Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Total { get; set; }
        public string Descripcion { get; set; }
        public string Chino { get; set; }
        public bool NoPerteneceOrden { get; set; }
        public bool ExcedeCantidad { get; set; }
        public string AlertaDetalle { get; set; }
        public bool CodigoValidado { get; set; }
        public bool CodeNewValidado { get; set; }
        public bool CodigoVhcrValidado { get; set; }
        public int? OrdenId { get; set; }
    }

    private async Task<int?> GetBlIdByName(NpgsqlConnection connection, string blName)
    {
        using var cmd = new NpgsqlCommand(
            "SELECT id FROM bl WHERE UPPER(TRIM(nombre)) = UPPER(TRIM(@blName)) LIMIT 1",
            connection);
        cmd.Parameters.AddWithValue("blName", blName);
        var result = await cmd.ExecuteScalarAsync();
        return result == null || result == DBNull.Value ? (int?)null : Convert.ToInt32(result);
    }



    // PATCH: api/invoicebl/sync-fechas-estados
    [HttpPatch("sync-fechas-estados")]
    public async Task<IActionResult> SyncFechasEstadosDesdeOracle([FromQuery] bool usarMapeoEstado = true)
    {
        // 1. Traer BLs desde Oracle (IMP_IMPORTAC, VOLUMEN = 1)
        List<BlOracleSync> blsOracle;
        try { blsOracle = await ObtenerBlsDesdeOracle(); }
        catch (Exception ex) { return StatusCode(500, new { message = $"Error consultando Oracle: {ex.Message}" }); }

        if (blsOracle.Count == 0)
            return Ok(new { message = "Oracle no devolvió BLs.", total = 0 });

        int estadosActualizados = 0, fechasInsertadas = 0, fechasActualizadas = 0;
        var noEncontrados = new List<string>();
        var errores = new List<object>();
        var detalle = new List<object>();

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var tx = await connection.BeginTransactionAsync();

        int i = 0;
        foreach (var bl in blsOracle)
        {
            // savepoint por fila: si una falla, no aborta toda la transacción
            string sp = $"sp_{i++}";
            await tx.SaveAsync(sp);
            try
            {
                if (string.IsNullOrWhiteSpace(bl.Bl))
                    throw new Exception("NUMEROBL vacío en Oracle.");

                // a) Ubicar el BL en Postgres por nombre
                int? blId = null;
                using (var cmdBl = new NpgsqlCommand(
                    "SELECT id FROM bl WHERE UPPER(TRIM(nombre)) = UPPER(TRIM(@nombre)) LIMIT 1",
                    connection, tx))
                {
                    cmdBl.Parameters.AddWithValue("nombre", bl.Bl);
                    var r = await cmdBl.ExecuteScalarAsync();
                    if (r != null && r != DBNull.Value) blId = Convert.ToInt32(r);
                }

                if (!blId.HasValue)
                {
                    noEncontrados.Add(bl.Bl);
                    await tx.RollbackAsync(sp);
                    continue;
                }

                // b) Actualizar estado del BL (COALESCE: si Oracle viene null, no lo borra)
                string estadoFinal = usarMapeoEstado ? MapearEstado(bl.Estado) : bl.Estado;
                using (var cmdEstado = new NpgsqlCommand(
                    "UPDATE bl SET estado = COALESCE(@estado, estado) WHERE id = @id", connection, tx))
                {
                    cmdEstado.Parameters.Add(new NpgsqlParameter("estado", DbType.String)
                    { Value = (object?)estadoFinal ?? DBNull.Value });
                    cmdEstado.Parameters.AddWithValue("id", blId.Value);
                    if (await cmdEstado.ExecuteNonQueryAsync() > 0) estadosActualizados++;
                }

                // c) Upsert de fechas en fechasbl (por idbl)
                int? fechasId = null;
                using (var cmdCheck = new NpgsqlCommand(
                    "SELECT id FROM fechasbl WHERE idbl = @idbl LIMIT 1", connection, tx))
                {
                    cmdCheck.Parameters.AddWithValue("idbl", blId.Value);
                    var r = await cmdCheck.ExecuteScalarAsync();
                    if (r != null && r != DBNull.Value) fechasId = Convert.ToInt32(r);
                }

                string accionFecha;
                if (fechasId.HasValue)
                {
                    using var cmdUpd = new NpgsqlCommand(@"
                    UPDATE fechasbl SET
                        fembarque = COALESCE(@fembarque, fembarque),
                        farrivop  = COALESCE(@farrivop,  farrivop)
                    WHERE idbl = @idbl", connection, tx);
                    cmdUpd.Parameters.Add(new NpgsqlParameter("fembarque", DbType.Date) { Value = (object?)bl.FechaEmbarque ?? DBNull.Value });
                    cmdUpd.Parameters.Add(new NpgsqlParameter("farrivop", DbType.Date) { Value = (object?)bl.FechaArribo ?? DBNull.Value });
                    cmdUpd.Parameters.AddWithValue("idbl", blId.Value);
                    await cmdUpd.ExecuteNonQueryAsync();
                    fechasActualizadas++;
                    accionFecha = "actualizada";
                }
                else
                {
                    using var cmdIns = new NpgsqlCommand(@"
                    INSERT INTO fechasbl (idbl, fembarque, farrivop)
                    VALUES (@idbl, @fembarque, @farrivop)", connection, tx);
                    cmdIns.Parameters.AddWithValue("idbl", blId.Value);
                    cmdIns.Parameters.Add(new NpgsqlParameter("fembarque", DbType.Date) { Value = (object?)bl.FechaEmbarque ?? DBNull.Value });
                    cmdIns.Parameters.Add(new NpgsqlParameter("farrivop", DbType.Date) { Value = (object?)bl.FechaArribo ?? DBNull.Value });
                    await cmdIns.ExecuteNonQueryAsync();
                    fechasInsertadas++;
                    accionFecha = "insertada";
                }

                await tx.ReleaseAsync(sp);
                detalle.Add(new
                {
                    bl = bl.Bl,
                    blId,
                    estado = estadoFinal,
                    fembarque = bl.FechaEmbarque,
                    farrivop = bl.FechaArribo,
                    fecha = accionFecha
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(sp);
                errores.Add(new { bl = bl.Bl, error = ex.Message });
            }
        }

        await tx.CommitAsync();

        return Ok(new
        {
            message = "Sincronización completada.",
            total_oracle = blsOracle.Count,
            estados_actualizados = estadosActualizados,
            fechas_insertadas = fechasInsertadas,
            fechas_actualizadas = fechasActualizadas,
            no_encontrados = new { total = noEncontrados.Count, bls = noEncontrados },
            errores = new { total = errores.Count, detalle = errores },
            detalle
        });
    }

    // ─── Helpers para la sincronización de BLs desde Oracle ──────────────────────

    private async Task<List<BlOracleSync>> ObtenerBlsDesdeOracle()
    {
        var lista = new List<BlOracleSync>();
        const string sql = @"
        SELECT IM.NUMEROBL     AS BL,
               IM.FECHBL       AS FECHA_EMBARQUE,
               IM.FECHLLEG     AS FECHA_ARRIBO,
               IM.PROV_CEDURUC AS PROVEEDOR_ID,
               PR.NOMBRE       AS PROVEEDOR,
               IM.ESIM_ESTADO  AS ESTADO
        FROM IMP_IMPORTAC IM
        JOIN GEN_PROVEEDOR PR
          ON (PR.CEDURUC = IM.PROV_CEDURUC AND PR.CMPN_COMPANIA = IM.PROV_COMPANIA)
       ";

        using var conn = new OracleConnection(_oracleConnectionString);
        await conn.OpenAsync();
        using var cmd = new OracleCommand(sql, conn) { CommandTimeout = 120 };
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new BlOracleSync
            {
                Bl = reader["BL"]?.ToString()?.Trim(),
                FechaEmbarque = reader["FECHA_EMBARQUE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["FECHA_EMBARQUE"]).Date,
                FechaArribo = reader["FECHA_ARRIBO"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["FECHA_ARRIBO"]).Date,
                Estado = reader["ESTADO"]?.ToString()?.Trim(),
                ProveedorId = reader["PROVEEDOR_ID"]?.ToString()?.Trim(),
                Proveedor = reader["PROVEEDOR"]?.ToString()?.Trim()
            });
        }
        return lista;
    }

    // Catálogo de ESIM_ESTADO:
    //   ET → Tránsito | PL y LQ → Liquidado
    // "Transito" sin tilde para que cuadre con el default de GetOrCreateBlId.
    private static readonly Dictionary<string, string> MapaEstadosBl =
        new(StringComparer.OrdinalIgnoreCase)
    {
    { "ET", "Transito" },
    { "PL", "Liquidado" },
    { "LQ", "Liquidado" },
    };

    private static string MapearEstado(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        codigo = codigo.Trim();
        return MapaEstadosBl.TryGetValue(codigo, out var v) ? v : codigo;
    }

    public class BlOracleSync
    {
        public string Bl { get; set; }
        public DateTime? FechaEmbarque { get; set; }
        public DateTime? FechaArribo { get; set; }
        public string Estado { get; set; }
        public string ProveedorId { get; set; }
        public string Proveedor { get; set; }
    }

    private async Task<(bool noPertenece, bool excedeCantidad, string alerta, bool esActualizacion)>
    UpsertDetalleInvoiceblAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx,
        int invoiceBlId, int ordenId,
        DetalleInvoicebl1 detalle,
        string codeNew, string codigoVhcr,
        bool codigoValidado, bool codeNewValidado, bool codigoVhcrValidado)
    {
        string codigo = detalle.Codigo;
        int cantidadNueva = detalle.Cantidad;
        decimal fobNuevo = detalle.Precio_Unitario;

        // ── 1. ¿El código pertenece a esta orden en detalleordencompra? ───────────
        var cmdOrden = new NpgsqlCommand(@"
        SELECT cantidad
        FROM detalleordencompra
        WHERE orden_id = @ordenId
          AND UPPER(TRIM(codigo)) = UPPER(TRIM(@codigo))
        LIMIT 1",
            conn, tx);
        cmdOrden.Parameters.AddWithValue("ordenId", ordenId);
        cmdOrden.Parameters.AddWithValue("codigo", codigo ?? string.Empty);

        var cantSolObj = await cmdOrden.ExecuteScalarAsync();
        bool noPertenece = cantSolObj == null || cantSolObj == DBNull.Value;
        int cantSolicitada = noPertenece ? 0 : Convert.ToInt32(cantSolObj);

        // ── 2. ¿Ya existe una fila en detalleinvoicebl para código + orden? ───────
        //    Busca por todas las invoices ligadas a la misma orden
        var cmdExiste = new NpgsqlCommand(@"
        SELECT d.id, d.cantidad, d.precio_unitario
        FROM detalleinvoicebl d
        INNER JOIN invoicebl i ON i.id = d.invoiceblid
        WHERE i.ordenid = @ordenId
          AND UPPER(TRIM(d.codigo)) = UPPER(TRIM(@codigo))
        LIMIT 1",
            conn, tx);
        cmdExiste.Parameters.AddWithValue("ordenId", ordenId);
        cmdExiste.Parameters.AddWithValue("codigo", codigo ?? string.Empty);

        int? existingId = null;
        int cantExistente = 0;
        decimal fobExistente = 0m;
        bool esActualizacion = false;

        using (var reader = await cmdExiste.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                existingId = reader.GetInt32(0);
                cantExistente = Convert.ToInt32(reader.GetValue(1));
                fobExistente = Convert.ToDecimal(reader.GetValue(2));
                esActualizacion = true;
            }
        }

        // ── 3. Calcular valores consolidados ──────────────────────────────────────
        int cantTotal = cantExistente + cantidadNueva;
        decimal fobPromedio = cantTotal > 0
            ? Math.Round((cantExistente * fobExistente + cantidadNueva * fobNuevo) / cantTotal, 4)
            : fobNuevo;
        decimal totalNuevo = Math.Round(cantTotal * fobPromedio, 4);

        // ── 4. Validar exceso ─────────────────────────────────────────────────────
        bool excedeCantidad = !noPertenece && cantTotal > cantSolicitada;
        string alerta = noPertenece
            ? $"Código '{codigo}' no pertenece a la orden {ordenId}."
            : excedeCantidad
                ? $"Excede cantidad: solicitado={cantSolicitada}, " +
                  $"existente={cantExistente}, nueva={cantidadNueva}, total={cantTotal}."
                : null;

        // ── 5. UPDATE si existe / INSERT si es nuevo ──────────────────────────────
        if (esActualizacion)
        {
            var cmdUpdate = new NpgsqlCommand(@"
            UPDATE detalleinvoicebl SET
                cantidad             = @cantTotal,
                precio_unitario      = @fobPromedio,
                total                = @totalNuevo,
                code_new             = COALESCE(NULLIF(@codeNew,    ''), code_new),
                codigovhcr           = COALESCE(NULLIF(@codigoVhcr, ''), codigovhcr),
                codigo_validado      = codigo_validado      OR @codigoValidado,
                code_new_validado    = code_new_validado    OR @codeNewValidado,
                codigovhcr_validado  = codigovhcr_validado  OR @codigoVhcrValidado,
                no_pertenece_orden   = @noPertenece,
                excede_cantidad      = @excedeCantidad,
                alerta_detalle       = @alerta
            WHERE id = @id",
                conn, tx);

            cmdUpdate.Parameters.AddWithValue("cantTotal", cantTotal);
            cmdUpdate.Parameters.AddWithValue("fobPromedio", fobPromedio);
            cmdUpdate.Parameters.AddWithValue("totalNuevo", totalNuevo);
            cmdUpdate.Parameters.AddWithValue("codeNew", string.IsNullOrWhiteSpace(codeNew) ? string.Empty : codeNew);
            cmdUpdate.Parameters.AddWithValue("codigoVhcr", string.IsNullOrWhiteSpace(codigoVhcr) ? string.Empty : codigoVhcr);
            cmdUpdate.Parameters.AddWithValue("codigoValidado", codigoValidado);
            cmdUpdate.Parameters.AddWithValue("codeNewValidado", codeNewValidado);
            cmdUpdate.Parameters.AddWithValue("codigoVhcrValidado", codigoVhcrValidado);
            cmdUpdate.Parameters.AddWithValue("noPertenece", noPertenece);
            cmdUpdate.Parameters.AddWithValue("excedeCantidad", excedeCantidad);
            cmdUpdate.Parameters.AddWithValue("alerta", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);
            cmdUpdate.Parameters.AddWithValue("id", existingId!.Value);

            await cmdUpdate.ExecuteNonQueryAsync();
        }
        else
        {
            var cmdInsert = new NpgsqlCommand(@"
            INSERT INTO detalleinvoicebl
                (invoiceblid, producto_id, codigo, descripcion, chino,
                 cantidad, precio_unitario, total,
                 code_new, codigovhcr,
                 codigo_validado, code_new_validado, codigovhcr_validado,
                 no_pertenece_orden, excede_cantidad, alerta_detalle)
            VALUES
                (@invoiceblid, @producto_id, @codigo, @descripcion, @chino,
                 @cantidad, @precio_unitario, @total,
                 @code_new, @codigovhcr,
                 @codigo_validado, @code_new_validado, @codigovhcr_validado,
                 @no_pertenece_orden, @excede_cantidad, @alerta_detalle)",
                conn, tx);

            cmdInsert.Parameters.AddWithValue("invoiceblid", detalle.InvoiceblId);
            cmdInsert.Parameters.AddWithValue("producto_id", detalle.Producto_Id ?? (object)DBNull.Value);
            cmdInsert.Parameters.AddWithValue("codigo", detalle.Codigo ?? (object)DBNull.Value);
            cmdInsert.Parameters.AddWithValue("descripcion", detalle.Descripcion ?? (object)DBNull.Value);
            cmdInsert.Parameters.AddWithValue("chino", detalle.Chino ?? (object)DBNull.Value);
            cmdInsert.Parameters.AddWithValue("cantidad", cantTotal);
            cmdInsert.Parameters.AddWithValue("precio_unitario", fobPromedio);
            cmdInsert.Parameters.AddWithValue("total", totalNuevo);
            cmdInsert.Parameters.AddWithValue("code_new", string.IsNullOrWhiteSpace(codeNew) ? DBNull.Value : (object)codeNew);
            cmdInsert.Parameters.AddWithValue("codigovhcr", string.IsNullOrWhiteSpace(codigoVhcr) ? DBNull.Value : (object)codigoVhcr);
            cmdInsert.Parameters.AddWithValue("codigo_validado", codigoValidado);
            cmdInsert.Parameters.AddWithValue("code_new_validado", codeNewValidado);
            cmdInsert.Parameters.AddWithValue("codigovhcr_validado", codigoVhcrValidado);
            cmdInsert.Parameters.AddWithValue("no_pertenece_orden", noPertenece);
            cmdInsert.Parameters.AddWithValue("excede_cantidad", excedeCantidad);
            cmdInsert.Parameters.AddWithValue("alerta_detalle", string.IsNullOrEmpty(alerta) ? DBNull.Value : (object)alerta);

            await cmdInsert.ExecuteNonQueryAsync();
        }

        return (noPertenece, excedeCantidad, alerta, esActualizacion);
    }

    // Método auxiliar para el parsing correcto de números
    private static decimal ParseDecimalWithProperFormat(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0m;

        // Limpiar el valor: remover espacios en blanco
        value = value.Trim();

        // Si el valor contiene tanto punto como coma, determinar cuál es el separador decimal
        if (value.Contains('.') && value.Contains(','))
        {
            // El último separador es el decimal, el anterior es de miles
            int lastCommaIndex = value.LastIndexOf(',');
            int lastDotIndex = value.LastIndexOf('.');

            if (lastCommaIndex > lastDotIndex)
            {
                // La coma es el separador decimal: 1.234,56
                value = value.Replace(".", "").Replace(",", ".");
            }
            else
            {
                // El punto es el separador decimal: 1,234.56
                value = value.Replace(",", "");
            }
        }
        else if (value.Contains(','))
        {
            // Solo contiene comas
            // Determinar si es separador de miles o decimal basado en la posición
            var commaCount = value.Count(c => c == ',');
            var lastCommaIndex = value.LastIndexOf(',');
            var digitsAfterComma = value.Length - lastCommaIndex - 1;

            if (commaCount > 1 || digitsAfterComma > 3)
            {
                // Es separador de miles, remover todas las comas
                value = value.Replace(",", "");
            }
            else
            {
                // Es separador decimal
                value = value.Replace(",", ".");
            }
        }

        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal result) ? result : 0m;
    }
    // --- Helper Method: Get or Create BL ID ---
    // Maps Excel "BL" column to bl.nombre
    private async Task<int?> GetOrCreateBlId(NpgsqlConnection connection, NpgsqlTransaction transaction, string blName)
    {
        // 1. Try to find existing BL by name
        using (var command = new NpgsqlCommand("SELECT id FROM bl WHERE nombre = @nombre", connection, transaction))
        {
            command.Parameters.AddWithValue("nombre", blName);
            var result = await command.ExecuteScalarAsync();
            if (result != null && result != DBNull.Value)
            {
                return Convert.ToInt32(result);
            }
        }

        // 2. If not found, insert a new BL and return its ID
        using (var command = new NpgsqlCommand("INSERT INTO bl (nombre, estado) VALUES (@nombre, @estado) RETURNING id", connection, transaction))
        {
            command.Parameters.AddWithValue("nombre", blName);
            command.Parameters.AddWithValue("estado", "Transito"); // Default state for a new BL
            var newId = await command.ExecuteScalarAsync();
            if (newId != null && newId != DBNull.Value)
            {
                return Convert.ToInt32(newId);
            }
        }
        return null; // Should ideally not be reached if insertion is successful
    }

    // --- Helper Method: Get OrdenCompra ID ---
    // Maps Excel "OR PI" column (via 'invoicen' lookup) to ordenescompra.orden_id
    private async Task<int?> GetOrdenCompraId(NpgsqlConnection connection, NpgsqlTransaction transaction, string invoicen)
    {
        // Use LIKE with wildcards as requested. LIMIT 1 to get one if multiple match.
        using (var command = new NpgsqlCommand("SELECT orden_id FROM ordenescompra WHERE invoicen LIKE @invoicen LIMIT 1", connection, transaction))
        {
            command.Parameters.AddWithValue("invoicen", $"%{invoicen}%"); // Search for 'invoicen' containing the Excel value
            var result = await command.ExecuteScalarAsync();
            if (result != null && result != DBNull.Value)
            {
                return Convert.ToInt32(result);
            }
        }
        return null; // OrdenCompra not found
    }

    // --- Helper Method: Get or Create InvoiceBL ID ---
    // Maps Excel "REF." column to invoicebl.invoicebl (name), and uses found OrdenId and BlId

    /*private async Task<int> GetOrCreateInvoiceblId(NpgsqlConnection connection, NpgsqlTransaction transaction, string invoiceblRef, int ordenId, int blId)
    {
        int? invoiceblId = null;

        // 1. Try to find an existing InvoiceBL based on a unique combination
        // (invoicebl name from Excel, linked orden_id, and linked bl_id)
        using (var command = new NpgsqlCommand("SELECT id FROM invoicebl WHERE invoicebl = @invoiceblRef AND ordenid = @ordenId AND idbl = @blId", connection, transaction))
        {
            command.Parameters.AddWithValue("invoiceblRef", invoiceblRef);
            command.Parameters.AddWithValue("ordenId", ordenId);
            command.Parameters.AddWithValue("blId", blId);
            var result = await command.ExecuteScalarAsync();
            if (result != null && result != DBNull.Value)
            {
                invoiceblId = Convert.ToInt32(result);
            }
        }

        // 2. If no existing InvoiceBL found, insert a new one
        if (!invoiceblId.HasValue)
        {
            // First, retrieve the 'bl.nombre' as the 'invoicebl.bl' column expects the BL's name string
            string blNameFromDb;
            using (var blCommand = new NpgsqlCommand("SELECT nombre FROM bl WHERE id = @id", connection, transaction))
            {
                blCommand.Parameters.AddWithValue("id", blId);
                blNameFromDb = (await blCommand.ExecuteScalarAsync())?.ToString();
                if (string.IsNullOrWhiteSpace(blNameFromDb))
                {
                    throw new Exception($"Error interno: No se encontró el nombre del BL para el ID {blId} al intentar crear un InvoiceBL. La base de datos podría estar inconsistente.");
                }
            }

            using (var command = new NpgsqlCommand(
                "INSERT INTO invoicebl (ordenid, invoicebl, bl, contenedor, liquidacion, estado, idbl) " +
                "VALUES (@ordenid, @invoicebl_name, @bl_name, @contenedor, @liquidacion, @estado, @idbl) RETURNING id",
                connection, transaction))
            {
                command.Parameters.AddWithValue("ordenid", ordenId);
                command.Parameters.AddWithValue("invoicebl_name", invoiceblRef); // This is the Excel "REF." value
                command.Parameters.AddWithValue("bl_name", blNameFromDb); // The name of the BL, not its ID
                command.Parameters.AddWithValue("contenedor", DBNull.Value); // Default to NULL or populate from Excel if available
                command.Parameters.AddWithValue("liquidacion", DBNull.Value); // Default to NULL or populate from Excel if available
                command.Parameters.AddWithValue("estado", "Pendiente"); // Default status for new InvoiceBL
                command.Parameters.AddWithValue("idbl", blId); // The actual foreign key to the 'bl' table

                var newInvoiceBlId = await command.ExecuteScalarAsync();
                if (newInvoiceBlId == null || newInvoiceBlId == DBNull.Value)
                {
                    throw new Exception("No se pudo insertar el nuevo InvoiceBL.");
                }
                invoiceblId = Convert.ToInt32(newInvoiceBlId);
            }
        }
        return invoiceblId.Value;
    }
   */
    public class DetalleInvoicebl1
    {
        public int Id { get; set; }
        public int InvoiceblId { get; set; }
        public int? Producto_Id { get; set; } // Nullable, as it's not in Excel and can be DBNull
        public string Codigo { get; set; }
        public string Descripcion { get; set; } // Maps to DESCRIPCION ESPAÑOL
        public string Chino { get; set; }
        public int Cantidad { get; set; } // Maps to QTY
        public decimal Precio_Unitario { get; set; } // Maps to UNIT FOB
        public decimal Total { get; set; } // Maps to TOTAL FOB
    }

    public class Invoicebl
    {
        public int Id { get; set; }
        public int InvoiceblId { get; set; }
        public int? Producto_Id { get; set; } // Nullable, as it's not in excel and can be DBNull
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string Chino { get; set; }
        public int Cantidad { get; set; }
        public decimal Precio_Unitario { get; set; }
        public decimal Total { get; set; }
    }

    public class OrdenCompra
    {
        public int Orden_Id { get; set; }
        public string Invoicen { get; set; }
        public int? Idcotizacion { get; set; }
        public string Estado { get; set; }
    }

    public class Bl
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Estado { get; set; }
    }
}