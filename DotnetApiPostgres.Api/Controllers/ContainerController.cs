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
    // DTOs para Container Management
    // ============================================

    public class ContainerDto
    {
        public int Id { get; set; }
        public string ContainerNumber { get; set; } = string.Empty;
        public string SealNumber { get; set; } = string.Empty;
        public string ContentDescription { get; set; } = string.Empty;
        public string[]? ChassisNumbers { get; set; }
        public string[]? CabNumbers { get; set; }
        public int QtyPackagingUnits { get; set; }
        public decimal NetWeightKg { get; set; }
        public decimal GrossWeightKg { get; set; }
        public decimal VolumeM3 { get; set; }
        public DateTime? PackingDate { get; set; }
        public string ContainerStatus { get; set; } = "stuffed";
        public string? Remarks { get; set; }
    }

    public class CreateContainerDto
    {
        [Required]
        public int OrderId { get; set; }

        [Required]
        public int InvoiceId { get; set; }

        [Required]
        public int BlId { get; set; }

        [Required]
        public int SerialNumber { get; set; }

        [Required]
        public string ContainerNumber { get; set; } = string.Empty;

        [Required]
        public string SealNumber { get; set; } = string.Empty;

        public string ContentDescription { get; set; } = string.Empty;
        public string[]? ChassisNumbers { get; set; }
        public string[]? CabNumbers { get; set; }
        public int QtyPackagingUnits { get; set; }
        public decimal NetWeightKg { get; set; }
        public decimal GrossWeightKg { get; set; }
        public decimal VolumeM3 { get; set; }
        public DateTime? PackingDate { get; set; }
        public string ContainerStatus { get; set; } = "stuffed";
        public string? Remarks { get; set; }
    }

    public class UpdateContainerDto
    {
        public string? SealNumber { get; set; }
        public string? ContentDescription { get; set; }
        public string[]? ChassisNumbers { get; set; }
        public string[]? CabNumbers { get; set; }
        public int? QtyPackagingUnits { get; set; }
        public decimal? NetWeightKg { get; set; }
        public decimal? GrossWeightKg { get; set; }
        public decimal? VolumeM3 { get; set; }
        public DateTime? PackingDate { get; set; }
        public string? ContainerStatus { get; set; }
        public string? Remarks { get; set; }
    }

    public class ContainerContentDto
    {
        public int Id { get; set; }
        public int ContainerId { get; set; }
        public string ItemTypeCode { get; set; } = string.Empty;
        public string ItemTypeName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string? Specifications { get; set; }
    }

    public class CreateContainerContentDto
    {
        [Required]
        public int ItemTypeId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; } = 1;

        public string? Specifications { get; set; }
    }

    public class ShippingOrderDto
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int BlId { get; set; }
        public string BlNumber { get; set; } = string.Empty;
        public string? OrderDescription { get; set; }
        public string Destination { get; set; } = string.Empty;
        public int TotalContainers { get; set; }
        public string ContainerType { get; set; } = string.Empty;
        public decimal TotalNetWeight { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public decimal TotalVolume { get; set; }
        public string OrderStatus { get; set; } = string.Empty;
    }

    public class CreateShippingOrderDto
    {
        [Required]
        public string OrderNumber { get; set; } = string.Empty;

        [Required]
        public int InvoiceId { get; set; }

        [Required]
        public int BlId { get; set; }

        public string? OrderDescription { get; set; }
        public string Destination { get; set; } = "Ecuador";
        public int? TotalContainers { get; set; }
        public string ContainerType { get; set; } = "40HC";
        public string OrderStatus { get; set; } = "pending";
    }

    public class InvoiceWithContainersDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }
        public int BlId { get; set; }
        public string BlNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public int ContainerCount { get; set; }
        public decimal TotalNetWeight { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public decimal TotalVolume { get; set; }
        public List<ContainerSummaryDto> Containers { get; set; } = new();
    }

    public class ContainerSummaryDto
    {
        public int Id { get; set; }
        public string ContainerNumber { get; set; } = string.Empty;
        public string SealNumber { get; set; } = string.Empty;
        public decimal GrossWeightKg { get; set; }
        public decimal VolumeM3 { get; set; }
        public string ContentDescription { get; set; } = string.Empty;
    }

    public class BlHierarchyDto
    {
        public int Id { get; set; }
        public string BlNumber { get; set; } = string.Empty;
        public DateTime? BlDate { get; set; }
        public string VesselName { get; set; } = string.Empty;
        public string PortOfLoading { get; set; } = string.Empty;
        public string PortOfDischarge { get; set; } = string.Empty;
        public int TotalContainers { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public decimal TotalVolume { get; set; }
        public List<InvoiceInBlDto> Invoices { get; set; } = new();
    }

    public class InvoiceInBlDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int ContainerCount { get; set; }
        public decimal TotalGrossWeight { get; set; }
        public List<ContainerSummaryDto> Containers { get; set; } = new();
    }

    [Route("api/[controller]")]
    [ApiController]
    public class ContainerController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // GET: Obtener jerarquía completa del B/L
        // ============================================
        [HttpGet("bl-hierarchy/{blId}")]
        public async Task<IActionResult> GetBlHierarchy(int blId)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que el B/L existe
                var blQuery = @"
                    SELECT bl_id, bl_number, bl_date, vessel_name, 
                           port_of_loading, port_of_discharge,
                           total_containers, total_gross_weight, total_volume
                    FROM bills_of_lading 
                    WHERE bl_id = @blId";

                using var blCmd = new NpgsqlCommand(blQuery, connection);
                blCmd.Parameters.AddWithValue("@blId", blId);

                using var blReader = await blCmd.ExecuteReaderAsync();
                if (!await blReader.ReadAsync())
                {
                    return NotFound($"No se encontró el B/L con ID: {blId}");
                }

                var hierarchy = new BlHierarchyDto
                {
                    Id = blReader.GetInt32(0),
                    BlNumber = blReader.GetString(1),
                    BlDate = blReader.IsDBNull(2) ? null : blReader.GetDateTime(2),
                    VesselName = blReader.IsDBNull(3) ? string.Empty : blReader.GetString(3),
                    PortOfLoading = blReader.IsDBNull(4) ? string.Empty : blReader.GetString(4),
                    PortOfDischarge = blReader.IsDBNull(5) ? string.Empty : blReader.GetString(5),
                    TotalContainers = blReader.IsDBNull(6) ? 0 : blReader.GetInt32(6),
                    TotalGrossWeight = blReader.IsDBNull(7) ? 0 : blReader.GetDecimal(7),
                    TotalVolume = blReader.IsDBNull(8) ? 0 : blReader.GetDecimal(8)
                };
                await blReader.CloseAsync();

                // Obtener invoices asociadas
                var invoicesQuery = @"
                    SELECT i.invoice_id, i.invoice_number, i.container_count, i.total_gross_weight
                    FROM invoices i
                    WHERE i.bl_id = @blId
                    ORDER BY i.invoice_number";

                using var invCmd = new NpgsqlCommand(invoicesQuery, connection);
                invCmd.Parameters.AddWithValue("@blId", blId);

                using var invReader = await invCmd.ExecuteReaderAsync();
                while (await invReader.ReadAsync())
                {
                    hierarchy.Invoices.Add(new InvoiceInBlDto
                    {
                        Id = invReader.GetInt32(0),
                        InvoiceNumber = invReader.GetString(1),
                        ContainerCount = invReader.IsDBNull(2) ? 0 : invReader.GetInt32(2),
                        TotalGrossWeight = invReader.IsDBNull(3) ? 0 : invReader.GetDecimal(3)
                    });
                }
                await invReader.CloseAsync();

                // Obtener contenedores por invoice
                foreach (var invoice in hierarchy.Invoices)
                {
                    var containersQuery = @"
                        SELECT c.container_id, c.container_number, c.seal_number,
                               c.gross_weight_kg, c.volume_m3, c.content_description
                        FROM containers c
                        WHERE c.invoice_id = @invoiceId
                        ORDER BY c.serial_number";

                    using var contCmd = new NpgsqlCommand(containersQuery, connection);
                    contCmd.Parameters.AddWithValue("@invoiceId", invoice.Id);

                    using var contReader = await contCmd.ExecuteReaderAsync();
                    while (await contReader.ReadAsync())
                    {
                        invoice.Containers.Add(new ContainerSummaryDto
                        {
                            Id = contReader.GetInt32(0),
                            ContainerNumber = contReader.GetString(1),
                            SealNumber = contReader.GetString(2),
                            GrossWeightKg = contReader.GetDecimal(3),
                            VolumeM3 = contReader.GetDecimal(4),
                            ContentDescription = contReader.IsDBNull(5) ? string.Empty : contReader.GetString(5)
                        });
                    }
                    await contReader.CloseAsync();
                }

                return Ok(hierarchy);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener invoice con sus contenedores
        // ============================================
        [HttpGet("invoice/{invoiceId}")]
        public async Task<IActionResult> GetInvoiceWithContainers(int invoiceId)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        i.invoice_id, i.invoice_number, i.invoice_date,
                        i.bl_id, bl.bl_number,
                        cus.company_name as customer_name,
                        i.container_count, i.total_net_weight, 
                        i.total_gross_weight, i.total_volume
                    FROM invoices i
                    JOIN bills_of_lading bl ON i.bl_id = bl.bl_id
                    LEFT JOIN customers cus ON i.customer_id = cus.customer_id
                    WHERE i.invoice_id = @invoiceId";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@invoiceId", invoiceId);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return NotFound($"No se encontró la invoice con ID: {invoiceId}");
                }

                var result = new InvoiceWithContainersDto
                {
                    Id = reader.GetInt32(0),
                    InvoiceNumber = reader.GetString(1),
                    InvoiceDate = reader.GetDateTime(2),
                    BlId = reader.GetInt32(3),
                    BlNumber = reader.GetString(4),
                    CustomerName = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                    ContainerCount = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                    TotalNetWeight = reader.IsDBNull(7) ? 0 : reader.GetDecimal(7),
                    TotalGrossWeight = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
                    TotalVolume = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9)
                };
                await reader.CloseAsync();

                // Obtener contenedores
                var containersQuery = @"
                    SELECT container_id, container_number, seal_number,
                           gross_weight_kg, volume_m3, content_description
                    FROM containers
                    WHERE invoice_id = @invoiceId
                    ORDER BY serial_number";

                using var contCmd = new NpgsqlCommand(containersQuery, connection);
                contCmd.Parameters.AddWithValue("@invoiceId", invoiceId);

                using var contReader = await contCmd.ExecuteReaderAsync();
                while (await contReader.ReadAsync())
                {
                    result.Containers.Add(new ContainerSummaryDto
                    {
                        Id = contReader.GetInt32(0),
                        ContainerNumber = contReader.GetString(1),
                        SealNumber = contReader.GetString(2),
                        GrossWeightKg = contReader.GetDecimal(3),
                        VolumeM3 = contReader.GetDecimal(4),
                        ContentDescription = contReader.IsDBNull(5) ? string.Empty : contReader.GetString(5)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener todos los contenedores
        // ============================================
        [HttpGet("containers")]
        public async Task<IActionResult> GetAllContainers([FromQuery] int? invoiceId, [FromQuery] int? blId)
        {
            var result = new List<ContainerDto>();
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        c.container_id, c.container_number, c.seal_number,
                        c.content_description, c.chassis_numbers, c.cab_numbers,
                        c.qty_packaging_units, c.net_weight_kg, c.gross_weight_kg,
                        c.volume_m3, c.packing_date, c.container_status, c.remarks,
                        i.invoice_number, bl.bl_number
                    FROM containers c
                    JOIN invoices i ON c.invoice_id = i.invoice_id
                    JOIN bills_of_lading bl ON c.bl_id = bl.bl_id
                    WHERE 1=1";

                if (invoiceId.HasValue)
                    query += " AND c.invoice_id = @invoiceId";
                if (blId.HasValue)
                    query += " AND c.bl_id = @blId";

                query += " ORDER BY c.container_number";

                using var cmd = new NpgsqlCommand(query, connection);
                if (invoiceId.HasValue)
                    cmd.Parameters.AddWithValue("@invoiceId", invoiceId.Value);
                if (blId.HasValue)
                    cmd.Parameters.AddWithValue("@blId", blId.Value);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new ContainerDto
                    {
                        Id = reader.GetInt32(0),
                        ContainerNumber = reader.GetString(1),
                        SealNumber = reader.GetString(2),
                        ContentDescription = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                        ChassisNumbers = reader.IsDBNull(4) ? null : (string[])reader.GetValue(4),
                        CabNumbers = reader.IsDBNull(5) ? null : (string[])reader.GetValue(5),
                        QtyPackagingUnits = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
                        NetWeightKg = reader.GetDecimal(7),
                        GrossWeightKg = reader.GetDecimal(8),
                        VolumeM3 = reader.GetDecimal(9),
                        PackingDate = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
                        ContainerStatus = reader.GetString(11),
                        Remarks = reader.IsDBNull(12) ? null : reader.GetString(12)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener contenedor por ID con contenido
        // ============================================
        [HttpGet("containers/{id}")]
        public async Task<IActionResult> GetContainerById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Obtener contenedor
                var query = @"
                    SELECT 
                        c.*, i.invoice_number, so.order_number, bl.bl_number
                    FROM containers c
                    JOIN invoices i ON c.invoice_id = i.invoice_id
                    JOIN shipping_orders so ON c.order_id = so.order_id
                    JOIN bills_of_lading bl ON c.bl_id = bl.bl_id
                    WHERE c.container_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return NotFound($"No se encontró el contenedor con ID: {id}");
                }

                var container = new
                {
                    Id = reader.GetInt32(0),
                    ContainerNumber = reader.GetString(1),
                    // ... mapear todas las propiedades
                    InvoiceNumber = reader.GetString(reader.GetOrdinal("invoice_number")),
                    OrderNumber = reader.GetString(reader.GetOrdinal("order_number")),
                    BlNumber = reader.GetString(reader.GetOrdinal("bl_number"))
                };
                await reader.CloseAsync();

                // Obtener contenido del contenedor
                var contentQuery = @"
                    SELECT 
                        cc.content_id, cc.container_id,
                        it.type_code, it.type_name, it.type_name_es,
                        cc.quantity, cc.specifications
                    FROM container_contents cc
                    JOIN item_types it ON cc.item_type_id = it.item_type_id
                    WHERE cc.container_id = @id";

                using var contentCmd = new NpgsqlCommand(contentQuery, connection);
                contentCmd.Parameters.AddWithValue("@id", id);

                var contents = new List<ContainerContentDto>();
                using var contentReader = await contentCmd.ExecuteReaderAsync();
                while (await contentReader.ReadAsync())
                {
                    contents.Add(new ContainerContentDto
                    {
                        Id = contentReader.GetInt32(0),
                        ContainerId = contentReader.GetInt32(1),
                        ItemTypeCode = contentReader.GetString(2),
                        ItemTypeName = contentReader.GetString(3),
                        Quantity = contentReader.GetInt32(5),
                        Specifications = contentReader.IsDBNull(6) ? null : contentReader.GetString(6)
                    });
                }

                return Ok(new { container, contents });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear nuevo contenedor
        // ============================================
        [HttpPost("containers")]
        public async Task<IActionResult> CreateContainer([FromBody] CreateContainerDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que la orden existe
                var checkOrder = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM shipping_orders WHERE order_id = @orderId", connection);
                checkOrder.Parameters.AddWithValue("@orderId", dto.OrderId);
                var orderExists = Convert.ToInt32(await checkOrder.ExecuteScalarAsync()) > 0;

                if (!orderExists)
                    return BadRequest($"La orden con ID {dto.OrderId} no existe");

                // Verificar que el número de contenedor no exista
                var checkContainer = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM containers WHERE container_number = @containerNumber", connection);
                checkContainer.Parameters.AddWithValue("@containerNumber", dto.ContainerNumber);
                var containerExists = Convert.ToInt32(await checkContainer.ExecuteScalarAsync()) > 0;

                if (containerExists)
                    return BadRequest($"El contenedor {dto.ContainerNumber} ya existe");

                // Insertar contenedor
                var insertQuery = @"
                    INSERT INTO containers (
                        order_id, invoice_id, bl_id, serial_number, container_number,
                        seal_number, content_description, chassis_numbers, cab_numbers,
                        qty_packaging_units, net_weight_kg, gross_weight_kg, volume_m3,
                        packing_date, container_status, remarks
                    ) VALUES (
                        @orderId, @invoiceId, @blId, @serialNumber, @containerNumber,
                        @sealNumber, @contentDescription, @chassisNumbers, @cabNumbers,
                        @qtyPackagingUnits, @netWeightKg, @grossWeightKg, @volumeM3,
                        @packingDate, @containerStatus, @remarks
                    ) RETURNING container_id";

                using var cmd = new NpgsqlCommand(insertQuery, connection);
                cmd.Parameters.AddWithValue("@orderId", dto.OrderId);
                cmd.Parameters.AddWithValue("@invoiceId", dto.InvoiceId);
                cmd.Parameters.AddWithValue("@blId", dto.BlId);
                cmd.Parameters.AddWithValue("@serialNumber", dto.SerialNumber);
                cmd.Parameters.AddWithValue("@containerNumber", dto.ContainerNumber);
                cmd.Parameters.AddWithValue("@sealNumber", dto.SealNumber);
                cmd.Parameters.AddWithValue("@contentDescription", dto.ContentDescription ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@chassisNumbers", dto.ChassisNumbers ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@cabNumbers", dto.CabNumbers ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@qtyPackagingUnits", dto.QtyPackagingUnits);
                cmd.Parameters.AddWithValue("@netWeightKg", dto.NetWeightKg);
                cmd.Parameters.AddWithValue("@grossWeightKg", dto.GrossWeightKg);
                cmd.Parameters.AddWithValue("@volumeM3", dto.VolumeM3);
                cmd.Parameters.AddWithValue("@packingDate", dto.PackingDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@containerStatus", dto.ContainerStatus);
                cmd.Parameters.AddWithValue("@remarks", dto.Remarks ?? (object)DBNull.Value);

                var newId = await cmd.ExecuteScalarAsync();

                // Actualizar totales en la orden
                await UpdateOrderTotals(connection, dto.OrderId);

                // Actualizar totales en la invoice
                await UpdateInvoiceTotals(connection, dto.InvoiceId);

                // Actualizar totales en el B/L
                await UpdateBlTotals(connection, dto.BlId);

                return Ok(new
                {
                    success = true,
                    message = "Contenedor creado exitosamente",
                    id = newId
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear contenedor: {ex.Message}");
            }
        }

        // ============================================
        // PUT: Actualizar contenedor
        // ============================================
        [HttpPut("containers/{id}")]
        public async Task<IActionResult> UpdateContainer(int id, [FromBody] UpdateContainerDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que existe
                var checkCmd = new NpgsqlCommand(
                    "SELECT order_id, invoice_id, bl_id FROM containers WHERE container_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                using var reader = await checkCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Contenedor con ID {id} no encontrado");

                var orderId = reader.GetInt32(0);
                var invoiceId = reader.GetInt32(1);
                var blId = reader.GetInt32(2);
                await reader.CloseAsync();

                // Construir query dinámica
                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.SealNumber != null)
                {
                    updates.Add("seal_number = @sealNumber");
                    parameters.Add(new NpgsqlParameter("@sealNumber", dto.SealNumber));
                }
                if (dto.ContentDescription != null)
                {
                    updates.Add("content_description = @contentDescription");
                    parameters.Add(new NpgsqlParameter("@contentDescription", dto.ContentDescription));
                }
                if (dto.ChassisNumbers != null)
                {
                    updates.Add("chassis_numbers = @chassisNumbers");
                    parameters.Add(new NpgsqlParameter("@chassisNumbers", dto.ChassisNumbers));
                }
                if (dto.CabNumbers != null)
                {
                    updates.Add("cab_numbers = @cabNumbers");
                    parameters.Add(new NpgsqlParameter("@cabNumbers", dto.CabNumbers));
                }
                if (dto.QtyPackagingUnits.HasValue)
                {
                    updates.Add("qty_packaging_units = @qtyPackagingUnits");
                    parameters.Add(new NpgsqlParameter("@qtyPackagingUnits", dto.QtyPackagingUnits.Value));
                }
                if (dto.NetWeightKg.HasValue)
                {
                    updates.Add("net_weight_kg = @netWeightKg");
                    parameters.Add(new NpgsqlParameter("@netWeightKg", dto.NetWeightKg.Value));
                }
                if (dto.GrossWeightKg.HasValue)
                {
                    updates.Add("gross_weight_kg = @grossWeightKg");
                    parameters.Add(new NpgsqlParameter("@grossWeightKg", dto.GrossWeightKg.Value));
                }
                if (dto.VolumeM3.HasValue)
                {
                    updates.Add("volume_m3 = @volumeM3");
                    parameters.Add(new NpgsqlParameter("@volumeM3", dto.VolumeM3.Value));
                }
                if (dto.PackingDate.HasValue)
                {
                    updates.Add("packing_date = @packingDate");
                    parameters.Add(new NpgsqlParameter("@packingDate", dto.PackingDate.Value));
                }
                if (dto.ContainerStatus != null)
                {
                    updates.Add("container_status = @containerStatus");
                    parameters.Add(new NpgsqlParameter("@containerStatus", dto.ContainerStatus));
                }
                if (dto.Remarks != null)
                {
                    updates.Add("remarks = @remarks");
                    parameters.Add(new NpgsqlParameter("@remarks", dto.Remarks));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                var query = $"UPDATE containers SET {string.Join(", ", updates)}, updated_at = CURRENT_TIMESTAMP WHERE container_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Actualizar totales
                    await UpdateOrderTotals(connection, orderId);
                    await UpdateInvoiceTotals(connection, invoiceId);
                    await UpdateBlTotals(connection, blId);

                    return Ok(new { message = "Contenedor actualizado exitosamente", id });
                }

                return BadRequest("No se pudo actualizar el contenedor");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar contenedor: {ex.Message}");
            }
        }

        // ============================================
        // DELETE: Eliminar contenedor
        // ============================================
        [HttpDelete("containers/{id}")]
        public async Task<IActionResult> DeleteContainer(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Obtener IDs antes de eliminar para actualizar totales después
                var getIdsCmd = new NpgsqlCommand(
                    "SELECT order_id, invoice_id, bl_id FROM containers WHERE container_id = @id",
                    connection);
                getIdsCmd.Parameters.AddWithValue("@id", id);

                using var reader = await getIdsCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Contenedor con ID {id} no encontrado");

                var orderId = reader.GetInt32(0);
                var invoiceId = reader.GetInt32(1);
                var blId = reader.GetInt32(2);
                await reader.CloseAsync();

                // Eliminar (cascade eliminará contenidos)
                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM containers WHERE container_id = @id", connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Actualizar totales
                    await UpdateOrderTotals(connection, orderId);
                    await UpdateInvoiceTotals(connection, invoiceId);
                    await UpdateBlTotals(connection, blId);

                    return Ok(new { message = "Contenedor eliminado exitosamente", id });
                }

                return BadRequest("No se pudo eliminar el contenedor");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar contenedor: {ex.Message}");
            }
        }

        // ============================================
        // POST: Agregar contenido a contenedor
        // ============================================
        [HttpPost("containers/{containerId}/contents")]
        public async Task<IActionResult> AddContainerContent(int containerId, [FromBody] CreateContainerContentDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que el contenedor existe
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM containers WHERE container_id = @containerId",
                    connection);
                checkCmd.Parameters.AddWithValue("@containerId", containerId);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                    return NotFound($"Contenedor con ID {containerId} no encontrado");

                // Insertar contenido
                var insertQuery = @"
                    INSERT INTO container_contents (container_id, item_type_id, quantity, specifications)
                    VALUES (@containerId, @itemTypeId, @quantity, @specifications)
                    RETURNING content_id";

                using var cmd = new NpgsqlCommand(insertQuery, connection);
                cmd.Parameters.AddWithValue("@containerId", containerId);
                cmd.Parameters.AddWithValue("@itemTypeId", dto.ItemTypeId);
                cmd.Parameters.AddWithValue("@quantity", dto.Quantity);
                cmd.Parameters.AddWithValue("@specifications", dto.Specifications ?? (object)DBNull.Value);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new
                {
                    success = true,
                    message = "Contenido agregado exitosamente",
                    id = newId
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al agregar contenido: {ex.Message}");
            }
        }

        // ============================================
        // GET: Buscar contenedor por número de chasis
        // ============================================
        [HttpGet("search-by-chassis/{chassisNumber}")]
        public async Task<IActionResult> SearchByChassis(string chassisNumber)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        c.container_id, c.container_number, c.seal_number,
                        c.chassis_numbers, c.cab_numbers,
                        i.invoice_number, bl.bl_number
                    FROM containers c
                    JOIN invoices i ON c.invoice_id = i.invoice_id
                    JOIN bills_of_lading bl ON c.bl_id = bl.bl_id
                    WHERE c.chassis_numbers @> ARRAY[@chassisNumber]::text[]";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@chassisNumber", chassisNumber);

                var result = new List<object>();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        ContainerId = reader.GetInt32(0),
                        ContainerNumber = reader.GetString(1),
                        SealNumber = reader.GetString(2),
                        ChassisNumbers = reader.GetValue(3),
                        CabNumbers = reader.GetValue(4),
                        InvoiceNumber = reader.GetString(5),
                        BlNumber = reader.GetString(6)
                    });
                }

                if (result.Count == 0)
                    return NotFound($"No se encontraron contenedores con el chasis: {chassisNumber}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================
        // GET: Resumen de inventario por tipo de item
        // ============================================
        [HttpGet("inventory-summary")]
        public async Task<IActionResult> GetInventorySummary([FromQuery] int? blId)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        it.type_code,
                        it.type_name,
                        it.type_name_es,
                        SUM(cc.quantity) as total_quantity,
                        COUNT(DISTINCT cc.container_id) as containers_count
                    FROM container_contents cc
                    JOIN item_types it ON cc.item_type_id = it.item_type_id
                    JOIN containers c ON cc.container_id = c.container_id
                    WHERE 1=1";

                if (blId.HasValue)
                    query += " AND c.bl_id = @blId";

                query += " GROUP BY it.item_type_id, it.type_code, it.type_name, it.type_name_es";

                using var cmd = new NpgsqlCommand(query, connection);
                if (blId.HasValue)
                    cmd.Parameters.AddWithValue("@blId", blId.Value);

                var result = new List<object>();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        TypeCode = reader.GetString(0),
                        TypeName = reader.GetString(1),
                        TypeNameEs = reader.IsDBNull(2) ? null : reader.GetString(2),
                        TotalQuantity = reader.GetInt64(3),
                        ContainersCount = reader.GetInt32(4)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // ============================================
        // MÉTODOS PRIVADOS AUXILIARES
        // ============================================

        private async Task UpdateOrderTotals(NpgsqlConnection connection, int orderId)
        {
            var query = @"
                UPDATE shipping_orders 
                SET 
                    total_containers = (SELECT COUNT(*) FROM containers WHERE order_id = @orderId),
                    total_net_weight = (SELECT COALESCE(SUM(net_weight_kg), 0) FROM containers WHERE order_id = @orderId),
                    total_gross_weight = (SELECT COALESCE(SUM(gross_weight_kg), 0) FROM containers WHERE order_id = @orderId),
                    total_volume = (SELECT COALESCE(SUM(volume_m3), 0) FROM containers WHERE order_id = @orderId),
                    updated_at = CURRENT_TIMESTAMP
                WHERE order_id = @orderId";

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@orderId", orderId);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task UpdateInvoiceTotals(NpgsqlConnection connection, int invoiceId)
        {
            var query = @"
                UPDATE invoices 
                SET 
                    container_count = (SELECT COUNT(*) FROM containers WHERE invoice_id = @invoiceId),
                    total_net_weight = (SELECT COALESCE(SUM(net_weight_kg), 0) FROM containers WHERE invoice_id = @invoiceId),
                    total_gross_weight = (SELECT COALESCE(SUM(gross_weight_kg), 0) FROM containers WHERE invoice_id = @invoiceId),
                    total_volume = (SELECT COALESCE(SUM(volume_m3), 0) FROM containers WHERE invoice_id = @invoiceId),
                    updated_at = CURRENT_TIMESTAMP
                WHERE invoice_id = @invoiceId";

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@invoiceId", invoiceId);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task UpdateBlTotals(NpgsqlConnection connection, int blId)
        {
            var query = @"
                UPDATE bills_of_lading 
                SET 
                    total_containers = (SELECT COUNT(*) FROM containers WHERE bl_id = @blId),
                    total_net_weight = (SELECT COALESCE(SUM(net_weight_kg), 0) FROM containers WHERE bl_id = @blId),
                    total_gross_weight = (SELECT COALESCE(SUM(gross_weight_kg), 0) FROM containers WHERE bl_id = @blId),
                    total_volume = (SELECT COALESCE(SUM(volume_m3), 0) FROM containers WHERE bl_id = @blId),
                    updated_at = CURRENT_TIMESTAMP
                WHERE bl_id = @blId";

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@blId", blId);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}