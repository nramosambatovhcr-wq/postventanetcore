using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    // Define the route for the controller
    [Route("api/[controller]")]
    [ApiController]
    public class ProveedorClController : ControllerBase
    {
        // Connection string should ideally be loaded from configuration (appsettings.json), 
        // but for similarity to the original controller, it's defined here.
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";

        // This path is likely not needed for a simple GET all operation, 
        // but kept here for consistency with the original file if future methods require it.
        private readonly string _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "Repuestos");

        // HTTP GET method to retrieve all providers from the 'proveedores_cl' table
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Query to select all data from the 'proveedores_cl' table
                    var command = new NpgsqlCommand(
                        // *** IMPORTANT: The table name is changed to proveedores_cl ***
                        @"SELECT id_proveedor, nombre_proveedor from public.proveedores_cl", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                // *** IMPORTANT: Column names are changed to match the table definition ***
                                { "id", reader["id_proveedor"] },
                                { "nombre", reader["nombre_proveedor"] },
                            };
                            result.Add(row);
                        }
                    }
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Return a BadRequest with the error message if the operation fails
                return BadRequest($"Error retrieving Proveedores CL: {ex.Message}");
            }
        }
    }
}