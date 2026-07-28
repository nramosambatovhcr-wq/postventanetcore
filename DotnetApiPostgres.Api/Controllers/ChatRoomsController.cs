using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    public class ChatRoomModel
    {
        public int? RoomId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public int CreatedBy { get; set; }
        public bool IsPrivate { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class ChatRoomsController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=taskflow";

        // GET, GET by ID, POST, PUT, DELETE operations similar to CalendarEventsController.
        // Adapt SQL and model mapping.
        // Example GET:
        [HttpGet]
        public async Task<IActionResult> GetAllChatRooms()
        {
            var rooms = new List<ChatRoomModel>();
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT room_id, name, description, created_at, created_by, is_private FROM public.chat_rooms ORDER BY created_at DESC";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                rooms.Add(new ChatRoomModel
                                {
                                    RoomId = reader.GetInt32(reader.GetOrdinal("room_id")),
                                    Name = reader.GetString(reader.GetOrdinal("name")),
                                    Description = reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString(reader.GetOrdinal("description")),
                                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                                    CreatedBy = reader.GetInt32(reader.GetOrdinal("created_by")),
                                    IsPrivate = reader.GetBoolean(reader.GetOrdinal("is_private"))
                                });
                            }
                        }
                    }
                }
                return Ok(rooms);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // ... other methods (GetById, Post, Put, Delete) following the same pattern
        // Remember to return newId in POST requests and handle NotFound for GET, PUT, DELETE.
    }
}