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
    // DTOs para Checklist de Ensamblaje SKD
    // ============================================

    public class ChecklistEnsamblajeDto
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Modelo { get; set; } = string.Empty;
        public string NumeroVin { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public decimal PorcentajeAvance { get; set; }
        public int TareasCompletadas { get; set; }
        public int TotalTareas { get; set; }
    }

    public class CreateChecklistEnsamblajeDto
    {
        [Required]
        public DateTime Fecha { get; set; }

        [Required]
        [StringLength(100)]
        public string Modelo { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string NumeroVin { get; set; } = string.Empty;

        public string? Observaciones { get; set; }
    }

    public class UpdateChecklistEnsamblajeDto
    {
        public DateTime? Fecha { get; set; }
        public string? Modelo { get; set; }
        public string? NumeroVin { get; set; }
        public string? Observaciones { get; set; }
    }

    public class ChecklistListDto
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Modelo { get; set; } = string.Empty;
        public string NumeroVin { get; set; } = string.Empty;
        public decimal PorcentajeAvance { get; set; }
        public int TareasCompletadas { get; set; }
        public int TotalTareas { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class RegistroCumplimientoDto
    {
        public int Id { get; set; }
        public int TareaId { get; set; }
        public string Grupo { get; set; } = string.Empty;
        public string DescripcionTarea { get; set; } = string.Empty;
        public int OrdenTarea { get; set; }
        public bool Completado { get; set; }
        public string? Observaciones { get; set; }
        public string? RealizadoPor { get; set; }
        public DateTime? FechaRealizacion { get; set; }
    }

    public class UpdateRegistroCumplimientoDto
    {
        public bool Completado { get; set; }
        public string? Observaciones { get; set; }
        public string? RealizadoPor { get; set; }
    }

    public class ChecklistDetailDto : ChecklistEnsamblajeDto
    {
        public List<RegistroCumplimientoDto> Registros { get; set; } = new();
    }

    public class GrupoTrabajoDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public List<TareaDto> Tareas { get; set; } = new();
    }

    public class TareaDto
    {
        public int Id { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public int Orden { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class ChecklistEnsamblajeController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=vehiculos";

        // ============================================
        // GET: Obtener todos los checklists
        // ============================================
        [HttpGet]
        public async Task<IActionResult> GetAllChecklists(
    [FromQuery] string? modelo = null,
    [FromQuery] string? numeroVin = null,
    [FromQuery] DateTime? dateFrom = null,
    [FromQuery] DateTime? dateTo = null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
            SELECT 
                c.id,
                c.fecha,
                c.modelo,
                c.numero_vin,
                c.observaciones,
                c.created_at,
                COUNT(r.id) FILTER (WHERE r.completado = true) as tareas_completadas,
                COUNT(r.id) as total_tareas,
                CASE 
                    WHEN COUNT(r.id) > 0 
                    THEN ROUND(COUNT(r.id) FILTER (WHERE r.completado = true) * 100.0 / COUNT(r.id), 2)
                    ELSE 0 
                END as porcentaje_avance
            FROM checklist_ensamblaje c
            LEFT JOIN registros_cumplimiento r ON c.id = r.checklist_id
            WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (!string.IsNullOrWhiteSpace(modelo))
                {
                    query += " AND c.modelo ILIKE @modelo";
                    parameters.Add(new NpgsqlParameter("@modelo", $"%{modelo}%"));
                }

                if (!string.IsNullOrWhiteSpace(numeroVin))
                {
                    query += " AND c.numero_vin ILIKE @numeroVin";
                    parameters.Add(new NpgsqlParameter("@numeroVin", $"%{numeroVin}%"));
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
            GROUP BY c.id, c.fecha, c.modelo, c.numero_vin, c.observaciones, c.created_at
            ORDER BY c.created_at DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var result = new List<ChecklistListDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    // Índices corregidos según el orden del SELECT:
                    // 0: c.id (int)
                    // 1: c.fecha (date/timestamp)
                    // 2: c.modelo (text/string)
                    // 3: c.numero_vin (text/string)
                    // 4: c.observaciones (text/string, nullable)
                    // 5: c.created_at (timestamp)
                    // 6: tareas_completadas (bigint, necesita cast a int)
                    // 7: total_tareas (bigint, necesita cast a int)
                    // 8: porcentaje_avance (numeric/decimal)

                    result.Add(new ChecklistListDto
                    {
                        Id = reader.GetInt32(0),
                        Fecha = reader.GetDateTime(1),
                        Modelo = reader.GetString(2),
                        NumeroVin = reader.GetString(3),
                        // Observaciones no está en el DTO, pero está en la consulta en índice 4
                        TareasCompletadas = Convert.ToInt32(reader.GetInt64(6)), // COUNT devuelve bigint
                        TotalTareas = Convert.ToInt32(reader.GetInt64(7)),     // COUNT devuelve bigint
                        PorcentajeAvance = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8),
                        CreatedAt = reader.GetDateTime(5)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener checklists: {ex.Message}");
            }
        }


        // ============================================
        // GET: Obtener checklist por ID
        // ============================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetChecklistById(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        c.id, c.fecha, c.modelo, c.numero_vin, c.observaciones,
                        c.created_at, c.updated_at,
                        COUNT(r.id) FILTER (WHERE r.completado = true) as tareas_completadas,
                        COUNT(r.id) as total_tareas
                    FROM checklist_ensamblaje c
                    LEFT JOIN registros_cumplimiento r ON c.id = r.checklist_id
                    WHERE c.id = @id
                    GROUP BY c.id, c.fecha, c.modelo, c.numero_vin, c.observaciones, c.created_at, c.updated_at";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound($"No se encontró el checklist con ID: {id}");
                }

                var totalTareas = reader.GetInt32(8);
                var tareasCompletadas = reader.GetInt32(7);

                var checklist = new ChecklistEnsamblajeDto
                {
                    Id = reader.GetInt32(0),
                    Fecha = reader.GetDateTime(1),
                    Modelo = reader.GetString(2),
                    NumeroVin = reader.GetString(3),
                    Observaciones = reader.IsDBNull(4) ? null : reader.GetString(4),
                    CreatedAt = reader.GetDateTime(5),
                    UpdatedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                    TotalTareas = totalTareas,
                    TareasCompletadas = tareasCompletadas,
                    PorcentajeAvance = totalTareas > 0 ? Math.Round((decimal)tareasCompletadas * 100 / totalTareas, 2) : 0
                };

                return Ok(checklist);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener checklist: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener checklist con detalle de tareas
        // ============================================
        [HttpGet("{id}/detail")]
        public async Task<IActionResult> GetChecklistDetail(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Obtener datos del checklist
                var checklistQuery = @"
                    SELECT 
                        c.id, c.fecha, c.modelo, c.numero_vin, c.observaciones,
                        c.created_at, c.updated_at
                    FROM checklist_ensamblaje c
                    WHERE c.id = @id";

                using var checklistCmd = new NpgsqlCommand(checklistQuery, connection);
                checklistCmd.Parameters.AddWithValue("@id", id);

                using var checklistReader = await checklistCmd.ExecuteReaderAsync();

                if (!await checklistReader.ReadAsync())
                {
                    return NotFound($"No se encontró el checklist con ID: {id}");
                }

                var checklist = new ChecklistDetailDto
                {
                    Id = checklistReader.GetInt32(0),
                    Fecha = checklistReader.GetDateTime(1),
                    Modelo = checklistReader.GetString(2),
                    NumeroVin = checklistReader.GetString(3),
                    Observaciones = checklistReader.IsDBNull(4) ? null : checklistReader.GetString(4),
                    CreatedAt = checklistReader.GetDateTime(5),
                    UpdatedAt = checklistReader.IsDBNull(6) ? null : checklistReader.GetDateTime(6)
                };
                await checklistReader.CloseAsync();

                // Obtener registros de cumplimiento agrupados por grupo
                var registrosQuery = @"
                    SELECT 
                        r.id,
                        r.tarea_id,
                        g.nombre as grupo,
                        t.descripcion,
                        t.orden,
                        r.completado,
                        r.observaciones,
                        r.realizado_por,
                        r.fecha_realizacion
                    FROM registros_cumplimiento r
                    JOIN tareas_checklist t ON r.tarea_id = t.id
                    JOIN grupos_trabajo g ON t.grupo_id = g.id
                    WHERE r.checklist_id = @checklistId
                    ORDER BY g.orden, t.orden";

                using var regCmd = new NpgsqlCommand(registrosQuery, connection);
                regCmd.Parameters.AddWithValue("@checklistId", id);

                using var regReader = await regCmd.ExecuteReaderAsync();
                int completadas = 0;
                int total = 0;

                while (await regReader.ReadAsync())
                {
                    total++;
                    if (regReader.GetBoolean(5)) completadas++;

                    checklist.Registros.Add(new RegistroCumplimientoDto
                    {
                        Id = regReader.GetInt32(0),
                        TareaId = regReader.GetInt32(1),
                        Grupo = regReader.GetString(2),
                        DescripcionTarea = regReader.GetString(3),
                        OrdenTarea = regReader.GetInt32(4),
                        Completado = regReader.GetBoolean(5),
                        Observaciones = regReader.IsDBNull(6) ? null : regReader.GetString(6),
                        RealizadoPor = regReader.IsDBNull(7) ? null : regReader.GetString(7),
                        FechaRealizacion = regReader.IsDBNull(8) ? null : regReader.GetDateTime(8)
                    });
                }

                checklist.TotalTareas = total;
                checklist.TareasCompletadas = completadas;
                checklist.PorcentajeAvance = total > 0 ? Math.Round((decimal)completadas * 100 / total, 2) : 0;

                return Ok(checklist);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener detalle del checklist: {ex.Message}");
            }
        }

        // ============================================
        // GET: Buscar checklist por VIN
        // ============================================
        [HttpGet("search/{numeroVin}")]
        public async Task<IActionResult> SearchByVin(string numeroVin)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        c.id, c.fecha, c.modelo, c.numero_vin, c.observaciones, c.created_at,
                        COUNT(r.id) FILTER (WHERE r.completado = true) as tareas_completadas,
                        COUNT(r.id) as total_tareas
                    FROM checklist_ensamblaje c
                    LEFT JOIN registros_cumplimiento r ON c.id = r.checklist_id
                    WHERE c.numero_vin ILIKE @numeroVin
                    GROUP BY c.id, c.fecha, c.modelo, c.numero_vin, c.observaciones, c.created_at
                    ORDER BY c.fecha DESC";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@numeroVin", $"%{numeroVin}%");

                var result = new List<ChecklistListDto>();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    var total = reader.GetInt32(7);
                    var completadas = reader.GetInt32(6);

                    result.Add(new ChecklistListDto
                    {
                        Id = reader.GetInt32(0),
                        Fecha = reader.GetDateTime(1),
                        Modelo = reader.GetString(2),
                        NumeroVin = reader.GetString(3),
                        PorcentajeAvance = total > 0 ? Math.Round((decimal)completadas * 100 / total, 2) : 0,
                        TareasCompletadas = completadas,
                        TotalTareas = total,
                        CreatedAt = reader.GetDateTime(5)
                    });
                }

                if (result.Count == 0)
                    return NotFound($"No se encontraron checklists con VIN: {numeroVin}");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al buscar checklist: {ex.Message}");
            }
        }

        // ============================================
        // POST: Crear nuevo checklist
        // ============================================
        [HttpPost]
        public async Task<IActionResult> CreateChecklist([FromBody] CreateChecklistEnsamblajeDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            NpgsqlConnection? connection = null;
            NpgsqlTransaction? transaction = null;

            try
            {
                connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que el VIN no exista
                using (var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM checklist_ensamblaje WHERE numero_vin = @numeroVin",
                    connection))
                {
                    checkCmd.Parameters.AddWithValue("@numeroVin", dto.NumeroVin);
                    var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                    if (exists)
                        return BadRequest($"Ya existe un checklist con el VIN: {dto.NumeroVin}");
                }

                // Iniciar transacción
                transaction = await connection.BeginTransactionAsync();

                // 1. Insertar el checklist
                int newId;
                using (var cmd = new NpgsqlCommand(@"
            INSERT INTO checklist_ensamblaje (
                fecha, modelo, numero_vin, observaciones, created_at, updated_at
            ) VALUES (
                @fecha, @modelo, @numeroVin, @observaciones, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
            ) RETURNING id", connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@fecha", dto.Fecha);
                    cmd.Parameters.AddWithValue("@modelo", dto.Modelo);
                    cmd.Parameters.AddWithValue("@numeroVin", dto.NumeroVin);
                    cmd.Parameters.AddWithValue("@observaciones",
                        string.IsNullOrEmpty(dto.Observaciones) ? (object)DBNull.Value : dto.Observaciones);

                    newId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
                }

                // 2. Crear registros de cumplimiento para todas las tareas existentes
                using (var cmdRegistros = new NpgsqlCommand(@"
            INSERT INTO registros_cumplimiento (checklist_id, tarea_id, completado)
            SELECT @checklistId, id, false FROM tareas_checklist", connection, transaction))
                {
                    cmdRegistros.Parameters.AddWithValue("@checklistId", newId);
                    await cmdRegistros.ExecuteNonQueryAsync();
                }

                // Confirmar transacción
                await transaction.CommitAsync();

                return Ok(new
                {
                    success = true,
                    message = "Checklist creado exitosamente",
                    id = newId
                });
            }
            catch (Exception ex)
            {
                if (transaction != null)
                {
                    try { await transaction.RollbackAsync(); } catch { /* ignorar errores de rollback */ }
                }
                return BadRequest($"Error al crear checklist: {ex.Message}");
            }
            finally
            {
                transaction?.Dispose();
                connection?.Close();
                connection?.Dispose();
            }
        }

        // ============================================
        // PUT: Actualizar checklist
        // ============================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateChecklist(int id, [FromBody] UpdateChecklistEnsamblajeDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que existe
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM checklist_ensamblaje WHERE id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"Checklist con ID {id} no encontrado");

                // Verificar VIN único si se está actualizando
                if (!string.IsNullOrEmpty(dto.NumeroVin))
                {
                    var checkVinCmd = new NpgsqlCommand(
                        "SELECT COUNT(*) FROM checklist_ensamblaje WHERE numero_vin = @numeroVin AND id != @id",
                        connection);
                    checkVinCmd.Parameters.AddWithValue("@numeroVin", dto.NumeroVin);
                    checkVinCmd.Parameters.AddWithValue("@id", id);

                    var vinExists = Convert.ToInt32(await checkVinCmd.ExecuteScalarAsync()) > 0;
                    if (vinExists)
                        return BadRequest($"Ya existe otro checklist con el VIN: {dto.NumeroVin}");
                }

                // Construir query dinámica
                var updates = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                if (dto.Fecha.HasValue)
                {
                    updates.Add("fecha = @fecha");
                    parameters.Add(new NpgsqlParameter("@fecha", dto.Fecha.Value));
                }
                if (dto.Modelo != null)
                {
                    updates.Add("modelo = @modelo");
                    parameters.Add(new NpgsqlParameter("@modelo", dto.Modelo));
                }
                if (dto.NumeroVin != null)
                {
                    updates.Add("numero_vin = @numeroVin");
                    parameters.Add(new NpgsqlParameter("@numeroVin", dto.NumeroVin));
                }
                if (dto.Observaciones != null)
                {
                    updates.Add("observaciones = @observaciones");
                    parameters.Add(new NpgsqlParameter("@observaciones", dto.Observaciones));
                }

                if (updates.Count == 0)
                    return BadRequest("No se proporcionaron campos para actualizar");

                updates.Add("updated_at = CURRENT_TIMESTAMP");

                var query = $"UPDATE checklist_ensamblaje SET {string.Join(", ", updates)} WHERE id = @id";
                parameters.Add(new NpgsqlParameter("@id", id));

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddRange(parameters.ToArray());

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Checklist actualizado exitosamente",
                        id
                    });
                }

                return BadRequest("No se pudo actualizar el checklist");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar checklist: {ex.Message}");
            }
        }

        // ============================================
        // PUT: Actualizar registro de cumplimiento (marcar tarea como completada)
        // ============================================
        [HttpPut("{checklistId}/tareas/{tareaId}")]
        public async Task<IActionResult> UpdateRegistroCumplimiento(
            int checklistId,
            int tareaId,
            [FromBody] UpdateRegistroCumplimientoDto dto)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que existe el registro
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM registros_cumplimiento WHERE checklist_id = @checklistId AND tarea_id = @tareaId",
                    connection);
                checkCmd.Parameters.AddWithValue("@checklistId", checklistId);
                checkCmd.Parameters.AddWithValue("@tareaId", tareaId);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"No se encontró la tarea {tareaId} en el checklist {checklistId}");

                var query = @"
                    UPDATE registros_cumplimiento 
                    SET completado = @completado,
                        observaciones = @observaciones,
                        realizado_por = @realizadoPor,
                        fecha_realizacion = CASE 
                            WHEN @completado = true AND completado = false THEN CURRENT_TIMESTAMP
                            WHEN @completado = false THEN NULL
                            ELSE fecha_realizacion
                        END
                    WHERE checklist_id = @checklistId AND tarea_id = @tareaId";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@completado", dto.Completado);
                cmd.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(dto.Observaciones) ? (object)DBNull.Value : dto.Observaciones);
                cmd.Parameters.AddWithValue("@realizadoPor", string.IsNullOrEmpty(dto.RealizadoPor) ? (object)DBNull.Value : dto.RealizadoPor);
                cmd.Parameters.AddWithValue("@checklistId", checklistId);
                cmd.Parameters.AddWithValue("@tareaId", tareaId);

                var rowsAffected = await cmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = dto.Completado ? "Tarea marcada como completada" : "Tarea marcada como pendiente",
                        checklistId,
                        tareaId
                    });
                }

                return BadRequest("No se pudo actualizar el registro");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar registro: {ex.Message}");
            }
        }

        // ============================================
        // DELETE: Eliminar checklist
        // ============================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteChecklist(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                // Verificar que existe
                var checkCmd = new NpgsqlCommand(
                    "SELECT COUNT(*) FROM checklist_ensamblaje WHERE id = @id",
                    connection);
                checkCmd.Parameters.AddWithValue("@id", id);

                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                if (!exists)
                    return NotFound($"Checklist con ID {id} no encontrado");

                // Eliminar (los registros de cumplimiento se eliminarán en cascada)
                var deleteCmd = new NpgsqlCommand(
                    "DELETE FROM checklist_ensamblaje WHERE id = @id",
                    connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected > 0)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Checklist eliminado exitosamente",
                        id
                    });
                }

                return BadRequest("No se pudo eliminar el checklist");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar checklist: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener grupos y tareas disponibles (catálogo)
        // ============================================
        [HttpGet("catalogo/tareas")]
        public async Task<IActionResult> GetCatalogoTareas()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        g.id as grupo_id,
                        g.nombre as grupo_nombre,
                        t.id as tarea_id,
                        t.descripcion,
                        t.orden
                    FROM grupos_trabajo g
                    JOIN tareas_checklist t ON t.grupo_id = g.id
                    ORDER BY g.orden, t.orden";

                using var cmd = new NpgsqlCommand(query, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                var grupos = new List<GrupoTrabajoDto>();
                GrupoTrabajoDto? currentGrupo = null;
                int currentGrupoId = 0;

                while (await reader.ReadAsync())
                {
                    var grupoId = reader.GetInt32(0);

                    if (grupoId != currentGrupoId)
                    {
                        currentGrupo = new GrupoTrabajoDto
                        {
                            Id = grupoId,
                            Nombre = reader.GetString(1),
                            Tareas = new List<TareaDto>()
                        };
                        grupos.Add(currentGrupo);
                        currentGrupoId = grupoId;
                    }

                    currentGrupo?.Tareas.Add(new TareaDto
                    {
                        Id = reader.GetInt32(2),
                        Descripcion = reader.GetString(3),
                        Orden = reader.GetInt32(4)
                    });
                }

                return Ok(grupos);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener catálogo: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener estadísticas de ensamblaje
        // ============================================
        [HttpGet("stats/summary")]
        public async Task<IActionResult> GetStatistics()
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        COUNT(DISTINCT c.id) as total_checklists,
                        COUNT(DISTINCT CASE WHEN c.fecha >= CURRENT_DATE - INTERVAL '30 days' THEN c.id END) as recent_checklists,
                        COUNT(r.id) as total_tareas_registradas,
                        COUNT(r.id) FILTER (WHERE r.completado = true) as tareas_completadas,
                        COUNT(DISTINCT c.modelo) as total_modelos
                    FROM checklist_ensamblaje c
                    LEFT JOIN registros_cumplimiento r ON c.id = r.checklist_id";

                using var cmd = new NpgsqlCommand(query, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var totalTareas = reader.GetInt32(2);
                    var tareasCompletadas = reader.GetInt32(3);

                    var stats = new
                    {
                        TotalChecklists = reader.GetInt32(0),
                        RecentChecklists = reader.GetInt32(1),
                        TotalTareasRegistradas = totalTareas,
                        TareasCompletadas = tareasCompletadas,
                        TareasPendientes = totalTareas - tareasCompletadas,
                        PorcentajeGlobal = totalTareas > 0 ? Math.Round((decimal)tareasCompletadas * 100 / totalTareas, 2) : 0,
                        TotalModelos = reader.GetInt32(4)
                    };

                    return Ok(stats);
                }

                return Ok(new
                {
                    TotalChecklists = 0,
                    RecentChecklists = 0,
                    TotalTareasRegistradas = 0,
                    TareasCompletadas = 0,
                    TareasPendientes = 0,
                    PorcentajeGlobal = 0,
                    TotalModelos = 0
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener estadísticas: {ex.Message}");
            }
        }

        // ============================================
        // GET: Obtener progreso por grupo para un checklist
        // ============================================
        [HttpGet("{id}/progreso-grupos")]
        public async Task<IActionResult> GetProgresoPorGrupo(int id)
        {
            try
            {
                using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"
                    SELECT 
                        g.nombre as grupo,
                        COUNT(r.id) as total_tareas,
                        COUNT(r.id) FILTER (WHERE r.completado = true) as completadas,
                        ROUND(COUNT(r.id) FILTER (WHERE r.completado = true) * 100.0 / NULLIF(COUNT(r.id), 0), 2) as porcentaje
                    FROM registros_cumplimiento r
                    JOIN tareas_checklist t ON r.tarea_id = t.id
                    JOIN grupos_trabajo g ON t.grupo_id = g.id
                    WHERE r.checklist_id = @checklistId
                    GROUP BY g.id, g.nombre, g.orden
                    ORDER BY g.orden";

                using var cmd = new NpgsqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@checklistId", id);

                using var reader = await cmd.ExecuteReaderAsync();

                var result = new List<object>();
                while (await reader.ReadAsync())
                {
                    result.Add(new
                    {
                        Grupo = reader.GetString(0),
                        TotalTareas = reader.GetInt32(1),
                        Completadas = reader.GetInt32(2),
                        Porcentaje = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3)
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al obtener progreso: {ex.Message}");
            }
        }
    }
}