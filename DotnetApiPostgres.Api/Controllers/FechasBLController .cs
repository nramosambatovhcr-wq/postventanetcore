// File: FechasBLController.cs
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models; // Assuming your models are here
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FechasBLController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        // GET: api/FechasBL/5
        [HttpGet("{idbl}")]
        public async Task<IActionResult> GetFechasByBlId(long idbl) // Changed to long for idbl
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        "SELECT * FROM fechasbl WHERE idbl = @idbl", // Changed table and column
                        connection);

                    command.Parameters.AddWithValue("@idbl", idbl);

                    using var reader = await command.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                    {
                        var fechasBL = new FechasBL // Using FechasBL model
                        {
                            id = reader.GetInt64(reader.GetOrdinal("id")), // Changed to GetInt64 for bigint
                            idbl = reader.GetInt64(reader.GetOrdinal("idbl")), // Changed to GetInt64 for bigint
                            fpedidocont = reader.IsDBNull(reader.GetOrdinal("fpedidocont")) ? null : reader.GetDateTime(reader.GetOrdinal("fpedidocont")),
                            fembarque = reader.IsDBNull(reader.GetOrdinal("fembarque")) ? null : reader.GetDateTime(reader.GetOrdinal("fembarque")),
                            ftransito = reader.IsDBNull(reader.GetOrdinal("ftransito")) ? null : reader.GetDateTime(reader.GetOrdinal("ftransito")),
                            farrivop = reader.IsDBNull(reader.GetOrdinal("farrivop")) ? null : reader.GetDateTime(reader.GetOrdinal("farrivop")),
                            faduana = reader.IsDBNull(reader.GetOrdinal("faduana")) ? null : reader.GetDateTime(reader.GetOrdinal("faduana")),
                            faduanas = reader.IsDBNull(reader.GetOrdinal("faduanas")) ? null : reader.GetDateTime(reader.GetOrdinal("faduanas")),
                            farribob = reader.IsDBNull(reader.GetOrdinal("farribob")) ? null : reader.GetDateTime(reader.GetOrdinal("farribob")),
                            fpreliquidacion = reader.IsDBNull(reader.GetOrdinal("fpreliquidacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fpreliquidacion")),
                            fliquidacion = reader.IsDBNull(reader.GetOrdinal("fliquidacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fliquidacion")) // New field
                        };

                        return Ok(fechasBL);
                    }

                    return NotFound($"No se encontraron fechas para el BL con ID: {idbl}");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // PUT: api/FechasBL/blid={idbl}
        [HttpPut("blid={idbl}")]
        public async Task<IActionResult> UpdateFechasBL(long idbl, [FromBody] FechasBLUpdateDto fechasUpdate)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si existe el registro
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM fechasbl WHERE idbl = @idbl", connection);
                    checkCommand.Parameters.AddWithValue("@idbl", idbl);

                    var exists = (long)await checkCommand.ExecuteScalarAsync() > 0;

                    if (!exists)
                    {
                        return NotFound($"No se encontró registro con ID de BL: {idbl}");
                    }

                    // Construir la consulta de actualización dinámicamente
                    var updateBuilder = new System.Text.StringBuilder("UPDATE fechasbl SET ");
                    var updateParams = new List<NpgsqlParameter>();

                    // Función helper para extraer solo la fecha (sin hora) y crear DateTime en Ecuador
                    DateTime ConvertToEcuadorDate(DateTime inputDate)
                    {
                        // Extraer solo año, mes y día, ignorando la hora
                        return new DateTime(inputDate.Year, inputDate.Month, inputDate.Day, 0, 0, 0, DateTimeKind.Unspecified);
                    }

                    // Añadir cada campo no nulo a la actualización
                    if (fechasUpdate.fpedidocont.HasValue)
                    {
                        updateBuilder.Append("fpedidocont = @fpedidocont, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.fpedidocont.Value);
                        updateParams.Add(new NpgsqlParameter("@fpedidocont", ecuadorDate));
                    }

                    if (fechasUpdate.fembarque.HasValue)
                    {
                        updateBuilder.Append("fembarque = @fembarque, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.fembarque.Value);
                        updateParams.Add(new NpgsqlParameter("@fembarque", ecuadorDate));
                    }

                    if (fechasUpdate.ftransito.HasValue)
                    {
                        updateBuilder.Append("ftransito = @ftransito, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.ftransito.Value);
                        updateParams.Add(new NpgsqlParameter("@ftransito", ecuadorDate));
                    }

                    if (fechasUpdate.farrivop.HasValue)
                    {
                        updateBuilder.Append("farrivop = @farrivop, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.farrivop.Value);
                        updateParams.Add(new NpgsqlParameter("@farrivop", ecuadorDate));
                    }

                    if (fechasUpdate.faduana.HasValue)
                    {
                        updateBuilder.Append("faduana = @faduana, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.faduana.Value);
                        updateParams.Add(new NpgsqlParameter("@faduana", ecuadorDate));
                    }

                    if (fechasUpdate.faduanas.HasValue)
                    {
                        updateBuilder.Append("faduanas = @faduanas, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.faduanas.Value);
                        updateParams.Add(new NpgsqlParameter("@faduanas", ecuadorDate));
                    }

                    if (fechasUpdate.farribob.HasValue)
                    {
                        updateBuilder.Append("farribob = @farribob, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.farribob.Value);
                        updateParams.Add(new NpgsqlParameter("@farribob", ecuadorDate));
                    }

                    if (fechasUpdate.fpreliquidacion.HasValue)
                    {
                        updateBuilder.Append("fpreliquidacion = @fpreliquidacion, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.fpreliquidacion.Value);
                        updateParams.Add(new NpgsqlParameter("@fpreliquidacion", ecuadorDate));
                    }

                    if (fechasUpdate.fliquidacion.HasValue)
                    {
                        updateBuilder.Append("fliquidacion = @fliquidacion, ");
                        var ecuadorDate = ConvertToEcuadorDate(fechasUpdate.fliquidacion.Value);
                        updateParams.Add(new NpgsqlParameter("@fliquidacion", ecuadorDate));
                    }

                    // Remover la coma final
                    if (updateParams.Count > 0)
                    {
                        updateBuilder.Length -= 2; // Eliminar la última coma y espacio
                        updateBuilder.Append(" WHERE idbl = @idbl");
                        updateParams.Add(new NpgsqlParameter("@idbl", idbl));

                        var updateCommand = new NpgsqlCommand(updateBuilder.ToString(), connection);
                        updateCommand.Parameters.AddRange(updateParams.ToArray());

                        var rowsAffected = await updateCommand.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            // Obtener el registro actualizado
                            var getCommand = new NpgsqlCommand("SELECT * FROM fechasbl WHERE idbl = @idbl", connection);
                            getCommand.Parameters.AddWithValue("@idbl", idbl);

                            using var reader = await getCommand.ExecuteReaderAsync();
                            if (await reader.ReadAsync())
                            {
                                var fechasBL = new FechasBL
                                {
                                    id = reader.GetInt64(reader.GetOrdinal("id")),
                                    idbl = reader.GetInt64(reader.GetOrdinal("idbl")),
                                    fpedidocont = reader.IsDBNull(reader.GetOrdinal("fpedidocont")) ? null : reader.GetDateTime(reader.GetOrdinal("fpedidocont")),
                                    fembarque = reader.IsDBNull(reader.GetOrdinal("fembarque")) ? null : reader.GetDateTime(reader.GetOrdinal("fembarque")),
                                    ftransito = reader.IsDBNull(reader.GetOrdinal("ftransito")) ? null : reader.GetDateTime(reader.GetOrdinal("ftransito")),
                                    farrivop = reader.IsDBNull(reader.GetOrdinal("farrivop")) ? null : reader.GetDateTime(reader.GetOrdinal("farrivop")),
                                    faduana = reader.IsDBNull(reader.GetOrdinal("faduana")) ? null : reader.GetDateTime(reader.GetOrdinal("faduana")),
                                    faduanas = reader.IsDBNull(reader.GetOrdinal("faduanas")) ? null : reader.GetDateTime(reader.GetOrdinal("faduanas")),
                                    farribob = reader.IsDBNull(reader.GetOrdinal("farribob")) ? null : reader.GetDateTime(reader.GetOrdinal("farribob")),
                                    fpreliquidacion = reader.IsDBNull(reader.GetOrdinal("fpreliquidacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fpreliquidacion")),
                                    fliquidacion = reader.IsDBNull(reader.GetOrdinal("fliquidacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fliquidacion"))
                                };

                                return Ok(fechasBL);
                            }
                        }

                        return NoContent();
                    }
                    else
                    {
                        return BadRequest("No se proporcionaron datos para actualizar");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar: {ex.Message}");
            }
        }

        // POST: api/FechasBL
        [HttpPost]
        public async Task<IActionResult> CreateFechasBL([FromBody] FechasBLUpdateDto fechasCreate) // Using FechasBLUpdateDto for creation
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si ya existe un registro para este idbl
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM fechasbl WHERE idbl = @idbl", connection); // Changed table and column
                    checkCommand.Parameters.AddWithValue("@idbl", fechasCreate.idbl); // Use idbl from DTO

                    var exists = (long)await checkCommand.ExecuteScalarAsync() > 0;

                    if (exists)
                    {
                        return BadRequest($"Ya existe un registro de fechas para el BL con ID: {fechasCreate.idbl}"); // Message updated
                    }

                    // Crear nuevo registro
                    var insertSql = @"
                        INSERT INTO fechasbl (
                            idbl, fpedidocont, fembarque, ftransito, farrivop, faduana,
                            faduanas, farribob, fpreliquidacion, fliquidacion
                        ) VALUES (
                            @idbl, @fpedidocont, @fembarque, @ftransito, @farrivop, @faduana,
                            @faduanas, @farribob, @fpreliquidacion, @fliquidacion
                        ) RETURNING id"; // Changed table and added fliquidacion

                    var insertCommand = new NpgsqlCommand(insertSql, connection);

                    insertCommand.Parameters.AddWithValue("@idbl", fechasCreate.idbl ?? (object)DBNull.Value); // Ensure idbl is handled for null if nullable in DTO
                    insertCommand.Parameters.AddWithValue("@fpedidocont", fechasCreate.fpedidocont ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fembarque", fechasCreate.fembarque ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@ftransito", fechasCreate.ftransito ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@farrivop", fechasCreate.farrivop ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@faduana", fechasCreate.faduana ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@faduanas", fechasCreate.faduanas ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@farribob", fechasCreate.farribob ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fpreliquidacion", fechasCreate.fpreliquidacion ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fliquidacion", fechasCreate.fliquidacion ?? (object)DBNull.Value); // New field

                    var newId = await insertCommand.ExecuteScalarAsync();

                    if (newId != null)
                    {
                        var newFechasBL = new FechasBL // Using FechasBL model
                        {
                            id = Convert.ToInt64(newId), // Changed to Convert.ToInt64
                            idbl = fechasCreate.idbl.GetValueOrDefault(), // Handle nullable idbl from DTO
                            fpedidocont = fechasCreate.fpedidocont,
                            fembarque = fechasCreate.fembarque,
                            ftransito = fechasCreate.ftransito,
                            farrivop = fechasCreate.farrivop,
                            faduana = fechasCreate.faduana,
                            faduanas = fechasCreate.faduanas,
                            farribob = fechasCreate.farribob,
                            fpreliquidacion = fechasCreate.fpreliquidacion,
                            fliquidacion = fechasCreate.fliquidacion
                        };

                        return CreatedAtAction(nameof(GetFechasByBlId), new { idbl = fechasCreate.idbl }, newFechasBL); // Changed parameter name
                    }

                    return BadRequest("No se pudo crear el registro de fechas");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear: {ex.Message}");
            }
        }
    }

    public class FechasBL
    {
        public long id { get; set; }
        public long idbl { get; set; } // Changed to long
        public DateTime? fpedidocont { get; set; }
        public DateTime? fembarque { get; set; }
        public DateTime? ftransito { get; set; }
        public DateTime? farrivop { get; set; }
        public DateTime? faduana { get; set; }
        public DateTime? faduanas { get; set; }
        public DateTime? farribob { get; set; }
        public DateTime? fpreliquidacion { get; set; }
        public DateTime? fliquidacion { get; set; }
    }

    public class FechasBLUpdateDto
    {
        // idbl es opcional para updates ya que viene en la URL
        public long? idbl { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? fpedidocont { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? fembarque { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? ftransito { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? farrivop { get; set; } // Esta es la fecha de arribo a puerto de destino

        [DataType(DataType.DateTime)]
        public DateTime? faduana { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? faduanas { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? farribob { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? fpreliquidacion { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? fliquidacion { get; set; }

        // Método para validar que al menos un campo esté presente
        public bool HasAnyValue()
        {
            return fpedidocont.HasValue || fembarque.HasValue || ftransito.HasValue ||
                   farrivop.HasValue || faduana.HasValue || faduanas.HasValue ||
                   farribob.HasValue || fpreliquidacion.HasValue || fliquidacion.HasValue;
        }
    }


}