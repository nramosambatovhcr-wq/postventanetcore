using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations; // For data annotations if needed, though not explicitly used for all fields here.

namespace DotnetApiPostgres.Api.Controllers
{
    // Model for activity_log table
    public class ActivityLogModel
    {
        public int? LogId { get; set; } // Nullable for POST (auto-generated)
        public int UserId { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int? EntityId { get; set; } // Nullable if not always present
        public string Details { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string UserAgent { get; set; } = string.Empty;
        public DateTimeOffset Timestamp { get; set; } // Consider UTC if timestamps are global
    }

    [Route("api/[controller]")]
    [ApiController]
    public class ActivityLogController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=taskflow";

         

        // GET: api/ActivityLog
        [HttpGet]
        public async Task<IActionResult> GetAllActivityLogs()
        {
            var logs = new List<ActivityLogModel>();
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT log_id, user_id, action_type, entity_type, entity_id, details, ip_address, user_agent, timestamp FROM public.activity_log ORDER BY timestamp DESC";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                logs.Add(new ActivityLogModel
                                {
                                    LogId = reader.GetInt32(reader.GetOrdinal("log_id")),
                                    UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                                    ActionType = reader.GetString(reader.GetOrdinal("action_type")),
                                    EntityType = reader.GetString(reader.GetOrdinal("entity_type")),
                                    EntityId = reader.IsDBNull(reader.GetOrdinal("entity_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("entity_id")),
                                    Details = reader.GetString(reader.GetOrdinal("details")),
                                    IpAddress = reader.GetString(reader.GetOrdinal("ip_address")),
                                    UserAgent = reader.GetString(reader.GetOrdinal("user_agent")),
                                    Timestamp = (DateTimeOffset)reader.GetValue(reader.GetOrdinal("timestamp"))
                                });
                            }
                        }
                    }
                }
                return Ok(logs);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using ILogger)
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // GET: api/ActivityLog/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetActivityLogById(int id)
        {
            ActivityLogModel? log = null; // Use nullable reference type for log
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT log_id, user_id, action_type, entity_type, entity_id, details, ip_address, user_agent, timestamp FROM public.activity_log WHERE log_id = @id";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("id", id);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                log = new ActivityLogModel
                                {
                                    LogId = reader.GetInt32(reader.GetOrdinal("log_id")),
                                    UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                                    ActionType = reader.GetString(reader.GetOrdinal("action_type")),
                                    EntityType = reader.GetString(reader.GetOrdinal("entity_type")),
                                    EntityId = reader.IsDBNull(reader.GetOrdinal("entity_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("entity_id")),
                                    Details = reader.GetString(reader.GetOrdinal("details")),
                                    IpAddress = reader.GetString(reader.GetOrdinal("ip_address")),
                                    UserAgent = reader.GetString(reader.GetOrdinal("user_agent")),
                                    Timestamp = (DateTimeOffset)reader.GetValue(reader.GetOrdinal("timestamp"))
                                  
                                };
                            }
                        }
                    }
                }
                if (log == null)
                {
                    return NotFound($"Activity log with ID {id} not found.");
                }
                return Ok(log);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // GET: api/ActivityLog/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetActivityLogsByUserId(int userId)
        {
            var logs = new List<ActivityLogModel>();
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT log_id, user_id, action_type, entity_type, entity_id, details, ip_address, user_agent, timestamp FROM public.activity_log WHERE user_id = @userId ORDER BY timestamp DESC";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("userId", userId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                logs.Add(new ActivityLogModel
                                {
                                    LogId = reader.GetInt32(reader.GetOrdinal("log_id")),
                                    UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                                    ActionType = reader.GetString(reader.GetOrdinal("action_type")),
                                    EntityType = reader.GetString(reader.GetOrdinal("entity_type")),
                                    EntityId = reader.IsDBNull(reader.GetOrdinal("entity_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("entity_id")),
                                    Details = reader.GetString(reader.GetOrdinal("details")),
                                    IpAddress = reader.GetString(reader.GetOrdinal("ip_address")),
                                    UserAgent = reader.GetString(reader.GetOrdinal("user_agent")),
                                    Timestamp = (DateTimeOffset)reader.GetValue(reader.GetOrdinal("timestamp"))
                                });
                            }
                        }
                    }
                }
                if (logs.Count == 0)
                {
                    return NotFound($"No activity logs found for user ID {userId}.");
                }
                return Ok(logs);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // POST: api/ActivityLog
        [HttpPost]
        public async Task<IActionResult> CreateActivityLog([FromBody] ActivityLogModel logModel)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = @"INSERT INTO public.activity_log (user_id, action_type, entity_type, entity_id, details, ip_address, user_agent, timestamp)
                                VALUES (@userId, @actionType, @entityType, @entityId, @details, @ipAddress, @userAgent, @timestamp)
                                RETURNING log_id;"; // RETURNING the ID after insert

                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("userId", logModel.UserId);
                        cmd.Parameters.AddWithValue("actionType", logModel.ActionType);
                        cmd.Parameters.AddWithValue("entityType", logModel.EntityType);
                        cmd.Parameters.AddWithValue("entityId", logModel.EntityId ?? (object)DBNull.Value); // Handle nullable
                        cmd.Parameters.AddWithValue("details", logModel.Details);
                        cmd.Parameters.AddWithValue("ipAddress", logModel.IpAddress);
                        cmd.Parameters.AddWithValue("userAgent", logModel.UserAgent);
                        cmd.Parameters.AddWithValue("timestamp", logModel.Timestamp); // Ensure this is set by client or defaulted in model/db

                        var newId = (int)await cmd.ExecuteScalarAsync(); // Get the newly generated ID
                        logModel.LogId = newId; // Update the model with the generated ID
                    }
                }
                return CreatedAtAction(nameof(GetActivityLogById), new { id = logModel.LogId }, logModel);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}