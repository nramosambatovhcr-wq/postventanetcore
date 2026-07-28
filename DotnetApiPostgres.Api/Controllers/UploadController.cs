//using EPPlus.DataExtractor;
using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models.Subca;
namespace DotnetApiPostgres.Api.Controllers;

     
    [Route("api/[controller]")]
    [ApiController]
    public class UploadController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";
    
        [HttpPost("upload")]
        public async Task<IActionResult> UploadExcel(IFormFile file)
        {

        ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
       // ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            // Procesar el archivo Excel
            var package = new ExcelPackage(file.OpenReadStream());
            var worksheet = package.Workbook.Worksheets[0]; // Primer hoja

            var rowCount = worksheet.Dimension.Rows;
            var columnCount = worksheet.Dimension.Columns;

            // Crear una lista para almacenar los datos
            List<Dictionary<string, object>> excelData = new List<Dictionary<string, object>>();

            for (int row = 2; row <= rowCount; row++) // Suponemos que la primera fila son encabezados
            {
                var rowData = new Dictionary<string, object>();
                for (int col = 1; col <= columnCount; col++)
                {
                    var header = worksheet.Cells[1, col].Text;
                    var cellValue = worksheet.Cells[row, col].Text;
                    rowData[header] = cellValue;
                }
                excelData.Add(rowData);
            }

            // Insertar los datos en PostgreSQL
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                foreach (var row in excelData)
                {
                    var command = new NpgsqlCommand("INSERT INTO prueba (tipo, modeloc, modelo,  cabina, motor, caja, ejedelantero, ejemotriz, pedidos) " +
                        "VALUES (@columna1, @columna2, @columna3,@columna4, @columna5, @columna6,@columna7, @columna8, @columna9)", connection);
                    command.Parameters.AddWithValue("columna1", row["TIPO"]);
                    command.Parameters.AddWithValue("columna2", row["MODELOC"]);
                    command.Parameters.AddWithValue("columna3", row["MODELO"]);
                    command.Parameters.AddWithValue("columna4", row["CABINA"]);
                    command.Parameters.AddWithValue("columna5", row["MOTOR"]);
                    command.Parameters.AddWithValue("columna6", row["CAJA"]);
                    command.Parameters.AddWithValue("columna7", row["EJE DELANTERO"]);
                    command.Parameters.AddWithValue("columna8", row["EJE MOTRIZ"]);
                    int pedido = int.Parse((string)row["NUMEROS DE PEDIDOS EN 2024"]);
                    command.Parameters.AddWithValue("columna9", pedido);


                await command.ExecuteNonQueryAsync();
                }
            }

            return Ok("Archivo procesado y datos insertados en la base de datos.");
        }

    [HttpPost]
    public async Task<IActionResult> GetData()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Ejecutar un SELECT y obtener los resultados
                var command = new NpgsqlCommand("SELECT * FROM prueba", connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "tipo", reader["tipo"] },
                                { "modeloc", reader["modeloc"] },
                                { "columna3", reader["modelo"] },
                                 { "modelo", reader["cabina"] },
                                { "cabina", reader["motor"] },
                                { "caja", reader["caja"] },
                                { "ejed", reader["ejedelantero"] },
                                { "ejem", reader["ejemotriz"] },
                                { "pedido", reader["pedidos"] },
                            };
                        result.Add(row);
                    }
                }
            }

            return Ok(result); // Devolver los resultados como JSON
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }
    
    [HttpGet]
    public async Task<IActionResult> GetData1()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Ejecutar un SELECT y obtener los resultados
                var command = new NpgsqlCommand("SELECT * FROM productos", connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "precio", reader["precio"] },
                                 { "estado", reader["estado"] },
                               
                            };
                        result.Add(row);
                    }
                }
            }

            return Ok(result); // Devolver los resultados como JSON
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }

    /*
    [HttpPost]
    public async Task<IActionResult> GetData1([FromBody] PaginationRequest request)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            // Valores predeterminados si no se proporcionan
            int pageNumber = request?.PageNumber ?? 1;
            int pageSize = request?.PageSize ?? 100;
            int totalRecords = 0;

            // Validación básica
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1 || pageSize > 1000) pageSize = 100;

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Obtener el recuento total de registros (opcional)
                
                using (var countCommand = new NpgsqlCommand("SELECT COUNT(*) FROM productos", connection))
                {
                    totalRecords = Convert.ToInt32(await countCommand.ExecuteScalarAsync());
                }

                // Consulta con paginación
                string query = @"
                SELECT codigo, descripcion, precio, estado 
                FROM productos
                ORDER BY codigo
                LIMIT @PageSize OFFSET @Offset";

                var command = new NpgsqlCommand(query, connection);
                command.Parameters.AddWithValue("@PageSize", pageSize);
                command.Parameters.AddWithValue("@Offset", (pageNumber - 1) * pageSize);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                    {
                        { "codigo", reader["codigo"] },
                        { "descripcion", reader["descripcion"] },
                        { "precio", reader["precio"] },
                        { "estado", reader["estado"] },
                    };
                        result.Add(row);
                    }
                }
            }

            // Devolver los resultados paginados
            var response = new
            {
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize),
                Data = result
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }

    // Clase para la solicitud de paginación
    public class PaginationRequest
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 100;
    }
    */

}

