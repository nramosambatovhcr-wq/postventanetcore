using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models;
using OfficeOpenXml;
using System.IO;
using System.Linq;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExtraccionRepuestosController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string estado = null, [FromQuery] string agencia = null)
        {
            var result = new List<ExtraccionRepuesto>();

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = @"SELECT * FROM extraccion_repuestos WHERE 1=1";
            if (!string.IsNullOrEmpty(estado))
                query += " AND estado = @estado";
            if (!string.IsNullOrEmpty(agencia))
                query += " AND agencia = @agencia";

            await using var command = new NpgsqlCommand(query, connection);
            if (!string.IsNullOrEmpty(estado)) command.Parameters.AddWithValue("@estado", estado);
            if (!string.IsNullOrEmpty(agencia)) command.Parameters.AddWithValue("@agencia", agencia);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new ExtraccionRepuesto
                {
                    Id = reader.GetInt32(0),
                    Codigo = reader.GetString(1),
                    Articulo = reader.GetString(2),
                    Cantidad = reader.GetInt32(3),
                    ConjuntoUnidad = reader.GetString(4),
                    Vin = reader.IsDBNull(5) ? null : reader.GetString(5),
                    FechaExtraccion = reader.GetDateTime(6),
                    Agencia = reader.GetString(7),
                    AjusteJymmy = reader.IsDBNull(8) ? null : reader.GetString(8),
                    Cliente = reader.IsDBNull(9) ? null : reader.GetString(9),
                    OtPrefacturaProforma = reader.IsDBNull(10) ? null : reader.GetString(10),
                    SolicitadoPor = reader.IsDBNull(11) ? null : reader.GetString(11),
                    FechaDevolucion = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                    Reservado = reader.IsDBNull(13) ? null : reader.GetString(13),
                    Estado = reader.GetString(14),
                    Observacion = reader.IsDBNull(15) ? null : reader.GetString(15)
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
                "SELECT * FROM extraccion_repuestos WHERE id = @id", connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound();

            var repuesto = new ExtraccionRepuesto
            {
                Id = reader.GetInt32(0),
                Codigo = reader.GetString(1),
                Articulo = reader.GetString(2),
                Cantidad = reader.GetInt32(3),
                ConjuntoUnidad = reader.GetString(4),
                Vin = reader.IsDBNull(5) ? null : reader.GetString(5),
                FechaExtraccion = reader.GetDateTime(6),
                Agencia = reader.GetString(7),
                AjusteJymmy = reader.IsDBNull(8) ? null : reader.GetString(8),
                Cliente = reader.IsDBNull(9) ? null : reader.GetString(9),
                OtPrefacturaProforma = reader.IsDBNull(10) ? null : reader.GetString(10),
                SolicitadoPor = reader.IsDBNull(11) ? null : reader.GetString(11),
                FechaDevolucion = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                Reservado = reader.IsDBNull(13) ? null : reader.GetString(13),
                Estado = reader.GetString(14),
                Observacion = reader.IsDBNull(15) ? null : reader.GetString(15)
            };

            return Ok(repuesto);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ExtraccionRepuesto repuesto)
        {
            if (repuesto == null) return BadRequest("Datos inválidos");

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(@"
                INSERT INTO extraccion_repuestos (
                    codigo, articulo, cantidad, conjunto_unidad, vin, fecha_extraccion, agencia,
                    ajuste_jymmy, cliente, ot_prefactura_proforma, solicitado_por, fecha_devolucion,
                    reservado, estado, observacion)
                VALUES (
                    @codigo, @articulo, @cantidad, @conjunto_unidad, @vin, @fecha_extraccion, @agencia,
                    @ajuste_jymmy, @cliente, @ot_prefactura_proforma, @solicitado_por, @fecha_devolucion,
                    @reservado, @estado, @observacion)
                RETURNING id;", connection);

            command.Parameters.AddWithValue("@codigo", repuesto.Codigo);
            command.Parameters.AddWithValue("@articulo", repuesto.Articulo);
            command.Parameters.AddWithValue("@cantidad", repuesto.Cantidad);
            command.Parameters.AddWithValue("@conjunto_unidad", repuesto.ConjuntoUnidad);
            command.Parameters.AddWithValue("@vin", repuesto.Vin ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_extraccion", repuesto.FechaExtraccion);
            command.Parameters.AddWithValue("@agencia", repuesto.Agencia);
            command.Parameters.AddWithValue("@ajuste_jymmy", repuesto.AjusteJymmy ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@cliente", repuesto.Cliente ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ot_prefactura_proforma", repuesto.OtPrefacturaProforma ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@solicitado_por", repuesto.SolicitadoPor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_devolucion", repuesto.FechaDevolucion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@reservado", repuesto.Reservado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@estado", repuesto.Estado);
            command.Parameters.AddWithValue("@observacion", repuesto.Observacion ?? (object)DBNull.Value);

            var newId = await command.ExecuteScalarAsync();
            repuesto.Id = (int)newId;

            return CreatedAtAction(nameof(GetById), new { id = repuesto.Id }, repuesto);
        }



        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ExtraccionRepuesto repuesto)
        {
            if (repuesto == null || id != repuesto.Id) return BadRequest("Datos inválidos");

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(@"
                UPDATE extraccion_repuestos SET
                    codigo = @codigo,
                    articulo = @articulo,
                    cantidad = @cantidad,
                    conjunto_unidad = @conjunto_unidad,
                    vin = @vin,
                    fecha_extraccion = @fecha_extraccion,
                    agencia = @agencia,
                    ajuste_jymmy = @ajuste_jymmy,
                    cliente = @cliente,
                    ot_prefactura_proforma = @ot_prefactura_proforma,
                    solicitado_por = @solicitado_por,
                    fecha_devolucion = @fecha_devolucion,
                    reservado = @reservado,
                    estado = @estado,
                    observacion = @observacion
                WHERE id = @id", connection);

            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@codigo", repuesto.Codigo);
            command.Parameters.AddWithValue("@articulo", repuesto.Articulo);
            command.Parameters.AddWithValue("@cantidad", repuesto.Cantidad);
            command.Parameters.AddWithValue("@conjunto_unidad", repuesto.ConjuntoUnidad);
            command.Parameters.AddWithValue("@vin", repuesto.Vin ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_extraccion", repuesto.FechaExtraccion);
            command.Parameters.AddWithValue("@agencia", repuesto.Agencia);
            command.Parameters.AddWithValue("@ajuste_jymmy", repuesto.AjusteJymmy ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@cliente", repuesto.Cliente ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@ot_prefactura_proforma", repuesto.OtPrefacturaProforma ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@solicitado_por", repuesto.SolicitadoPor ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@fecha_devolucion", repuesto.FechaDevolucion ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@reservado", repuesto.Reservado ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@estado", repuesto.Estado);
            command.Parameters.AddWithValue("@observacion", repuesto.Observacion ?? (object)DBNull.Value);

            var rows = await command.ExecuteNonQueryAsync();
            return rows > 0 ? NoContent() : NotFound();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                "DELETE FROM extraccion_repuestos WHERE id = @id", connection);
            command.Parameters.AddWithValue("@id", id);

            var rows = await command.ExecuteNonQueryAsync();
            return rows > 0 ? NoContent() : NotFound();
        }

        [HttpPost("upload-excel")]
        public async Task<IActionResult> UploadExcel(IFormFile excelFile)
        {
            if (excelFile == null || excelFile.Length == 0)
                return BadRequest("No se ha proporcionado ningún archivo");

            if (!Path.GetExtension(excelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Solo se permiten archivos Excel (.xlsx)");

            var lista = new List<ExtraccionRepuesto>();

            ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
            using var package = new ExcelPackage(excelFile.OpenReadStream());
            var worksheet = package.Workbook.Worksheets[0];
            var rowCount = worksheet.Dimension?.Rows ?? 0;

            if (rowCount <= 2) return BadRequest("El archivo no contiene datos válidos");

            // Mapeo de columnas según tu Excel original
            for (int row = 3; row <= rowCount; row++)
            {
                var codigo = worksheet.Cells[row, 1].Text?.Trim();
                var articulo = worksheet.Cells[row, 2].Text?.Trim();
                if (string.IsNullOrEmpty(codigo) || string.IsNullOrEmpty(articulo)) continue;

                var rep = new ExtraccionRepuesto
                {
                    Codigo = codigo,
                    Articulo = articulo,
                    Cantidad = int.TryParse(worksheet.Cells[row, 3].Text, out var c) ? c : 1,
                    ConjuntoUnidad = worksheet.Cells[row, 4].Text?.Trim() ?? "",
                    Vin = worksheet.Cells[row, 5].Text?.Trim(),
                    FechaExtraccion = DateTime.TryParse(worksheet.Cells[row, 6].Text, out var fd) ? fd : DateTime.Today,
                    Agencia = worksheet.Cells[row, 7].Text?.Trim() ?? "",
                    AjusteJymmy = worksheet.Cells[row, 8].Text?.Trim(),
                    Cliente = worksheet.Cells[row, 9].Text?.Trim(),
                    OtPrefacturaProforma = worksheet.Cells[row, 10].Text?.Trim(),
                    SolicitadoPor = worksheet.Cells[row, 11].Text?.Trim(),
                    FechaDevolucion = DateTime.TryParse(worksheet.Cells[row, 12].Text, out var fdd) ? fdd : null,
                    Reservado = worksheet.Cells[row, 13].Text?.Trim(),
                    Estado = worksheet.Cells[row, 14].Text?.Trim() ?? "PENDIENTE",
                    Observacion = worksheet.Cells[row, 15].Text?.Trim()
                };
                lista.Add(rep);
            }

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            foreach (var rep in lista)
            {
                await using var cmd = new NpgsqlCommand(@"
            INSERT INTO extraccion_repuestos (
                codigo, articulo, cantidad, conjunto_unidad, vin, fecha_extraccion, agencia,
                ajuste_jymmy, cliente, ot_prefactura_proforma, solicitado_por, fecha_devolucion,
                reservado, estado, observacion)
            VALUES (
                @codigo, @articulo, @cantidad, @conjunto_unidad, @vin, @fecha_extraccion, @agencia,
                @ajuste_jymmy, @cliente, @ot_prefactura_proforma, @solicitado_por, @fecha_devolucion,
                @reservado, @estado, @observacion)
            ON CONFLICT DO NOTHING;", connection, transaction);

                cmd.Parameters.AddWithValue("@codigo", rep.Codigo);
                cmd.Parameters.AddWithValue("@articulo", rep.Articulo);
                cmd.Parameters.AddWithValue("@cantidad", rep.Cantidad);
                cmd.Parameters.AddWithValue("@conjunto_unidad", rep.ConjuntoUnidad);
                cmd.Parameters.AddWithValue("@vin", rep.Vin ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@fecha_extraccion", rep.FechaExtraccion);
                cmd.Parameters.AddWithValue("@agencia", rep.Agencia);
                cmd.Parameters.AddWithValue("@ajuste_jymmy", rep.AjusteJymmy ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@cliente", rep.Cliente ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ot_prefactura_proforma", rep.OtPrefacturaProforma ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@solicitado_por", rep.SolicitadoPor ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@fecha_devolucion", rep.FechaDevolucion ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@reservado", rep.Reservado ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@estado", rep.Estado);
                cmd.Parameters.AddWithValue("@observacion", rep.Observacion ?? (object)DBNull.Value);

                await cmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return Ok(new { message = $"{lista.Count} registros importados correctamente" });
        }
    }

    public class ExtraccionRepuesto
    {
        public int? Id { get; set; }
        public string Codigo { get; set; }
        public string Articulo { get; set; }
        public int Cantidad { get; set; }
        public string ConjuntoUnidad { get; set; }
        public string? Vin { get; set; }
        public DateTime FechaExtraccion { get; set; }
        public string Agencia { get; set; }
        public string? AjusteJymmy { get; set; }
        public string? Cliente { get; set; }
        public string? OtPrefacturaProforma { get; set; }
        public string? SolicitadoPor { get; set; }
        public DateTime? FechaDevolucion { get; set; }
        public string? Reservado { get; set; }
        public string Estado { get; set; }
        public string? Observacion { get; set; }
    }
}