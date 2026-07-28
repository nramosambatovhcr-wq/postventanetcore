using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using System;

namespace DotnetApiPostgres.Api.Controllers
{
    // ============================================
    // DTOs para Invoices
    // ============================================

    public class InvoiceDto
    {
        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime? InvoiceDate { get; set; }
        public int? BlId { get; set; }
        public int? CustomerId { get; set; }
        public string? Currency { get; set; }
        public decimal TotalAmount { get; set; }
        public string? PaymentTerms { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Status { get; set; }
        public int ContainerCount { get; set; }
        public decimal TotalNetWeight { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public decimal TotalVolume { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? Notes { get; set; }
    }

    public class CreateInvoiceDto
    {
        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime? InvoiceDate { get; set; }
        public int? BlId { get; set; }
        public int? CustomerId { get; set; }
        public string? Currency { get; set; }
        public decimal TotalAmount { get; set; }
        public string? PaymentTerms { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Status { get; set; }
        public int ContainerCount { get; set; }
        public decimal TotalNetWeight { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public decimal TotalVolume { get; set; }
        public string? CreatedBy { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateInvoiceDto
    {
        public string? InvoiceNumber { get; set; }
        public DateTime? InvoiceDate { get; set; }
        public int? BlId { get; set; }
        public int? CustomerId { get; set; }
        public string? Currency { get; set; }
        public decimal? TotalAmount { get; set; }
        public string? PaymentTerms { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Status { get; set; }
        public int? ContainerCount { get; set; }
        public decimal? TotalNetWeight { get; set; }
        public decimal? TotalGrossWeight { get; set; }
        public decimal? TotalVolume { get; set; }
        public string? CreatedBy { get; set; }
        public string? Notes { get; set; }
    }

    // ============================================
    // DTOs para Invoice Details
    // ============================================

    public class InvoiceDetailDto
    {
        public int DetailId { get; set; }
        public int InvoiceId { get; set; }
        public int LineNumber { get; set; }
        public string? ItemDescription { get; set; }
        public string? ItemCode { get; set; }
        public int Quantity { get; set; }
        public string? UnitOfMeasure { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string? HsCode { get; set; }
        public string? OriginCountry { get; set; }
    }

    public class CreateInvoiceDetailDto
    {
        [Required]
        public int InvoiceId { get; set; }
        public int LineNumber { get; set; }
        public string? ItemDescription { get; set; }
        public string? ItemCode { get; set; }
        public int Quantity { get; set; }
        public string? UnitOfMeasure { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string? HsCode { get; set; }
        public string? OriginCountry { get; set; }
    }

    public class UpdateInvoiceDetailDto
    {
        public int? LineNumber { get; set; }
        public string? ItemDescription { get; set; }
        public string? ItemCode { get; set; }
        public int? Quantity { get; set; }
        public string? UnitOfMeasure { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? TotalPrice { get; set; }
        public string? HsCode { get; set; }
        public string? OriginCountry { get; set; }
    }

    // ============================================
    // CONTROLLER: Invoices
    // ============================================

    [Route("api/[controller]")]
    [ApiController]
    public class InvoicesVehiController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // GET: Obtener todas las invoices
        // GET /api/invoices
        // GET /api/invoices?status=pending&blId=5&customerId=3
        // ============================================
        [HttpGet]
        public async Task<IActionResult> GetAllInvoices(
            [FromQuery] int? blId = null,
            [FromQuery] int? customerId = null,
            [FromQuery] string? status = null,
            [FromQuery] string? invoiceNumber = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        invoice_id, invoice_number, invoice_date, bl_id, customer_id,
                        currency, total_amount, payment_terms, due_date, status,
                        container_count, total_net_weight, total_gross_weight, total_volume,
                        created_by, created_at, updated_at, notes
                    FROM invoices
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (blId.HasValue)
                {
                    query += " AND bl_id = @blId";
                    parameters.Add(new NpgsqlParameter("@blId", blId.Value));
                }
                if (customerId.HasValue)
                {
                    query += " AND customer_id = @customerId";
                    parameters.Add(new NpgsqlParameter("@customerId", customerId.Value));
                }
                if (!string.IsNullOrWhiteSpace(status))
                {
                    query += " AND status ILIKE @status";
                    parameters.Add(new NpgsqlParameter("@status", $"%{status}%"));
                }
                if (!string.IsNullOrWhiteSpace(invoiceNumber))
                {
                    query += " AND invoice_number ILIKE @invoiceNumber";
                    parameters.Add(new NpgsqlParameter("@invoiceNumber", $"%{invoiceNumber}%"));
                }
                if (dateFrom.HasValue)
                {
                    query += " AND invoice_date >= @dateFrom";
                    parameters.Add(new NpgsqlParameter("@dateFrom", dateFrom.Value));
                }
                if (dateTo.HasValue)
                {
                    query += " AND invoice_date <= @dateTo";
                    parameters.Add(new NpgsqlParameter("@dateTo", dateTo.Value));
                }

                query += " ORDER BY created_at DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<InvoiceDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(MapInvoice(reader));
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener invoices: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener invoice por ID
        // GET /api/invoices/{id}
        // ============================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetInvoiceById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        invoice_id, invoice_number, invoice_date, bl_id, customer_id,
                        currency, total_amount, payment_terms, due_date, status,
                        container_count, total_net_weight, total_gross_weight, total_volume,
                        created_by, created_at, updated_at, notes
                    FROM invoices
                    WHERE invoice_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound($"Invoice con ID {id} no encontrada");

                return Ok(MapInvoice(reader));
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener invoice: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener invoice con sus líneas de detalle
        // GET /api/invoices/{id}/detail
        // ============================================
        [HttpGet("{id}/detail")]
        public async Task<IActionResult> GetInvoiceWithDetails(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Obtener invoice
                var invQuery = @"
                    SELECT 
                        invoice_id, invoice_number, invoice_date, bl_id, customer_id,
                        currency, total_amount, payment_terms, due_date, status,
                        container_count, total_net_weight, total_gross_weight, total_volume,
                        created_by, created_at, updated_at, notes
                    FROM invoices
                    WHERE invoice_id = @id";

                using var invCmd = new NpgsqlCommand(invQuery, connection);
                invCmd.Parameters.AddWithValue("@id", id);

                InvoiceDto? invoice = null;
                using var invReader = await invCmd.ExecuteReaderAsync();

                if (!await invReader.ReadAsync())
                    return NotFound($"Invoice con ID {id} no encontrada");

                invoice = MapInvoice(invReader);
                await invReader.CloseAsync();

                // Obtener líneas de detalle
                var detailQuery = @"
                    SELECT 
                        detail_id, invoice_id, line_number, item_description, item_code,
                        quantity, unit_of_measure, unit_price, total_price, hs_code, origin_country
                    FROM invoice_details
                    WHERE invoice_id = @invoiceId
                    ORDER BY line_number";

                using var detailCmd = new NpgsqlCommand(detailQuery, connection);
                detailCmd.Parameters.AddWithValue("@invoiceId", id);

                var details = new List<InvoiceDetailDto>();
                using var detailReader = await detailCmd.ExecuteReaderAsync();

                while (await detailReader.ReadAsync())
                {
                    details.Add(MapDetail(detailReader));
                }

                return Ok(new { Invoice = invoice, Details = details });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener detalle de invoice: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear nueva invoice
        // POST /api/invoices
        // ============================================
        [HttpPost]
        public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que el número de invoice no exista
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoices WHERE invoice_number = @invoiceNumber",
                    connection);
                checkCmd.Parameters.AddWithValue("@invoiceNumber", dto.InvoiceNumber);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (exists)
                    return BadRequest($"Ya existe una invoice con el número: {dto.InvoiceNumber}");

                var insertQuery = @"
                    INSERT INTO invoices (
                        invoice_number, invoice_date, bl_id, customer_id,
                        currency, total_amount, payment_terms, due_date, status,
                        container_count, total_net_weight, total_gross_weight, total_volume,
                        created_by, created_at, updated_at, notes
                    ) VALUES (
                        @invoiceNumber, @invoiceDate, @blId, @customerId,
                        @currency, @totalAmount, @paymentTerms, @dueDate, @status,
                        @containerCount, @totalNetWeight, @totalGrossWeight, @totalVolume,
                        @createdBy, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, @notes
                    ) RETURNING invoice_id";

                using var cmd = new NpgsqlCommand(insertQuery, connection);
                cmd.Parameters.AddWithValue("@invoiceNumber", dto.InvoiceNumber);
                cmd.Parameters.AddWithValue("@invoiceDate", dto.InvoiceDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@blId", dto.BlId.HasValue ? (object)dto.BlId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@customerId", dto.CustomerId.HasValue ? (object)dto.CustomerId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@currency", string.IsNullOrEmpty(dto.Currency) ? (object)DBNull.Value : dto.Currency);
                cmd.Parameters.AddWithValue("@totalAmount", dto.TotalAmount);
                cmd.Parameters.AddWithValue("@paymentTerms", string.IsNullOrEmpty(dto.PaymentTerms) ? (object)DBNull.Value : dto.PaymentTerms);
                cmd.Parameters.AddWithValue("@dueDate", dto.DueDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@status", string.IsNullOrEmpty(dto.Status) ? (object)DBNull.Value : dto.Status);
                cmd.Parameters.AddWithValue("@containerCount", dto.ContainerCount);
                cmd.Parameters.AddWithValue("@totalNetWeight", dto.TotalNetWeight);
                cmd.Parameters.AddWithValue("@totalGrossWeight", dto.TotalGrossWeight);
                cmd.Parameters.AddWithValue("@totalVolume", dto.TotalVolume);
                cmd.Parameters.AddWithValue("@createdBy", string.IsNullOrEmpty(dto.CreatedBy) ? (object)DBNull.Value : dto.CreatedBy);
                cmd.Parameters.AddWithValue("@notes", string.IsNullOrEmpty(dto.Notes) ? (object)DBNull.Value : dto.Notes);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new { success = true, message = "Invoice creada exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear invoice: {ex.Message}");
            }
        }

        // ============================================
        // PUT: Actualizar invoice
        // PUT /api/invoices/{id}
        // ============================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInvoice(int id, [FromBody] UpdateInvoiceDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoices WHERE invoice_id = @id", connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"Invoice con ID {id} no encontrada");

                // Verificar número único si se está actualizando
                if (!string.IsNullOrEmpty(dto.InvoiceNumber))
                {
                    var checkNumCmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM invoices WHERE invoice_number = @invoiceNumber AND invoice_id != @id",
                        connection);
                    checkNumCmd.Parameters.AddWithValue("@invoiceNumber", dto.InvoiceNumber);
                    checkNumCmd.Parameters.AddWithValue("@id", id);

                    if (Convert.ToInt32(await checkNumCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest($"Ya existe otra invoice con el número: {dto.InvoiceNumber}");
                }

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.InvoiceNumber != null) { updates.Add("invoice_number = @invoiceNumber"); parameters.Add(new NpgsqlParameter("@invoiceNumber", dto.InvoiceNumber)); }
                if (dto.InvoiceDate.HasValue) { updates.Add("invoice_date = @invoiceDate"); parameters.Add(new NpgsqlParameter("@invoiceDate", dto.InvoiceDate.Value)); }
                if (dto.BlId.HasValue) { updates.Add("bl_id = @blId"); parameters.Add(new NpgsqlParameter("@blId", dto.BlId.Value)); }
                if (dto.CustomerId.HasValue) { updates.Add("customer_id = @customerId"); parameters.Add(new NpgsqlParameter("@customerId", dto.CustomerId.Value)); }
                if (dto.Currency != null) { updates.Add("currency = @currency"); parameters.Add(new NpgsqlParameter("@currency", dto.Currency)); }
                if (dto.TotalAmount.HasValue) { updates.Add("total_amount = @totalAmount"); parameters.Add(new NpgsqlParameter("@totalAmount", dto.TotalAmount.Value)); }
                if (dto.PaymentTerms != null) { updates.Add("payment_terms = @paymentTerms"); parameters.Add(new NpgsqlParameter("@paymentTerms", dto.PaymentTerms)); }
                if (dto.DueDate.HasValue) { updates.Add("due_date = @dueDate"); parameters.Add(new NpgsqlParameter("@dueDate", dto.DueDate.Value)); }
                if (dto.Status != null) { updates.Add("status = @status"); parameters.Add(new NpgsqlParameter("@status", dto.Status)); }
                if (dto.ContainerCount.HasValue) { updates.Add("container_count = @containerCount"); parameters.Add(new NpgsqlParameter("@containerCount", dto.ContainerCount.Value)); }
                if (dto.TotalNetWeight.HasValue) { updates.Add("total_net_weight = @totalNetWeight"); parameters.Add(new NpgsqlParameter("@totalNetWeight", dto.TotalNetWeight.Value)); }
                if (dto.TotalGrossWeight.HasValue) { updates.Add("total_gross_weight = @totalGrossWeight"); parameters.Add(new NpgsqlParameter("@totalGrossWeight", dto.TotalGrossWeight.Value)); }
                if (dto.TotalVolume.HasValue) { updates.Add("total_volume = @totalVolume"); parameters.Add(new NpgsqlParameter("@totalVolume", dto.TotalVolume.Value)); }
                if (dto.CreatedBy != null) { updates.Add("created_by = @createdBy"); parameters.Add(new NpgsqlParameter("@createdBy", dto.CreatedBy)); }
                if (dto.Notes != null) { updates.Add("notes = @notes"); parameters.Add(new NpgsqlParameter("@notes", dto.Notes)); }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE invoices SET {string.Join(", ", updates)} WHERE invoice_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Invoice actualizada exitosamente", id });

                return BadRequest("No se pudo actualizar la invoice");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar invoice: {ex.Message}");
            }
        }

        // ============================================
        // DELETE: Eliminar invoice
        // DELETE /api/invoices/{id}
        // ============================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteInvoice(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoices WHERE invoice_id = @id", connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"Invoice con ID {id} no encontrada");

                // Verificar si tiene líneas de detalle
                var checkDetailsCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoice_details WHERE invoice_id = @id", connection);
                checkDetailsCmd.Parameters.AddWithValue("@id", id);

                var hasDetails = Convert.ToInt32(await checkDetailsCmd.ExecuteScalarAsync()) > 0;
                if (hasDetails)
                    return BadRequest("No se puede eliminar la invoice porque tiene líneas de detalle. Elimine primero los detalles.");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM invoices WHERE invoice_id = @id", connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rows = await deleteCmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Invoice eliminada exitosamente", id });

                return BadRequest("No se pudo eliminar la invoice");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar invoice: {ex.Message}");
            }
        }

        // ============================================
        // GET: Estadísticas de invoices
        // GET /api/invoices/stats/summary
        // ============================================
        [HttpGet("stats/summary")]
        public async Task<IActionResult> GetInvoiceStats()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        COUNT(*) as total_invoices,
                        COUNT(CASE WHEN status = 'pending' THEN 1 END) as pending,
                        COUNT(CASE WHEN status = 'paid' THEN 1 END) as paid,
                        COALESCE(SUM(total_amount), 0) as total_amount,
                        COALESCE(SUM(CASE WHEN status = 'pending' THEN total_amount END), 0) as pending_amount
                    FROM invoices";

                using var cmd = new NpgsqlCommand(query, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return Ok(new
                    {
                        TotalInvoices = reader.GetInt32(0),
                        Pending = reader.GetInt32(1),
                        Paid = reader.GetInt32(2),
                        TotalAmount = reader.GetDecimal(3),
                        PendingAmount = reader.GetDecimal(4)
                    });
                }

                return Ok(new { TotalInvoices = 0 });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener estadísticas: {ex.Message}");
            }
        }

        // ============================================
        // Helpers
        // ============================================
        private InvoiceDto MapInvoice(NpgsqlDataReader r) => new InvoiceDto
        {
            InvoiceId = r.GetInt32(0),
            InvoiceNumber = r.GetString(1),
            InvoiceDate = r.IsDBNull(2) ? null : r.GetDateTime(2),
            BlId = r.IsDBNull(3) ? null : r.GetInt32(3),
            CustomerId = r.IsDBNull(4) ? null : r.GetInt32(4),
            Currency = r.IsDBNull(5) ? null : r.GetString(5),
            TotalAmount = r.IsDBNull(6) ? 0 : r.GetDecimal(6),
            PaymentTerms = r.IsDBNull(7) ? null : r.GetString(7),
            DueDate = r.IsDBNull(8) ? null : r.GetDateTime(8),
            Status = r.IsDBNull(9) ? null : r.GetString(9),
            ContainerCount = r.IsDBNull(10) ? 0 : r.GetInt32(10),
            TotalNetWeight = r.IsDBNull(11) ? 0 : r.GetDecimal(11),
            TotalGrossWeight = r.IsDBNull(12) ? 0 : r.GetDecimal(12),
            TotalVolume = r.IsDBNull(13) ? 0 : r.GetDecimal(13),
            CreatedBy = r.IsDBNull(14) ? null : r.GetString(14),
            CreatedAt = r.GetDateTime(15),
            UpdatedAt = r.IsDBNull(16) ? null : r.GetDateTime(16),
            Notes = r.IsDBNull(17) ? null : r.GetString(17)
        };

        private InvoiceDetailDto MapDetail(NpgsqlDataReader r) => new InvoiceDetailDto
        {
            DetailId = r.GetInt32(0),
            InvoiceId = r.GetInt32(1),
            LineNumber = r.GetInt32(2),
            ItemDescription = r.IsDBNull(3) ? null : r.GetString(3),
            ItemCode = r.IsDBNull(4) ? null : r.GetString(4),
            Quantity = r.IsDBNull(5) ? 0 : r.GetInt32(5),
            UnitOfMeasure = r.IsDBNull(6) ? null : r.GetString(6),
            UnitPrice = r.IsDBNull(7) ? 0 : r.GetDecimal(7),
            TotalPrice = r.IsDBNull(8) ? 0 : r.GetDecimal(8),
            HsCode = r.IsDBNull(9) ? null : r.GetString(9),
            OriginCountry = r.IsDBNull(10) ? null : r.GetString(10)
        };
    }

    // ============================================
    // CONTROLLER: Invoice Details
    // ============================================

    [Route("api/[controller]")]
    [ApiController]
    public class InvoiceDetailsVehiController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // GET: Obtener todos los detalles de una invoice
        // GET /api/invoicedetails?invoiceId=5
        // ============================================
        [HttpGet]
        public async Task<IActionResult> GetDetailsByInvoice([FromQuery] int invoiceId)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        detail_id, invoice_id, line_number, item_description, item_code,
                        quantity, unit_of_measure, unit_price, total_price, hs_code, origin_country
                    FROM invoice_details
                    WHERE invoice_id = @invoiceId
                    ORDER BY line_number";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@invoiceId", invoiceId);

                var result = new List<InvoiceDetailDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(MapDetail(reader));
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener detalles: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener detalle por ID
        // GET /api/invoicedetails/{id}
        // ============================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDetailById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        detail_id, invoice_id, line_number, item_description, item_code,
                        quantity, unit_of_measure, unit_price, total_price, hs_code, origin_country
                    FROM invoice_details
                    WHERE detail_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound($"Detalle con ID {id} no encontrado");

                return Ok(MapDetail(reader));
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener detalle: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear línea de detalle
        // POST /api/invoicedetails
        // ============================================
        [HttpPost]
        public async Task<IActionResult> CreateDetail([FromBody] CreateInvoiceDetailDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que la invoice existe
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoices WHERE invoice_id = @invoiceId", connection);
                checkCmd.Parameters.AddWithValue("@invoiceId", dto.InvoiceId);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return BadRequest($"No existe una invoice con ID: {dto.InvoiceId}");

                // Auto-asignar line_number si no se especificó
                var lineNumber = dto.LineNumber;
                if (lineNumber <= 0)
                {
                    var maxLineCmd = new NpgsqlCommand(
                        "SELECT COALESCE(MAX(line_number), 0) + 1 FROM invoice_details WHERE invoice_id = @invoiceId",
                        connection);
                    maxLineCmd.Parameters.AddWithValue("@invoiceId", dto.InvoiceId);
                    lineNumber = Convert.ToInt32(await maxLineCmd.ExecuteScalarAsync());
                }

                var insertQuery = @"
                    INSERT INTO invoice_details (
                        invoice_id, line_number, item_description, item_code,
                        quantity, unit_of_measure, unit_price, total_price, hs_code, origin_country
                    ) VALUES (
                        @invoiceId, @lineNumber, @itemDescription, @itemCode,
                        @quantity, @unitOfMeasure, @unitPrice, @totalPrice, @hsCode, @originCountry
                    ) RETURNING detail_id";

                using var cmd = new NpgsqlCommand(insertQuery, connection);
                cmd.Parameters.AddWithValue("@invoiceId", dto.InvoiceId);
                cmd.Parameters.AddWithValue("@lineNumber", lineNumber);
                cmd.Parameters.AddWithValue("@itemDescription", string.IsNullOrEmpty(dto.ItemDescription) ? (object)DBNull.Value : dto.ItemDescription);
                cmd.Parameters.AddWithValue("@itemCode", string.IsNullOrEmpty(dto.ItemCode) ? (object)DBNull.Value : dto.ItemCode);
                cmd.Parameters.AddWithValue("@quantity", dto.Quantity);
                cmd.Parameters.AddWithValue("@unitOfMeasure", string.IsNullOrEmpty(dto.UnitOfMeasure) ? (object)DBNull.Value : dto.UnitOfMeasure);
                cmd.Parameters.AddWithValue("@unitPrice", dto.UnitPrice);
                cmd.Parameters.AddWithValue("@totalPrice", dto.TotalPrice);
                cmd.Parameters.AddWithValue("@hsCode", string.IsNullOrEmpty(dto.HsCode) ? (object)DBNull.Value : dto.HsCode);
                cmd.Parameters.AddWithValue("@originCountry", string.IsNullOrEmpty(dto.OriginCountry) ? (object)DBNull.Value : dto.OriginCountry);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new { success = true, message = "Línea de detalle creada exitosamente", id = newId, lineNumber });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear detalle: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear múltiples líneas a la vez (bulk)
        // POST /api/invoicedetails/bulk
        // ============================================
        [HttpPost("bulk")]
        public async Task<IActionResult> CreateDetailsBulk([FromBody] List<CreateInvoiceDetailDto> dtos)
        {
            if (dtos == null || dtos.Count == 0)
                return BadRequest("La lista de detalles no puede estar vacía");

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                using var transaction = await connection.BeginTransactionAsync();

                var createdIds = new List<object?>();

                foreach (var dto in dtos)
                {
                    var lineNumber = dto.LineNumber;
                    if (lineNumber <= 0)
                    {
                        var maxLineCmd = new NpgsqlCommand(
                            "SELECT COALESCE(MAX(line_number), 0) + 1 FROM invoice_details WHERE invoice_id = @invoiceId",
                            connection, transaction);
                        maxLineCmd.Parameters.AddWithValue("@invoiceId", dto.InvoiceId);
                        lineNumber = Convert.ToInt32(await maxLineCmd.ExecuteScalarAsync());
                    }

                    var insertQuery = @"
                        INSERT INTO invoice_details (
                            invoice_id, line_number, item_description, item_code,
                            quantity, unit_of_measure, unit_price, total_price, hs_code, origin_country
                        ) VALUES (
                            @invoiceId, @lineNumber, @itemDescription, @itemCode,
                            @quantity, @unitOfMeasure, @unitPrice, @totalPrice, @hsCode, @originCountry
                        ) RETURNING detail_id";

                    using var cmd = new NpgsqlCommand(insertQuery, connection, transaction);
                    cmd.Parameters.AddWithValue("@invoiceId", dto.InvoiceId);
                    cmd.Parameters.AddWithValue("@lineNumber", lineNumber);
                    cmd.Parameters.AddWithValue("@itemDescription", string.IsNullOrEmpty(dto.ItemDescription) ? (object)DBNull.Value : dto.ItemDescription);
                    cmd.Parameters.AddWithValue("@itemCode", string.IsNullOrEmpty(dto.ItemCode) ? (object)DBNull.Value : dto.ItemCode);
                    cmd.Parameters.AddWithValue("@quantity", dto.Quantity);
                    cmd.Parameters.AddWithValue("@unitOfMeasure", string.IsNullOrEmpty(dto.UnitOfMeasure) ? (object)DBNull.Value : dto.UnitOfMeasure);
                    cmd.Parameters.AddWithValue("@unitPrice", dto.UnitPrice);
                    cmd.Parameters.AddWithValue("@totalPrice", dto.TotalPrice);
                    cmd.Parameters.AddWithValue("@hsCode", string.IsNullOrEmpty(dto.HsCode) ? (object)DBNull.Value : dto.HsCode);
                    cmd.Parameters.AddWithValue("@originCountry", string.IsNullOrEmpty(dto.OriginCountry) ? (object)DBNull.Value : dto.OriginCountry);

                    createdIds.Add(await cmd.ExecuteScalarAsync());
                }

                await transaction.CommitAsync();

                return Ok(new { success = true, message = $"{createdIds.Count} líneas creadas exitosamente", ids = createdIds });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear detalles en lote: {ex.Message}");
            }
        }

        // ============================================
        // PUT: Actualizar línea de detalle
        // PUT /api/invoicedetails/{id}
        // ============================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDetail(int id, [FromBody] UpdateInvoiceDetailDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoice_details WHERE detail_id = @id", connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"Detalle con ID {id} no encontrado");

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.LineNumber.HasValue) { updates.Add("line_number = @lineNumber"); parameters.Add(new NpgsqlParameter("@lineNumber", dto.LineNumber.Value)); }
                if (dto.ItemDescription != null) { updates.Add("item_description = @itemDescription"); parameters.Add(new NpgsqlParameter("@itemDescription", dto.ItemDescription)); }
                if (dto.ItemCode != null) { updates.Add("item_code = @itemCode"); parameters.Add(new NpgsqlParameter("@itemCode", dto.ItemCode)); }
                if (dto.Quantity.HasValue) { updates.Add("quantity = @quantity"); parameters.Add(new NpgsqlParameter("@quantity", dto.Quantity.Value)); }
                if (dto.UnitOfMeasure != null) { updates.Add("unit_of_measure = @unitOfMeasure"); parameters.Add(new NpgsqlParameter("@unitOfMeasure", dto.UnitOfMeasure)); }
                if (dto.UnitPrice.HasValue) { updates.Add("unit_price = @unitPrice"); parameters.Add(new NpgsqlParameter("@unitPrice", dto.UnitPrice.Value)); }
                if (dto.TotalPrice.HasValue) { updates.Add("total_price = @totalPrice"); parameters.Add(new NpgsqlParameter("@totalPrice", dto.TotalPrice.Value)); }
                if (dto.HsCode != null) { updates.Add("hs_code = @hsCode"); parameters.Add(new NpgsqlParameter("@hsCode", dto.HsCode)); }
                if (dto.OriginCountry != null) { updates.Add("origin_country = @originCountry"); parameters.Add(new NpgsqlParameter("@originCountry", dto.OriginCountry)); }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                var query = $"UPDATE invoice_details SET {string.Join(", ", updates)} WHERE detail_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Detalle actualizado exitosamente", id });

                return BadRequest("No se pudo actualizar el detalle");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar detalle: {ex.Message}");
            }
        }

        // ============================================
        // DELETE: Eliminar línea de detalle
        // DELETE /api/invoicedetails/{id}
        // ============================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDetail(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoice_details WHERE detail_id = @id", connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"Detalle con ID {id} no encontrado");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM invoice_details WHERE detail_id = @id", connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rows = await deleteCmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Detalle eliminado exitosamente", id });

                return BadRequest("No se pudo eliminar el detalle");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar detalle: {ex.Message}");
            }
        }

        // ============================================
        // DELETE: Eliminar todas las líneas de una invoice
        // DELETE /api/invoicedetails/by-invoice/{invoiceId}
        // ============================================
        [HttpDelete("by-invoice/{invoiceId}")]
        public async Task<IActionResult> DeleteAllDetailsByInvoice(int invoiceId)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM invoice_details WHERE invoice_id = @invoiceId", connection);
                deleteCmd.Parameters.AddWithValue("@invoiceId", invoiceId);

                var rows = await deleteCmd.ExecuteNonQueryAsync();

                return Ok(new { success = true, message = $"{rows} líneas eliminadas de la invoice {invoiceId}", deletedCount = rows });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar detalles: {ex.Message}");
            }
        }

        // ============================================
        // Helpers
        // ============================================
        private InvoiceDetailDto MapDetail(NpgsqlDataReader r) => new InvoiceDetailDto
        {
            DetailId = r.GetInt32(0),
            InvoiceId = r.GetInt32(1),
            LineNumber = r.GetInt32(2),
            ItemDescription = r.IsDBNull(3) ? null : r.GetString(3),
            ItemCode = r.IsDBNull(4) ? null : r.GetString(4),
            Quantity = r.IsDBNull(5) ? 0 : r.GetInt32(5),
            UnitOfMeasure = r.IsDBNull(6) ? null : r.GetString(6),
            UnitPrice = r.IsDBNull(7) ? 0 : r.GetDecimal(7),
            TotalPrice = r.IsDBNull(8) ? 0 : r.GetDecimal(8),
            HsCode = r.IsDBNull(9) ? null : r.GetString(9),
            OriginCountry = r.IsDBNull(10) ? null : r.GetString(10)
        };
    }
}