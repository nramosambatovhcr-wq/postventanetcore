using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    public class RequestCommentModel
    {
        public int? CommentId { get; set; }
        public int RequestId { get; set; }
        public int UserId { get; set; }
        public string Content { get; set; } = string.Empty;
        public bool Pinned { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class RequestCommentsController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=taskflow";

        // GET, GET by ID, GET by Request ID, POST, PUT, DELETE operations.
        // Example Get by Request ID:
        [HttpGet("request/{requestId}")]
        public async Task<IActionResult> GetCommentsByRequestId(int requestId)
        {
            var comments = new List<RequestCommentModel>();
            try
            {
                using (var conn = new NpgsqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "SELECT comment_id, request_id, user_id, content, pinned, created_at FROM public.request_comments WHERE request_id = @requestId ORDER BY created_at ASC";
                    using (var cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("requestId", requestId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                comments.Add(new RequestCommentModel
                                {
                                    CommentId = reader.GetInt32(reader.GetOrdinal("comment_id")),
                                    RequestId = reader.GetInt32(reader.GetOrdinal("request_id")),
                                    UserId = reader.GetInt32(reader.GetOrdinal("user_id")),
                                    Content = reader.GetString(reader.GetOrdinal("content")),
                                    Pinned = reader.GetBoolean(reader.GetOrdinal("pinned")),
                                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"))
                                });
                            }
                        }
                    }
                }
                if (comments.Count == 0)
                {
                    return NotFound($"No comments found for request ID {requestId}.");
                }
                return Ok(comments);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
        // ... other methods (GetAll, GetById, Post, Put, Delete)
    }
}