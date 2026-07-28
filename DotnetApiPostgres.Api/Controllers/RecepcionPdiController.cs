using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using System;

namespace DotnetApiPostgres.Api.Controllers
{
    // ==============================================================
    // DTOs — RECEPCIÓN PDI
    // ==============================================================

    public class RecepcionPdiDto
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string NumeroVin { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public string? Color { get; set; }
        public int? Kilometraje { get; set; }
        public string EstadoGeneral { get; set; } = "Bueno";
        public bool ChasisOk { get; set; }
        public bool ModeloCoincide { get; set; }
        public bool DocumentosOk { get; set; }
        public string? Observaciones { get; set; }
        public string? RecibidoPor { get; set; }
        public string? EntregadoPor { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateRecepcionPdiDto
    {
        [Required]
        public DateTime Fecha { get; set; }

        [Required]
        [StringLength(50)]
        public string NumeroVin { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Modelo { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Color { get; set; }

        public int? Kilometraje { get; set; }

        [StringLength(20)]
        public string EstadoGeneral { get; set; } = "Bueno";   // Bueno | Regular | Con Daños

        public bool ChasisOk { get; set; }
        public bool ModeloCoincide { get; set; }
        public bool DocumentosOk { get; set; }

        public string? Observaciones { get; set; }

        [StringLength(100)]
        public string? RecibidoPor { get; set; }

        [StringLength(100)]
        public string? EntregadoPor { get; set; }
    }

    public class UpdateRecepcionPdiDto
    {
        public DateTime? Fecha { get; set; }
        public string? NumeroVin { get; set; }
        public string? Modelo { get; set; }
        public string? Color { get; set; }
        public int? Kilometraje { get; set; }
        public string? EstadoGeneral { get; set; }
        public bool? ChasisOk { get; set; }
        public bool? ModeloCoincide { get; set; }
        public bool? DocumentosOk { get; set; }
        public string? Observaciones { get; set; }
        public string? RecibidoPor { get; set; }
        public string? EntregadoPor { get; set; }
    }

    // ==============================================================
    // DTOs — CHECKLIST PDI (Mecánica / Latonería)
    // ==============================================================

    public class ChecklistPdiDto
    {
        public int Id { get; set; }
        public int? RecepcionId { get; set; }
        public DateTime Fecha { get; set; }
        public string Modelo { get; set; } = string.Empty;
        public string NumeroVin { get; set; } = string.Empty;
        public int? Kilometraje { get; set; }
        public string? Color { get; set; }
        public string? Concesionario { get; set; }
        public string? Observaciones { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public decimal PorcentajeAvance { get; set; }
        public decimal PorcentajeMecanica { get; set; }
        public decimal PorcentajeLatoneria { get; set; }
        public int TareasCompletadas { get; set; }
        public int TotalTareas { get; set; }
    }

    public class CreateChecklistPdiDto
    {
        public int? RecepcionId { get; set; }

        [Required]
        public DateTime Fecha { get; set; }

        [Required]
        [StringLength(100)]
        public string Modelo { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string NumeroVin { get; set; } = string.Empty;

        public int? Kilometraje { get; set; }

        [StringLength(50)]
        public string? Color { get; set; }

        [StringLength(150)]
        public string? Concesionario { get; set; }

        public string? Observaciones { get; set; }
    }

    public class UpdateChecklistPdiDto
    {
        public int? RecepcionId { get; set; }
        public DateTime? Fecha { get; set; }
        public string? Modelo { get; set; }
        public string? NumeroVin { get; set; }
        public int? Kilometraje { get; set; }
        public string? Color { get; set; }
        public string? Concesionario { get; set; }
        public string? Observaciones { get; set; }
    }

    public class ChecklistPdiListDto
    {
        public int Id { get; set; }
        public int? RecepcionId { get; set; }
        public DateTime Fecha { get; set; }
        public string Modelo { get; set; } = string.Empty;
        public string NumeroVin { get; set; } = string.Empty;
        public string? Color { get; set; }
        public string? Concesionario { get; set; }
        public string? Observaciones { get; set; }
        public decimal PorcentajeAvance { get; set; }
        public decimal PorcentajeMecanica { get; set; }
        public decimal PorcentajeLatoneria { get; set; }
        public int TareasCompletadas { get; set; }
        public int TotalTareas { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class RegistroCumplimientoPdiDto
    {
        public int Id { get; set; }
        public int TareaId { get; set; }
        public string Area { get; set; } = string.Empty;   // mecanica | latoneria
        public string Grupo { get; set; } = string.Empty;
        public string DescripcionTarea { get; set; } = string.Empty;
        public int OrdenTarea { get; set; }
        public bool Completado { get; set; }
        public string? Observaciones { get; set; }
        public string? RealizadoPor { get; set; }
        public DateTime? FechaRealizacion { get; set; }
    }

    public class UpdateRegistroCumplimientoPdiDto
    {
        public bool Completado { get; set; }
        public string? Observaciones { get; set; }
        public string? RealizadoPor { get; set; }
    }

    public class ChecklistPdiDetailDto : ChecklistPdiDto
    {
        public List<RegistroCumplimientoPdiDto> Registros { get; set; } = new();
    }

    public class GrupoPdiDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public List<TareaPdiDto> Tareas { get; set; } = new();
    }

    public class TareaPdiDto
    {
        public int Id { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public int Orden { get; set; }
    }

    public class ProgresoGrupoPdiDto
    {
        public string Area { get; set; } = string.Empty;
        public string Grupo { get; set; } = string.Empty;
        public int TotalTareas { get; set; }
        public int Completadas { get; set; }
        public decimal Porcentaje { get; set; }
    }


    // ==============================================================
    // CONTROLLER — RECEPCIÓN PDI
    // ==============================================================

    [Route("api/[controller]")]
    [ApiController]
    public class RecepcionPdiController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // GET: api/recepcionpdi
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? numeroVin = null,
            [FromQuery] string? modelo = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT id, fecha, numero_vin, modelo, color, kilometraje,
                           estado_general, chasis_ok, modelo_coincide, documentos_ok,
                           observaciones, recibido_por, entregado_por, created_at, updated_at
                    FROM recepcion_pdi
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (!string.IsNullOrWhiteSpace(numeroVin))
                {
                    query += " AND numero_vin ILIKE @vin";
                    parameters.Add(new NpgsqlParameter("@vin", $"%{numeroVin}%"));
                }
                if (!string.IsNullOrWhiteSpace(modelo))
                {
                    query += " AND modelo ILIKE @modelo";
                    parameters.Add(new NpgsqlParameter("@modelo", $"%{modelo}%"));
                }
                if (dateFrom.HasValue)
                {
                    query += " AND fecha >= @dateFrom";
                    parameters.Add(new NpgsqlParameter("@dateFrom", dateFrom.Value));
                }
                if (dateTo.HasValue)
                {
                    query += " AND fecha <= @dateTo";
                    parameters.Add(new NpgsqlParameter("@dateTo", dateTo.Value));
                }

                query += " ORDER BY created_at DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<RecepcionPdiDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(MapRecepcion(reader));
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener recepciones PDI: {ex.Message}");
            }
        }

        // GET: api/recepcionpdi/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT id, fecha, numero_vin, modelo, color, kilometraje,
                           estado_general, chasis_ok, modelo_coincide, documentos_ok,
                           observaciones, recibido_por, entregado_por, created_at, updated_at
                    FROM recepcion_pdi WHERE id = @id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound($"Recepción PDI con ID {id} no encontrada");

                return Ok(MapRecepcion(reader));
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener recepción PDI: {ex.Message}");
            }
        }

        // POST: api/recepcionpdi
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRecepcionPdiDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    INSERT INTO recepcion_pdi
                        (fecha, numero_vin, modelo, color, kilometraje, estado_general,
                         chasis_ok, modelo_coincide, documentos_ok,
                         observaciones, recibido_por, entregado_por)
                    VALUES
                        (@fecha, @vin, @modelo, @color, @km, @estado,
                         @chasisOk, @modeloCoincide, @documentosOk,
                         @obs, @recibidoPor, @entregadoPor)
                    RETURNING id";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@fecha", dto.Fecha);
                cmd.Parameters.AddWithValue("@vin", dto.NumeroVin);
                cmd.Parameters.AddWithValue("@modelo", dto.Modelo);
                cmd.Parameters.AddWithValue("@color", string.IsNullOrEmpty(dto.Color) ? (object)DBNull.Value : dto.Color);
                cmd.Parameters.AddWithValue("@km", dto.Kilometraje.HasValue ? (object)dto.Kilometraje.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@estado", dto.EstadoGeneral);
                cmd.Parameters.AddWithValue("@chasisOk", dto.ChasisOk);
                cmd.Parameters.AddWithValue("@modeloCoincide", dto.ModeloCoincide);
                cmd.Parameters.AddWithValue("@documentosOk", dto.DocumentosOk);
                cmd.Parameters.AddWithValue("@obs", string.IsNullOrEmpty(dto.Observaciones) ? (object)DBNull.Value : dto.Observaciones);
                cmd.Parameters.AddWithValue("@recibidoPor", string.IsNullOrEmpty(dto.RecibidoPor) ? (object)DBNull.Value : dto.RecibidoPor);
                cmd.Parameters.AddWithValue("@entregadoPor", string.IsNullOrEmpty(dto.EntregadoPor) ? (object)DBNull.Value : dto.EntregadoPor);

                var newId = (int)(await cmd.ExecuteScalarAsync() ?? throw new Exception("No se obtuvo el ID"));

                return Ok(new { success = true, message = "Recepción PDI registrada exitosamente", id = newId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear recepción PDI: {ex.Message}");
            }
        }

        // PUT: api/recepcionpdi/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateRecepcionPdiDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.Fecha.HasValue) { updates.Add("fecha = @fecha"); parameters.Add(new NpgsqlParameter("@fecha", dto.Fecha.Value)); }
                if (dto.NumeroVin != null) { updates.Add("numero_vin = @vin"); parameters.Add(new NpgsqlParameter("@vin", dto.NumeroVin)); }
                if (dto.Modelo != null) { updates.Add("modelo = @modelo"); parameters.Add(new NpgsqlParameter("@modelo", dto.Modelo)); }
                if (dto.Color != null) { updates.Add("color = @color"); parameters.Add(new NpgsqlParameter("@color", dto.Color)); }
                if (dto.Kilometraje.HasValue) { updates.Add("kilometraje = @km"); parameters.Add(new NpgsqlParameter("@km", dto.Kilometraje.Value)); }
                if (dto.EstadoGeneral != null) { updates.Add("estado_general = @estado"); parameters.Add(new NpgsqlParameter("@estado", dto.EstadoGeneral)); }
                if (dto.ChasisOk.HasValue) { updates.Add("chasis_ok = @chasisOk"); parameters.Add(new NpgsqlParameter("@chasisOk", dto.ChasisOk.Value)); }
                if (dto.ModeloCoincide.HasValue) { updates.Add("modelo_coincide = @modeloCoinc"); parameters.Add(new NpgsqlParameter("@modeloCoinc", dto.ModeloCoincide.Value)); }
                if (dto.DocumentosOk.HasValue) { updates.Add("documentos_ok = @documentosOk"); parameters.Add(new NpgsqlParameter("@documentosOk", dto.DocumentosOk.Value)); }
                if (dto.Observaciones != null) { updates.Add("observaciones = @obs"); parameters.Add(new NpgsqlParameter("@obs", dto.Observaciones)); }
                if (dto.RecibidoPor != null) { updates.Add("recibido_por = @recibidoPor"); parameters.Add(new NpgsqlParameter("@recibidoPor", dto.RecibidoPor)); }
                if (dto.EntregadoPor != null) { updates.Add("entregado_por = @entregadoPor"); parameters.Add(new NpgsqlParameter("@entregadoPor", dto.EntregadoPor)); }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE recepcion_pdi SET {string.Join(", ", updates)} WHERE id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Recepción PDI actualizada exitosamente", id });

                return NotFound($"Recepción PDI con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar recepción PDI: {ex.Message}");
            }
        }

        // DELETE: api/recepcionpdi/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var cmd = new NpgsqlCommand("DELETE FROM recepcion_pdi WHERE id = @id", connection);
                cmd.Parameters.AddWithValue("@id", id);

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new { success = true, message = "Recepción PDI eliminada exitosamente", id });

                return NotFound($"Recepción PDI con ID {id} no encontrada");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar recepción PDI: {ex.Message}");
            }
        }

        // Mapear reader a DTO
        private static RecepcionPdiDto MapRecepcion(NpgsqlDataReader r) => new()
        {
            Id = r.GetInt32(0),
            Fecha = r.GetDateTime(1),
            NumeroVin = r.GetString(2),
            Modelo = r.GetString(3),
            Color = r.IsDBNull(4) ? null : r.GetString(4),
            Kilometraje = r.IsDBNull(5) ? null : r.GetInt32(5),
            EstadoGeneral = r.GetString(6),
            ChasisOk = r.GetBoolean(7),
            ModeloCoincide = r.GetBoolean(8),
            DocumentosOk = r.GetBoolean(9),
            Observaciones = r.IsDBNull(10) ? null : r.GetString(10),
            RecibidoPor = r.IsDBNull(11) ? null : r.GetString(11),
            EntregadoPor = r.IsDBNull(12) ? null : r.GetString(12),
            CreatedAt = r.GetDateTime(13),
            UpdatedAt = r.IsDBNull(14) ? null : r.GetDateTime(14)
        };
    }


    // ==============================================================
    // CONTROLLER — CHECKLIST PDI (Mecánica + Latonería)
    // ==============================================================

    [Route("api/[controller]")]
    [ApiController]
    public class ChecklistPdiController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // GET: Todos los checklists PDI
        // ============================================
        [HttpGet]
        public async Task<IActionResult> GetAllChecklists(
            [FromQuery] string? modelo = null,
            [FromQuery] string? numeroVin = null,
            [FromQuery] string? concesionario = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT
                        c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                        c.color, c.concesionario, c.observaciones, c.created_at,
                        COUNT(r.id)                                       AS total_tareas,
                        COUNT(r.id) FILTER (WHERE r.completado = true)    AS completadas,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica')    AS total_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica' AND r.completado = true) AS comp_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria')   AS total_lat,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria' AND r.completado = true) AS comp_lat
                    FROM checklist_pdi c
                    LEFT JOIN registros_cumplimiento_pdi r ON c.id = r.checklist_id
                    LEFT JOIN tareas_pdi t  ON r.tarea_id = t.id
                    LEFT JOIN grupos_pdi  g ON t.grupo_id = g.id
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (!string.IsNullOrWhiteSpace(modelo))
                {
                    query += " AND c.modelo ILIKE @modelo";
                    parameters.Add(new NpgsqlParameter("@modelo", $"%{modelo}%"));
                }
                if (!string.IsNullOrWhiteSpace(numeroVin))
                {
                    query += " AND c.numero_vin ILIKE @vin";
                    parameters.Add(new NpgsqlParameter("@vin", $"%{numeroVin}%"));
                }
                if (!string.IsNullOrWhiteSpace(concesionario))
                {
                    query += " AND c.concesionario ILIKE @concesionario";
                    parameters.Add(new NpgsqlParameter("@concesionario", $"%{concesionario}%"));
                }
                if (dateFrom.HasValue)
                {
                    query += " AND c.fecha >= @dateFrom";
                    parameters.Add(new NpgsqlParameter("@dateFrom", dateFrom.Value));
                }
                if (dateTo.HasValue)
                {
                    query += " AND c.fecha <= @dateTo";
                    parameters.Add(new NpgsqlParameter("@dateTo", dateTo.Value));
                }

                query += @"
                    GROUP BY c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                             c.color, c.concesionario, c.observaciones, c.created_at
                    ORDER BY c.created_at DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<ChecklistPdiListDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(MapChecklistList(reader));
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener checklists PDI: {ex.Message}");
            }
        }

        // GET: api/checklistpdi/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT
                        c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                        c.kilometraje, c.color, c.concesionario, c.observaciones,
                        c.created_at, c.updated_at,
                        COUNT(r.id)                                       AS total_tareas,
                        COUNT(r.id) FILTER (WHERE r.completado = true)    AS completadas,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica')    AS total_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica' AND r.completado = true) AS comp_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria')   AS total_lat,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria' AND r.completado = true) AS comp_lat
                    FROM checklist_pdi c
                    LEFT JOIN registros_cumplimiento_pdi r ON c.id = r.checklist_id
                    LEFT JOIN tareas_pdi t ON r.tarea_id = t.id
                    LEFT JOIN grupos_pdi g ON t.grupo_id = g.id
                    WHERE c.id = @id
                    GROUP BY c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                             c.kilometraje, c.color, c.concesionario, c.observaciones,
                             c.created_at, c.updated_at";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return NotFound($"Checklist PDI con ID {id} no encontrado");

                return Ok(MapChecklistFull(reader));
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener checklist PDI: {ex.Message}");
            }
        }

        // GET: api/checklistpdi/{id}/detail
        [HttpGet("{id}/detail")]
        public async Task<IActionResult> GetDetail(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // 1. Header
                var headerQuery = @"
                    SELECT c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                           c.kilometraje, c.color, c.concesionario, c.observaciones,
                           c.created_at, c.updated_at
                    FROM checklist_pdi c WHERE c.id = @id";

                using var headerCmd = new NpgsqlCommand(headerQuery, connection);
                headerCmd.Parameters.AddWithValue("@id", id);
                using var headerReader = await headerCmd.ExecuteReaderAsync();

                if (!await headerReader.ReadAsync())
                    return NotFound($"Checklist PDI con ID {id} no encontrado");

                var detail = new ChecklistPdiDetailDto
                {
                    Id = headerReader.GetInt32(0),
                    RecepcionId = headerReader.IsDBNull(1) ? null : headerReader.GetInt32(1),
                    Fecha = headerReader.GetDateTime(2),
                    Modelo = headerReader.GetString(3),
                    NumeroVin = headerReader.GetString(4),
                    Kilometraje = headerReader.IsDBNull(5) ? null : headerReader.GetInt32(5),
                    Color = headerReader.IsDBNull(6) ? null : headerReader.GetString(6),
                    Concesionario = headerReader.IsDBNull(7) ? null : headerReader.GetString(7),
                    Observaciones = headerReader.IsDBNull(8) ? null : headerReader.GetString(8),
                    CreatedAt = headerReader.GetDateTime(9),
                    UpdatedAt = headerReader.IsDBNull(10) ? null : headerReader.GetDateTime(10)
                };
                await headerReader.CloseAsync();

                // 2. Registros ordenados por área → grupo → tarea
                var registrosQuery = @"
                    SELECT r.id, r.tarea_id, g.area, g.nombre AS grupo,
                           t.descripcion, t.orden,
                           r.completado, r.observaciones, r.realizado_por, r.fecha_realizacion
                    FROM registros_cumplimiento_pdi r
                    JOIN tareas_pdi t ON r.tarea_id = t.id
                    JOIN grupos_pdi g ON t.grupo_id = g.id
                    WHERE r.checklist_id = @id
                    ORDER BY g.area, g.orden, t.orden";

                using var regCmd = new NpgsqlCommand(registrosQuery, connection);
                regCmd.Parameters.AddWithValue("@id", id);
                using var regReader = await regCmd.ExecuteReaderAsync();

                while (await regReader.ReadAsync())
                {
                    detail.Registros.Add(new RegistroCumplimientoPdiDto
                    {
                        Id = regReader.GetInt32(0),
                        TareaId = regReader.GetInt32(1),
                        Area = regReader.GetString(2),
                        Grupo = regReader.GetString(3),
                        DescripcionTarea = regReader.GetString(4),
                        OrdenTarea = regReader.GetInt32(5),
                        Completado = regReader.GetBoolean(6),
                        Observaciones = regReader.IsDBNull(7) ? null : regReader.GetString(7),
                        RealizadoPor = regReader.IsDBNull(8) ? null : regReader.GetString(8),
                        FechaRealizacion = regReader.IsDBNull(9) ? null : regReader.GetDateTime(9)
                    });
                }

                // 3. Calcular porcentajes
                detail.TotalTareas = detail.Registros.Count;
                detail.TareasCompletadas = detail.Registros.FindAll(r => r.Completado).Count;
                detail.PorcentajeAvance = CalcPct(detail.TareasCompletadas, detail.TotalTareas);

                var mec = detail.Registros.FindAll(r => r.Area == "mecanica");
                detail.PorcentajeMecanica = CalcPct(mec.FindAll(r => r.Completado).Count, mec.Count);

                var lat = detail.Registros.FindAll(r => r.Area == "latoneria");
                detail.PorcentajeLatoneria = CalcPct(lat.FindAll(r => r.Completado).Count, lat.Count);

                return Ok(detail);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener detalle PDI: {ex.Message}");
            }
        }

        // GET: api/checklistpdi/search/{vin}
        [HttpGet("search/{numeroVin}")]
        public async Task<IActionResult> SearchByVin(string numeroVin)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT
                        c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                        c.color, c.concesionario, c.observaciones, c.created_at,
                        COUNT(r.id)                                       AS total_tareas,
                        COUNT(r.id) FILTER (WHERE r.completado = true)    AS completadas,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica')    AS total_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica' AND r.completado = true) AS comp_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria')   AS total_lat,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria' AND r.completado = true) AS comp_lat
                    FROM checklist_pdi c
                    LEFT JOIN registros_cumplimiento_pdi r ON c.id = r.checklist_id
                    LEFT JOIN tareas_pdi t ON r.tarea_id = t.id
                    LEFT JOIN grupos_pdi g ON t.grupo_id = g.id
                    WHERE c.numero_vin ILIKE @vin
                    GROUP BY c.id, c.recepcion_id, c.fecha, c.modelo, c.numero_vin,
                             c.color, c.concesionario, c.observaciones, c.created_at
                    ORDER BY c.created_at DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@vin", $"%{numeroVin}%");

                var result = new List<ChecklistPdiListDto>();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) result.Add(MapChecklistList(reader));

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al buscar PDI por VIN: {ex.Message}");
            }
        }

        // POST: api/checklistpdi
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateChecklistPdiDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();
                using var transaction = await connection.BeginTransactionAsync();

                try
                {
                    var insertQuery = @"
                        INSERT INTO checklist_pdi
                            (recepcion_id, fecha, modelo, numero_vin, kilometraje, color, concesionario, observaciones)
                        VALUES (@recepcionId, @fecha, @modelo, @vin, @km, @color, @concesionario, @obs)
                        RETURNING id";

                    using var insertCmd = new NpgsqlCommand(insertQuery, connection, transaction);
                    insertCmd.Parameters.AddWithValue("@recepcionId", dto.RecepcionId.HasValue ? (object)dto.RecepcionId.Value : DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@fecha", dto.Fecha);
                    insertCmd.Parameters.AddWithValue("@modelo", dto.Modelo);
                    insertCmd.Parameters.AddWithValue("@vin", dto.NumeroVin);
                    insertCmd.Parameters.AddWithValue("@km", dto.Kilometraje.HasValue ? (object)dto.Kilometraje.Value : DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@color", string.IsNullOrEmpty(dto.Color) ? (object)DBNull.Value : dto.Color);
                    insertCmd.Parameters.AddWithValue("@concesionario", string.IsNullOrEmpty(dto.Concesionario) ? (object)DBNull.Value : dto.Concesionario);
                    insertCmd.Parameters.AddWithValue("@obs", string.IsNullOrEmpty(dto.Observaciones) ? (object)DBNull.Value : dto.Observaciones);

                    var newId = (int)(await insertCmd.ExecuteScalarAsync() ?? throw new Exception("No se obtuvo el ID"));

                    // Crear registros para TODAS las tareas (mecánica + latonería)
                    var regQuery = @"
                        INSERT INTO registros_cumplimiento_pdi (checklist_id, tarea_id, completado)
                        SELECT @checklistId, id, false FROM tareas_pdi";

                    using var regCmd = new NpgsqlCommand(regQuery, connection, transaction);
                    regCmd.Parameters.AddWithValue("@checklistId", newId);
                    await regCmd.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    return Ok(new { success = true, message = "Checklist PDI creado exitosamente", id = newId });
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear checklist PDI: {ex.Message}");
            }
        }

        // PUT: api/checklistpdi/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateChecklistPdiDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.RecepcionId.HasValue) { updates.Add("recepcion_id = @recepcionId"); parameters.Add(new NpgsqlParameter("@recepcionId", dto.RecepcionId.Value)); }
                if (dto.Fecha.HasValue) { updates.Add("fecha = @fecha"); parameters.Add(new NpgsqlParameter("@fecha", dto.Fecha.Value)); }
                if (dto.Modelo != null) { updates.Add("modelo = @modelo"); parameters.Add(new NpgsqlParameter("@modelo", dto.Modelo)); }
                if (dto.NumeroVin != null) { updates.Add("numero_vin = @vin"); parameters.Add(new NpgsqlParameter("@vin", dto.NumeroVin)); }
                if (dto.Kilometraje.HasValue) { updates.Add("kilometraje = @km"); parameters.Add(new NpgsqlParameter("@km", dto.Kilometraje.Value)); }
                if (dto.Color != null) { updates.Add("color = @color"); parameters.Add(new NpgsqlParameter("@color", dto.Color)); }
                if (dto.Concesionario != null) { updates.Add("concesionario = @concesionario"); parameters.Add(new NpgsqlParameter("@concesionario", dto.Concesionario)); }
                if (dto.Observaciones != null) { updates.Add("observaciones = @obs"); parameters.Add(new NpgsqlParameter("@obs", dto.Observaciones)); }

                if (updates.Count == 0) return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE checklist_pdi SET {string.Join(", ", updates)} WHERE id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0) return Ok(new { success = true, message = "Checklist PDI actualizado exitosamente", id });

                return NotFound($"Checklist PDI con ID {id} no encontrado");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar checklist PDI: {ex.Message}");
            }
        }

        // PUT: api/checklistpdi/{checklistId}/tareas/{tareaId}
        [HttpPut("{checklistId}/tareas/{tareaId}")]
        public async Task<IActionResult> UpdateTarea(
            int checklistId, int tareaId,
            [FromBody] UpdateRegistroCumplimientoPdiDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM registros_cumplimiento_pdi WHERE checklist_id = @cId AND tarea_id = @tId",
                    connection);
                checkCmd.Parameters.AddWithValue("@cId", checklistId);
                checkCmd.Parameters.AddWithValue("@tId", tareaId);

                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                    return NotFound($"Tarea {tareaId} no encontrada en checklist PDI {checklistId}");

                var query = @"
                    UPDATE registros_cumplimiento_pdi
                    SET completado        = @completado,
                        observaciones     = @obs,
                        realizado_por     = @realizadoPor,
                        fecha_realizacion = CASE
                            WHEN @completado = true  AND completado = false THEN CURRENT_TIMESTAMP
                            WHEN @completado = false THEN NULL
                            ELSE fecha_realizacion
                        END
                    WHERE checklist_id = @cId AND tarea_id = @tId";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@completado", dto.Completado);
                cmd.Parameters.AddWithValue("@obs", string.IsNullOrEmpty(dto.Observaciones) ? (object)DBNull.Value : dto.Observaciones);
                cmd.Parameters.AddWithValue("@realizadoPor", string.IsNullOrEmpty(dto.RealizadoPor) ? (object)DBNull.Value : dto.RealizadoPor);
                cmd.Parameters.AddWithValue("@cId", checklistId);
                cmd.Parameters.AddWithValue("@tId", tareaId);

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                    return Ok(new
                    {
                        success = true,
                        message = dto.Completado ? "Tarea PDI completada" : "Tarea PDI marcada como pendiente",
                        checklistId,
                        tareaId
                    });

                return BadRequest("No se pudo actualizar el registro PDI");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar tarea PDI: {ex.Message}");
            }
        }

        // DELETE: api/checklistpdi/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var cmd = new NpgsqlCommand("DELETE FROM checklist_pdi WHERE id = @id", connection);
                cmd.Parameters.AddWithValue("@id", id);

                var rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0) return Ok(new { success = true, message = "Checklist PDI eliminado exitosamente", id });

                return NotFound($"Checklist PDI con ID {id} no encontrado");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar checklist PDI: {ex.Message}");
            }
        }

        // GET: api/checklistpdi/catalogo/tareas  (opcionalmente filtrar por area)
        [HttpGet("catalogo/tareas")]
        public async Task<IActionResult> GetCatalogo([FromQuery] string? area = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT g.id, g.nombre, g.area, t.id, t.descripcion, t.orden
                    FROM grupos_pdi g
                    JOIN tareas_pdi t ON t.grupo_id = g.id
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();
                if (!string.IsNullOrWhiteSpace(area))
                {
                    query += " AND g.area = @area";
                    parameters.Add(new NpgsqlParameter("@area", area));
                }
                query += " ORDER BY g.area, g.orden, t.orden";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());
                using var reader = await cmd.ExecuteReaderAsync();

                var grupos = new List<GrupoPdiDto>();
                GrupoPdiDto? currentGrupo = null;
                int currentGrupoId = 0;

                while (await reader.ReadAsync())
                {
                    var grupoId = reader.GetInt32(0);
                    if (grupoId != currentGrupoId)
                    {
                        currentGrupo = new GrupoPdiDto
                        {
                            Id = grupoId,
                            Nombre = reader.GetString(1),
                            Area = reader.GetString(2),
                            Tareas = new List<TareaPdiDto>()
                        };
                        grupos.Add(currentGrupo);
                        currentGrupoId = grupoId;
                    }
                    currentGrupo?.Tareas.Add(new TareaPdiDto
                    {
                        Id = reader.GetInt32(3),
                        Descripcion = reader.GetString(4),
                        Orden = reader.GetInt32(5)
                    });
                }

                return Ok(grupos);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener catálogo PDI: {ex.Message}");
            }
        }

        // GET: api/checklistpdi/stats/summary
        [HttpGet("stats/summary")]
        public async Task<IActionResult> GetStatistics()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT
                        COUNT(DISTINCT c.id) AS total_checklists,
                        COUNT(DISTINCT CASE WHEN c.fecha >= CURRENT_DATE - INTERVAL '30 days' THEN c.id END) AS recent_checklists,
                        COUNT(r.id) AS total_tareas,
                        COUNT(r.id) FILTER (WHERE r.completado = true) AS completadas,
                        COUNT(DISTINCT c.modelo) AS total_modelos,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica') AS total_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'mecanica' AND r.completado = true) AS comp_mec,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria') AS total_lat,
                        COUNT(r.id) FILTER (WHERE g.area = 'latoneria' AND r.completado = true) AS comp_lat
                    FROM checklist_pdi c
                    LEFT JOIN registros_cumplimiento_pdi r ON c.id = r.checklist_id
                    LEFT JOIN tareas_pdi t ON r.tarea_id = t.id
                    LEFT JOIN grupos_pdi g ON t.grupo_id = g.id";

                using var cmd = new NpgsqlCommand(query, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var totalTareas = Convert.ToInt32(reader.GetInt64(2));
                    var completadas = Convert.ToInt32(reader.GetInt64(3));
                    var totalMec = Convert.ToInt32(reader.GetInt64(5));
                    var compMec = Convert.ToInt32(reader.GetInt64(6));
                    var totalLat = Convert.ToInt32(reader.GetInt64(7));
                    var compLat = Convert.ToInt32(reader.GetInt64(8));

                    return Ok(new
                    {
                        TotalChecklists = Convert.ToInt32(reader.GetInt64(0)),
                        RecentChecklists = Convert.ToInt32(reader.GetInt64(1)),
                        TotalTareasRegistradas = totalTareas,
                        TareasCompletadas = completadas,
                        TareasPendientes = totalTareas - completadas,
                        PorcentajeGlobal = CalcPct(completadas, totalTareas),
                        TotalModelos = Convert.ToInt32(reader.GetInt64(4)),
                        PorcentajeMecanica = CalcPct(compMec, totalMec),
                        PorcentajeLatoneria = CalcPct(compLat, totalLat)
                    });
                }

                return Ok(new
                {
                    TotalChecklists = 0,
                    RecentChecklists = 0,
                    TotalTareasRegistradas = 0,
                    TareasCompletadas = 0,
                    TareasPendientes = 0,
                    PorcentajeGlobal = 0m,
                    TotalModelos = 0,
                    PorcentajeMecanica = 0m,
                    PorcentajeLatoneria = 0m
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener estadísticas PDI: {ex.Message}");
            }
        }

        // GET: api/checklistpdi/{id}/progreso-grupos
        [HttpGet("{id}/progreso-grupos")]
        public async Task<IActionResult> GetProgresoPorGrupo(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT g.area, g.nombre,
                           COUNT(r.id) AS total,
                           COUNT(r.id) FILTER (WHERE r.completado = true) AS completadas,
                           ROUND(COUNT(r.id) FILTER (WHERE r.completado = true) * 100.0 / NULLIF(COUNT(r.id), 0), 2) AS pct
                    FROM registros_cumplimiento_pdi r
                    JOIN tareas_pdi t ON r.tarea_id = t.id
                    JOIN grupos_pdi g ON t.grupo_id = g.id
                    WHERE r.checklist_id = @id
                    GROUP BY g.id, g.area, g.nombre, g.orden
                    ORDER BY g.area, g.orden";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                var result = new List<ProgresoGrupoPdiDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.Add(new ProgresoGrupoPdiDto
                    {
                        Area = reader.GetString(0),
                        Grupo = reader.GetString(1),
                        TotalTareas = Convert.ToInt32(reader.GetInt64(2)),
                        Completadas = Convert.ToInt32(reader.GetInt64(3)),
                        Porcentaje = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener progreso PDI: {ex.Message}");
            }
        }

        // ── Helpers ──────────────────────────────────────────────

        private static decimal CalcPct(int completadas, int total) =>
            total > 0 ? Math.Round((decimal)completadas * 100 / total, 2) : 0;

        private static ChecklistPdiListDto MapChecklistList(NpgsqlDataReader r)
        {
            var totalTareas = Convert.ToInt32(r.GetInt64(9));
            var completadas = Convert.ToInt32(r.GetInt64(10));
            var totalMec = Convert.ToInt32(r.GetInt64(11));
            var compMec = Convert.ToInt32(r.GetInt64(12));
            var totalLat = Convert.ToInt32(r.GetInt64(13));
            var compLat = Convert.ToInt32(r.GetInt64(14));

            return new ChecklistPdiListDto
            {
                Id = r.GetInt32(0),
                RecepcionId = r.IsDBNull(1) ? null : r.GetInt32(1),
                Fecha = r.GetDateTime(2),
                Modelo = r.GetString(3),
                NumeroVin = r.GetString(4),
                Color = r.IsDBNull(5) ? null : r.GetString(5),
                Concesionario = r.IsDBNull(6) ? null : r.GetString(6),
                Observaciones = r.IsDBNull(7) ? null : r.GetString(7),
                CreatedAt = r.GetDateTime(8),
                TotalTareas = totalTareas,
                TareasCompletadas = completadas,
                PorcentajeAvance = CalcPct(completadas, totalTareas),
                PorcentajeMecanica = CalcPct(compMec, totalMec),
                PorcentajeLatoneria = CalcPct(compLat, totalLat)
            };
        }

        private static ChecklistPdiDto MapChecklistFull(NpgsqlDataReader r)
        {
            var totalTareas = Convert.ToInt32(r.GetInt64(11));
            var completadas = Convert.ToInt32(r.GetInt64(12));
            var totalMec = Convert.ToInt32(r.GetInt64(13));
            var compMec = Convert.ToInt32(r.GetInt64(14));
            var totalLat = Convert.ToInt32(r.GetInt64(15));
            var compLat = Convert.ToInt32(r.GetInt64(16));

            return new ChecklistPdiDto
            {
                Id = r.GetInt32(0),
                RecepcionId = r.IsDBNull(1) ? null : r.GetInt32(1),
                Fecha = r.GetDateTime(2),
                Modelo = r.GetString(3),
                NumeroVin = r.GetString(4),
                Kilometraje = r.IsDBNull(5) ? null : r.GetInt32(5),
                Color = r.IsDBNull(6) ? null : r.GetString(6),
                Concesionario = r.IsDBNull(7) ? null : r.GetString(7),
                Observaciones = r.IsDBNull(8) ? null : r.GetString(8),
                CreatedAt = r.GetDateTime(9),
                UpdatedAt = r.IsDBNull(10) ? null : r.GetDateTime(10),
                TotalTareas = totalTareas,
                TareasCompletadas = completadas,
                PorcentajeAvance = CalcPct(completadas, totalTareas),
                PorcentajeMecanica = CalcPct(compMec, totalMec),
                PorcentajeLatoneria = CalcPct(compLat, totalLat)
            };
        }
    }
}