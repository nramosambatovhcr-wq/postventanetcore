using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FechasOrdenController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        // GET: api/FechasOrden/5
        [HttpGet("{idOrden}")]
        public async Task<IActionResult> GetFechasByOrdenId(int idOrden)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand(
                        "SELECT * FROM fechasorden WHERE idorden = @idOrden",
                        connection);

                    command.Parameters.AddWithValue("@idOrden", idOrden);

                    using var reader = await command.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                    {
                        var fechasOrden = new FechasOrden
                        {
                            id = reader.GetInt32(reader.GetOrdinal("id")),
                            idorden = reader.GetInt32(reader.GetOrdinal("idorden")),
                            fcotizacion = reader.IsDBNull(reader.GetOrdinal("fcotizacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fcotizacion")),
                            frespuesta = reader.IsDBNull(reader.GetOrdinal("frespuesta")) ? null : reader.GetDateTime(reader.GetOrdinal("frespuesta")),
                            faprobacion = reader.IsDBNull(reader.GetOrdinal("faprobacion")) ? null : reader.GetDateTime(reader.GetOrdinal("faprobacion")),
                            fpedido = reader.IsDBNull(reader.GetOrdinal("fpedido")) ? null : reader.GetDateTime(reader.GetOrdinal("fpedido")),
                            fpedidocont = reader.IsDBNull(reader.GetOrdinal("fpedidocont")) ? null : reader.GetDateTime(reader.GetOrdinal("fpedidocont")),
                            fembarque = reader.IsDBNull(reader.GetOrdinal("fembarque")) ? null : reader.GetDateTime(reader.GetOrdinal("fembarque")),
                            ftransito = reader.IsDBNull(reader.GetOrdinal("ftransito")) ? null : reader.GetDateTime(reader.GetOrdinal("ftransito")),
                            farrivop = reader.IsDBNull(reader.GetOrdinal("farrivop")) ? null : reader.GetDateTime(reader.GetOrdinal("farrivop")),
                            faduana = reader.IsDBNull(reader.GetOrdinal("faduana")) ? null : reader.GetDateTime(reader.GetOrdinal("faduana")),
                            faduanas = reader.IsDBNull(reader.GetOrdinal("faduanas")) ? null : reader.GetDateTime(reader.GetOrdinal("faduanas")),
                            farribob = reader.IsDBNull(reader.GetOrdinal("farribob")) ? null : reader.GetDateTime(reader.GetOrdinal("farribob")),
                            fpreliquidacion = reader.IsDBNull(reader.GetOrdinal("fpreliquidacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fpreliquidacion"))
                        };

                        return Ok(fechasOrden);
                    }

                    return NotFound($"No se encontraron fechas para la orden con ID: {idOrden}");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        // PUT: api/FechasOrden/5
        [HttpPut("orden={id}")]
        public async Task<IActionResult> UpdateFechasOrden(int id, [FromBody] FechasOrdenUpdateDto fechasUpdate)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si existe el registro
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM fechasorden WHERE idorden = @id", connection);
                    checkCommand.Parameters.AddWithValue("@id", id);

                    var exists = (long)await checkCommand.ExecuteScalarAsync() > 0;

                    if (!exists)
                    {
                        return NotFound($"No se encontró registro con ID: {id}");
                    }

                    // Construir la consulta de actualización dinámicamente
                    var updateBuilder = new System.Text.StringBuilder("UPDATE fechasorden SET ");
                    var updateParams = new List<NpgsqlParameter>();

                    // Añadir cada campo no nulo a la actualización
                    if (fechasUpdate.fcotizacion.HasValue)
                    {
                        updateBuilder.Append("fcotizacion = @fcotizacion, ");
                        updateParams.Add(new NpgsqlParameter("@fcotizacion", fechasUpdate.fcotizacion.Value));
                    }

                    if (fechasUpdate.frespuesta.HasValue)
                    {
                        updateBuilder.Append("frespuesta = @frespuesta, ");
                        updateParams.Add(new NpgsqlParameter("@frespuesta", fechasUpdate.frespuesta.Value));
                    }

                    if (fechasUpdate.faprobacion.HasValue)
                    {
                        updateBuilder.Append("faprobacion = @faprobacion, ");
                        updateParams.Add(new NpgsqlParameter("@faprobacion", fechasUpdate.faprobacion.Value));
                    }

                    if (fechasUpdate.fpedido.HasValue)
                    {
                        updateBuilder.Append("fpedido = @fpedido, ");
                        updateParams.Add(new NpgsqlParameter("@fpedido", fechasUpdate.fpedido.Value));
                    }

                    if (fechasUpdate.fpedidocont.HasValue)
                    {
                        updateBuilder.Append("fpedidocont = @fpedidocont, ");
                        updateParams.Add(new NpgsqlParameter("@fpedidocont", fechasUpdate.fpedidocont.Value));
                    }

                    if (fechasUpdate.fembarque.HasValue)
                    {
                        updateBuilder.Append("fembarque = @fembarque, ");
                        updateParams.Add(new NpgsqlParameter("@fembarque", fechasUpdate.fembarque.Value));
                    }

                    if (fechasUpdate.ftransito.HasValue)
                    {
                        updateBuilder.Append("ftransito = @ftransito, ");
                        updateParams.Add(new NpgsqlParameter("@ftransito", fechasUpdate.ftransito.Value));
                    }

                    if (fechasUpdate.farrivop.HasValue)
                    {
                        updateBuilder.Append("farrivop = @farrivop, ");
                        updateParams.Add(new NpgsqlParameter("@farrivop", fechasUpdate.farrivop.Value));
                    }

                    if (fechasUpdate.faduana.HasValue)
                    {
                        updateBuilder.Append("faduana = @faduana, ");
                        updateParams.Add(new NpgsqlParameter("@faduana", fechasUpdate.faduana.Value));
                    }

                    if (fechasUpdate.faduanas.HasValue)
                    {
                        updateBuilder.Append("faduanas = @faduanas, ");
                        updateParams.Add(new NpgsqlParameter("@faduanas", fechasUpdate.faduanas.Value));
                    }

                    if (fechasUpdate.farribob.HasValue)
                    {
                        updateBuilder.Append("farribob = @farribob, ");
                        updateParams.Add(new NpgsqlParameter("@farribob", fechasUpdate.farribob.Value));
                    }

                    if (fechasUpdate.fpreliquidacion.HasValue)
                    {
                        updateBuilder.Append("fpreliquidacion = @fpreliquidacion, ");
                        updateParams.Add(new NpgsqlParameter("@fpreliquidacion", fechasUpdate.fpreliquidacion.Value));
                    }

                    // Remover la coma final
                    if (updateParams.Count > 0)
                    {
                        updateBuilder.Length -= 2; // Eliminar la última coma y espacio
                        updateBuilder.Append(" WHERE idorden = @id");
                        updateParams.Add(new NpgsqlParameter("@id", id));

                        var updateCommand = new NpgsqlCommand(updateBuilder.ToString(), connection);
                        updateCommand.Parameters.AddRange(updateParams.ToArray());

                        var rowsAffected = await updateCommand.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            // Obtener el registro actualizado
                            var getCommand = new NpgsqlCommand("SELECT * FROM fechasorden WHERE id = @id", connection);
                            getCommand.Parameters.AddWithValue("@id", id);

                            using var reader = await getCommand.ExecuteReaderAsync();
                            if (await reader.ReadAsync())
                            {
                                var fechasOrden = new FechasOrden
                                {
                                    id = reader.GetInt32(reader.GetOrdinal("id")),
                                    idorden = reader.GetInt32(reader.GetOrdinal("idorden")),
                                    fcotizacion = reader.IsDBNull(reader.GetOrdinal("fcotizacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fcotizacion")),
                                    frespuesta = reader.IsDBNull(reader.GetOrdinal("frespuesta")) ? null : reader.GetDateTime(reader.GetOrdinal("frespuesta")),
                                    faprobacion = reader.IsDBNull(reader.GetOrdinal("faprobacion")) ? null : reader.GetDateTime(reader.GetOrdinal("faprobacion")),
                                    fpedido = reader.IsDBNull(reader.GetOrdinal("fpedido")) ? null : reader.GetDateTime(reader.GetOrdinal("fpedido")),
                                    fpedidocont = reader.IsDBNull(reader.GetOrdinal("fpedidocont")) ? null : reader.GetDateTime(reader.GetOrdinal("fpedidocont")),
                                    fembarque = reader.IsDBNull(reader.GetOrdinal("fembarque")) ? null : reader.GetDateTime(reader.GetOrdinal("fembarque")),
                                    ftransito = reader.IsDBNull(reader.GetOrdinal("ftransito")) ? null : reader.GetDateTime(reader.GetOrdinal("ftransito")),
                                    farrivop = reader.IsDBNull(reader.GetOrdinal("farrivop")) ? null : reader.GetDateTime(reader.GetOrdinal("farrivop")),
                                    faduana = reader.IsDBNull(reader.GetOrdinal("faduana")) ? null : reader.GetDateTime(reader.GetOrdinal("faduana")),
                                    faduanas = reader.IsDBNull(reader.GetOrdinal("faduanas")) ? null : reader.GetDateTime(reader.GetOrdinal("faduanas")),
                                    farribob = reader.IsDBNull(reader.GetOrdinal("farribob")) ? null : reader.GetDateTime(reader.GetOrdinal("farribob")),
                                    fpreliquidacion = reader.IsDBNull(reader.GetOrdinal("fpreliquidacion")) ? null : reader.GetDateTime(reader.GetOrdinal("fpreliquidacion"))
                                };

                                return Ok(fechasOrden);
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

        // POST: api/FechasOrden
        [HttpPost]
        public async Task<IActionResult> CreateFechasOrden([FromBody] FechasOrdenUpdateDto fechasCreate)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // Verificar si ya existe un registro para esta orden
                    var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM fechasorden WHERE idorden = @idOrden", connection);
                    checkCommand.Parameters.AddWithValue("@idOrden", fechasCreate.idorden);

                    var exists = (long)await checkCommand.ExecuteScalarAsync() > 0;

                    if (exists)
                    {
                        return BadRequest($"Ya existe un registro de fechas para la orden con ID: {fechasCreate.idorden}");
                    }

                    // Crear nuevo registro
                    var insertSql = @"
                        INSERT INTO fechasorden (
                            idorden, fcotizacion, frespuesta, faprobacion, fpedido, 
                            fpedidocont, fembarque, ftransito, farrivop, faduana, 
                            faduanas, farribob, fpreliquidacion
                        ) VALUES (
                            @idOrden, @fcotizacion, @frespuesta, @faprobacion, @fpedido,
                            @fpedidocont, @fembarque, @ftransito, @farrivop, @faduana,
                            @faduanas, @farribob, @fpreliquidacion
                        ) RETURNING id";

                    var insertCommand = new NpgsqlCommand(insertSql, connection);

                    insertCommand.Parameters.AddWithValue("@idOrden", fechasCreate.idorden);
                    insertCommand.Parameters.AddWithValue("@fcotizacion", fechasCreate.fcotizacion ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@frespuesta", fechasCreate.frespuesta ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@faprobacion", fechasCreate.faprobacion ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fpedido", fechasCreate.fpedido ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fpedidocont", fechasCreate.fpedidocont ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fembarque", fechasCreate.fembarque ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@ftransito", fechasCreate.ftransito ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@farrivop", fechasCreate.farrivop ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@faduana", fechasCreate.faduana ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@faduanas", fechasCreate.faduanas ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@farribob", fechasCreate.farribob ?? (object)DBNull.Value);
                    insertCommand.Parameters.AddWithValue("@fpreliquidacion", fechasCreate.fpreliquidacion ?? (object)DBNull.Value);

                    var newId = await insertCommand.ExecuteScalarAsync();

                    if (newId != null)
                    {
                        var newFechasOrden = new FechasOrden
                        {
                            id = Convert.ToInt32(newId),
                            idorden = fechasCreate.idorden,
                            fcotizacion = fechasCreate.fcotizacion,
                            frespuesta = fechasCreate.frespuesta,
                            faprobacion = fechasCreate.faprobacion,
                            fpedido = fechasCreate.fpedido,
                            fpedidocont = fechasCreate.fpedidocont,
                            fembarque = fechasCreate.fembarque,
                            ftransito = fechasCreate.ftransito,
                            farrivop = fechasCreate.farrivop,
                            faduana = fechasCreate.faduana,
                            faduanas = fechasCreate.faduanas,
                            farribob = fechasCreate.farribob,
                            fpreliquidacion = fechasCreate.fpreliquidacion
                        };

                        return CreatedAtAction(nameof(GetFechasByOrdenId), new { idOrden = fechasCreate.idorden }, newFechasOrden);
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
}