using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    public class CalendarEventModel
    {
        public int? EventId { get; set; }
        public int Userid { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTimeOffset StartTime { get; set; }
        public DateTimeOffset EndTime { get; set; }
        public bool AllDay { get; set; }
        public int? ReminderMinutes { get; set; }
        public string? Location { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
      //  public DateTimeOffset? LastModifiedTimestamp { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class CalendarEventsController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=taskflow";

         

        // GET: api/CalendarEvents
        [HttpGet]
        public async Task<IActionResult> GetAllCalendarEvents()
        {
            var events = new List<CalendarEventModel>();
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT event_id, title, description, start_time, end_time, is_all_day, reminder_minutes, location, created_at FROM public.calendar_events ORDER BY start_time";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                events.Add(new CalendarEventModel
                                {
                                    EventId = reader.GetInt32(reader.GetOrdinal("event_id")),
                                    Title = reader.GetString(reader.GetOrdinal("title")),
                                    Description = reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString(reader.GetOrdinal("description")),
                                    StartTime = reader.GetDateTime(reader.GetOrdinal("start_time")),
                                    EndTime = reader.GetDateTime(reader.GetOrdinal("end_time")),
                                    AllDay = reader.GetBoolean(reader.GetOrdinal("is_all_day")),
                                    ReminderMinutes = reader.IsDBNull(reader.GetOrdinal("reminder_minutes")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("reminder_minutes")),
                                    Location = reader.IsDBNull(reader.GetOrdinal("location")) ? null : reader.GetString(reader.GetOrdinal("location")),
                                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                                  //  LastModifiedTimestamp = reader.IsDBNull(reader.GetOrdinal("last_modified_timestamp")) ? (DateTimeOffset?)null : reader.GetDateTime(reader.GetOrdinal("last_modified_timestamp"))
                                });
                            }
                        }
                    }
                }
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // GET: api/CalendarEvents/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCalendarEventById(int id)
        {
            CalendarEventModel? calendarEvent = null;
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT event_id, title, description, start_time, end_time, is_all_day, reminder_minutes, location, created_at FROM public.calendar_events WHERE event_id = @id";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("id", id);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                calendarEvent = new CalendarEventModel
                                {
                                    EventId = reader.GetInt32(reader.GetOrdinal("event_id")),
                                    Title = reader.GetString(reader.GetOrdinal("title")),
                                    Description = reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString(reader.GetOrdinal("description")),
                                    StartTime = reader.GetDateTime(reader.GetOrdinal("start_time")),
                                    EndTime = reader.GetDateTime(reader.GetOrdinal("end_time")),
                                    AllDay = reader.GetBoolean(reader.GetOrdinal("is_all_day")),
                                    ReminderMinutes = reader.IsDBNull(reader.GetOrdinal("reminder_minutes")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("reminder_minutes")),
                                    Location = reader.IsDBNull(reader.GetOrdinal("location")) ? null : reader.GetString(reader.GetOrdinal("location")),
                                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                                  // LastModifiedTimestamp = reader.IsDBNull(reader.GetOrdinal("last_modified_timestamp")) ? (DateTimeOffset?)null : reader.GetDateTime(reader.GetOrdinal("last_modified_timestamp"))
                                };
                            }
                        }
                    }
                }
                if (calendarEvent == null)
                {
                    return NotFound($"Calendar event with ID {id} not found.");
                }
                return Ok(calendarEvent);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // POST: api/CalendarEvents
        [HttpPost]
        public async Task<IActionResult> CreateCalendarEvent([FromBody] CalendarEventModel eventModel)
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
                    var sql = @"INSERT INTO public.calendar_events (user_id, title, description, start_time, end_time, is_all_day, reminder_minutes, location, created_at)
                                VALUES (@userid, @title, @description, @startTime, @endTime, @allDay, @reminderMinutes, @location, @createdAt )
                                RETURNING event_id;";

                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("userid", eventModel.Userid);
                        cmd.Parameters.AddWithValue("title", eventModel.Title);
                        cmd.Parameters.AddWithValue("description", eventModel.Description ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("startTime", eventModel.StartTime);
                        cmd.Parameters.AddWithValue("endTime", eventModel.EndTime);
                        cmd.Parameters.AddWithValue("allDay", eventModel.AllDay);
                        cmd.Parameters.AddWithValue("reminderMinutes", eventModel.ReminderMinutes ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("location", eventModel.Location ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("createdAt", eventModel.CreatedAt == DateTimeOffset.MinValue ? DateTimeOffset.UtcNow : eventModel.CreatedAt); // Set default if not provided
                       

                        var newId = (int)await cmd.ExecuteScalarAsync();
                        eventModel.EventId = newId;
                    }
                }
                return CreatedAtAction(nameof(GetCalendarEventById), new { id = eventModel.EventId }, eventModel);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // PUT: api/CalendarEvents/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCalendarEvent(int id, [FromBody] CalendarEventModel eventModel)
        {
            if (id != eventModel.EventId)
            {
                return BadRequest("Event ID in route does not match ID in body.");
            }
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = @"UPDATE public.calendar_events SET
                                title = @title,
                                description = @description,
                                start_time = @startTime,
                                end_time = @endTime,
                                all_day = @allDay,
                                reminder_minutes = @reminderMinutes,
                                location = @location
                                WHERE event_id = @id;";

                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("id", id);
                        cmd.Parameters.AddWithValue("title", eventModel.Title);
                        cmd.Parameters.AddWithValue("description", eventModel.Description ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("startTime", eventModel.StartTime);
                        cmd.Parameters.AddWithValue("endTime", eventModel.EndTime);
                        cmd.Parameters.AddWithValue("allDay", eventModel.AllDay);
                        cmd.Parameters.AddWithValue("reminderMinutes", eventModel.ReminderMinutes ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("location", eventModel.Location ?? (object)DBNull.Value);

                        var rowsAffected = await cmd.ExecuteNonQueryAsync();
                        if (rowsAffected == 0)
                        {
                            return NotFound($"Calendar event with ID {id} not found.");
                        }
                    }
                }
                return NoContent(); // 204 No Content for successful update
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // DELETE: api/CalendarEvents/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCalendarEvent(int id)
        {
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "DELETE FROM public.calendar_events WHERE event_id = @id";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("id", id);
                        var rowsAffected = await cmd.ExecuteNonQueryAsync();
                        if (rowsAffected == 0)
                        {
                            return NotFound($"Calendar event with ID {id} not found.");
                        }
                    }
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}