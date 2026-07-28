using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using System;
using System.Linq;

namespace DotnetApiPostgres.Api.Controllers
{
    // ============================================
    // DTOs PARA BILL OF LADING (B/L)
    // ============================================

    public class BlVehiculosDto
    {
        public int Id { get; set; }
        public string BlNumber { get; set; } = string.Empty;
        public DateTime? BlDate { get; set; }
        public string VesselName { get; set; } = string.Empty;
        public string VoyageNumber { get; set; } = string.Empty;
        public string PortOfLoading { get; set; } = string.Empty;
        public string PortOfDischarge { get; set; } = string.Empty;
        public DateTime? Etd { get; set; }
        public DateTime? Eta { get; set; }
        public string? ShippingLine { get; set; }
        public string? AgentName { get; set; }
        public int TotalContainers { get; set; }
        public decimal TotalNetWeight { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public decimal TotalVolume { get; set; }
        public string? Remarks { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateBlVehiculosDto
    {
        [Required]
        public string BlNumber { get; set; } = string.Empty;
        public DateTime? BlDate { get; set; }
        [Required]
        public string VesselName { get; set; } = string.Empty;
        public string VoyageNumber { get; set; } = string.Empty;
        [Required]
        public string PortOfLoading { get; set; } = string.Empty;
        [Required]
        public string PortOfDischarge { get; set; } = string.Empty;
        public DateTime? Etd { get; set; }
        public DateTime? Eta { get; set; }
        public string? ShippingLine { get; set; }
        public string? AgentName { get; set; }
        public string? Remarks { get; set; }
    }

    public class UpdateBlVehiculosDto
    {
        public string? BlNumber { get; set; }
        public DateTime? BlDate { get; set; }
        public string? VesselName { get; set; }
        public string? VoyageNumber { get; set; }
        public string? PortOfLoading { get; set; }
        public string? PortOfDischarge { get; set; }
        public DateTime? Etd { get; set; }
        public DateTime? Eta { get; set; }
        public string? ShippingLine { get; set; }
        public string? AgentName { get; set; }
        public string? Remarks { get; set; }
    }

    public class BlVehiculosListDto
    {
        public int Id { get; set; }
        public string BlNumber { get; set; } = string.Empty;
        public DateTime? BlDate { get; set; }
        public string VesselName { get; set; } = string.Empty;
        public string PortOfLoading { get; set; } = string.Empty;
        public string PortOfDischarge { get; set; } = string.Empty;
        public int TotalContainers { get; set; }
        public int InvoiceCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class BlVehiculosDetailDto : BlVehiculosDto
    {
        public List<BlInvoiceSummaryDto> Invoices { get; set; } = new();
    }

    public class InvoiceDetailLineDto
    {
        public int DetailId { get; set; }
        public int LineNumber { get; set; }
        public string ItemDescription { get; set; } = string.Empty;
        public string ItemCode { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string HsCode { get; set; } = string.Empty;
        public string OriginCountry { get; set; } = string.Empty;
    }

    public class BlInvoiceSummaryDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime? InvoiceDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int ContainerCount { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public List<InvoiceDetailLineDto> Details { get; set; } = new();
    }

    // ============================================
    // DTOs PARA CONTENEDORES
    // ============================================

    public class BlContainerDto
    {
        public int ContainerId { get; set; }
        public int? OrderId { get; set; }
        public int? InvoiceId { get; set; }
        public int? BlId { get; set; }
        public int? SerialNumber { get; set; }
        public string ContainerNumber { get; set; } = string.Empty;
        public string SealNumber { get; set; } = string.Empty;
        public string? ContainerSize { get; set; }
        public string? ItemCategory { get; set; }
        public string? ContentDescription { get; set; }
        public string[] ChassisNumbers { get; set; } = Array.Empty<string>();
        public string[] CabNumbers { get; set; } = Array.Empty<string>();
        public string[] EngineNumbers { get; set; } = Array.Empty<string>();
        public int? QtyPackagingUnits { get; set; }
        public string? PackagingUnitType { get; set; }
        public decimal NetWeightKg { get; set; }
        public decimal GrossWeightKg { get; set; }
        public decimal VolumeM3 { get; set; }
        public DateTime? PackingDate { get; set; }
        public string? ContainerStatus { get; set; }
        public string? Remarks { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? InvoiceNumber { get; set; }
    }

    // ============================================
    // DTOs PARA REVISIÓN DE VEHÍCULOS (NUEVOS)
    // ============================================

    public class SaveRevisionDto
    {
        public string RevisedBy { get; set; } = string.Empty;
        public List<RevisionItemDto> Items { get; set; } = new();
    }

    public class RevisionItemDto
    {
        public int ContainerId { get; set; }
        public string ItemType { get; set; } = string.Empty; // 'chassis', 'cab', 'engine'
        public string ItemNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // 'pending', 'revised', 'observation', 'missing'
        public string Note { get; set; } = string.Empty;
    }

    // DTOs de respuesta para GET /revision
    public class RevisionResponseDto
    {
        public int RevisionId { get; set; }
        public int BlId { get; set; }
        public DateTime RevisionDate { get; set; }
        public string RevisedBy { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public int RevisedItems { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public List<RevisionItemResponseDto> Items { get; set; } = new();
    }

    public class RevisionItemResponseDto
    {
        public int ItemId { get; set; }
        public int ContainerId { get; set; }
        public string ContainerNumber { get; set; } = string.Empty;
        public string ItemType { get; set; } = string.Empty;
        public string ItemNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public DateTime? RevisedAt { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class BlVehiculosController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // GET: Obtener todos los B/L
        // ============================================
        [HttpGet]
        public async Task<IActionResult> GetAllBlVehiculos(
            [FromQuery] string? vesselName = null,
            [FromQuery] string? portOfLoading = null,
            [FromQuery] string? portOfDischarge = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        bl.bl_id,
                        bl.bl_number,
                        bl.bl_date,
                        bl.vessel_name,
                        bl.port_of_loading,
                        bl.port_of_discharge,
                        COALESCE(bl.total_containers, 0) as total_containers,
                        COUNT(DISTINCT i.invoice_id) as invoice_count,
                        bl.created_at
                    FROM bills_of_lading bl
                    LEFT JOIN invoices i ON bl.bl_id = i.bl_id
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (!string.IsNullOrWhiteSpace(vesselName))
                {
                    query += " AND bl.vessel_name ILIKE @vesselName";
                    parameters.Add(new NpgsqlParameter("@vesselName", $"%{vesselName}%"));
                }

                if (!string.IsNullOrWhiteSpace(portOfLoading))
                {
                    query += " AND bl.port_of_loading ILIKE @portOfLoading";
                    parameters.Add(new NpgsqlParameter("@portOfLoading", $"%{portOfLoading}%"));
                }

                if (!string.IsNullOrWhiteSpace(portOfDischarge))
                {
                    query += " AND bl.port_of_discharge ILIKE @portOfDischarge";
                    parameters.Add(new NpgsqlParameter("@portOfDischarge", $"%{portOfDischarge}%"));
                }

                if (dateFrom.HasValue)
                {
                    query += " AND bl.bl_date >= @dateFrom";
                    parameters.Add(new NpgsqlParameter("@dateFrom", dateFrom.Value));
                }

                if (dateTo.HasValue)
                {
                    query += " AND bl.bl_date <= @dateTo";
                    parameters.Add(new NpgsqlParameter("@dateTo", dateTo.Value));
                }

                query += @" 
                    GROUP BY bl.bl_id, bl.bl_number, bl.bl_date, bl.vessel_name, 
                             bl.port_of_loading, bl.port_of_discharge, bl.total_containers, bl.created_at
                    ORDER BY bl.created_at DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<BlVehiculosListDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new BlVehiculosListDto
                    {
                        Id = reader.GetInt32(0),
                        BlNumber = reader.GetString(1),
                        BlDate = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                        VesselName = reader.GetString(3),
                        PortOfLoading = reader.GetString(4),
                        PortOfDischarge = reader.GetString(5),
                        TotalContainers = reader.GetInt32(6),
                        InvoiceCount = reader.GetInt32(7),
                        CreatedAt = reader.GetDateTime(8)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener B/L: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener B/L por ID
        // ============================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetBlVehiculosById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        bl_id, bl_number, bl_date, vessel_name, voyage_number,
                        port_of_loading, port_of_discharge, etd, eta,
                        shipping_line, agent_name, total_containers, 
                        total_net_weight, total_gross_weight, total_volume,
                        remarks, created_at, updated_at
                    FROM bills_of_lading 
                    WHERE bl_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound($"No se encontró el B/L con ID: {id}");
                }

                var bl = new BlVehiculosDto
                {
                    Id = reader.GetInt32(0),
                    BlNumber = reader.GetString(1),
                    BlDate = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                    VesselName = reader.GetString(3),
                    VoyageNumber = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    PortOfLoading = reader.GetString(5),
                    PortOfDischarge = reader.GetString(6),
                    Etd = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                    Eta = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    ShippingLine = reader.IsDBNull(9) ? null : reader.GetString(9),
                    AgentName = reader.IsDBNull(10) ? null : reader.GetString(10),
                    TotalContainers = reader.IsDBNull(11) ? 0 : reader.GetInt32(11),
                    TotalNetWeight = reader.IsDBNull(12) ? 0 : reader.GetDecimal(12),
                    TotalGrossWeight = reader.IsDBNull(13) ? 0 : reader.GetDecimal(13),
                    TotalVolume = reader.IsDBNull(14) ? 0 : reader.GetDecimal(14),
                    Remarks = reader.IsDBNull(15) ? null : reader.GetString(15),
                    CreatedAt = reader.GetDateTime(16),
                    UpdatedAt = reader.IsDBNull(17) ? null : reader.GetDateTime(17)
                };

                return Ok(bl);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener B/L: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener B/L por ID con detalle de invoices
        // ============================================
        [HttpGet("{id}/detail")]
        public async Task<IActionResult> GetBlVehiculosDetail(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // ── 1. B/L principal ──────────────────────────────────────────────
                var blQuery = @"
                    SELECT bl_id, bl_number, bl_date, vessel_name, voyage_number,
                           port_of_loading, port_of_discharge, etd, eta, shipping_line,
                           forwarder, total_containers, total_net_weight, total_gross_weight,
                           total_volume, bl_status, release_date, original_bl_qty,
                           created_at, updated_at
                    FROM bills_of_lading
                    WHERE bl_id = @id";

                using var blCmd = new NpgsqlCommand(blQuery, connection);
                blCmd.Parameters.AddWithValue("@id", id);
                using var blReader = await blCmd.ExecuteReaderAsync();

                if (!await blReader.ReadAsync())
                    return NotFound($"No se encontró el B/L con ID: {id}");

                var bl = new BlVehiculosDetailDto
                {
                    Id = blReader.GetInt32(0),
                    BlNumber = blReader.GetString(1),
                    BlDate = blReader.IsDBNull(2) ? null : blReader.GetDateTime(2),
                    VesselName = blReader.IsDBNull(3) ? null : blReader.GetString(3),
                    VoyageNumber = blReader.IsDBNull(4) ? string.Empty : blReader.GetString(4),
                    PortOfLoading = blReader.IsDBNull(5) ? null : blReader.GetString(5),
                    PortOfDischarge = blReader.IsDBNull(6) ? null : blReader.GetString(6),
                    Etd = blReader.IsDBNull(7) ? null : blReader.GetDateTime(7),
                    Eta = blReader.IsDBNull(8) ? null : blReader.GetDateTime(8),
                    ShippingLine = blReader.IsDBNull(9) ? null : blReader.GetString(9),
                    AgentName = blReader.IsDBNull(10) ? null : blReader.GetString(10),
                    TotalContainers = blReader.IsDBNull(11) ? 0 : blReader.GetInt32(11),
                    TotalNetWeight = blReader.IsDBNull(12) ? 0 : blReader.GetDecimal(12),
                    TotalGrossWeight = blReader.IsDBNull(13) ? 0 : blReader.GetDecimal(13),
                    TotalVolume = blReader.IsDBNull(14) ? 0 : blReader.GetDecimal(14),
                    CreatedAt = blReader.GetDateTime(18),
                    UpdatedAt = blReader.IsDBNull(19) ? null : blReader.GetDateTime(19)
                };
                await blReader.CloseAsync();

                // ── 2. Invoices + detalle en un solo JOIN ─────────────────────────
                var invoicesQuery = @"
                    SELECT
                        i.invoice_id,
                        i.invoice_number,
                        i.invoice_date,
                        COALESCE(cus.company_name, 'Sin cliente')  AS customer_name,
                        COALESCE(i.container_count,    0)           AS container_count,
                        COALESCE(i.total_gross_weight, 0)           AS total_gross_weight,
                        d.detail_id,
                        d.line_number,
                        d.item_description,
                        d.item_code,
                        d.quantity,
                        d.unit_of_measure,
                        d.unit_price,
                        d.total_price,
                        d.hs_code,
                        d.origin_country
                    FROM invoices i
                    LEFT JOIN customers       cus ON cus.customer_id = i.customer_id
                    LEFT JOIN invoice_details d   ON d.invoice_id    = i.invoice_id
                    WHERE i.bl_id = @blId
                    ORDER BY i.invoice_number, d.line_number";

                using var invCmd = new NpgsqlCommand(invoicesQuery, connection);
                invCmd.Parameters.AddWithValue("@blId", id);
                using var invReader = await invCmd.ExecuteReaderAsync();

                var invoicesMap = new Dictionary<int, BlInvoiceSummaryDto>();

                while (await invReader.ReadAsync())
                {
                    var invoiceId = invReader.GetInt32(0);

                    if (!invoicesMap.TryGetValue(invoiceId, out var invoice))
                    {
                        invoice = new BlInvoiceSummaryDto
                        {
                            Id = invoiceId,
                            InvoiceNumber = invReader.GetString(1),
                            InvoiceDate = invReader.IsDBNull(2) ? null : invReader.GetDateTime(2),
                            CustomerName = invReader.GetString(3),
                            ContainerCount = invReader.GetInt32(4),
                            TotalGrossWeight = invReader.GetDecimal(5)
                        };
                        invoicesMap[invoiceId] = invoice;
                    }

                    if (!invReader.IsDBNull(6))
                    {
                        invoice.Details.Add(new InvoiceDetailLineDto
                        {
                            DetailId = invReader.GetInt32(6),
                            LineNumber = invReader.GetInt32(7),
                            ItemDescription = invReader.IsDBNull(8) ? string.Empty : invReader.GetString(8),
                            ItemCode = invReader.IsDBNull(9) ? string.Empty : invReader.GetString(9),
                            Quantity = invReader.IsDBNull(10) ? 0 : invReader.GetInt32(10),
                            UnitOfMeasure = invReader.IsDBNull(11) ? string.Empty : invReader.GetString(11),
                            UnitPrice = invReader.IsDBNull(12) ? 0 : invReader.GetDecimal(12),
                            TotalPrice = invReader.IsDBNull(13) ? 0 : invReader.GetDecimal(13),
                            HsCode = invReader.IsDBNull(14) ? string.Empty : invReader.GetString(14),
                            OriginCountry = invReader.IsDBNull(15) ? string.Empty : invReader.GetString(15)
                        });
                    }
                }

                bl.Invoices.AddRange(invoicesMap.Values);

                return Ok(bl);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener detalle del B/L: {ex.Message}");
            }
        }

        // ============================================
        // GET: Buscar B/L por número
        // ============================================
        [HttpGet("search/{blNumber}")]
        public async Task<IActionResult> SearchByBlNumber(string blNumber)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        bl_id, bl_number, bl_date, vessel_name, 
                        port_of_loading, port_of_discharge,
                        total_containers, total_gross_weight, created_at
                    FROM bills_of_lading 
                    WHERE bl_number ILIKE @blNumber
                    ORDER BY bl_number";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@blNumber", $"%{blNumber}%");

                var result = new List<BlVehiculosListDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new BlVehiculosListDto
                    {
                        Id = reader.GetInt32(0),
                        BlNumber = reader.GetString(1),
                        BlDate = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                        VesselName = reader.GetString(3),
                        PortOfLoading = reader.GetString(4),
                        PortOfDischarge = reader.GetString(5),
                        TotalContainers = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                        InvoiceCount = 0,
                        CreatedAt = reader.GetDateTime(8)
                    });
                }

                if (result.Count == 0)
                    return NotFound($"No se encontraron B/L con número: {blNumber}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al buscar B/L: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear nuevo B/L
        // ============================================
        [HttpPost]
        public async Task<IActionResult> CreateBlVehiculos([FromBody] CreateBlVehiculosDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM bills_of_lading WHERE bl_number = @blNumber",
                    connection);
                checkCmd.Parameters.AddWithValue("@blNumber", dto.BlNumber);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (exists)
                    return BadRequest($"Ya existe un B/L con el número: {dto.BlNumber}");

                var insertQuery = @"
                    INSERT INTO bills_of_lading (
                        bl_number, bl_date, vessel_name, voyage_number,
                        port_of_loading, port_of_discharge, etd, eta,
                        shipping_line, agent_name, remarks,
                        total_containers, total_net_weight, total_gross_weight, total_volume,
                        created_at, updated_at
                    ) VALUES (
                        @blNumber, @blDate, @vesselName, @voyageNumber,
                        @portOfLoading, @portOfDischarge, @etd, @eta,
                        @shippingLine, @agentName, @remarks,
                        0, 0, 0, 0,
                        CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
                    ) RETURNING bl_id";

                using var cmd = new NpgsqlCommand(insertQuery, connection);
                cmd.Parameters.AddWithValue("@blNumber", dto.BlNumber);
                cmd.Parameters.AddWithValue("@blDate", dto.BlDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@vesselName", dto.VesselName);
                cmd.Parameters.AddWithValue("@voyageNumber", string.IsNullOrEmpty(dto.VoyageNumber) ? (object)DBNull.Value : dto.VoyageNumber);
                cmd.Parameters.AddWithValue("@portOfLoading", dto.PortOfLoading);
                cmd.Parameters.AddWithValue("@portOfDischarge", dto.PortOfDischarge);
                cmd.Parameters.AddWithValue("@etd", dto.Etd ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@eta", dto.Eta ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@shippingLine", string.IsNullOrEmpty(dto.ShippingLine) ? (object)DBNull.Value : dto.ShippingLine);
                cmd.Parameters.AddWithValue("@agentName", string.IsNullOrEmpty(dto.AgentName) ? (object)DBNull.Value : dto.AgentName);
                cmd.Parameters.AddWithValue("@remarks", string.IsNullOrEmpty(dto.Remarks) ? (object)DBNull.Value : dto.Remarks);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new
                {
                    success = true,
                    message = "B/L creado exitosamente",
                    id = newId
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear B/L: {ex.Message}");
            }
        }

        // ============================================
        // PUT: Actualizar B/L
        // ============================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBlVehiculos(int id, [FromBody] UpdateBlVehiculosDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM bills_of_lading WHERE bl_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"B/L con ID {id} no encontrado");

                if (!string.IsNullOrEmpty(dto.BlNumber))
                {
                    var checkNumberCmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM bills_of_lading WHERE bl_number = @blNumber AND bl_id != @id",
                        connection);
                    checkNumberCmd.Parameters.AddWithValue("@blNumber", dto.BlNumber);
                    checkNumberCmd.Parameters.AddWithValue("@id", id);

                    var numberExists = Convert.ToInt32(await checkNumberCmd.ExecuteScalarAsync()) > 0;
                    if (numberExists)
                        return BadRequest($"Ya existe otro B/L con el número: {dto.BlNumber}");
                }

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.BlNumber != null)
                {
                    updates.Add("bl_number = @blNumber");
                    parameters.Add(new NpgsqlParameter("@blNumber", dto.BlNumber));
                }
                if (dto.BlDate.HasValue)
                {
                    updates.Add("bl_date = @blDate");
                    parameters.Add(new NpgsqlParameter("@blDate", dto.BlDate.Value));
                }
                if (dto.VesselName != null)
                {
                    updates.Add("vessel_name = @vesselName");
                    parameters.Add(new NpgsqlParameter("@vesselName", dto.VesselName));
                }
                if (dto.VoyageNumber != null)
                {
                    updates.Add("voyage_number = @voyageNumber");
                    parameters.Add(new NpgsqlParameter("@voyageNumber", dto.VoyageNumber));
                }
                if (dto.PortOfLoading != null)
                {
                    updates.Add("port_of_loading = @portOfLoading");
                    parameters.Add(new NpgsqlParameter("@portOfLoading", dto.PortOfLoading));
                }
                if (dto.PortOfDischarge != null)
                {
                    updates.Add("port_of_discharge = @portOfDischarge");
                    parameters.Add(new NpgsqlParameter("@portOfDischarge", dto.PortOfDischarge));
                }
                if (dto.Etd.HasValue)
                {
                    updates.Add("etd = @etd");
                    parameters.Add(new NpgsqlParameter("@etd", dto.Etd.Value));
                }
                if (dto.Eta.HasValue)
                {
                    updates.Add("eta = @eta");
                    parameters.Add(new NpgsqlParameter("@eta", dto.Eta.Value));
                }
                if (dto.ShippingLine != null)
                {
                    updates.Add("shipping_line = @shippingLine");
                    parameters.Add(new NpgsqlParameter("@shippingLine", dto.ShippingLine));
                }
                if (dto.AgentName != null)
                {
                    updates.Add("agent_name = @agentName");
                    parameters.Add(new NpgsqlParameter("@agentName", dto.AgentName));
                }
                if (dto.Remarks != null)
                {
                    updates.Add("remarks = @remarks");
                    parameters.Add(new NpgsqlParameter("@remarks", dto.Remarks));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE bills_of_lading SET {string.Join(", ", updates)} WHERE bl_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "B/L actualizado exitosamente",
                        id
                    });
                }

                return BadRequest("No se pudo actualizar el B/L");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar B/L: {ex.Message}");
            }
        }

        // ============================================
        // DELETE: Eliminar B/L
        // ============================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBlVehiculos(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM bills_of_lading WHERE bl_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"B/L con ID {id} no encontrado");

                var checkInvoicesCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM invoices WHERE bl_id = @id",
                    connection);
                checkInvoicesCmd.Parameters.AddWithValue("@id", id);

                var hasInvoices = Convert.ToInt32(await checkInvoicesCmd.ExecuteScalarAsync()) > 0;
                if (hasInvoices)
                    return BadRequest("No se puede eliminar el B/L porque tiene invoices asociadas. Elimine primero las invoices.");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM bills_of_lading WHERE bl_id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "B/L eliminado exitosamente",
                        id
                    });
                }

                return BadRequest("No se pudo eliminar el B/L");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar B/L: {ex.Message}");
            }
        }

        // ============================================
        // GET: Contenedores de un B/L
        // ============================================
        [HttpGet("{id}/containers")]
        public async Task<IActionResult> GetContainersByBl(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM bills_of_lading WHERE bl_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);
                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"No se encontró el B/L con ID: {id}");

                var query = @"
                    SELECT
                        c.container_id,
                        c.order_id,
                        c.invoice_id,
                        c.bl_id,
                        c.serial_number,
                        c.container_number,
                        c.seal_number,
                        c.container_size,
                        c.item_category,
                        c.content_description,
                        c.chassis_numbers,
                        c.cab_numbers,
                        c.engine_numbers,
                        c.qty_packaging_units,
                        c.packaging_unit_type,
                        c.net_weight_kg,
                        c.gross_weight_kg,
                        c.volume_m3,
                        c.packing_date,
                        c.container_status,
                        c.remarks,
                        c.created_at,
                        c.updated_at,
                        i.invoice_number
                    FROM containers c
                    LEFT JOIN invoices i ON i.invoice_id = c.invoice_id
                    WHERE c.bl_id = @blId
                    ORDER BY c.invoice_id, c.serial_number";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@blId", id);

                var result = new List<BlContainerDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new BlContainerDto
                    {
                        ContainerId = reader.GetInt32(0),
                        OrderId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                        InvoiceId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                        BlId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                        SerialNumber = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                        ContainerNumber = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                        SealNumber = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                        ContainerSize = reader.IsDBNull(7) ? null : reader.GetString(7),
                        ItemCategory = reader.IsDBNull(8) ? null : reader.GetString(8),
                        ContentDescription = reader.IsDBNull(9) ? null : reader.GetString(9),
                        ChassisNumbers = reader.IsDBNull(10) ? Array.Empty<string>() : reader.GetFieldValue<string[]>(10),
                        CabNumbers = reader.IsDBNull(11) ? Array.Empty<string>() : reader.GetFieldValue<string[]>(11),
                        EngineNumbers = reader.IsDBNull(12) ? Array.Empty<string>() : reader.GetFieldValue<string[]>(12),
                        QtyPackagingUnits = reader.IsDBNull(13) ? (int?)null : reader.GetInt32(13),
                        PackagingUnitType = reader.IsDBNull(14) ? null : reader.GetString(14),
                        NetWeightKg = reader.IsDBNull(15) ? 0m : reader.GetDecimal(15),
                        GrossWeightKg = reader.IsDBNull(16) ? 0m : reader.GetDecimal(16),
                        VolumeM3 = reader.IsDBNull(17) ? 0m : reader.GetDecimal(17),
                        PackingDate = reader.IsDBNull(18) ? (DateTime?)null : reader.GetDateTime(18),
                        ContainerStatus = reader.IsDBNull(19) ? null : reader.GetString(19),
                        Remarks = reader.IsDBNull(20) ? null : reader.GetString(20),
                        CreatedAt = reader.GetDateTime(21),
                        UpdatedAt = reader.IsDBNull(22) ? (DateTime?)null : reader.GetDateTime(22),
                        InvoiceNumber = reader.IsDBNull(23) ? null : reader.GetString(23)
                    });
                }

                return Ok(new
                {
                    BlId = id,
                    TotalContainers = result.Count,
                    Containers = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener contenedores: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener estadísticas de B/L
        // ============================================
        [HttpGet("stats/summary")]
        public async Task<IActionResult> GetBlStatistics()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        COUNT(*) as total_bl,
                        COUNT(CASE WHEN bl_date >= CURRENT_DATE - INTERVAL '30 days' THEN 1 END) as recent_bl,
                        SUM(total_containers) as total_containers,
                        SUM(total_gross_weight) as total_gross_weight
                    FROM bills_of_lading";

                using var cmd = new NpgsqlCommand(query, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var stats = new
                    {
                        TotalBl = reader.GetInt32(0),
                        RecentBl = reader.GetInt32(1),
                        TotalContainers = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                        TotalGrossWeight = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3)
                    };

                    return Ok(stats);
                }

                return Ok(new { TotalBl = 0, RecentBl = 0, TotalContainers = 0, TotalGrossWeight = 0 });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener estadísticas: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear/Actualizar revisión de vehículos
        // ============================================
        [HttpPost("{id}/revision")]
        public async Task<IActionResult> SaveRevision(int id, [FromBody] SaveRevisionDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                using var transaction = await connection.BeginTransactionAsync();

                try
                {
                    // 1. Crear o obtener revisión existente
                    var revisionId = await GetOrCreateRevision(connection, transaction, id, dto.RevisedBy);

                    // 2. Limpiar ítems anteriores (si es actualización)
                    await ClearRevisionItems(connection, transaction, revisionId);

                    // 3. Insertar nuevos ítems
                    foreach (var item in dto.Items)
                    {
                        await InsertRevisionItem(connection, transaction, revisionId, dto.RevisedBy, item);
                    }

                    // 4. Actualizar contadores
                    await UpdateRevisionCounters(connection, transaction, revisionId);

                    await transaction.CommitAsync();

                    return Ok(new { success = true, revisionId });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al guardar revisión: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener revisión de vehículos
        // ============================================
        [HttpGet("{id}/revision")]
        public async Task<IActionResult> GetRevision(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar si existe revisión
                var checkQuery = "SELECT revision_id FROM bl_vehicle_revisions WHERE bl_id = @blId";
                using var checkCmd = new NpgsqlCommand(checkQuery, connection);
                checkCmd.Parameters.AddWithValue("@blId", id);

                var revisionIdObj = await checkCmd.ExecuteScalarAsync();
                if (revisionIdObj == null)
                {
                    return Ok(new RevisionResponseDto
                    {
                        BlId = id,
                        Items = new List<RevisionItemResponseDto>(),
                        Status = "not_started"
                    });
                }

                var revisionId = (int)revisionIdObj;

                // Obtener datos de la revisión y sus ítems
                var query = @"
                    SELECT 
                        r.revision_id,
                        r.bl_id,
                        r.revision_date,
                        r.revised_by,
                        r.total_items,
                        r.revised_items,
                        r.status,
                        r.notes,
                        i.item_id,
                        i.container_id,
                        i.item_type,
                        i.item_number,
                        i.status as item_status,
                        i.note as item_note,
                        i.revised_at,
                        c.container_number
                    FROM bl_vehicle_revisions r
                    LEFT JOIN bl_revision_items i ON i.revision_id = r.revision_id
                    LEFT JOIN containers c ON c.container_id = i.container_id
                    WHERE r.revision_id = @revisionId
                    ORDER BY i.item_type, i.item_number";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@revisionId", revisionId);

                using var reader = await cmd.ExecuteReaderAsync();

                RevisionResponseDto? revision = null;
                var items = new List<RevisionItemResponseDto>();

                while (await reader.ReadAsync())
                {
                    if (revision == null)
                    {
                        revision = new RevisionResponseDto
                        {
                            RevisionId = reader.GetInt32(0),
                            BlId = reader.GetInt32(1),
                            RevisionDate = reader.GetDateTime(2),
                            RevisedBy = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            TotalItems = reader.GetInt32(4),
                            RevisedItems = reader.GetInt32(5),
                            Status = reader.GetString(6),
                            Notes = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                            Items = items
                        };
                    }

                    // Si hay ítems (puede ser null si es LEFT JOIN)
                    if (!reader.IsDBNull(8))
                    {
                        items.Add(new RevisionItemResponseDto
                        {
                            ItemId = reader.GetInt32(8),
                            ContainerId = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),
                            ItemType = reader.GetString(10),
                            ItemNumber = reader.GetString(11),
                            Status = reader.GetString(12),
                            Note = reader.IsDBNull(13) ? string.Empty : reader.GetString(13),
                            RevisedAt = reader.IsDBNull(14) ? null : reader.GetDateTime(14),
                            ContainerNumber = reader.IsDBNull(15) ? string.Empty : reader.GetString(15)
                        });
                    }
                }

                if (revision == null)
                {
                    return NotFound($"No se encontró la revisión para el B/L: {id}");
                }

                return Ok(revision);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener revisión: {ex.Message}");
            }
        }

        // ============================================
        // MÉTODOS AUXILIARES PRIVADOS
        // ============================================

        private async Task<int> GetOrCreateRevision(NpgsqlConnection connection, NpgsqlTransaction transaction, int blId, string revisedBy)
        {
            // Buscar revisión existente
            var selectQuery = "SELECT revision_id FROM bl_vehicle_revisions WHERE bl_id = @blId";
            using var selectCmd = new NpgsqlCommand(selectQuery, connection, transaction);
            selectCmd.Parameters.AddWithValue("@blId", blId);

            var existingId = await selectCmd.ExecuteScalarAsync();
            if (existingId != null)
            {
                return (int)existingId;
            }

            // Crear nueva revisión
            var insertQuery = @"
                INSERT INTO bl_vehicle_revisions (bl_id, revision_date, revised_by, status)
                VALUES (@blId, CURRENT_TIMESTAMP, @revisedBy, 'in_progress')
                RETURNING revision_id";

            using var insertCmd = new NpgsqlCommand(insertQuery, connection, transaction);
            insertCmd.Parameters.AddWithValue("@blId", blId);
            insertCmd.Parameters.AddWithValue("@revisedBy", string.IsNullOrEmpty(revisedBy) ? (object)DBNull.Value : revisedBy);

            var newId = await insertCmd.ExecuteScalarAsync();
            return (int)newId!;
        }

        private async Task ClearRevisionItems(NpgsqlConnection connection, NpgsqlTransaction transaction, int revisionId)
        {
            var deleteQuery = "DELETE FROM bl_revision_items WHERE revision_id = @revisionId";
            using var cmd = new NpgsqlCommand(deleteQuery, connection, transaction);
            cmd.Parameters.AddWithValue("@revisionId", revisionId);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task InsertRevisionItem(NpgsqlConnection connection, NpgsqlTransaction transaction, int revisionId, string revisedBy, RevisionItemDto item)
        {
            var insertQuery = @"
                INSERT INTO bl_revision_items 
                    (revision_id, container_id, item_type, item_number, status, note, revised_at, revised_by)
                VALUES 
                    (@revisionId, @containerId, @itemType, @itemNumber, @status, @note, 
                     CASE WHEN @status != 'pending' THEN CURRENT_TIMESTAMP ELSE NULL END, 
                     CASE WHEN @status != 'pending' THEN @revisedBy ELSE NULL END)";

            using var cmd = new NpgsqlCommand(insertQuery, connection, transaction);
            cmd.Parameters.AddWithValue("@revisionId", revisionId);
            cmd.Parameters.AddWithValue("@containerId", item.ContainerId);
            cmd.Parameters.AddWithValue("@itemType", item.ItemType);
            cmd.Parameters.AddWithValue("@itemNumber", item.ItemNumber);
            cmd.Parameters.AddWithValue("@status", item.Status);
            cmd.Parameters.AddWithValue("@note", string.IsNullOrEmpty(item.Note) ? (object)DBNull.Value : item.Note);
            cmd.Parameters.AddWithValue("@revisedBy", string.IsNullOrEmpty(revisedBy) ? (object)DBNull.Value : revisedBy);

            await cmd.ExecuteNonQueryAsync();
        }

        private async Task UpdateRevisionCounters(NpgsqlConnection connection, NpgsqlTransaction transaction, int revisionId)
        {
            var updateQuery = @"
                UPDATE bl_vehicle_revisions 
                SET total_items = (SELECT COUNT(*) FROM bl_revision_items WHERE revision_id = @revisionId),
                    revised_items = (SELECT COUNT(*) FROM bl_revision_items WHERE revision_id = @revisionId AND status != 'pending'),
                    status = CASE 
                        WHEN (SELECT COUNT(*) FROM bl_revision_items WHERE revision_id = @revisionId) = 0 THEN 'in_progress'
                        WHEN (SELECT COUNT(*) FROM bl_revision_items WHERE revision_id = @revisionId AND status != 'pending') 
                             = (SELECT COUNT(*) FROM bl_revision_items WHERE revision_id = @revisionId) THEN 'completed'
                        ELSE 'in_progress'
                    END,
                    updated_at = CURRENT_TIMESTAMP
                WHERE revision_id = @revisionId";

            using var cmd = new NpgsqlCommand(updateQuery, connection, transaction);
            cmd.Parameters.AddWithValue("@revisionId", revisionId);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}