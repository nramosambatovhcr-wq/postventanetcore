using Microsoft.AspNetCore.Mvc;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProveedorController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";
        private readonly string _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Laboratorio", "Repuestos");
        private readonly IConfiguration _configuration;
        private readonly string _oracleConn;

        public ProveedorController(IConfiguration configuration)
        {
            _configuration = configuration;
            _oracleConn = _configuration.GetConnectionString("OraclePedidos")!;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
            try
            {
                // ── 1. Intentar sincronizar Oracle → PostgreSQL ─────
                try
                {
                    using var oraConn = new OracleConnection(_oracleConn);
                    await oraConn.OpenAsync();

                    using var oraCmd = new OracleCommand(
                        @"SELECT PR.CEDURUC, PR.NOMBRE
                          FROM GEN_PROVEEDOR PR
                          WHERE PR.CPRO_CLASE = 'EXIM'
                          ORDER BY PR.NOMBRE", oraConn);

                    using var oraReader = await oraCmd.ExecuteReaderAsync();

                    using var pgSync = new NpgsqlConnection(_connectionString);
                    await pgSync.OpenAsync();

                    while (await oraReader.ReadAsync())
                    {
                        var codigo = oraReader["CEDURUC"]?.ToString()?.Trim() ?? "";
                        var nombre = oraReader["NOMBRE"]?.ToString()?.Trim() ?? "";

                        if (string.IsNullOrEmpty(codigo)) continue;

                        using var upsertCmd = new NpgsqlCommand(
                            @"INSERT INTO proveedores (nombre, codigo)
                              VALUES (@nombre, @codigo)
                              ON CONFLICT (codigo) DO UPDATE
                                SET nombre = EXCLUDED.nombre", pgSync);

                        upsertCmd.Parameters.AddWithValue("nombre", nombre);
                        upsertCmd.Parameters.AddWithValue("codigo", codigo);
                        await upsertCmd.ExecuteNonQueryAsync();
                    }
                }
                catch (Exception)
                {
                    // Oracle caído o error → se ignora, continúa con PostgreSQL
                }

                // ── 2. Siempre retorna desde PostgreSQL ─────────────
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        @"SELECT proveedor_id, nombre, direccion, telefono, email, codigo
                          FROM proveedores
                          ORDER BY nombre", connection);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id",        reader["proveedor_id"] },
                                { "nombre",    reader["nombre"] },
                                { "direccion", reader["direccion"] },
                                { "telefono",  reader["telefono"] },
                                { "email",     reader["email"] },
                                { "codigo",    reader["codigo"] },
                            };
                            result.Add(row);
                        }
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // Agregar dentro de ProveedorController.cs o en un nuevo controlador ImportacionController.cs

        [HttpGet("importacion/bl-activos")]
        public async Task<IActionResult> GetBlActivos()
        {
            var result = new List<Dictionary<string, object?>>();
            try
            {
                // ── 1. Leer desde Oracle ────────────────────────────────────
                try
                {
                    using var oraConn = new OracleConnection(_oracleConn);
                    await oraConn.OpenAsync();
                    using var oraCmd = new OracleCommand(
                        @"SELECT IM.NUMEROBL       AS BL,
                         IM.FECHBL         AS FECHA_EMBARQUE,
                         IM.FECHLLEG       AS FECHA_ARRIBO,
                         IM.PROV_CEDURUC   AS PROVEEDOR_ID,
                         PR.NOMBRE         AS PROVEEDOR,
                         IM.ESIM_ESTADO    AS ESTADO
                  FROM IMP_IMPORTAC IM
                  JOIN GEN_PROVEEDOR PR
                       ON PR.CEDURUC = IM.PROV_CEDURUC
                      AND PR.CMPN_COMPANIA = IM.PROV_COMPANIA
                  WHERE IM.VOLUMEN = 1", oraConn);
                    using var reader = await oraCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object?>
                {
                    { "bl",             reader["BL"]?.ToString()?.Trim() },
                    { "fechaEmbarque",  reader["FECHA_EMBARQUE"] == DBNull.Value ? null : Convert.ToDateTime(reader["FECHA_EMBARQUE"]) },
                    { "fechaArribo",    reader["FECHA_ARRIBO"]   == DBNull.Value ? null : Convert.ToDateTime(reader["FECHA_ARRIBO"]) },
                    { "proveedorId",    reader["PROVEEDOR_ID"]   == DBNull.Value ? null : reader["PROVEEDOR_ID"]?.ToString()?.Trim() },
                    { "proveedor",      reader["PROVEEDOR"]      == DBNull.Value ? null : reader["PROVEEDOR"]?.ToString()?.Trim() },
                    { "estado",         reader["ESTADO"]         == DBNull.Value ? null : reader["ESTADO"]?.ToString()?.Trim() },
                });
                    }
                    return Ok(result);
                }
                catch (OracleException ex)
                {
                    return BadRequest(new { error = $"Error Oracle: {ex.Message}" });
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }


    }
}