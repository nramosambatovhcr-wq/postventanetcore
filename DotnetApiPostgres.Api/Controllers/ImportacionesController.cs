using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models.Subca;
using DotnetApiPostgres.Api.Models.DTO;
using System.Diagnostics;
using DotnetApiPostgres.Api.Models;
using System.Text;
namespace DotnetApiPostgres.Api.Controllers;


[Route("api/[controller]")]
[ApiController]
public class ImportacionesController
        : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";


    [HttpGet]
    public async Task<IActionResult> GetData()
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var command = new NpgsqlCommand(@"
        SELECT 
            -- Datos de Cotización
            cot.cotizacionid,
            cot.codigocot,
            cot.proveedorid,
            cot.fechasolicitud,
            cot.fecharespuesta,
            cot.estadocotizacion,
            cot.referenciasolicitud,
            cot.referenciaproveedor,
            cot.observacionessolicitud,
            cot.observacionesrespuesta,
            cot.usuario,
            
            -- Datos del Proveedor
            prov.nombre as proveedor_nombre,
            prov.direccion as proveedor_direccion,
            prov.telefono as proveedor_telefono,
            prov.email as proveedor_email,
            prov.codigo as proveedor_codigo,
            
            -- Datos de Orden de Compra
            oc.orden_id,
            oc.invoicen,
            oc.idcotizacion,
            oc.estado as estado_orden,
            
            -- Datos de Invoice/BL
            inv.id as invoice_id,
            inv.ordenid,
            inv.invoicebl,
            inv.bl,
            inv.contenedor,
            inv.liquidacion,
            inv.estado as estado_bl,
            
            -- Datos de Fechas
            fo.fembarque,
            fo.farrivop
            
        FROM cotizaciones cot
        LEFT JOIN proveedores prov ON cot.proveedorid = prov.proveedor_id
        INNER JOIN ordenescompra oc ON cot.cotizacionid = oc.idcotizacion
        LEFT JOIN invoicebl inv ON oc.orden_id = inv.ordenid
        LEFT JOIN fechasorden fo ON inv.id = fo.idorden
        
        ORDER BY 
            cot.cotizacionid DESC,
            oc.orden_id DESC,
            inv.id DESC
    ", connection);

                var cotizaciones = new Dictionary<int, dynamic>();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int cotizacionId = Convert.ToInt32(reader["cotizacionid"]);
                        int ordenId = Convert.ToInt32(reader["orden_id"]);

                        // Si la cotización no existe, crearla
                        if (!cotizaciones.ContainsKey(cotizacionId))
                        {
                            cotizaciones[cotizacionId] = new
                            {
                                cotizacionId = cotizacionId,
                                codigoCot = reader["codigocot"]?.ToString(),
                                proveedorId = reader["proveedorid"] != DBNull.Value ? Convert.ToInt32(reader["proveedorid"]) : (int?)null,
                                proveedor = reader["proveedorid"] != DBNull.Value ? new
                                {
                                    id = Convert.ToInt32(reader["proveedorid"]),
                                    nombre = reader["proveedor_nombre"]?.ToString(),
                                    direccion = reader["proveedor_direccion"]?.ToString(),
                                    telefono = reader["proveedor_telefono"]?.ToString(),
                                    email = reader["proveedor_email"]?.ToString(),
                                    codigo = reader["proveedor_codigo"]?.ToString()
                                } : null,
                                fechaSolicitud = reader["fechasolicitud"] != DBNull.Value ? Convert.ToDateTime(reader["fechasolicitud"]) : (DateTime?)null,
                                fechaRespuesta = reader["fecharespuesta"] != DBNull.Value ? Convert.ToDateTime(reader["fecharespuesta"]) : (DateTime?)null,
                                estadoCotizacion = reader["estadocotizacion"]?.ToString(),
                                referenciaSolicitud = reader["referenciasolicitud"]?.ToString(),
                                referenciaProveedor = reader["referenciaproveedor"]?.ToString(),
                                observacionesSolicitud = reader["observacionessolicitud"]?.ToString(),
                                observacionesRespuesta = reader["observacionesrespuesta"]?.ToString(),
                                usuario = reader["usuario"] != DBNull.Value ? Convert.ToInt32(reader["usuario"]) : (int?)null,
                                ordenesCompra = new Dictionary<int, dynamic>()
                            };
                        }

                        var cotizacion = cotizaciones[cotizacionId];

                        // Si la orden no existe en esta cotización, crearla
                        if (!cotizacion.ordenesCompra.ContainsKey(ordenId))
                        {
                            cotizacion.ordenesCompra[ordenId] = new
                            {
                                ordenId = ordenId,
                                invoiceN = reader["invoicen"]?.ToString(),
                                estadoOrden = reader["estado_orden"]?.ToString(),
                                invoices = new List<dynamic>(),
                                invoiceIds = new HashSet<int>() // Para controlar duplicados
                            };
                        }

                        var orden = cotizacion.ordenesCompra[ordenId];

                        // Agregar invoice/BL si existe y no ha sido agregado antes
                        if (reader["invoice_id"] != DBNull.Value)
                        {
                            int invoiceId = Convert.ToInt32(reader["invoice_id"]);

                            // Solo agregar si no existe ya en la lista
                            if (!orden.invoiceIds.Contains(invoiceId))
                            {
                                var invoice = new
                                {
                                    id = invoiceId,
                                    ordenId = Convert.ToInt32(reader["ordenid"]),
                                    invoiceBl = reader["invoicebl"]?.ToString(),
                                    bl = reader["bl"]?.ToString(),
                                    contenedor = reader["contenedor"]?.ToString(),
                                    liquidacion = reader["liquidacion"]?.ToString(),
                                    estadoBl = reader["estado_bl"]?.ToString(),
                                    fechaEmbarque = reader["fembarque"] != DBNull.Value ? Convert.ToDateTime(reader["fembarque"]) : (DateTime?)null,
                                    fechaArrivo = reader["farrivop"] != DBNull.Value ? Convert.ToDateTime(reader["farrivop"]) : (DateTime?)null
                                };

                                orden.invoices.Add(invoice);
                                orden.invoiceIds.Add(invoiceId);
                            }
                        }
                    }
                }

                // Convertir el diccionario a lista para el resultado
                var result = cotizaciones.Values.Select(cot => new
                {
                    cot.cotizacionId,
                    cot.codigoCot,
                    cot.proveedorId,
                    cot.proveedor,
                    cot.fechaSolicitud,
                    cot.fechaRespuesta,
                    cot.estadoCotizacion,
                    cot.referenciaSolicitud,
                    cot.referenciaProveedor,
                    cot.observacionesSolicitud,
                    cot.observacionesRespuesta,
                    cot.usuario,
                    ordenesCompra = ((Dictionary<int, dynamic>)cot.ordenesCompra).Values.Select(oc => new
                    {
                        oc.ordenId,
                        oc.invoiceN,
                        oc.estadoOrden,
                        invoices = oc.invoices
                    }).ToList()
                }).ToList();

                return Ok(result);
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message, stackTrace = ex.StackTrace });
        }
    }


    [HttpGet("usuario")]
    public async Task<IActionResult> GetData([FromQuery] int? usuarioId = null)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Query con parámetro de usuario
                var queryBuilder = new StringBuilder(@"
            SELECT 
                -- Datos de Cotización
                cot.cotizacionid,
                cot.codigocot,
                cot.proveedorid,
                cot.fechasolicitud,
                cot.fecharespuesta,
                cot.estadocotizacion,
                cot.referenciasolicitud,
                cot.referenciaproveedor,
                cot.observacionessolicitud,
                cot.observacionesrespuesta,
                cot.usuario,
                
                -- Datos del Proveedor
                prov.nombre as proveedor_nombre,
                prov.direccion as proveedor_direccion,
                prov.telefono as proveedor_telefono,
                prov.email as proveedor_email,
                prov.codigo as proveedor_codigo,
                
                -- Datos de Orden de Compra
                oc.orden_id,
                oc.invoicen,
                oc.idcotizacion,
                oc.estado as estado_orden,
                
                -- Datos de Invoice/BL
                inv.id as invoice_id,
                inv.ordenid,
                inv.invoicebl,
                inv.bl,
                inv.contenedor,
                inv.liquidacion,
                inv.estado as estado_bl,
                
                -- Datos de Fechas
                fo.fembarque,
                fo.farrivop
                
            FROM cotizaciones cot
            LEFT JOIN proveedores prov ON cot.proveedorid = prov.proveedor_id
            INNER JOIN ordenescompra oc ON cot.cotizacionid = oc.idcotizacion
            LEFT JOIN invoicebl inv ON oc.orden_id = inv.ordenid
            LEFT JOIN fechasorden fo ON inv.id = fo.idorden");

                // Agregar filtro de usuario si se proporciona
                if (usuarioId.HasValue)
                {
                    queryBuilder.Append(" WHERE cot.usuario = @usuarioId");
                }

                queryBuilder.Append(@"
            ORDER BY 
                cot.cotizacionid DESC,
                oc.orden_id DESC,
                inv.id DESC");

                var command = new NpgsqlCommand(queryBuilder.ToString(), connection);

                // Agregar parámetro si existe
                if (usuarioId.HasValue)
                {
                    command.Parameters.AddWithValue("@usuarioId", usuarioId.Value);
                }

                var cotizaciones = new Dictionary<int, CotizacionDto>();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int cotizacionId = reader.GetInt32(reader.GetOrdinal("cotizacionid"));
                        int ordenId = reader.GetInt32(reader.GetOrdinal("orden_id"));

                        // Si la cotización no existe, crearla
                        if (!cotizaciones.ContainsKey(cotizacionId))
                        {
                            // Crear objeto proveedor si existe
                            ProveedorDto proveedor = null;
                            if (!reader.IsDBNull(reader.GetOrdinal("proveedorid")))
                            {
                                proveedor = new ProveedorDto
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("proveedorid")),
                                    Nombre = reader.IsDBNull(reader.GetOrdinal("proveedor_nombre"))
                                        ? null : reader.GetString(reader.GetOrdinal("proveedor_nombre")),
                                    Direccion = reader.IsDBNull(reader.GetOrdinal("proveedor_direccion"))
                                        ? null : reader.GetString(reader.GetOrdinal("proveedor_direccion")),
                                    Telefono = reader.IsDBNull(reader.GetOrdinal("proveedor_telefono"))
                                        ? null : reader.GetString(reader.GetOrdinal("proveedor_telefono")),
                                    Email = reader.IsDBNull(reader.GetOrdinal("proveedor_email"))
                                        ? null : reader.GetString(reader.GetOrdinal("proveedor_email")),
                                    Codigo = reader.IsDBNull(reader.GetOrdinal("proveedor_codigo"))
                                        ? null : reader.GetString(reader.GetOrdinal("proveedor_codigo"))
                                };
                            }

                            cotizaciones[cotizacionId] = new CotizacionDto
                            {
                                CotizacionId = cotizacionId,
                                CodigoCot = reader.IsDBNull(reader.GetOrdinal("codigocot"))
                                    ? null : reader.GetString(reader.GetOrdinal("codigocot")),
                                ProveedorId = reader.IsDBNull(reader.GetOrdinal("proveedorid"))
                                    ? null : reader.GetInt32(reader.GetOrdinal("proveedorid")),
                                Proveedor = proveedor,
                                FechaSolicitud = reader.IsDBNull(reader.GetOrdinal("fechasolicitud"))
                                    ? null : reader.GetDateTime(reader.GetOrdinal("fechasolicitud")),
                                FechaRespuesta = reader.IsDBNull(reader.GetOrdinal("fecharespuesta"))
                                    ? null : reader.GetDateTime(reader.GetOrdinal("fecharespuesta")),
                                EstadoCotizacion = reader.IsDBNull(reader.GetOrdinal("estadocotizacion"))
                                    ? null : reader.GetString(reader.GetOrdinal("estadocotizacion")),
                                ReferenciaSolicitud = reader.IsDBNull(reader.GetOrdinal("referenciasolicitud"))
                                    ? null : reader.GetString(reader.GetOrdinal("referenciasolicitud")),
                                ReferenciaProveedor = reader.IsDBNull(reader.GetOrdinal("referenciaproveedor"))
                                    ? null : reader.GetString(reader.GetOrdinal("referenciaproveedor")),
                                ObservacionesSolicitud = reader.IsDBNull(reader.GetOrdinal("observacionessolicitud"))
                                    ? null : reader.GetString(reader.GetOrdinal("observacionessolicitud")),
                                ObservacionesRespuesta = reader.IsDBNull(reader.GetOrdinal("observacionesrespuesta"))
                                    ? null : reader.GetString(reader.GetOrdinal("observacionesrespuesta")),
                                Usuario = reader.IsDBNull(reader.GetOrdinal("usuario"))
                                    ? null : reader.GetInt32(reader.GetOrdinal("usuario")),
                                OrdenesCompra = new Dictionary<int, OrdenCompraDto>()
                            };
                        }

                        var cotizacion = cotizaciones[cotizacionId];

                        // Si la orden no existe en esta cotización, crearla
                        if (!cotizacion.OrdenesCompra.ContainsKey(ordenId))
                        {
                            cotizacion.OrdenesCompra[ordenId] = new OrdenCompraDto
                            {
                                OrdenId = ordenId,
                                InvoiceN = reader.IsDBNull(reader.GetOrdinal("invoicen"))
                                    ? null : reader.GetString(reader.GetOrdinal("invoicen")),
                                EstadoOrden = reader.IsDBNull(reader.GetOrdinal("estado_orden"))
                                    ? null : reader.GetString(reader.GetOrdinal("estado_orden")),
                                Invoices = new List<InvoiceDto>(),
                                InvoiceIds = new HashSet<int>()
                            };
                        }

                        var orden = cotizacion.OrdenesCompra[ordenId];

                        // Agregar invoice/BL si existe y no ha sido agregado antes
                        int invoiceIdOrdinal = reader.GetOrdinal("invoice_id");
                        if (!reader.IsDBNull(invoiceIdOrdinal))
                        {
                            int invoiceId = reader.GetInt32(invoiceIdOrdinal);

                            // Solo agregar si no existe ya en la lista
                            if (!orden.InvoiceIds.Contains(invoiceId))
                            {
                                var invoice = new InvoiceDto
                                {
                                    Id = invoiceId,
                                    OrdenId = reader.GetInt32(reader.GetOrdinal("ordenid")),
                                    InvoiceBl = reader.IsDBNull(reader.GetOrdinal("invoicebl"))
                                        ? null : reader.GetString(reader.GetOrdinal("invoicebl")),
                                    Bl = reader.IsDBNull(reader.GetOrdinal("bl"))
                                        ? null : reader.GetString(reader.GetOrdinal("bl")),
                                    Contenedor = reader.IsDBNull(reader.GetOrdinal("contenedor"))
                                        ? null : reader.GetString(reader.GetOrdinal("contenedor")),
                                    Liquidacion = reader.IsDBNull(reader.GetOrdinal("liquidacion"))
                                        ? null : reader.GetString(reader.GetOrdinal("liquidacion")),
                                    EstadoBl = reader.IsDBNull(reader.GetOrdinal("estado_bl"))
                                        ? null : reader.GetString(reader.GetOrdinal("estado_bl")),
                                    FechaEmbarque = reader.IsDBNull(reader.GetOrdinal("fembarque"))
                                        ? null : reader.GetDateTime(reader.GetOrdinal("fembarque")),
                                    FechaArrivo = reader.IsDBNull(reader.GetOrdinal("farrivop"))
                                        ? null : reader.GetDateTime(reader.GetOrdinal("farrivop"))
                                };

                                orden.Invoices.Add(invoice);
                                orden.InvoiceIds.Add(invoiceId);
                            }
                        }
                    }
                }

                // Convertir el diccionario a lista para el resultado
                var result = cotizaciones.Values.Select(cot => new
                {
                    cot.CotizacionId,
                    cot.CodigoCot,
                    cot.ProveedorId,
                    cot.Proveedor,
                    cot.FechaSolicitud,
                    cot.FechaRespuesta,
                    cot.EstadoCotizacion,
                    cot.ReferenciaSolicitud,
                    cot.ReferenciaProveedor,
                    cot.ObservacionesSolicitud,
                    cot.ObservacionesRespuesta,
                    cot.Usuario,
                    OrdenesCompra = cot.OrdenesCompra.Values.Select(oc => new
                    {
                        oc.OrdenId,
                        oc.InvoiceN,
                        oc.EstadoOrden,
                        oc.Invoices
                    }).ToList()
                }).ToList();

                return Ok(new
                {
                    success = true,
                    count = result.Count,
                    usuarioFiltro = usuarioId,
                    data = result
                });
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                success = false,
                error = ex.Message,
                stackTrace = ex.StackTrace
            });
        }
    }

    public class ProveedorDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Direccion { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public string Codigo { get; set; }
    }
    // DTOs para mejor tipado
    public class CotizacionDto
    {
        public int CotizacionId { get; set; }
        public string CodigoCot { get; set; }
        public int? ProveedorId { get; set; }
        public ProveedorDto Proveedor { get; set; } // NUEVA PROPIEDAD
        public DateTime? FechaSolicitud { get; set; }
        public DateTime? FechaRespuesta { get; set; }
        public string EstadoCotizacion { get; set; }
        public string ReferenciaSolicitud { get; set; }
        public string ReferenciaProveedor { get; set; }
        public string ObservacionesSolicitud { get; set; }
        public string ObservacionesRespuesta { get; set; }
        public int? Usuario { get; set; }
        public Dictionary<int, OrdenCompraDto> OrdenesCompra { get; set; }
    }
    public class OrdenCompraDto
    {
        public int OrdenId { get; set; }
        public string? InvoiceN { get; set; }
        public string? EstadoOrden { get; set; }
        public List<InvoiceDto> Invoices { get; set; }
        public HashSet<int> InvoiceIds { get; set; }
    }

    public class InvoiceDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public string? InvoiceBl { get; set; }
        public string? Bl { get; set; }
        public string? Contenedor { get; set; }
        public string? Liquidacion { get; set; }
        public string? EstadoBl { get; set; }
        public DateTime? FechaEmbarque { get; set; }
        public DateTime? FechaArrivo { get; set; }
    }

    [HttpGet("liqui")]
    public async Task<IActionResult> GetDataAll()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Ejecutar un SELECT y obtener los resultados
                var command = new NpgsqlCommand("select a.codigocot, b.invoicen, c.*, d.fembarque, d.farrivop from cotizaciones a, ordenescompra b, invoicebl c, fechasorden d where a.cotizacionid=b.idcotizacion and b.orden_id = c.ordenid and c.id=d.idorden and c.estado='LIQUIDADO' order by   c.estado desc , c.bl desc", connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "codigocot", reader["codigocot"] },
                                { "invoicen", reader["invoicen"] },
                                { "id", reader["id"] },
                                { "ordenid", reader["ordenid"] },
                                { "invoicebl", reader["invoicebl"] },
                                { "bl", reader["bl"] },
                                { "contenedor", reader["contenedor"] },
                                { "liquidacion", reader["liquidacion"] },
                                { "estado", reader["estado"] },
                                { "embarque", reader["fembarque"] != DBNull.Value ? Convert.ToDateTime(reader["fembarque"]) : (DateTime?)null },
                                { "arrivo", reader["farrivop"]!= DBNull.Value ? Convert.ToDateTime(reader["farrivop"]) : (DateTime?)null },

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



    [HttpGet("{id}")]
        public async Task<IActionResult> GetPersonByIdAsync(int id)
        {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Ejecutar un SELECT y obtener los resultados
                var command = new NpgsqlCommand("select a.codigocot, b.invoicen, c.* from cotizaciones a, ordenescompra b, invoicebl c where a.cotizacionid=b.idcotizacion and b.orden_id = c.ordenid and c.id="+id, connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "codigocot", reader["codigocot"] },
                                { "invoicen", reader["invoicen"] },
                                { "id", reader["id"] },
                                { "ordenid", reader["ordenid"] },
                                { "invoicebl", reader["invoicebl"] },
                                { "bl", reader["bl"] },
                                { "contenedor", reader["contenedor"] },
                                { "liquidacion", reader["liquidacion"] },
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

    [HttpGet("cod={id}")]
    public async Task<IActionResult> GetDetalles(int id)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Ejecutar un SELECT y obtener los resultados
                var command = new NpgsqlCommand("SELECT b.invoicen, a.codigo, a.descripcion, a.cantidad, d.bl,d.invoicebl, d.estado ,d.liquidacion , c.fembarque, c.farrivop FROM detalleordencompra a, ordenescompra b, fechasorden c, invoicebl d  where b.orden_id=a.orden_id and d.ordenid=b.orden_id  and d.id=c.idorden and d.id=" + id, connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                            {
                                { "invoicen", reader["invoicen"] },
                                { "codigo", reader["codigo"] },
                                { "descripcion", reader["descripcion"] },
                                { "cantidad", reader["cantidad"] },
                                { "invoicebl", reader["invoicebl"] },
                                { "bl", reader["bl"] },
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

    // Controllers/DocumentosController.cs
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateImport(int id, [FromBody] ImportData importData)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Build the SQL update statement based on the properties in importData
                var updateBuilder = new System.Text.StringBuilder("UPDATE invoicebl SET ");
                var parameters = new List<NpgsqlParameter>();
                var paramCount = 0;

                // Dynamically add each property that's not null
                if (importData.invoiceWithBl != null)
                {
                    updateBuilder.Append($"invoicebl = @p{paramCount}, ");
                    parameters.Add(new NpgsqlParameter($"@p{paramCount++}", importData.invoiceWithBl));
                }

                if (importData.bl != null)
                {
                    updateBuilder.Append($"bl = @p{paramCount}, ");
                    parameters.Add(new NpgsqlParameter($"@p{paramCount++}", importData.bl));
                }

                if (importData.container != null)
                {
                    updateBuilder.Append($"contenedor = @p{paramCount}, ");
                    parameters.Add(new NpgsqlParameter($"@p{paramCount++}", importData.container));
                }

                if (importData.liquidation != null)
                {
                    updateBuilder.Append($"liquidacion = @p{paramCount}, ");
                    parameters.Add(new NpgsqlParameter($"@p{paramCount++}", importData.liquidation));
                }

                if (importData.status != null)
                {
                    updateBuilder.Append($"estado = @p{paramCount}, ");
                    parameters.Add(new NpgsqlParameter($"@p{paramCount++}", importData.status));
                }

                // Remove the trailing comma and space
                if (parameters.Count > 0)
                {
                    updateBuilder.Length -= 2;
                    updateBuilder.Append($" WHERE id = @p{paramCount}");
                    parameters.Add(new NpgsqlParameter($"@p{paramCount}", id));

                    var updateSql = updateBuilder.ToString();
                    var command = new NpgsqlCommand(updateSql, connection);
                    command.Parameters.AddRange(parameters.ToArray());

                    var rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        // Get the updated record
                        var getCommand = new NpgsqlCommand($"SELECT * FROM invoicebl WHERE id = {id}", connection);
                        using (var reader = await getCommand.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var updatedData = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    updatedData.Add(reader.GetName(i), reader[i]);
                                }
                                return Ok(updatedData);
                            }
                        }
                    }
                    return NotFound($"No record found with ID: {id}");
                }
                else
                {
                    return BadRequest("No fields to update provided");
                }
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error updating record: {ex.Message}");
        }
    }



}


