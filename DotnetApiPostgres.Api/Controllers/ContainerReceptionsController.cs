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
    // DTOs para Recepción de Contenedores
    // ============================================

    // Empresas de Transporte
    public class TransportCompanyDto
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Ruc { get; set; }
        public string? ContactPhone { get; set; }
        public string? ContactEmail { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateTransportCompanyDto
    {
        [Required]
        public string CompanyName { get; set; } = string.Empty;
        public string? Ruc { get; set; }
        public string? ContactPhone { get; set; }
        public string? ContactEmail { get; set; }
        public string? Address { get; set; }
    }

    public class UpdateTransportCompanyDto
    {
        public string? CompanyName { get; set; }
        public string? Ruc { get; set; }
        public string? ContactPhone { get; set; }
        public string? ContactEmail { get; set; }
        public string? Address { get; set; }
        public bool? IsActive { get; set; }
    }

    // Conductores
    public class DriverDto
    {
        public int DriverId { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string IdCard { get; set; } = string.Empty;
        public string? LicenseNumber { get; set; }
        public string? Phone { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateDriverDto
    {
        [Required]
        public int CompanyId { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string IdCard { get; set; } = string.Empty;

        public string? LicenseNumber { get; set; }
        public string? Phone { get; set; }
    }

    public class UpdateDriverDto
    {
        public int? CompanyId { get; set; }
        public string? FullName { get; set; }
        public string? IdCard { get; set; }
        public string? LicenseNumber { get; set; }
        public string? Phone { get; set; }
        public bool? IsActive { get; set; }
    }

    // Unidades de Transporte
    public class TransportUnitDto
    {
        public int UnitId { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string PlateNumber { get; set; } = string.Empty;
        public string? UnitType { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public int? Year { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateTransportUnitDto
    {
        [Required]
        public int CompanyId { get; set; }

        [Required]
        public string PlateNumber { get; set; } = string.Empty;

        public string? UnitType { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public int? Year { get; set; }
    }

    public class UpdateTransportUnitDto
    {
        public int? CompanyId { get; set; }
        public string? PlateNumber { get; set; }
        public string? UnitType { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public int? Year { get; set; }
        public bool? IsActive { get; set; }
    }

    // Recepción de Contenedores
    public class ContainerReceptionDto
    {
        public int ReceptionId { get; set; }
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public int DriverId { get; set; }
        public string DriverName { get; set; } = string.Empty;
        public string DriverIdCard { get; set; } = string.Empty;
        public int UnitId { get; set; }
        public string PlateNumber { get; set; } = string.Empty;
        public string? ContainerNumber { get; set; }
        public string? ContainerType { get; set; }
        public string? SealNumber { get; set; }
        public string? BlNumber { get; set; }
        public DateTime EntryDate { get; set; }
        public TimeSpan EntryTime { get; set; }
        public TimeSpan? ExitTime { get; set; }
        public string ReceptionStatus { get; set; } = string.Empty;
        public string? GeneralObservations { get; set; }
        public string? DeliveredBy { get; set; }
        public string? ReceivedBy { get; set; }
        public DateTime? CreatedAt { get; set; }
        public bool? HasInspection { get; set; }
    }

    public class ContainerReceptionDetailDto : ContainerReceptionDto
    {
        public ContainerInspectionDto? Inspection { get; set; }
    }

    public class CreateContainerReceptionDto
    {
        [Required]
        public int CompanyId { get; set; }

        [Required]
        public int DriverId { get; set; }

        [Required]
        public int UnitId { get; set; }

        public string? ContainerNumber { get; set; }
        public string? ContainerType { get; set; }
        public string? SealNumber { get; set; }
        public string? BlNumber { get; set; }

        public DateTime? EntryDate { get; set; }
        public TimeSpan? EntryTime { get; set; }
        public string? GeneralObservations { get; set; }
        public string? DeliveredBy { get; set; }
        public string? ReceivedBy { get; set; }
    }

    public class UpdateContainerReceptionDto
    {
        public int? CompanyId { get; set; }
        public int? DriverId { get; set; }
        public int? UnitId { get; set; }
        public string? ContainerNumber { get; set; }
        public string? ContainerType { get; set; }
        public string? SealNumber { get; set; }
        public string? BlNumber { get; set; }
        public DateTime? EntryDate { get; set; }
        public TimeSpan? EntryTime { get; set; }
        public TimeSpan? ExitTime { get; set; }
        public string? ReceptionStatus { get; set; }
        public string? GeneralObservations { get; set; }
        public string? DeliveredBy { get; set; }
        public string? ReceivedBy { get; set; }
    }

    // Inspección de Contenedores
    public class ContainerInspectionDto
    {
        public int InspectionId { get; set; }
        public int ReceptionId { get; set; }
        public string? OverallCondition { get; set; }

        // Estructura
        public string? TrailerBaseCondition { get; set; }
        public string? TrailerBaseNotes { get; set; }
        public string? DoorsCondition { get; set; }
        public string? DoorsNotes { get; set; }
        public string? RightWallCondition { get; set; }
        public string? RightWallNotes { get; set; }
        public string? RoofCondition { get; set; }
        public string? RoofNotes { get; set; }
        public string? FrontWallCondition { get; set; }
        public string? FrontWallNotes { get; set; }
        public string? LeftWallCondition { get; set; }
        public string? LeftWallNotes { get; set; }
        public string? FloorCondition { get; set; }
        public string? FloorNotes { get; set; }

        // Sellos
        public bool? LockMechanismOk { get; set; }
        public bool? SealPullTestOk { get; set; }
        public bool? SealTwistTestOk { get; set; }
        public string? SealCondition { get; set; }
        public string? SealNotes { get; set; }

        public List<string>? Photos { get; set; }
        public string? InspectedBy { get; set; }
        public DateTime InspectionDate { get; set; }
        public bool IsApproved { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class CreateContainerInspectionDto
    {
        [Required]
        public int ReceptionId { get; set; }

        public string? OverallCondition { get; set; }

        // Estructura
        public string? TrailerBaseCondition { get; set; }
        public string? TrailerBaseNotes { get; set; }
        public string? DoorsCondition { get; set; }
        public string? DoorsNotes { get; set; }
        public string? RightWallCondition { get; set; }
        public string? RightWallNotes { get; set; }
        public string? RoofCondition { get; set; }
        public string? RoofNotes { get; set; }
        public string? FrontWallCondition { get; set; }
        public string? FrontWallNotes { get; set; }
        public string? LeftWallCondition { get; set; }
        public string? LeftWallNotes { get; set; }
        public string? FloorCondition { get; set; }
        public string? FloorNotes { get; set; }

        // Sellos
        public bool? LockMechanismOk { get; set; }
        public bool? SealPullTestOk { get; set; }
        public bool? SealTwistTestOk { get; set; }
        public string? SealCondition { get; set; }
        public string? SealNotes { get; set; }

        public List<string>? Photos { get; set; }
        public string? InspectedBy { get; set; }
        public bool? IsApproved { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class UpdateContainerInspectionDto
    {
        public string? OverallCondition { get; set; }
        public string? TrailerBaseCondition { get; set; }
        public string? TrailerBaseNotes { get; set; }
        public string? DoorsCondition { get; set; }
        public string? DoorsNotes { get; set; }
        public string? RightWallCondition { get; set; }
        public string? RightWallNotes { get; set; }
        public string? RoofCondition { get; set; }
        public string? RoofNotes { get; set; }
        public string? FrontWallCondition { get; set; }
        public string? FrontWallNotes { get; set; }
        public string? LeftWallCondition { get; set; }
        public string? LeftWallNotes { get; set; }
        public string? FloorCondition { get; set; }
        public string? FloorNotes { get; set; }
        public bool? LockMechanismOk { get; set; }
        public bool? SealPullTestOk { get; set; }
        public bool? SealTwistTestOk { get; set; }
        public string? SealCondition { get; set; }
        public string? SealNotes { get; set; }
        public List<string>? Photos { get; set; }
        public string? InspectedBy { get; set; }
        public bool? IsApproved { get; set; }
        public string? RejectionReason { get; set; }
    }

    // DTOs para respuestas y filtros
    public class ReceptionStatsDto
    {
        public int TotalReceptions { get; set; }
        public int PendingReceptions { get; set; }
        public int CompletedReceptions { get; set; }
        public int TodayReceptions { get; set; }
        public int WeekReceptions { get; set; }
    }


    public class FindOrCreateDriverDto
    {
        public int CompanyId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? IdCard { get; set; }
    }

    public class FindOrCreateUnitDto
    {
        public int CompanyId { get; set; }
        public string PlateNumber { get; set; } = string.Empty;
    }

    [Route("api/[controller]")]
    [ApiController]
    public class ContainerReceptionsController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // EMPRESAS DE TRANSPORTE
        // ============================================

        [HttpGet("companies")]
        public async Task<IActionResult> GetAllCompanies([FromQuery] bool? isActive = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT * FROM transport_companies WHERE 1=1";
                var parameters = new List<NpgsqlParameter>();

                if (isActive.HasValue)
                {
                    query += " AND is_active = @isActive";
                    parameters.Add(new NpgsqlParameter("@isActive", isActive.Value));
                }

                query += " ORDER BY company_name";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<TransportCompanyDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new TransportCompanyDto
                    {
                        CompanyId = reader.GetInt32(0),
                        CompanyName = reader.GetString(1),
                        Ruc = reader.IsDBNull(2) ? null : reader.GetString(2),
                        ContactPhone = reader.IsDBNull(3) ? null : reader.GetString(3),
                        ContactEmail = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Address = reader.IsDBNull(5) ? null : reader.GetString(5),
                        IsActive = reader.GetBoolean(6),
                        CreatedAt = reader.GetDateTime(7)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener empresas: {ex.Message}");
            }
        }

        [HttpGet("companies/{id}")]
        public async Task<IActionResult> GetCompanyById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT * FROM transport_companies WHERE company_id = @id";
                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Empresa con ID {id} no encontrada");

                var company = new TransportCompanyDto
                {
                    CompanyId = reader.GetInt32(0),
                    CompanyName = reader.GetString(1),
                    Ruc = reader.IsDBNull(2) ? null : reader.GetString(2),
                    ContactPhone = reader.IsDBNull(3) ? null : reader.GetString(3),
                    ContactEmail = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Address = reader.IsDBNull(5) ? null : reader.GetString(5),
                    IsActive = reader.GetBoolean(6),
                    CreatedAt = reader.GetDateTime(7)
                };

                return Ok(company);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener empresa: {ex.Message}");
            }
        }

        [HttpPost("companies")]
        public async Task<IActionResult> CreateCompany([FromBody] CreateTransportCompanyDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar RUC único si se proporciona
                if (!string.IsNullOrEmpty(dto.Ruc))
                {
                    var checkCmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM transport_companies WHERE ruc = @ruc",
                        connection);
                    checkCmd.Parameters.AddWithValue("@ruc", dto.Ruc);

                    if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest($"Ya existe una empresa con RUC: {dto.Ruc}");
                }

                var query = @"
                    INSERT INTO transport_companies (company_name, ruc, contact_phone, contact_email, address)
                    VALUES (@companyName, @ruc, @contactPhone, @contactEmail, @address)
                    RETURNING company_id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@companyName", dto.CompanyName);
                cmd.Parameters.AddWithValue("@ruc", string.IsNullOrEmpty(dto.Ruc) ? (object)DBNull.Value : dto.Ruc);
                cmd.Parameters.AddWithValue("@contactPhone", string.IsNullOrEmpty(dto.ContactPhone) ? (object)DBNull.Value : dto.ContactPhone);
                cmd.Parameters.AddWithValue("@contactEmail", string.IsNullOrEmpty(dto.ContactEmail) ? (object)DBNull.Value : dto.ContactEmail);
                cmd.Parameters.AddWithValue("@address", string.IsNullOrEmpty(dto.Address) ? (object)DBNull.Value : dto.Address);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new { success = true, message = "Empresa creada exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear empresa: {ex.Message}");
            }
        }

        [HttpPut("companies/{id}")]
        public async Task<IActionResult> UpdateCompany(int id, [FromBody] UpdateTransportCompanyDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.CompanyName != null)
                {
                    updates.Add("company_name = @companyName");
                    parameters.Add(new NpgsqlParameter("@companyName", dto.CompanyName));
                }
                if (dto.Ruc != null)
                {
                    updates.Add("ruc = @ruc");
                    parameters.Add(new NpgsqlParameter("@ruc", dto.Ruc));
                }
                if (dto.ContactPhone != null)
                {
                    updates.Add("contact_phone = @contactPhone");
                    parameters.Add(new NpgsqlParameter("@contactPhone", dto.ContactPhone));
                }
                if (dto.ContactEmail != null)
                {
                    updates.Add("contact_email = @contactEmail");
                    parameters.Add(new NpgsqlParameter("@contactEmail", dto.ContactEmail));
                }
                if (dto.Address != null)
                {
                    updates.Add("address = @address");
                    parameters.Add(new NpgsqlParameter("@address", dto.Address));
                }
                if (dto.IsActive.HasValue)
                {
                    updates.Add("is_active = @isActive");
                    parameters.Add(new NpgsqlParameter("@isActive", dto.IsActive.Value));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE transport_companies SET {string.Join(", ", updates)} WHERE company_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Empresa actualizada exitosamente", id });

                return NotFound($"Empresa con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar empresa: {ex.Message}");
            }
        }

        [HttpDelete("companies/{id}")]
        public async Task<IActionResult> DeleteCompany(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar si tiene conductores o unidades asociadas
                var checkCmd = new NpgsqlCommand(@"
                    SELECT 
                        (SELECT COUNT(*) FROM drivers WHERE company_id = @id) +
                        (SELECT COUNT(*) FROM transport_units WHERE company_id = @id)",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var hasRelations = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (hasRelations)
                    return BadRequest("No se puede eliminar la empresa porque tiene conductores o unidades asociadas");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM transport_companies WHERE company_id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Empresa eliminada exitosamente", id });

                return NotFound($"Empresa con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar empresa: {ex.Message}");
            }
        }

        // ============================================
        // CONDUCTORES
        // ============================================

        [HttpGet("drivers")]
        public async Task<IActionResult> GetAllDrivers(
            [FromQuery] int? companyId = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] string? search = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT d.*, c.company_name 
                    FROM drivers d
                    JOIN transport_companies c ON d.company_id = c.company_id
                    WHERE 1=1";
                var parameters = new List<NpgsqlParameter>();

                if (companyId.HasValue)
                {
                    query += " AND d.company_id = @companyId";
                    parameters.Add(new NpgsqlParameter("@companyId", companyId.Value));
                }

                if (isActive.HasValue)
                {
                    query += " AND d.is_active = @isActive";
                    parameters.Add(new NpgsqlParameter("@isActive", isActive.Value));
                }

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query += " AND (d.full_name ILIKE @search OR d.id_card ILIKE @search)";
                    parameters.Add(new NpgsqlParameter("@search", $"%{search}%"));
                }

                query += " ORDER BY d.full_name";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<DriverDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new DriverDto
                    {
                        DriverId = reader.GetInt32(0),
                        CompanyId = reader.GetInt32(1),
                        FullName = reader.GetString(2),
                        IdCard = reader.GetString(3),
                        LicenseNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Phone = reader.IsDBNull(5) ? null : reader.GetString(5),
                        IsActive = reader.GetBoolean(6),
                        CompanyName = reader.GetString(9)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener conductores: {ex.Message}");
            }
        }

        [HttpGet("drivers/{id}")]
        public async Task<IActionResult> GetDriverById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT d.*, c.company_name 
                    FROM drivers d
                    JOIN transport_companies c ON d.company_id = c.company_id
                    WHERE d.driver_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Conductor con ID {id} no encontrado");

                var driver = new DriverDto
                {
                    DriverId = reader.GetInt32(0),
                    CompanyId = reader.GetInt32(1),
                    FullName = reader.GetString(2),
                    IdCard = reader.GetString(3),
                    LicenseNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Phone = reader.IsDBNull(5) ? null : reader.GetString(5),
                    IsActive = reader.GetBoolean(6),
                    CompanyName = reader.GetString(9)
                };

                return Ok(driver);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener conductor: {ex.Message}");
            }
        }

        [HttpPost("drivers")]
        public async Task<IActionResult> CreateDriver([FromBody] CreateDriverDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar cédula única
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM drivers WHERE id_card = @idCard",
                    connection);
                checkCmd.Parameters.AddWithValue("@idCard", dto.IdCard);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                    return BadRequest($"Ya existe un conductor con cédula: {dto.IdCard}");

                var query = @"
                    INSERT INTO drivers (company_id, full_name, id_card, license_number, phone)
                    VALUES (@companyId, @fullName, @idCard, @licenseNumber, @phone)
                    RETURNING driver_id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                cmd.Parameters.AddWithValue("@fullName", dto.FullName);
                cmd.Parameters.AddWithValue("@idCard", dto.IdCard);
                cmd.Parameters.AddWithValue("@licenseNumber", string.IsNullOrEmpty(dto.LicenseNumber) ? (object)DBNull.Value : dto.LicenseNumber);
                cmd.Parameters.AddWithValue("@phone", string.IsNullOrEmpty(dto.Phone) ? (object)DBNull.Value : dto.Phone);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new { success = true, message = "Conductor creado exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear conductor: {ex.Message}");
            }
        }

        [HttpPut("drivers/{id}")]
        public async Task<IActionResult> UpdateDriver(int id, [FromBody] UpdateDriverDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.CompanyId.HasValue)
                {
                    updates.Add("company_id = @companyId");
                    parameters.Add(new NpgsqlParameter("@companyId", dto.CompanyId.Value));
                }
                if (dto.FullName != null)
                {
                    updates.Add("full_name = @fullName");
                    parameters.Add(new NpgsqlParameter("@fullName", dto.FullName));
                }
                if (dto.IdCard != null)
                {
                    updates.Add("id_card = @idCard");
                    parameters.Add(new NpgsqlParameter("@idCard", dto.IdCard));
                }
                if (dto.LicenseNumber != null)
                {
                    updates.Add("license_number = @licenseNumber");
                    parameters.Add(new NpgsqlParameter("@licenseNumber", dto.LicenseNumber));
                }
                if (dto.Phone != null)
                {
                    updates.Add("phone = @phone");
                    parameters.Add(new NpgsqlParameter("@phone", dto.Phone));
                }
                if (dto.IsActive.HasValue)
                {
                    updates.Add("is_active = @isActive");
                    parameters.Add(new NpgsqlParameter("@isActive", dto.IsActive.Value));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE drivers SET {string.Join(", ", updates)} WHERE driver_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Conductor actualizado exitosamente", id });

                return NotFound($"Conductor con ID {id} no encontrado");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar conductor: {ex.Message}");
            }
        }

        [HttpDelete("drivers/{id}")]
        public async Task<IActionResult> DeleteDriver(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar si tiene recepciones asociadas
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM container_receptions WHERE driver_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                    return BadRequest("No se puede eliminar el conductor porque tiene recepciones asociadas");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM drivers WHERE driver_id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Conductor eliminado exitosamente", id });

                return NotFound($"Conductor con ID {id} no encontrado");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar conductor: {ex.Message}");
            }
        }

        // ============================================
        // UNIDADES DE TRANSPORTE
        // ============================================

        [HttpGet("units")]
        public async Task<IActionResult> GetAllUnits(
            [FromQuery] int? companyId = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] string? plateNumber = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT u.*, c.company_name 
                    FROM transport_units u
                    JOIN transport_companies c ON u.company_id = c.company_id
                    WHERE 1=1";
                var parameters = new List<NpgsqlParameter>();

                if (companyId.HasValue)
                {
                    query += " AND u.company_id = @companyId";
                    parameters.Add(new NpgsqlParameter("@companyId", companyId.Value));
                }

                if (isActive.HasValue)
                {
                    query += " AND u.is_active = @isActive";
                    parameters.Add(new NpgsqlParameter("@isActive", isActive.Value));
                }

                if (!string.IsNullOrWhiteSpace(plateNumber))
                {
                    query += " AND u.plate_number ILIKE @plateNumber";
                    parameters.Add(new NpgsqlParameter("@plateNumber", $"%{plateNumber}%"));
                }

                query += " ORDER BY u.plate_number";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<TransportUnitDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new TransportUnitDto
                    {
                        UnitId = reader.GetInt32(0),
                        CompanyId = reader.GetInt32(1),
                        PlateNumber = reader.GetString(2),
                        UnitType = reader.IsDBNull(3) ? null : reader.GetString(3),
                        Brand = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Model = reader.IsDBNull(5) ? null : reader.GetString(5),
                        Year = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                        IsActive = reader.GetBoolean(7),
                        CompanyName = reader.GetString(10)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener unidades: {ex.Message}");
            }
        }

        [HttpGet("units/{id}")]
        public async Task<IActionResult> GetUnitById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT u.*, c.company_name 
                    FROM transport_units u
                    JOIN transport_companies c ON u.company_id = c.company_id
                    WHERE u.unit_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Unidad con ID {id} no encontrada");

                var unit = new TransportUnitDto
                {
                    UnitId = reader.GetInt32(0),
                    CompanyId = reader.GetInt32(1),
                    PlateNumber = reader.GetString(2),
                    UnitType = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Brand = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Model = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Year = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                    IsActive = reader.GetBoolean(7),
                    CompanyName = reader.GetString(10)
                };

                return Ok(unit);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener unidad: {ex.Message}");
            }
        }

        [HttpPost("units")]
        public async Task<IActionResult> CreateUnit([FromBody] CreateTransportUnitDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar placa única
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM transport_units WHERE plate_number = @plateNumber",
                    connection);
                checkCmd.Parameters.AddWithValue("@plateNumber", dto.PlateNumber);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                    return BadRequest($"Ya existe una unidad con placa: {dto.PlateNumber}");

                var query = @"
                    INSERT INTO transport_units (company_id, plate_number, unit_type, brand, model, year)
                    VALUES (@companyId, @plateNumber, @unitType, @brand, @model, @year)
                    RETURNING unit_id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                cmd.Parameters.AddWithValue("@plateNumber", dto.PlateNumber);
                cmd.Parameters.AddWithValue("@unitType", string.IsNullOrEmpty(dto.UnitType) ? (object)DBNull.Value : dto.UnitType);
                cmd.Parameters.AddWithValue("@brand", string.IsNullOrEmpty(dto.Brand) ? (object)DBNull.Value : dto.Brand);
                cmd.Parameters.AddWithValue("@model", string.IsNullOrEmpty(dto.Model) ? (object)DBNull.Value : dto.Model);
                cmd.Parameters.AddWithValue("@year", dto.Year.HasValue ? (object)dto.Year.Value : DBNull.Value);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new { success = true, message = "Unidad creada exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear unidad: {ex.Message}");
            }
        }

        [HttpPut("units/{id}")]
        public async Task<IActionResult> UpdateUnit(int id, [FromBody] UpdateTransportUnitDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.CompanyId.HasValue)
                {
                    updates.Add("company_id = @companyId");
                    parameters.Add(new NpgsqlParameter("@companyId", dto.CompanyId.Value));
                }
                if (dto.PlateNumber != null)
                {
                    updates.Add("plate_number = @plateNumber");
                    parameters.Add(new NpgsqlParameter("@plateNumber", dto.PlateNumber));
                }
                if (dto.UnitType != null)
                {
                    updates.Add("unit_type = @unitType");
                    parameters.Add(new NpgsqlParameter("@unitType", dto.UnitType));
                }
                if (dto.Brand != null)
                {
                    updates.Add("brand = @brand");
                    parameters.Add(new NpgsqlParameter("@brand", dto.Brand));
                }
                if (dto.Model != null)
                {
                    updates.Add("model = @model");
                    parameters.Add(new NpgsqlParameter("@model", dto.Model));
                }
                if (dto.Year.HasValue)
                {
                    updates.Add("year = @year");
                    parameters.Add(new NpgsqlParameter("@year", dto.Year.Value));
                }
                if (dto.IsActive.HasValue)
                {
                    updates.Add("is_active = @isActive");
                    parameters.Add(new NpgsqlParameter("@isActive", dto.IsActive.Value));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE transport_units SET {string.Join(", ", updates)} WHERE unit_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Unidad actualizada exitosamente", id });

                return NotFound($"Unidad con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar unidad: {ex.Message}");
            }
        }

        [HttpDelete("units/{id}")]
        public async Task<IActionResult> DeleteUnit(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar si tiene recepciones asociadas
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM container_receptions WHERE unit_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                    return BadRequest("No se puede eliminar la unidad porque tiene recepciones asociadas");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM transport_units WHERE unit_id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Unidad eliminada exitosamente", id });

                return NotFound($"Unidad con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar unidad: {ex.Message}");
            }
        }

        // ============================================
        // RECEPCIONES DE CONTENEDORES
        // ============================================

        [HttpGet]
        public async Task<IActionResult> GetAllReceptions(
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null,
            [FromQuery] string? status = null,
            [FromQuery] int? companyId = null,
            [FromQuery] string? containerNumber = null,
            [FromQuery] string? blNumber = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        r.*,
                        c.company_name,
                        d.full_name as driver_name,
                        d.id_card as driver_id_card,
                        u.plate_number,
                        CASE WHEN i.inspection_id IS NOT NULL THEN true ELSE false END as has_inspection
                    FROM container_receptions r
                    JOIN transport_companies c ON r.company_id = c.company_id
                    JOIN drivers d ON r.driver_id = d.driver_id
                    JOIN transport_units u ON r.unit_id = u.unit_id
                    LEFT JOIN container_inspections i ON r.reception_id = i.reception_id
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (dateFrom.HasValue)
                {
                    query += " AND r.entry_date >= @dateFrom";
                    parameters.Add(new NpgsqlParameter("@dateFrom", dateFrom.Value));
                }

                if (dateTo.HasValue)
                {
                    query += " AND r.entry_date <= @dateTo";
                    parameters.Add(new NpgsqlParameter("@dateTo", dateTo.Value));
                }

                if (!string.IsNullOrWhiteSpace(status))
                {
                    query += " AND r.reception_status = @status";
                    parameters.Add(new NpgsqlParameter("@status", status));
                }

                if (companyId.HasValue)
                {
                    query += " AND r.company_id = @companyId";
                    parameters.Add(new NpgsqlParameter("@companyId", companyId.Value));
                }

                if (!string.IsNullOrWhiteSpace(containerNumber))
                {
                    query += " AND r.container_number ILIKE @containerNumber";
                    parameters.Add(new NpgsqlParameter("@containerNumber", $"%{containerNumber}%"));
                }

                if (!string.IsNullOrWhiteSpace(blNumber))
                {
                    query += " AND r.bl_number ILIKE @blNumber";
                    parameters.Add(new NpgsqlParameter("@blNumber", $"%{blNumber}%"));
                }

                query += " ORDER BY r.entry_date DESC, r.entry_time DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<ContainerReceptionDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new ContainerReceptionDto
                    {
                        ReceptionId = reader.GetInt32(0),
                        CompanyId = reader.GetInt32(1),
                        DriverId = reader.GetInt32(2),
                        UnitId = reader.GetInt32(3),
                        ContainerNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                        ContainerType = reader.IsDBNull(5) ? null : reader.GetString(5),
                        SealNumber = reader.IsDBNull(6) ? null : reader.GetString(6),
                        BlNumber = reader.IsDBNull(7) ? null : reader.GetString(7),
                        EntryDate = reader.GetDateTime(8),
                        EntryTime = reader.GetTimeSpan(9),
                        ExitTime = reader.IsDBNull(10) ? null : reader.GetTimeSpan(10),
                        ReceptionStatus = reader.GetString(11),
                        GeneralObservations = reader.IsDBNull(12) ? null : reader.GetString(12),
                        DeliveredBy = reader.IsDBNull(13) ? null : reader.GetString(13),
                        ReceivedBy = reader.IsDBNull(14) ? null : reader.GetString(14),
                        CreatedAt = reader.GetDateTime(15),
                        // índice 16 = updated_at (timestamp) — se omite
                        CompanyName = reader.GetString(17),
                        DriverName = reader.GetString(18),
                        DriverIdCard = reader.GetString(19),
                        PlateNumber = reader.GetString(20),
                        HasInspection = reader.GetBoolean(21)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener recepciones: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetReceptionById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        r.*,
                        c.company_name,
                        d.full_name as driver_name,
                        d.id_card as driver_id_card,
                        u.plate_number
                    FROM container_receptions r
                    JOIN transport_companies c ON r.company_id = c.company_id
                    JOIN drivers d ON r.driver_id = d.driver_id
                    JOIN transport_units u ON r.unit_id = u.unit_id
                    WHERE r.reception_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Recepción con ID {id} no encontrada");

                var reception = new ContainerReceptionDetailDto
                {
                    ReceptionId = reader.GetInt32(0),
                    CompanyId = reader.GetInt32(1),
                    DriverId = reader.GetInt32(2),
                    UnitId = reader.GetInt32(3),
                    ContainerNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ContainerType = reader.IsDBNull(5) ? null : reader.GetString(5),
                    SealNumber = reader.IsDBNull(6) ? null : reader.GetString(6),
                    BlNumber = reader.IsDBNull(7) ? null : reader.GetString(7),
                    EntryDate = reader.GetDateTime(8),
                    EntryTime = reader.GetTimeSpan(9),
                    ExitTime = reader.IsDBNull(10) ? null : reader.GetTimeSpan(10),
                    ReceptionStatus = reader.GetString(11),
                    GeneralObservations = reader.IsDBNull(12) ? null : reader.GetString(12),
                    DeliveredBy = reader.IsDBNull(13) ? null : reader.GetString(13),
                    ReceivedBy = reader.IsDBNull(14) ? null : reader.GetString(14),
                    CreatedAt = reader.GetDateTime(15),
                    // índice 16 = updated_at (timestamp) — se omite
                    CompanyName = reader.GetString(17),
                    DriverName = reader.GetString(18),
                    DriverIdCard = reader.GetString(19),
                    PlateNumber = reader.GetString(20)
                };

                await reader.CloseAsync();

                // Obtener inspección si existe
                var inspectionQuery = @"
                    SELECT * FROM container_inspections WHERE reception_id = @receptionId";

                using var inspectionCmd = new NpgsqlCommand(inspectionQuery, connection);
                inspectionCmd.Parameters.AddWithValue("@receptionId", id);

                using var inspectionReader = await inspectionCmd.ExecuteReaderAsync();
                if (await inspectionReader.ReadAsync())
                {
                    reception.Inspection = new ContainerInspectionDto
                    {
                        InspectionId = inspectionReader.GetInt32(0),
                        ReceptionId = inspectionReader.GetInt32(1),
                        OverallCondition = inspectionReader.IsDBNull(2) ? null : inspectionReader.GetString(2),
                        TrailerBaseCondition = inspectionReader.IsDBNull(3) ? null : inspectionReader.GetString(3),
                        TrailerBaseNotes = inspectionReader.IsDBNull(4) ? null : inspectionReader.GetString(4),
                        DoorsCondition = inspectionReader.IsDBNull(5) ? null : inspectionReader.GetString(5),
                        DoorsNotes = inspectionReader.IsDBNull(6) ? null : inspectionReader.GetString(6),
                        RightWallCondition = inspectionReader.IsDBNull(7) ? null : inspectionReader.GetString(7),
                        RightWallNotes = inspectionReader.IsDBNull(8) ? null : inspectionReader.GetString(8),
                        RoofCondition = inspectionReader.IsDBNull(9) ? null : inspectionReader.GetString(9),
                        RoofNotes = inspectionReader.IsDBNull(10) ? null : inspectionReader.GetString(10),
                        FrontWallCondition = inspectionReader.IsDBNull(11) ? null : inspectionReader.GetString(11),
                        FrontWallNotes = inspectionReader.IsDBNull(12) ? null : inspectionReader.GetString(12),
                        LeftWallCondition = inspectionReader.IsDBNull(13) ? null : inspectionReader.GetString(13),
                        LeftWallNotes = inspectionReader.IsDBNull(14) ? null : inspectionReader.GetString(14),
                        FloorCondition = inspectionReader.IsDBNull(15) ? null : inspectionReader.GetString(15),
                        FloorNotes = inspectionReader.IsDBNull(16) ? null : inspectionReader.GetString(16),
                        LockMechanismOk = inspectionReader.IsDBNull(17) ? null : inspectionReader.GetBoolean(17),
                        SealPullTestOk = inspectionReader.IsDBNull(18) ? null : inspectionReader.GetBoolean(18),
                        SealTwistTestOk = inspectionReader.IsDBNull(19) ? null : inspectionReader.GetBoolean(19),
                        SealCondition = inspectionReader.IsDBNull(20) ? null : inspectionReader.GetString(20),
                        SealNotes = inspectionReader.IsDBNull(21) ? null : inspectionReader.GetString(21),
                        Photos = inspectionReader.IsDBNull(22) ? null : inspectionReader.GetFieldValue<List<string>>(22),
                        InspectedBy = inspectionReader.IsDBNull(23) ? null : inspectionReader.GetString(23),
                        InspectionDate = inspectionReader.GetDateTime(24),
                        IsApproved = inspectionReader.GetBoolean(25),
                        RejectionReason = inspectionReader.IsDBNull(26) ? null : inspectionReader.GetString(26)
                    };
                }

                return Ok(reception);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener recepción: {ex.Message}");
            }
        }


        // ============================================
        // FIND-OR-CREATE: Conductor
        // Busca conductor por cédula dentro de la empresa.
        // Si no existe, lo crea automáticamente.
        // ============================================

        [HttpPost("drivers/find-or-create")]
        public async Task<IActionResult> FindOrCreateDriver([FromBody] FindOrCreateDriverDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.FullName))
                return BadRequest("El nombre del conductor es obligatorio");

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Buscar por cédula si se proporcionó
                if (!string.IsNullOrWhiteSpace(dto.IdCard))
                {
                    var findCmd = new NpgsqlCommand(
                        "SELECT driver_id FROM drivers WHERE id_card = @idCard AND company_id = @companyId AND is_active = true",
                        connection);
                    findCmd.Parameters.AddWithValue("@idCard", dto.IdCard);
                    findCmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                    var existingId = await findCmd.ExecuteScalarAsync();
                    if (existingId != null)
                        return Ok(new { success = true, id = (int)existingId, created = false });
                }

                // Buscar por nombre exacto si no hay cédula
                var findByNameCmd = new NpgsqlCommand(
                    "SELECT driver_id FROM drivers WHERE LOWER(full_name) = LOWER(@fullName) AND company_id = @companyId AND is_active = true",
                    connection);
                findByNameCmd.Parameters.AddWithValue("@fullName", dto.FullName.Trim());
                findByNameCmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                var foundByName = await findByNameCmd.ExecuteScalarAsync();
                if (foundByName != null)
                    return Ok(new { success = true, id = (int)foundByName, created = false });

                // No existe — crear nuevo conductor
                var createCmd = new NpgsqlCommand(@"
                    INSERT INTO drivers (company_id, full_name, id_card)
                    VALUES (@companyId, @fullName, @idCard)
                    RETURNING driver_id", connection);
                createCmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                createCmd.Parameters.AddWithValue("@fullName", dto.FullName.Trim());
                createCmd.Parameters.AddWithValue("@idCard",
                    string.IsNullOrWhiteSpace(dto.IdCard) ? (object)DBNull.Value : dto.IdCard.Trim());

                var newId = await createCmd.ExecuteScalarAsync();
                return Ok(new { success = true, id = (int)newId!, created = true });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al buscar/crear conductor: {ex.Message}");
            }
        }

        // ============================================
        // FIND-OR-CREATE: Unidad de transporte
        // Busca unidad por placa. Si no existe, la crea.
        // ============================================

        [HttpPost("units/find-or-create")]
        public async Task<IActionResult> FindOrCreateUnit([FromBody] FindOrCreateUnitDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.PlateNumber))
                return BadRequest("La placa es obligatoria");

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Buscar placa (sin importar empresa)
                var findCmd = new NpgsqlCommand(
                    "SELECT unit_id FROM transport_units WHERE UPPER(plate_number) = UPPER(@plateNumber) AND is_active = true",
                    connection);
                findCmd.Parameters.AddWithValue("@plateNumber", dto.PlateNumber.Trim());
                var existingId = await findCmd.ExecuteScalarAsync();
                if (existingId != null)
                    return Ok(new { success = true, id = (int)existingId, created = false });

                // No existe — crear nueva unidad
                var createCmd = new NpgsqlCommand(@"
                    INSERT INTO transport_units (company_id, plate_number)
                    VALUES (@companyId, @plateNumber)
                    RETURNING unit_id", connection);
                createCmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                createCmd.Parameters.AddWithValue("@plateNumber", dto.PlateNumber.Trim().ToUpper());

                var newId = await createCmd.ExecuteScalarAsync();
                return Ok(new { success = true, id = (int)newId!, created = true });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al buscar/crear unidad: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateReception([FromBody] CreateContainerReceptionDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var entryDate = dto.EntryDate ?? DateTime.Now.Date;
                var entryTime = dto.EntryTime ?? DateTime.Now.TimeOfDay;

                var query = @"
                    INSERT INTO container_receptions (
                        company_id, driver_id, unit_id, container_number, container_type,
                        seal_number, bl_number, entry_date, entry_time, reception_status,
                        general_observations, delivered_by, received_by
                    ) VALUES (
                        @companyId, @driverId, @unitId, @containerNumber, @containerType,
                        @sealNumber, @blNumber, @entryDate, @entryTime, 'EN_PROCESO',
                        @generalObservations, @deliveredBy, @receivedBy
                    ) RETURNING reception_id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@companyId", dto.CompanyId);
                cmd.Parameters.AddWithValue("@driverId", dto.DriverId);
                cmd.Parameters.AddWithValue("@unitId", dto.UnitId);
                cmd.Parameters.AddWithValue("@containerNumber", string.IsNullOrEmpty(dto.ContainerNumber) ? (object)DBNull.Value : dto.ContainerNumber);
                cmd.Parameters.AddWithValue("@containerType", string.IsNullOrEmpty(dto.ContainerType) ? (object)DBNull.Value : dto.ContainerType);
                cmd.Parameters.AddWithValue("@sealNumber", string.IsNullOrEmpty(dto.SealNumber) ? (object)DBNull.Value : dto.SealNumber);
                cmd.Parameters.AddWithValue("@blNumber", string.IsNullOrEmpty(dto.BlNumber) ? (object)DBNull.Value : dto.BlNumber);
                cmd.Parameters.AddWithValue("@entryDate", entryDate);
                cmd.Parameters.AddWithValue("@entryTime", entryTime);
                cmd.Parameters.AddWithValue("@generalObservations", string.IsNullOrEmpty(dto.GeneralObservations) ? (object)DBNull.Value : dto.GeneralObservations);
                cmd.Parameters.AddWithValue("@deliveredBy", string.IsNullOrEmpty(dto.DeliveredBy) ? (object)DBNull.Value : dto.DeliveredBy);
                cmd.Parameters.AddWithValue("@receivedBy", string.IsNullOrEmpty(dto.ReceivedBy) ? (object)DBNull.Value : dto.ReceivedBy);

                var newId = await cmd.ExecuteScalarAsync();

                return Ok(new { success = true, message = "Recepción creada exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear recepción: {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateReception(int id, [FromBody] UpdateContainerReceptionDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.CompanyId.HasValue)
                {
                    updates.Add("company_id = @companyId");
                    parameters.Add(new NpgsqlParameter("@companyId", dto.CompanyId.Value));
                }
                if (dto.DriverId.HasValue)
                {
                    updates.Add("driver_id = @driverId");
                    parameters.Add(new NpgsqlParameter("@driverId", dto.DriverId.Value));
                }
                if (dto.UnitId.HasValue)
                {
                    updates.Add("unit_id = @unitId");
                    parameters.Add(new NpgsqlParameter("@unitId", dto.UnitId.Value));
                }
                if (dto.ContainerNumber != null)
                {
                    updates.Add("container_number = @containerNumber");
                    parameters.Add(new NpgsqlParameter("@containerNumber", dto.ContainerNumber));
                }
                if (dto.ContainerType != null)
                {
                    updates.Add("container_type = @containerType");
                    parameters.Add(new NpgsqlParameter("@containerType", dto.ContainerType));
                }
                if (dto.SealNumber != null)
                {
                    updates.Add("seal_number = @sealNumber");
                    parameters.Add(new NpgsqlParameter("@sealNumber", dto.SealNumber));
                }
                if (dto.BlNumber != null)
                {
                    updates.Add("bl_number = @blNumber");
                    parameters.Add(new NpgsqlParameter("@blNumber", dto.BlNumber));
                }
                if (dto.EntryDate.HasValue)
                {
                    updates.Add("entry_date = @entryDate");
                    parameters.Add(new NpgsqlParameter("@entryDate", dto.EntryDate.Value));
                }
                if (dto.EntryTime.HasValue)
                {
                    updates.Add("entry_time = @entryTime");
                    parameters.Add(new NpgsqlParameter("@entryTime", dto.EntryTime.Value));
                }
                if (dto.ExitTime.HasValue)
                {
                    updates.Add("exit_time = @exitTime");
                    parameters.Add(new NpgsqlParameter("@exitTime", dto.ExitTime.Value));
                }
                if (dto.ReceptionStatus != null)
                {
                    updates.Add("reception_status = @receptionStatus");
                    parameters.Add(new NpgsqlParameter("@receptionStatus", dto.ReceptionStatus));
                }
                if (dto.GeneralObservations != null)
                {
                    updates.Add("general_observations = @generalObservations");
                    parameters.Add(new NpgsqlParameter("@generalObservations", dto.GeneralObservations));
                }
                if (dto.DeliveredBy != null)
                {
                    updates.Add("delivered_by = @deliveredBy");
                    parameters.Add(new NpgsqlParameter("@deliveredBy", dto.DeliveredBy));
                }
                if (dto.ReceivedBy != null)
                {
                    updates.Add("received_by = @receivedBy");
                    parameters.Add(new NpgsqlParameter("@receivedBy", dto.ReceivedBy));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE container_receptions SET {string.Join(", ", updates)} WHERE reception_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Recepción actualizada exitosamente", id });

                return NotFound($"Recepción con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar recepción: {ex.Message}");
            }
        }

        [HttpPut("{id}/exit")]
        public async Task<IActionResult> RegisterExit(int id, [FromBody] string? receivedBy = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    UPDATE container_receptions 
                    SET exit_time = @exitTime, 
                        reception_status = 'COMPLETADO',
                        received_by = COALESCE(@receivedBy, received_by),
                        updated_at = CURRENT_TIMESTAMP
                    WHERE reception_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@exitTime", DateTime.Now.TimeOfDay);
                cmd.Parameters.AddWithValue("@receivedBy", string.IsNullOrEmpty(receivedBy) ? (object)DBNull.Value : receivedBy);
                cmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Salida registrada exitosamente", id });

                return NotFound($"Recepción con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al registrar salida: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReception(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar si tiene inspección
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM container_inspections WHERE reception_id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                    return BadRequest("No se puede eliminar la recepción porque tiene una inspección asociada. Elimine primero la inspección.");

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM container_receptions WHERE reception_id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                    return Ok(new { success = true, message = "Recepción eliminada exitosamente", id });

                return NotFound($"Recepción con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar recepción: {ex.Message}");
            }
        }

        // ============================================
        // INSPECCIONES DE CONTENEDORES
        // ============================================

        [HttpGet("inspections")]
        public async Task<IActionResult> GetAllInspections(
            [FromQuery] int? receptionId = null,
            [FromQuery] bool? isApproved = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT i.*, r.container_number, c.company_name
                    FROM container_inspections i
                    JOIN container_receptions r ON i.reception_id = r.reception_id
                    JOIN transport_companies c ON r.company_id = c.company_id
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (receptionId.HasValue)
                {
                    query += " AND i.reception_id = @receptionId";
                    parameters.Add(new NpgsqlParameter("@receptionId", receptionId.Value));
                }

                if (isApproved.HasValue)
                {
                    query += " AND i.is_approved = @isApproved";
                    parameters.Add(new NpgsqlParameter("@isApproved", isApproved.Value));
                }

                if (dateFrom.HasValue)
                {
                    query += " AND i.inspection_date >= @dateFrom";
                    parameters.Add(new NpgsqlParameter("@dateFrom", dateFrom.Value));
                }

                if (dateTo.HasValue)
                {
                    query += " AND i.inspection_date <= @dateTo";
                    parameters.Add(new NpgsqlParameter("@dateTo", dateTo.Value));
                }

                query += " ORDER BY i.inspection_date DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<ContainerInspectionDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new ContainerInspectionDto
                    {
                        InspectionId = reader.GetInt32(0),
                        ReceptionId = reader.GetInt32(1),
                        OverallCondition = reader.IsDBNull(2) ? null : reader.GetString(2),
                        TrailerBaseCondition = reader.IsDBNull(3) ? null : reader.GetString(3),
                        TrailerBaseNotes = reader.IsDBNull(4) ? null : reader.GetString(4),
                        DoorsCondition = reader.IsDBNull(5) ? null : reader.GetString(5),
                        DoorsNotes = reader.IsDBNull(6) ? null : reader.GetString(6),
                        RightWallCondition = reader.IsDBNull(7) ? null : reader.GetString(7),
                        RightWallNotes = reader.IsDBNull(8) ? null : reader.GetString(8),
                        RoofCondition = reader.IsDBNull(9) ? null : reader.GetString(9),
                        RoofNotes = reader.IsDBNull(10) ? null : reader.GetString(10),
                        FrontWallCondition = reader.IsDBNull(11) ? null : reader.GetString(11),
                        FrontWallNotes = reader.IsDBNull(12) ? null : reader.GetString(12),
                        LeftWallCondition = reader.IsDBNull(13) ? null : reader.GetString(13),
                        LeftWallNotes = reader.IsDBNull(14) ? null : reader.GetString(14),
                        FloorCondition = reader.IsDBNull(15) ? null : reader.GetString(15),
                        FloorNotes = reader.IsDBNull(16) ? null : reader.GetString(16),
                        LockMechanismOk = reader.IsDBNull(17) ? null : reader.GetBoolean(17),
                        SealPullTestOk = reader.IsDBNull(18) ? null : reader.GetBoolean(18),
                        SealTwistTestOk = reader.IsDBNull(19) ? null : reader.GetBoolean(19),
                        SealCondition = reader.IsDBNull(20) ? null : reader.GetString(20),
                        SealNotes = reader.IsDBNull(21) ? null : reader.GetString(21),
                        Photos = reader.IsDBNull(22) ? null : reader.GetFieldValue<List<string>>(22),
                        InspectedBy = reader.IsDBNull(23) ? null : reader.GetString(23),
                        InspectionDate = reader.GetDateTime(24),
                        IsApproved = reader.GetBoolean(25),
                        RejectionReason = reader.IsDBNull(26) ? null : reader.GetString(26)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener inspecciones: {ex.Message}");
            }
        }

        [HttpGet("inspections/{id}")]
        public async Task<IActionResult> GetInspectionById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT * FROM container_inspections WHERE inspection_id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound($"Inspección con ID {id} no encontrada");

                var inspection = new ContainerInspectionDto
                {
                    InspectionId = reader.GetInt32(0),
                    ReceptionId = reader.GetInt32(1),
                    OverallCondition = reader.IsDBNull(2) ? null : reader.GetString(2),
                    TrailerBaseCondition = reader.IsDBNull(3) ? null : reader.GetString(3),
                    TrailerBaseNotes = reader.IsDBNull(4) ? null : reader.GetString(4),
                    DoorsCondition = reader.IsDBNull(5) ? null : reader.GetString(5),
                    DoorsNotes = reader.IsDBNull(6) ? null : reader.GetString(6),
                    RightWallCondition = reader.IsDBNull(7) ? null : reader.GetString(7),
                    RightWallNotes = reader.IsDBNull(8) ? null : reader.GetString(8),
                    RoofCondition = reader.IsDBNull(9) ? null : reader.GetString(9),
                    RoofNotes = reader.IsDBNull(10) ? null : reader.GetString(10),
                    FrontWallCondition = reader.IsDBNull(11) ? null : reader.GetString(11),
                    FrontWallNotes = reader.IsDBNull(12) ? null : reader.GetString(12),
                    LeftWallCondition = reader.IsDBNull(13) ? null : reader.GetString(13),
                    LeftWallNotes = reader.IsDBNull(14) ? null : reader.GetString(14),
                    FloorCondition = reader.IsDBNull(15) ? null : reader.GetString(15),
                    FloorNotes = reader.IsDBNull(16) ? null : reader.GetString(16),
                    LockMechanismOk = reader.IsDBNull(17) ? null : reader.GetBoolean(17),
                    SealPullTestOk = reader.IsDBNull(18) ? null : reader.GetBoolean(18),
                    SealTwistTestOk = reader.IsDBNull(19) ? null : reader.GetBoolean(19),
                    SealCondition = reader.IsDBNull(20) ? null : reader.GetString(20),
                    SealNotes = reader.IsDBNull(21) ? null : reader.GetString(21),
                    Photos = reader.IsDBNull(22) ? null : reader.GetFieldValue<List<string>>(22),
                    InspectedBy = reader.IsDBNull(23) ? null : reader.GetString(23),
                    InspectionDate = reader.GetDateTime(24),
                    IsApproved = reader.GetBoolean(25),
                    RejectionReason = reader.IsDBNull(26) ? null : reader.GetString(26)
                };

                return Ok(inspection);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener inspección: {ex.Message}");
            }
        }

        [HttpPost("inspections")]
        public async Task<IActionResult> CreateInspection([FromBody] CreateContainerInspectionDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que la recepción existe
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM container_receptions WHERE reception_id = @receptionId",
                    connection);
                checkCmd.Parameters.AddWithValue("@receptionId", dto.ReceptionId);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                    return NotFound($"Recepción con ID {dto.ReceptionId} no encontrada");

                // Verificar que no existe inspección previa
                var checkExistingCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM container_inspections WHERE reception_id = @receptionId",
                    connection);
                checkExistingCmd.Parameters.AddWithValue("@receptionId", dto.ReceptionId);

                if (Convert.ToInt32(await checkExistingCmd.ExecuteScalarAsync()) > 0)
                    return BadRequest($"Ya existe una inspección para la recepción {dto.ReceptionId}");

                var query = @"
                    INSERT INTO container_inspections (
                        reception_id, overall_condition,
                        trailer_base_condition, trailer_base_notes,
                        doors_condition, doors_notes,
                        right_wall_condition, right_wall_notes,
                        roof_condition, roof_notes,
                        front_wall_condition, front_wall_notes,
                        left_wall_condition, left_wall_notes,
                        floor_condition, floor_notes,
                        lock_mechanism_ok, seal_pull_test_ok, seal_twist_test_ok,
                        seal_condition, seal_notes, photos, inspected_by, is_approved, rejection_reason
                    ) VALUES (
                        @receptionId, @overallCondition,
                        @trailerBaseCondition, @trailerBaseNotes,
                        @doorsCondition, @doorsNotes,
                        @rightWallCondition, @rightWallNotes,
                        @roofCondition, @roofNotes,
                        @frontWallCondition, @frontWallNotes,
                        @leftWallCondition, @leftWallNotes,
                        @floorCondition, @floorNotes,
                        @lockMechanismOk, @sealPullTestOk, @sealTwistTestOk,
                        @sealCondition, @sealNotes, @photos, @inspectedBy, @isApproved, @rejectionReason
                    ) RETURNING inspection_id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@receptionId", dto.ReceptionId);
                cmd.Parameters.AddWithValue("@overallCondition", string.IsNullOrEmpty(dto.OverallCondition) ? (object)DBNull.Value : dto.OverallCondition);
                cmd.Parameters.AddWithValue("@trailerBaseCondition", string.IsNullOrEmpty(dto.TrailerBaseCondition) ? (object)DBNull.Value : dto.TrailerBaseCondition);
                cmd.Parameters.AddWithValue("@trailerBaseNotes", string.IsNullOrEmpty(dto.TrailerBaseNotes) ? (object)DBNull.Value : dto.TrailerBaseNotes);
                cmd.Parameters.AddWithValue("@doorsCondition", string.IsNullOrEmpty(dto.DoorsCondition) ? (object)DBNull.Value : dto.DoorsCondition);
                cmd.Parameters.AddWithValue("@doorsNotes", string.IsNullOrEmpty(dto.DoorsNotes) ? (object)DBNull.Value : dto.DoorsNotes);
                cmd.Parameters.AddWithValue("@rightWallCondition", string.IsNullOrEmpty(dto.RightWallCondition) ? (object)DBNull.Value : dto.RightWallCondition);
                cmd.Parameters.AddWithValue("@rightWallNotes", string.IsNullOrEmpty(dto.RightWallNotes) ? (object)DBNull.Value : dto.RightWallNotes);
                cmd.Parameters.AddWithValue("@roofCondition", string.IsNullOrEmpty(dto.RoofCondition) ? (object)DBNull.Value : dto.RoofCondition);
                cmd.Parameters.AddWithValue("@roofNotes", string.IsNullOrEmpty(dto.RoofNotes) ? (object)DBNull.Value : dto.RoofNotes);
                cmd.Parameters.AddWithValue("@frontWallCondition", string.IsNullOrEmpty(dto.FrontWallCondition) ? (object)DBNull.Value : dto.FrontWallCondition);
                cmd.Parameters.AddWithValue("@frontWallNotes", string.IsNullOrEmpty(dto.FrontWallNotes) ? (object)DBNull.Value : dto.FrontWallNotes);
                cmd.Parameters.AddWithValue("@leftWallCondition", string.IsNullOrEmpty(dto.LeftWallCondition) ? (object)DBNull.Value : dto.LeftWallCondition);
                cmd.Parameters.AddWithValue("@leftWallNotes", string.IsNullOrEmpty(dto.LeftWallNotes) ? (object)DBNull.Value : dto.LeftWallNotes);
                cmd.Parameters.AddWithValue("@floorCondition", string.IsNullOrEmpty(dto.FloorCondition) ? (object)DBNull.Value : dto.FloorCondition);
                cmd.Parameters.AddWithValue("@floorNotes", string.IsNullOrEmpty(dto.FloorNotes) ? (object)DBNull.Value : dto.FloorNotes);
                cmd.Parameters.AddWithValue("@lockMechanismOk", dto.LockMechanismOk.HasValue ? (object)dto.LockMechanismOk.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@sealPullTestOk", dto.SealPullTestOk.HasValue ? (object)dto.SealPullTestOk.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@sealTwistTestOk", dto.SealTwistTestOk.HasValue ? (object)dto.SealTwistTestOk.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@sealCondition", string.IsNullOrEmpty(dto.SealCondition) ? (object)DBNull.Value : dto.SealCondition);
                cmd.Parameters.AddWithValue("@sealNotes", string.IsNullOrEmpty(dto.SealNotes) ? (object)DBNull.Value : dto.SealNotes);
                cmd.Parameters.AddWithValue("@photos", dto.Photos != null && dto.Photos.Any() ? (object)dto.Photos : DBNull.Value);
                cmd.Parameters.AddWithValue("@inspectedBy", string.IsNullOrEmpty(dto.InspectedBy) ? (object)DBNull.Value : dto.InspectedBy);
                cmd.Parameters.AddWithValue("@isApproved", dto.IsApproved ?? false);
                cmd.Parameters.AddWithValue("@rejectionReason", string.IsNullOrEmpty(dto.RejectionReason) ? (object)DBNull.Value : dto.RejectionReason);

                var newId = await cmd.ExecuteScalarAsync();

                // Actualizar estado de la recepción si está aprobada
                if (dto.IsApproved == true)
                {
                    var updateStatusCmd = new NpgsqlCommand(
                        "UPDATE container_receptions SET reception_status = 'APROBADO' WHERE reception_id = @receptionId",
                        connection);
                    updateStatusCmd.Parameters.AddWithValue("@receptionId", dto.ReceptionId);
                    await updateStatusCmd.ExecuteNonQueryAsync();
                }

                return Ok(new { success = true, message = "Inspección creada exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear inspección: {ex.Message}");
            }
        }

        [HttpPut("inspections/{id}")]
        public async Task<IActionResult> UpdateInspection(int id, [FromBody] UpdateContainerInspectionDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.OverallCondition != null)
                {
                    updates.Add("overall_condition = @overallCondition");
                    parameters.Add(new NpgsqlParameter("@overallCondition", dto.OverallCondition));
                }
                if (dto.TrailerBaseCondition != null)
                {
                    updates.Add("trailer_base_condition = @trailerBaseCondition");
                    parameters.Add(new NpgsqlParameter("@trailerBaseCondition", dto.TrailerBaseCondition));
                }
                if (dto.TrailerBaseNotes != null)
                {
                    updates.Add("trailer_base_notes = @trailerBaseNotes");
                    parameters.Add(new NpgsqlParameter("@trailerBaseNotes", dto.TrailerBaseNotes));
                }
                if (dto.DoorsCondition != null)
                {
                    updates.Add("doors_condition = @doorsCondition");
                    parameters.Add(new NpgsqlParameter("@doorsCondition", dto.DoorsCondition));
                }
                if (dto.DoorsNotes != null)
                {
                    updates.Add("doors_notes = @doorsNotes");
                    parameters.Add(new NpgsqlParameter("@doorsNotes", dto.DoorsNotes));
                }
                if (dto.RightWallCondition != null)
                {
                    updates.Add("right_wall_condition = @rightWallCondition");
                    parameters.Add(new NpgsqlParameter("@rightWallCondition", dto.RightWallCondition));
                }
                if (dto.RightWallNotes != null)
                {
                    updates.Add("right_wall_notes = @rightWallNotes");
                    parameters.Add(new NpgsqlParameter("@rightWallNotes", dto.RightWallNotes));
                }
                if (dto.RoofCondition != null)
                {
                    updates.Add("roof_condition = @roofCondition");
                    parameters.Add(new NpgsqlParameter("@roofCondition", dto.RoofCondition));
                }
                if (dto.RoofNotes != null)
                {
                    updates.Add("roof_notes = @roofNotes");
                    parameters.Add(new NpgsqlParameter("@roofNotes", dto.RoofNotes));
                }
                if (dto.FrontWallCondition != null)
                {
                    updates.Add("front_wall_condition = @frontWallCondition");
                    parameters.Add(new NpgsqlParameter("@frontWallCondition", dto.FrontWallCondition));
                }
                if (dto.FrontWallNotes != null)
                {
                    updates.Add("front_wall_notes = @frontWallNotes");
                    parameters.Add(new NpgsqlParameter("@frontWallNotes", dto.FrontWallNotes));
                }
                if (dto.LeftWallCondition != null)
                {
                    updates.Add("left_wall_condition = @leftWallCondition");
                    parameters.Add(new NpgsqlParameter("@leftWallCondition", dto.LeftWallCondition));
                }
                if (dto.LeftWallNotes != null)
                {
                    updates.Add("left_wall_notes = @leftWallNotes");
                    parameters.Add(new NpgsqlParameter("@leftWallNotes", dto.LeftWallNotes));
                }
                if (dto.FloorCondition != null)
                {
                    updates.Add("floor_condition = @floorCondition");
                    parameters.Add(new NpgsqlParameter("@floorCondition", dto.FloorCondition));
                }
                if (dto.FloorNotes != null)
                {
                    updates.Add("floor_notes = @floorNotes");
                    parameters.Add(new NpgsqlParameter("@floorNotes", dto.FloorNotes));
                }
                if (dto.LockMechanismOk.HasValue)
                {
                    updates.Add("lock_mechanism_ok = @lockMechanismOk");
                    parameters.Add(new NpgsqlParameter("@lockMechanismOk", dto.LockMechanismOk.Value));
                }
                if (dto.SealPullTestOk.HasValue)
                {
                    updates.Add("seal_pull_test_ok = @sealPullTestOk");
                    parameters.Add(new NpgsqlParameter("@sealPullTestOk", dto.SealPullTestOk.Value));
                }
                if (dto.SealTwistTestOk.HasValue)
                {
                    updates.Add("seal_twist_test_ok = @sealTwistTestOk");
                    parameters.Add(new NpgsqlParameter("@sealTwistTestOk", dto.SealTwistTestOk.Value));
                }
                if (dto.SealCondition != null)
                {
                    updates.Add("seal_condition = @sealCondition");
                    parameters.Add(new NpgsqlParameter("@sealCondition", dto.SealCondition));
                }
                if (dto.SealNotes != null)
                {
                    updates.Add("seal_notes = @sealNotes");
                    parameters.Add(new NpgsqlParameter("@sealNotes", dto.SealNotes));
                }
                if (dto.Photos != null)
                {
                    updates.Add("photos = @photos");
                    parameters.Add(new NpgsqlParameter("@photos", dto.Photos.Any() ? (object)dto.Photos : DBNull.Value));
                }
                if (dto.InspectedBy != null)
                {
                    updates.Add("inspected_by = @inspectedBy");
                    parameters.Add(new NpgsqlParameter("@inspectedBy", dto.InspectedBy));
                }
                if (dto.IsApproved.HasValue)
                {
                    updates.Add("is_approved = @isApproved");
                    parameters.Add(new NpgsqlParameter("@isApproved", dto.IsApproved.Value));
                }
                if (dto.RejectionReason != null)
                {
                    updates.Add("rejection_reason = @rejectionReason");
                    parameters.Add(new NpgsqlParameter("@rejectionReason", dto.RejectionReason));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                var query = $"UPDATE container_inspections SET {string.Join(", ", updates)} WHERE inspection_id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Actualizar estado de recepción si cambió aprobación
                    if (dto.IsApproved.HasValue)
                    {
                        var getReceptionCmd = new NpgsqlCommand(
                            "SELECT reception_id FROM container_inspections WHERE inspection_id = @id",
                            connection);
                        getReceptionCmd.Parameters.AddWithValue("@id", id);
                        var receptionId = await getReceptionCmd.ExecuteScalarAsync();

                        var updateStatusCmd = new NpgsqlCommand(
                            "UPDATE container_receptions SET reception_status = @status WHERE reception_id = @receptionId",
                            connection);
                        updateStatusCmd.Parameters.AddWithValue("@status", dto.IsApproved.Value ? "APROBADO" : "RECHAZADO");
                        updateStatusCmd.Parameters.AddWithValue("@receptionId", receptionId!);
                        await updateStatusCmd.ExecuteNonQueryAsync();
                    }

                    return Ok(new { success = true, message = "Inspección actualizada exitosamente", id });
                }

                return NotFound($"Inspección con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar inspección: {ex.Message}");
            }
        }

        [HttpDelete("inspections/{id}")]
        public async Task<IActionResult> DeleteInspection(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Obtener reception_id antes de eliminar
                var getReceptionCmd = new NpgsqlCommand(
                    "SELECT reception_id FROM container_inspections WHERE inspection_id = @id",
                    connection);
                getReceptionCmd.Parameters.AddWithValue("@id", id);
                var receptionId = await getReceptionCmd.ExecuteScalarAsync();

                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM container_inspections WHERE inspection_id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    // Restaurar estado de recepción
                    if (receptionId != null)
                    {
                        var updateStatusCmd = new NpgsqlCommand(
                            "UPDATE container_receptions SET reception_status = 'EN_PROCESO' WHERE reception_id = @receptionId",
                            connection);
                        updateStatusCmd.Parameters.AddWithValue("@receptionId", receptionId);
                        await updateStatusCmd.ExecuteNonQueryAsync();
                    }

                    return Ok(new { success = true, message = "Inspección eliminada exitosamente", id });
                }

                return NotFound($"Inspección con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar inspección: {ex.Message}");
            }
        }

        // ============================================
        // ESTADÍSTICAS
        // ============================================

        [HttpGet("stats/summary")]
        public async Task<IActionResult> GetReceptionStats()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        COUNT(*) as total_receptions,
                        COUNT(CASE WHEN reception_status = 'EN_PROCESO' THEN 1 END) as pending_receptions,
                        COUNT(CASE WHEN reception_status = 'COMPLETADO' THEN 1 END) as completed_receptions,
                        COUNT(CASE WHEN entry_date = CURRENT_DATE THEN 1 END) as today_receptions,
                        COUNT(CASE WHEN entry_date >= CURRENT_DATE - INTERVAL '7 days' THEN 1 END) as week_receptions
                    FROM container_receptions";

                using var cmd = new NpgsqlCommand(query, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var stats = new ReceptionStatsDto
                    {
                        TotalReceptions = reader.GetInt32(0),
                        PendingReceptions = reader.GetInt32(1),
                        CompletedReceptions = reader.GetInt32(2),
                        TodayReceptions = reader.GetInt32(3),
                        WeekReceptions = reader.GetInt32(4)
                    };

                    return Ok(stats);
                }

                return Ok(new ReceptionStatsDto());
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener estadísticas: {ex.Message}");
            }
        }
    }
}