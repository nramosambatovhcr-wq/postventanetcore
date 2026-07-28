

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Threading.Tasks;
namespace DotnetApiPostgres.Api.Controllers;

// Define the model for the 'procesos' table
public class ProcesoModel
{
    public int IdProceso { get; set; }

    [Required]
    public string NombreProceso { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    [Required]
    public string Estado { get; set; } = string.Empty; // e.g., "Activo", "Inactivo"
}

[Route("api/[controller]")]
[ApiController]
public class ProcesoController : ControllerBase
{
    private readonly string _connectionString;

    public ProcesoController()
    {
        // Replace with your actual connection string from a configuration file
        // For example: _connectionString = Configuration.GetConnectionString("DefaultConnection");
        _connectionString = "Host=localhost;Port=5432;Database=procesosvhcr;Username=postgres;Password=Vehi2025;";
    }

    /// GET: api/Proceso/GetAll
    [HttpGet("GetAll")]
    public async Task<IActionResult> GetAllProcesos()
    {
        var procesos = new List<ProcesoModel>();
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = "SELECT \"IdProceso\", \"NombreProceso\", \"Descripcion\", \"Estado\" FROM public.\"Procesos\";";
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                procesos.Add(new ProcesoModel
                {
                    IdProceso = reader.GetInt32(reader.GetOrdinal("IdProceso")),
                    NombreProceso = reader.GetString(reader.GetOrdinal("NombreProceso")),
                    Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? string.Empty : reader.GetString(reader.GetOrdinal("Descripcion")),
                    Estado = reader.GetString(reader.GetOrdinal("Estado"))
                });
            }
            return Ok(procesos);
        }
        catch (Exception ex)
        {
            // Log the exception (e.g., with a logging framework)
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }




    /// POST: api/Proceso/Create
    [HttpPost("Create")]
    public async Task<IActionResult> CreateProceso([FromBody] ProcesoModel proceso)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = "INSERT INTO public.\"Procesos\" (\"NombreProceso\", \"Descripcion\", \"Estado\") VALUES (@nombre, @descripcion, @estado) RETURNING \"IdProceso\";";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("nombre", proceso.NombreProceso);
            command.Parameters.AddWithValue("descripcion", string.IsNullOrEmpty(proceso.Descripcion) ? (object)DBNull.Value : proceso.Descripcion);
            command.Parameters.AddWithValue("estado", proceso.Estado);

            var newId = (int)await command.ExecuteScalarAsync();
            proceso.IdProceso = newId;

            return CreatedAtAction(nameof(GetProcesoById), new { id = newId }, proceso);
        }
        catch (Exception ex)
        {
            // Log the exception
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// GET: api/Proceso/GetById/1
    [HttpGet("GetById/{id}")]
    public async Task<IActionResult> GetProcesoById(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = "SELECT \"IdProceso\", \"NombreProceso\", \"Descripcion\", \"Estado\" FROM public.\"Procesos\" WHERE \"IdProceso\" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var proceso = new ProcesoModel
                {
                    IdProceso = reader.GetInt32(reader.GetOrdinal("IdProceso")),
                    NombreProceso = reader.GetString(reader.GetOrdinal("NombreProceso")),
                    Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? string.Empty : reader.GetString(reader.GetOrdinal("Descripcion")),
                    Estado = reader.GetString(reader.GetOrdinal("Estado"))
                };
                return Ok(proceso);
            }
            else
            {
                return NotFound($"Proceso with ID {id} not found.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// PUT: api/Proceso/Update/1
    [HttpPut("Update/{id}")]
    public async Task<IActionResult> UpdateProceso(int id, [FromBody] ProcesoModel proceso)
    {
        if (id != proceso.IdProceso)
        {
            return BadRequest("ID in the URL does not match the ID in the body.");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = "UPDATE public.\"Procesos\" SET \"NombreProceso\" = @nombre, \"Descripcion\" = @descripcion, \"Estado\" = @estado WHERE \"IdProceso\" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("nombre", proceso.NombreProceso);
            command.Parameters.AddWithValue("descripcion", string.IsNullOrEmpty(proceso.Descripcion) ? (object)DBNull.Value : proceso.Descripcion);
            command.Parameters.AddWithValue("estado", proceso.Estado);
            command.Parameters.AddWithValue("id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound($"Proceso with ID {id} not found.");
            }

            return NoContent(); // 204 No Content is standard for a successful PUT
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// DELETE: api/Proceso/Delete/1
    [HttpDelete("Delete/{id}")]
    public async Task<IActionResult> DeleteProceso(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = "DELETE FROM public.\"Procesos\" WHERE \"IdProceso\" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound($"Proceso with ID {id} not found.");
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }
}