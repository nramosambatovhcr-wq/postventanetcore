using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers;

public class PlanMantenimientoModel
{
    public int idplanmantenimiento { get; set; }
    public int KilometrajeIntervalo { get; set; }
    public string DescripcionPlan { get; set; } = string.Empty;
}

[Route("api/planes-mantenimiento")]
[ApiController]
public class PlanMantenimientoController : ControllerBase
{
    // ⚠️ IMPORTANT: Update this connection string with your actual database details.
    private readonly string _connectionString = "Host=localhost;Port=5432;Database=procesosvhcr;Username=postgres;Password=Vehi2025;";

    /// GET: api/planes-mantenimiento
    [HttpGet]
    public async Task<IActionResult> GetAllPlanesMantenimiento()
    {
        var planes = new List<PlanMantenimientoModel>();
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"SELECT ""id_plan"", ""kilometraje_intervalo"", ""descripcion_plan"" 
                         FROM public.""plan_mantenimiento"";";
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                planes.Add(new PlanMantenimientoModel
                {
                    idplanmantenimiento = reader.GetInt32(reader.GetOrdinal("id_plan")),
                    KilometrajeIntervalo = reader.GetInt32(reader.GetOrdinal("kilometraje_intervalo")),
                    DescripcionPlan = reader.GetString(reader.GetOrdinal("descripcion_plan"))
                });
            }
            return Ok(planes);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }


    [HttpGet("vehi/{id}")]
    public async Task<IActionResult> GetAllPlanesMantenimientoVehi(int id)
    {
        var planes = new List<PlanMantenimientoModel>();
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();

            var sql = @"
            SELECT 
                p.id_plan, 
                p.kilometraje_intervalo, 
                p.descripcion_plan
            FROM 
                public.plan_mantenimiento p
            WHERE 
                LOWER(TRIM(p.modelo)) = (
                    SELECT 
                        LOWER(TRIM(v.modelo))
                    FROM 
                        public.vehiculo v
                    WHERE 
                        v.id_vehiculo = @Id
                );";

            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                planes.Add(new PlanMantenimientoModel
                {
                    idplanmantenimiento = reader.GetInt32(reader.GetOrdinal("id_plan")),
                    KilometrajeIntervalo = reader.GetInt32(reader.GetOrdinal("kilometraje_intervalo")),
                    DescripcionPlan = reader.GetString(reader.GetOrdinal("descripcion_plan"))
                });
            }
            return Ok(planes);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

}
