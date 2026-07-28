using Microsoft.AspNetCore.Mvc;
using Npgsql;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExtraccionBodController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string estado = null,
            [FromQuery] string agencia = null,
            [FromQuery] string codigo = null)
        {
            var result = new List<ExtraccionBod>();

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"SELECT * FROM extraccion_bod WHERE 1=1";
            if (!string.IsNullOrEmpty(estado)) query += " AND estado = @estado";
            if (!string.IsNullOrEmpty(agencia)) query += " AND agencia = @agencia";
            if (!string.IsNullOrEmpty(codigo)) query += " AND codigo ILIKE @codigo";

            await using var command = new NpgsqlCommand(query, connection);
            if (!string.IsNullOrEmpty(estado)) command.Parameters.AddWithValue("@estado", estado);
            if (!string.IsNullOrEmpty(agencia)) command.Parameters.AddWithValue("@agencia", agencia);
            if (!string.IsNullOrEmpty(codigo)) command.Parameters.AddWithValue("@codigo", $"%{codigo}%");

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new ExtraccionBod
                {
                    Id = reader.GetInt32(0),
                    Codigo = reader.GetString(1),
                    Articulo = reader.GetString(2),
                    Cantidad = reader.GetInt32(3),
                    Conjunto = reader.IsDBNull(4) ? null : reader.GetString(4),
                    CodigoConjunto = reader.IsDBNull(5) ? null : reader.GetString(5),
                    FechaExtraccion = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                    Agencia = reader.IsDBNull(7) ? null : reader.GetString(7),
                    RequisicionReversion = reader.IsDBNull(8) ? null : reader.GetString(8),
                    AjusteJimmy = reader.IsDBNull(9) ? null : reader.GetString(9),
                    Cliente = reader.IsDBNull(10) ? null : reader.GetString(10),
                    OtPrefacturaProforma = reader.IsDBNull(11) ? null : reader.GetString(11),
                    SolicitadoPor = reader.IsDBNull(12) ? null : reader.GetString(12),
                    FechaDevolucion = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
                    Reservado = reader.IsDBNull(14) ? null : reader.GetString(14),
                    Ajuste = reader.IsDBNull(15) ? null : reader.GetString(15),
                    CodigoEstado = reader.IsDBNull(16) ? null : reader.GetString(16),
                    Estado = reader.IsDBNull(17) ? null : reader.GetString(17),
                    Observacion = reader.IsDBNull(18) ? null : reader.GetString(18),
                    Proveedor = reader.IsDBNull(19) ? null : reader.GetString(19),
                    Stock = reader.IsDBNull(20) ? null : reader.GetString(20)
                });
            }

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "SELECT * FROM extraccion_bod WHERE id = @id", connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return NotFound();

            var bod = new ExtraccionBod
            {
                Id = reader.GetInt32(0),
                Codigo = reader.GetString(1),
                Articulo = reader.GetString(2),
                Cantidad = reader.GetInt32(3),
                Conjunto = reader.IsDBNull(4) ? null : reader.GetString(4),
                CodigoConjunto = reader.IsDBNull(5) ? null : reader.GetString(5),
                FechaExtraccion = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                Agencia = reader.IsDBNull(7) ? null : reader.GetString(7),
                RequisicionReversion = reader.IsDBNull(8) ? null : reader.GetString(8),
                AjusteJimmy = reader.IsDBNull(9) ? null : reader.GetString(9),
                Cliente = reader.IsDBNull(10) ? null : reader.GetString(10),
                OtPrefacturaProforma = reader.IsDBNull(11) ? null : reader.GetString(11),
                SolicitadoPor = reader.IsDBNull(12) ? null : reader.GetString(12),
                FechaDevolucion = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
                Reservado = reader.IsDBNull(14) ? null : reader.GetString(14),
                Ajuste = reader.IsDBNull(15) ? null : reader.GetString(15),
                CodigoEstado = reader.IsDBNull(16) ? null : reader.GetString(16),
                Estado = reader.IsDBNull(17) ? null : reader.GetString(17),
                Observacion = reader.IsDBNull(18) ? null : reader.GetString(18),
                Proveedor = reader.IsDBNull(19) ? null : reader.GetString(19),
                Stock = reader.IsDBNull(20) ? null : reader.GetString(20)
            };

            return Ok(bod);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ExtraccionBod bod)
        {
            if (bod == null) return BadRequest("Datos inválidos");

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(@"
                INSERT INTO extraccion_bod (
                    codigo, articulo, cantidad, conjunto, codigo_conjunto, fecha_extraccion, agencia,
                    requisicion_reversion, ajuste_jimmy, cliente, ot_prefactura_proforma, solicitado_por,
                    fecha_devolucion, reservado, ajuste, codigo_estado, estado, observacion, proveedor, stock)
                VALUES (
                    @codigo, @articulo, @cantidad, @conjunto, @codigo_conjunto, @fecha_extraccion, @agencia,
                    @requisicion_reversion, @ajuste_jimmy, @cliente, @ot_prefactura_proforma, @solicitado_por,
                    @fecha_devolucion, @reservado, @ajuste, @codigo_estado, @estado, @observacion, @proveedor, @stock)
                RETURNING id;", connection);

            command.Parameters.AddWithValue("@codigo", bod.Codigo);
            command.Parameters.AddWithValue("@articulo", bod.Articulo);
            command.Parameters.AddWithValue("@cantidad", bod.Cantidad);
            command.Parameters.AddWithValue("@conjunto", bod.Conjunto ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@codigo_conjunto", bod.CodigoConjunto ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_extraccion", bod.FechaExtraccion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@agencia", bod.Agencia ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@requisicion_reversion", bod.RequisicionReversion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ajuste_jimmy", bod.AjusteJimmy ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@cliente", bod.Cliente ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ot_prefactura_proforma", bod.OtPrefacturaProforma ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@solicitado_por", bod.SolicitadoPor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_devolucion", bod.FechaDevolucion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@reservado", bod.Reservado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ajuste", bod.Ajuste ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@codigo_estado", bod.CodigoEstado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@estado", bod.Estado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@observacion", bod.Observacion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@proveedor", bod.Proveedor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@stock", bod.Stock ?? (object)DBNull.Value);

            var newId = await command.ExecuteScalarAsync();
            bod.Id = (int)newId;

            return CreatedAtAction(nameof(GetById), new { id = bod.Id }, bod);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ExtraccionBod bod)
        {
            if (bod == null) return BadRequest("Datos inválidos");

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(@"
        UPDATE extraccion_bod SET
            codigo                 = @codigo,
            articulo               = @articulo,
            cantidad               = @cantidad,
            conjunto               = @conjunto,
            codigo_conjunto        = @codigo_conjunto,
            fecha_extraccion       = @fecha_extraccion,
            agencia                = @agencia,
            requisicion_reversion  = @requisicion_reversion,
            ajuste_jimmy           = @ajuste_jimmy,
            cliente                = @cliente,
            ot_prefactura_proforma = @ot_prefactura_proforma,
            solicitado_por         = @solicitado_por,
            fecha_devolucion       = @fecha_devolucion,
            reservado              = @reservado,
            ajuste                 = @ajuste,
            codigo_estado          = @codigo_estado,
            estado                 = @estado,
            observacion            = @observacion,
            proveedor              = @proveedor,
            stock                  = @stock
        WHERE id = @id;", connection);

            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@codigo", bod.Codigo);
            command.Parameters.AddWithValue("@articulo", bod.Articulo);
            command.Parameters.AddWithValue("@cantidad", bod.Cantidad);
            command.Parameters.AddWithValue("@conjunto", bod.Conjunto ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@codigo_conjunto", bod.CodigoConjunto ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_extraccion", bod.FechaExtraccion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@agencia", bod.Agencia ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@requisicion_reversion", bod.RequisicionReversion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ajuste_jimmy", bod.AjusteJimmy ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@cliente", bod.Cliente ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ot_prefactura_proforma", bod.OtPrefacturaProforma ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@solicitado_por", bod.SolicitadoPor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_devolucion", bod.FechaDevolucion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@reservado", bod.Reservado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ajuste", bod.Ajuste ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@codigo_estado", bod.CodigoEstado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@estado", bod.Estado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@observacion", bod.Observacion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@proveedor", bod.Proveedor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@stock", bod.Stock ?? (object)DBNull.Value);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
                return NotFound(new { mensaje = $"No se encontró el registro con id {id}", id });

            return Ok(new { mensaje = "Registro actualizado correctamente", id });
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarPorCodigo([FromQuery] string codigo)
        {
            if (string.IsNullOrEmpty(codigo))
                return BadRequest("El código es requerido");

            var result = new List<object>();

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "SELECT codigo_conjunto, conjunto, cantidad FROM extraccion_bod WHERE codigo_conjunto ILIKE @codigo", connection);
            command.Parameters.AddWithValue("@codigo", $"%{codigo}%");

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new
                {
                    Codigo = reader.GetString(0),
                    Articulo = reader.GetString(1),
                    Cantidad = reader.GetInt32(2)
                });
            }

            if (!result.Any())
                return NotFound(new { mensaje = $"No se encontraron registros con el código '{codigo}'" });

            return Ok(result);
        }

        [HttpPost("upload-excel")]
        public async Task<IActionResult> UploadExcel(IFormFile excelFile)
        {
            if (excelFile == null || excelFile.Length == 0)
                return BadRequest("No se ha proporcionado ningún archivo");

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");

            var lista = new List<ExtraccionBod>();

            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
            using var package = new ExcelPackage(excelFile.OpenReadStream());
            var worksheet = package.Workbook.Worksheets[0];
            var rowCount = worksheet.Dimension?.Rows ?? 0;

            if (rowCount <= 1) return BadRequest("El archivo no contiene datos válidos");

            for (int row = 2; row <= rowCount; row++)
            {
                var codigo = worksheet.Cells[row, 1].Text?.Trim();
                var articulo = worksheet.Cells[row, 2].Text?.Trim();
                if (string.IsNullOrEmpty(codigo) || string.IsNullOrEmpty(articulo)) continue;

                var bod = new ExtraccionBod
                {
                    Codigo = codigo,
                    Articulo = articulo,
                    Cantidad = int.TryParse(worksheet.Cells[row, 3].Text, out var c) ? c : 1,
                    Conjunto = worksheet.Cells[row, 4].Text?.Trim(),
                    CodigoConjunto = worksheet.Cells[row, 5].Text?.Trim(),
                    FechaExtraccion = DateTime.TryParse(worksheet.Cells[row, 6].Text, out var fd) ? fd : null,
                    Agencia = worksheet.Cells[row, 7].Text?.Trim(),
                    RequisicionReversion = worksheet.Cells[row, 8].Text?.Trim(),
                    AjusteJimmy = worksheet.Cells[row, 9].Text?.Trim(),
                    Cliente = worksheet.Cells[row, 10].Text?.Trim(),
                    OtPrefacturaProforma = worksheet.Cells[row, 11].Text?.Trim(),
                    SolicitadoPor = worksheet.Cells[row, 12].Text?.Trim(),
                    FechaDevolucion = DateTime.TryParse(worksheet.Cells[row, 13].Text, out var fdd) ? fdd : null,
                    Reservado = worksheet.Cells[row, 14].Text?.Trim(),
                    Ajuste = worksheet.Cells[row, 15].Text?.Trim(),
                    CodigoEstado = worksheet.Cells[row, 16].Text?.Trim(),
                    Estado = worksheet.Cells[row, 17].Text?.Trim(),
                    Observacion = worksheet.Cells[row, 18].Text?.Trim(),
                    Proveedor = worksheet.Cells[row, 19].Text?.Trim(),
                    Stock = worksheet.Cells[row, 20].Text?.Trim()
                };
                lista.Add(bod);
            }

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            foreach (var bod in lista)
            {
                await using var cmd = new NpgsqlCommand(@"
                    INSERT INTO extraccion_bod (
                        codigo, articulo, cantidad, conjunto, codigo_conjunto, fecha_extraccion, agencia,
                        requisicion_reversion, ajuste_jimmy, cliente, ot_prefactura_proforma, solicitado_por,
                        fecha_devolucion, reservado, ajuste, codigo_estado, estado, observacion, proveedor, stock)
                    VALUES (
                        @codigo, @articulo, @cantidad, @conjunto, @codigo_conjunto, @fecha_extraccion, @agencia,
                        @requisicion_reversion, @ajuste_jimmy, @cliente, @ot_prefactura_proforma, @solicitado_por,
                        @fecha_devolucion, @reservado, @ajuste, @codigo_estado, @estado, @observacion, @proveedor, @stock)
                    ON CONFLICT DO NOTHING;", connection, transaction);

                cmd.Parameters.AddWithValue("@codigo", bod.Codigo);
                cmd.Parameters.AddWithValue("@articulo", bod.Articulo);
                cmd.Parameters.AddWithValue("@cantidad", bod.Cantidad);
                cmd.Parameters.AddWithValue("@conjunto", bod.Conjunto ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@codigo_conjunto", bod.CodigoConjunto ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@fecha_extraccion", bod.FechaExtraccion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@agencia", bod.Agencia ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@requisicion_reversion", bod.RequisicionReversion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ajuste_jimmy", bod.AjusteJimmy ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@cliente", bod.Cliente ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ot_prefactura_proforma", bod.OtPrefacturaProforma ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@solicitado_por", bod.SolicitadoPor ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@fecha_devolucion", bod.FechaDevolucion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@reservado", bod.Reservado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ajuste", bod.Ajuste ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@codigo_estado", bod.CodigoEstado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@estado", bod.Estado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@observacion", bod.Observacion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@proveedor", bod.Proveedor ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@stock", bod.Stock ?? (object)DBNull.Value);

                await cmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return Ok(new { message = $"{lista.Count} registros importados correctamente" });
        }


        [HttpGet("download-excel")]
        public async Task<IActionResult> DownloadExcel([FromQuery] string estado = null)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"SELECT * FROM extraccion_bod WHERE 1=1";
            if (!string.IsNullOrEmpty(estado)) query += " AND estado = @estado";

            await using var command = new NpgsqlCommand(query, connection);
            if (!string.IsNullOrEmpty(estado)) command.Parameters.AddWithValue("@estado", estado);

            await using var reader = await command.ExecuteReaderAsync();
            var lista = new List<ExtraccionBod>();
            while (await reader.ReadAsync())
            {
                lista.Add(new ExtraccionBod
                {
                    Codigo = reader.GetString(1),
                    Articulo = reader.GetString(2),
                    Cantidad = reader.GetInt32(3),
                    Conjunto = reader.IsDBNull(4) ? null : reader.GetString(4),
                    CodigoConjunto = reader.IsDBNull(5) ? null : reader.GetString(5),
                    FechaExtraccion = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                    Agencia = reader.IsDBNull(7) ? null : reader.GetString(7),
                    RequisicionReversion = reader.IsDBNull(8) ? null : reader.GetString(8),
                    AjusteJimmy = reader.IsDBNull(9) ? null : reader.GetString(9),
                    Cliente = reader.IsDBNull(10) ? null : reader.GetString(10),
                    OtPrefacturaProforma = reader.IsDBNull(11) ? null : reader.GetString(11),
                    SolicitadoPor = reader.IsDBNull(12) ? null : reader.GetString(12),
                    FechaDevolucion = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
                    Reservado = reader.IsDBNull(14) ? null : reader.GetString(14),
                    Ajuste = reader.IsDBNull(15) ? null : reader.GetString(15),
                    CodigoEstado = reader.IsDBNull(16) ? null : reader.GetString(16),
                    Estado = reader.IsDBNull(17) ? null : reader.GetString(17),
                    Observacion = reader.IsDBNull(18) ? null : reader.GetString(18),
                    Proveedor = reader.IsDBNull(19) ? null : reader.GetString(19),
                    Stock = reader.IsDBNull(20) ? null : reader.GetString(20)
                });
            }

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("ExtraccionBod");
            ws.Cells["A1"].LoadFromCollection(lista, PrintHeaders: true);
            for (int i = 1; i <= 20; i++) ws.Column(i).AutoFit();

            var stream = new MemoryStream();
            package.SaveAs(stream);
            stream.Position = 0;

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "extraccion_bod.xlsx");
        }
  
    
    }

    public class ExtraccionBod
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Articulo { get; set; }
        public int Cantidad { get; set; }
        public string Conjunto { get; set; }
        public string CodigoConjunto { get; set; }
        public DateTime? FechaExtraccion { get; set; }
        public string Agencia { get; set; }
        public string? RequisicionReversion { get; set; }
        public string? AjusteJimmy { get; set; }
        public string? Cliente { get; set; }
        public string? OtPrefacturaProforma { get; set; }
        public string? SolicitadoPor { get; set; }
        public DateTime? FechaDevolucion { get; set; }
        public string? Reservado { get; set; }
        public string? Ajuste { get; set; }
        public string? CodigoEstado { get; set; }
        public string Estado { get; set; }
        public string? Observacion { get; set; }
        public string? Proveedor { get; set; }
        public string? Stock { get; set; }
    }
}