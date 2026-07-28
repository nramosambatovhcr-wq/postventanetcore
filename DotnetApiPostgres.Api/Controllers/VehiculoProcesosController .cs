using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers;

public class VehiculoModel
{
    public int? IdVehiculo { get; set; }
    public int IdCliente { get; set; }
    public string Chasis { get; set; } = string.Empty;
    public string? Tipo { get; set; }
    public int? IdAgencia { get; set; }
    public int? Kilometraje { get; set; }
    public double? Capacidad { get; set; }
    public string Modelo { get; set; } = string.Empty;
    public string? Placa { get; set; }
    public DateTime? Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int? Usuario { get; set; }
}

[Route("vehiculos")]
[ApiController]
public class VehiculoProcesosController : ControllerBase
{
    // ⚠️ IMPORTANT: Update this connection string with your actual database details.
    private readonly string _connectionString = "Host=localhost;Port=5432;Database=procesosvhcr;Username=postgres;Password=Vehi2025;";

    /// GET: api/vehiculos
    [HttpGet]
    public async Task<IActionResult> GetVehiculos()
    {
        var vehiculos = new List<VehiculoModel>();
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"SELECT ""id_vehiculo"", ""idcliente"", ""chasis"", ""tipo"", ""id_agencia"", 
                         ""kilometraje"", ""modelo"", ""placa"", ""fecha"", ""estado"", ""usuario"" 
                         FROM public.""vehiculo"";";
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                vehiculos.Add(new VehiculoModel
                {
                    IdVehiculo = reader.GetInt32(reader.GetOrdinal("id_vehiculo")),
                    IdCliente = reader.GetInt32(reader.GetOrdinal("idcliente")),
                    Chasis = reader.GetString(reader.GetOrdinal("chasis")),
                    Tipo = reader.IsDBNull(reader.GetOrdinal("tipo")) ? null : reader.GetString(reader.GetOrdinal("tipo")),
                    IdAgencia = reader.IsDBNull(reader.GetOrdinal("id_agencia")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id_agencia")),
                    Kilometraje = reader.IsDBNull(reader.GetOrdinal("kilometraje")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("kilometraje")),
                    Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                    Placa = reader.IsDBNull(reader.GetOrdinal("placa")) ? null : reader.GetString(reader.GetOrdinal("placa")),
                    Fecha = reader.IsDBNull(reader.GetOrdinal("fecha")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    Usuario = reader.IsDBNull(reader.GetOrdinal("usuario")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("usuario"))
                });
            }
            return Ok(vehiculos);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// GET: api/vehiculos/5
    [HttpGet("{id}")]
    public async Task<IActionResult> GetVehiculo(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"SELECT ""id_vehiculo"", ""idcliente"", ""chasis"", ""tipo"", ""id_agencia"", 
                         ""kilometraje"", ""modelo"", ""placa"", ""fecha"", ""estado"", ""usuario""
                         FROM public.""vehiculo"" WHERE ""id_vehiculo"" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var vehiculo = new VehiculoModel
                {
                    IdVehiculo = reader.GetInt32(reader.GetOrdinal("id_vehiculo")),
                    IdCliente = reader.GetInt32(reader.GetOrdinal("idcliente")),
                    Chasis = reader.GetString(reader.GetOrdinal("chasis")),
                    Tipo = reader.IsDBNull(reader.GetOrdinal("tipo")) ? null : reader.GetString(reader.GetOrdinal("tipo")),
                    IdAgencia = reader.IsDBNull(reader.GetOrdinal("id_agencia")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id_agencia")),
                    Kilometraje = reader.IsDBNull(reader.GetOrdinal("kilometraje")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("kilometraje")),
                    Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                    Placa = reader.IsDBNull(reader.GetOrdinal("placa")) ? null : reader.GetString(reader.GetOrdinal("placa")),
                    Fecha = reader.IsDBNull(reader.GetOrdinal("fecha")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    Usuario = reader.IsDBNull(reader.GetOrdinal("usuario")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("usuario"))
                };
                return Ok(vehiculo);
            }
            return NotFound($"Vehiculo with ID {id} not found.");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    [HttpGet("cliente/{id}")]
    public async Task<IActionResult> GetVehiculoCli(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"SELECT id_vehiculo, idcliente, chasis, tipo, id_agencia, kilometraje, modelo, placa, fecha, estado, usuario
                     FROM public.vehiculo WHERE idcliente = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();

            var vehiculos = new List<VehiculoModel>();

            while (await reader.ReadAsync())
            {
                var vehiculo = new VehiculoModel
                {
                    IdVehiculo = reader.GetInt32(reader.GetOrdinal("id_vehiculo")),
                    IdCliente = reader.GetInt32(reader.GetOrdinal("idcliente")),
                    Chasis = reader.GetString(reader.GetOrdinal("chasis")),
                    Tipo = reader.IsDBNull(reader.GetOrdinal("tipo")) ? null : reader.GetString(reader.GetOrdinal("tipo")),
                    IdAgencia = reader.IsDBNull(reader.GetOrdinal("id_agencia")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("id_agencia")),
                    Kilometraje = reader.IsDBNull(reader.GetOrdinal("kilometraje")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("kilometraje")),
                    Modelo = reader.GetString(reader.GetOrdinal("modelo")),
                    Placa = reader.IsDBNull(reader.GetOrdinal("placa")) ? null : reader.GetString(reader.GetOrdinal("placa")),
                    Fecha = reader.IsDBNull(reader.GetOrdinal("fecha")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    Usuario = reader.IsDBNull(reader.GetOrdinal("usuario")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("usuario"))
                };
                vehiculos.Add(vehiculo);
            }

            if (vehiculos.Count == 0)
            {
                return NotFound($"No se encontraron vehículos para el cliente con ID {id}.");
            }

            return Ok(vehiculos);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// POST: api/vehiculos
    [HttpPost]
    public async Task<IActionResult> CreateVehiculo([FromBody] VehiculoModel vehiculo)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"INSERT INTO public.""vehiculo"" (""idcliente"", ""chasis"", ""tipo"", ""id_agencia"", 
                         ""kilometraje"", ""modelo"", ""placa"", ""fecha"", ""estado"", ""usuario"", ""capacidad"") 
                         VALUES (@idcliente, @chasis, @tipo, @id_agencia, @kilometraje, 
                         @modelo, @placa, NOW(), @estado, @usuario, @capacidad) RETURNING ""id_vehiculo"";";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("idcliente", vehiculo.IdCliente);
            command.Parameters.AddWithValue("chasis", vehiculo.Chasis);
            command.Parameters.AddWithValue("tipo", string.IsNullOrEmpty(vehiculo.Tipo) ? (object)DBNull.Value : vehiculo.Tipo);

            // ⚠️ Corrección: Usar el operador ?? para proporcionar un valor predeterminado si el valor es null.
            command.Parameters.AddWithValue("id_agencia", vehiculo.IdAgencia ?? 0);
            command.Parameters.AddWithValue("kilometraje", vehiculo.Kilometraje ?? 0);

            command.Parameters.AddWithValue("modelo", vehiculo.Modelo);
            command.Parameters.AddWithValue("placa", string.IsNullOrEmpty(vehiculo.Placa) ? (object)DBNull.Value : vehiculo.Placa);
            command.Parameters.AddWithValue("estado", vehiculo.Estado);

            command.Parameters.AddWithValue("usuario", vehiculo.Usuario ?? 0);
            command.Parameters.AddWithValue("capacidad", vehiculo.Capacidad ?? 0.0);

            var newId = (int)await command.ExecuteScalarAsync();
            vehiculo.IdVehiculo = newId;

            return CreatedAtAction(nameof(GetVehiculo), new { id = newId }, vehiculo);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// PUT: api/vehiculos/5
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateVehiculo(int id, [FromBody] VehiculoModel vehiculo)
    {
        if (id != vehiculo.IdVehiculo)
        {
            return BadRequest("ID in URL and body do not match.");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"UPDATE public.""vehiculo"" SET 
                         ""idcliente"" = @idcliente, 
                         ""chasis"" = @chasis, 
                         ""tipo"" = @tipo, 
                         ""id_agencia"" = @id_agencia, 
                         ""kilometraje"" = @kilometraje, 
                         ""modelo"" = @modelo, 
                         ""placa"" = @placa, 
                         ""estado"" = @estado, 
                         ""usuario"" = @usuario 
                         WHERE ""id_vehiculo"" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("idcliente", vehiculo.IdCliente);
            command.Parameters.AddWithValue("chasis", vehiculo.Chasis);
            command.Parameters.AddWithValue("tipo", string.IsNullOrEmpty(vehiculo.Tipo) ? (object)DBNull.Value : vehiculo.Tipo);

            // ⚠️ Corrección: Usar el operador ?? para proporcionar un valor predeterminado si el valor es null.
            command.Parameters.AddWithValue("id_agencia", vehiculo.IdAgencia ?? 0);
            command.Parameters.AddWithValue("kilometraje", vehiculo.Kilometraje ?? 0);

            command.Parameters.AddWithValue("modelo", vehiculo.Modelo);
            command.Parameters.AddWithValue("placa", string.IsNullOrEmpty(vehiculo.Placa) ? (object)DBNull.Value : vehiculo.Placa);
            command.Parameters.AddWithValue("estado", vehiculo.Estado);

            command.Parameters.AddWithValue("usuario", vehiculo.Usuario ?? 0);
            command.Parameters.AddWithValue("id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound($"Vehiculo with ID {id} not found.");
            }
            return NoContent();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// DELETE: api/vehiculos/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteVehiculo(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"DELETE FROM public.""vehiculo"" WHERE ""id_vehiculo"" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound($"Vehiculo with ID {id} not found.");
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