using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models.Subca;
using System.ComponentModel.DataAnnotations;
namespace DotnetApiPostgres.Api.Controllers;
using OfficeOpenXml;
using System.Text.Json;
using System.ComponentModel;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Services;
using Microsoft.EntityFrameworkCore;

[Route("api/[controller]")]
[ApiController]
 
    public class CotProController : ControllerBase
    {
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";
    private readonly ApplicationDbContext _context;

    public CotProController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<ActionResult<ProveedorUsuario>> CrearProveedorUsuario(ProveedorUsuarioDto proveedorUsuarioDto)
    {
        // Verificar si el usuario existe
        var usuarioExiste = await _context.Usuarios.AnyAsync(u => u.id == proveedorUsuarioDto.IdUsuario);
        if (!usuarioExiste)
            return BadRequest(new ApiResponse { Success = false, Message = "El usuario no existe", ErrorCode = "PROV_001" });

        // Verificar si el proveedor existe
       /* var proveedorExiste = await _context.Proveedores.AnyAsync(p => p.id == proveedorUsuarioDto.IdProveedor);
        if (!proveedorExiste)
            return BadRequest(new ApiResponse { Success = false, Message = "El proveedor no existe", ErrorCode = "PROV_002" });
        */
        // Crear el registro en la tabla proveedorus
        var proveedorUsuario = new ProveedorUsuario
        {
            id_proveedor = proveedorUsuarioDto.IdProveedor,
            id_usuario = proveedorUsuarioDto.IdUsuario,
            nombre = proveedorUsuarioDto.Nombre,
            fecha = DateTime.UtcNow
        };

        var query = @"INSERT INTO proveedorus(nombre, idproveedor, idusuario,  fecha) 
                         VALUES(@nombre, @id_proveedor, @id_usuario,  @fecha)
                         RETURNING id, idproveedor, idusuario, nombre, fecha";

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@id_proveedor", proveedorUsuario.id_proveedor);
                    command.Parameters.AddWithValue("@id_usuario", proveedorUsuario.id_usuario);
                    command.Parameters.AddWithValue("@nombre", proveedorUsuario.nombre);
                    command.Parameters.AddWithValue("@fecha", proveedorUsuario.fecha);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            proveedorUsuario.id = reader.GetInt32(0);
                        }
                    }
                }
            }

            return Ok(proveedorUsuario);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al registrar usuario de proveedor: {ex.Message}");
            return StatusCode(500, new ApiResponse { Success = false, Message = "Error al registrar usuario de proveedor", ErrorCode = "PROV_003" });
        }
    }

    [HttpGet("usuario/{usuarioId}")]
    public async Task<IActionResult> GetCotizacionesByUsuario(int usuarioId)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Primero, obtenemos el id del proveedor desde la tabla proveedorus
                var proveedorIdSql = @"
                SELECT idproveedor 
                FROM public.proveedorus 
                WHERE idusuario = @usuarioId";

                int? proveedorId = null;

                using (var proveedorCommand = new NpgsqlCommand(proveedorIdSql, connection))
                {
                    proveedorCommand.Parameters.AddWithValue("@usuarioId", usuarioId);
                    var result = await proveedorCommand.ExecuteScalarAsync();

                    if (result == null || result == DBNull.Value)
                    {
                        return NotFound($"No se encontró proveedor asociado con el usuario ID: {usuarioId}");
                    }

                    proveedorId = Convert.ToInt32(result);
                }

                // Ahora buscamos las cotizaciones usando el id del proveedor
                var selectSql = @"
                SELECT c.cotizacionid, c.proveedorid, c.fechasolicitud, c.fecharespuesta, 
                       c.estadocotizacion, c.referenciasolicitud, c.referenciaproveedor, 
                       c.observacionessolicitud, c.observacionesrespuesta, c.codigocot
                FROM public.cotizaciones c
                    INNER join proveedores p on  p.proveedor_id = c.proveedorid
                WHERE c.proveedorid = @proveedorId 
                AND c.estadocotizacion != 'Aprobada' 
                AND c.estadocotizacion != 'Rechazada'";

                var cotizaciones = new List<Cotizacion>();

                using (var selectCommand = new NpgsqlCommand(selectSql, connection))
                {
                    selectCommand.Parameters.AddWithValue("@proveedorId", proveedorId);

                    using (var reader = await selectCommand.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var cotizacion = new Cotizacion
                            {
                                CotizacionId = reader.GetInt32(0),
                                ProveedorId = reader.GetInt32(1),
                                FechaSolicitud = reader.GetDateTime(2),
                                FechaRespuesta = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                EstadoCotizacion = reader.GetString(4),
                                ReferenciaSolicitud = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ReferenciaProveedor = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ObservacionesSolicitud = reader.IsDBNull(7) ? null : reader.GetString(7),
                                ObservacionesRespuesta = reader.IsDBNull(8) ? null : reader.GetString(8),
                                CodigoCot = reader.GetString(9)
                            };
                            cotizaciones.Add(cotizacion);
                        }
                    }
                }

                if (cotizaciones.Count > 0)
                {
                    return Ok(cotizaciones);
                }

                return NotFound($"No se encontraron cotizaciones pendientes para el proveedor ID: {proveedorId}");
            }
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener cotizaciones: {ex.Message}");
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<ProveedorUsuario>>> ObtenerTodos()
    {
        var query = @"SELECT id, id_proveedor, id_usuario, nombre, fecha FROM proveedorus";

        try
        {
            var result = new List<ProveedorUsuario>();

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(query, connection))
                {
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new ProveedorUsuario
                            {
                                id = reader.GetInt32(0),
                                id_proveedor = reader.GetInt32(1),
                                id_usuario = reader.GetInt32(2),
                                nombre = reader.GetString(3),
                                fecha = reader.GetDateTime(4)
                            });
                        }
                    }
                }
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al obtener usuarios de proveedores: {ex.Message}");
            return StatusCode(500, new ApiResponse { Success = false, Message = "Error al obtener usuarios de proveedores", ErrorCode = "PROV_004" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProveedorUsuario>> ObtenerPorId(int id)
    {
        var query = @"SELECT id, id_proveedor, id_usuario, nombre, fecha FROM proveedorus WHERE id = @id";

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var proveedorUsuario = new ProveedorUsuario
                            {
                                id = reader.GetInt32(0),
                                id_proveedor = reader.GetInt32(1),
                                id_usuario = reader.GetInt32(2),
                                nombre = reader.GetString(3),
                                fecha = reader.GetDateTime(4)
                            };

                            return Ok(proveedorUsuario);
                        }
                        else
                        {
                            return NotFound(new ApiResponse { Success = false, Message = "Usuario de proveedor no encontrado", ErrorCode = "PROV_005" });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al obtener usuario de proveedor: {ex.Message}");
            return StatusCode(500, new ApiResponse { Success = false, Message = "Error al obtener usuario de proveedor", ErrorCode = "PROV_006" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Eliminar(int id)
    {
        var query = @"DELETE FROM proveedorus WHERE id = @id";

        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@id", id);
                    var rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected == 0)
                        return NotFound(new ApiResponse { Success = false, Message = "Usuario de proveedor no encontrado", ErrorCode = "PROV_007" });

                    return Ok(new ApiResponse { Success = true, Message = "Usuario de proveedor eliminado correctamente" });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al eliminar usuario de proveedor: {ex.Message}");
            return StatusCode(500, new ApiResponse { Success = false, Message = "Error al eliminar usuario de proveedor", ErrorCode = "PROV_008" });
        }
    }

    // Modelo para el resultado de la consulta


    // Agregar este endpoint al BlController
    /*
    [HttpGet("orden-detalle/{ordenId}")]
    public async Task<IActionResult> GetOrdenDetalle(int ordenId)
    {
        List<OrdenDetalleDto> result = new List<OrdenDetalleDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
            SELECT
                    oc.orden_id AS ordenid,
                    oc.invoicen AS orden_invoicen,
                    COALESCE(dib.codigo, doc.codigo) AS codigo,
                    COALESCE(dib.descripcion, doc.descripcion) AS descripcion,
                    COALESCE(SUM(dib.cantidad), 0) AS cantidad_facturada,
                    COALESCE(MAX(doc.cantidad), 0) AS cantidad_solicitada,
                    STRING_AGG(DISTINCT ib.invoicebl, ', ') FILTER (WHERE ib.invoicebl IS NOT NULL) AS invoices_asociadas,
                    CASE 
                        WHEN COUNT(dib.codigo) > 0 AND COUNT(doc.codigo) > 0 THEN 'AMBOS'
                        WHEN COUNT(dib.codigo) > 0 THEN 'INVOICE_BL'
                        ELSE 'ORDEN_COMPRA'
                    END AS origen_datos
                FROM
                    ordenescompra oc
                LEFT JOIN
                    detalleordencompra doc ON oc.orden_id = doc.orden_id
                LEFT JOIN
                    invoicebl ib ON oc.orden_id = ib.ordenid
                LEFT JOIN
                    detalleinvoicebl dib ON ib.id = dib.invoiceblid AND doc.codigo = dib.codigo
                WHERE
                    oc.orden_id = @ordenId
                    AND (doc.codigo IS NOT NULL OR dib.codigo IS NOT NULL)
                GROUP BY
                    oc.orden_id,
                    oc.invoicen,
                    COALESCE(dib.codigo, doc.codigo),
                    COALESCE(dib.descripcion, doc.descripcion)
                ORDER BY
                    oc.orden_id,
                    CASE 
                        WHEN COUNT(dib.codigo) > 0 AND COUNT(doc.codigo) > 0 THEN 1
                        WHEN COUNT(dib.codigo) > 0 THEN 2
                        ELSE 3
                    END,
                    COALESCE(dib.codigo, doc.codigo)", connection);

                command.Parameters.AddWithValue("@ordenId", ordenId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        // Debug: Agregar logging para ver qué valores llegan
                        var cantidadSolicitadaRaw = reader["cantidad_solicitada"];
                        var cantidadFacturadaRaw = reader["cantidad_facturada"];

                        // Manejo más robusto de tipos numéricos
                        var cantidadSolicitada = 0;
                        var cantidadFacturada = 0;

                        // Para cantidad_solicitada
                        if (cantidadSolicitadaRaw != null && cantidadSolicitadaRaw != DBNull.Value)
                        {
                            if (decimal.TryParse(cantidadSolicitadaRaw.ToString(), out decimal solicitadaDecimal))
                            {
                                cantidadSolicitada = (int)solicitadaDecimal;
                            }
                            else if (int.TryParse(cantidadSolicitadaRaw.ToString(), out int solicitadaInt))
                            {
                                cantidadSolicitada = solicitadaInt;
                            }
                        }

                        // Para cantidad_facturada
                        if (cantidadFacturadaRaw != null && cantidadFacturadaRaw != DBNull.Value)
                        {
                            if (decimal.TryParse(cantidadFacturadaRaw.ToString(), out decimal facturadaDecimal))
                            {
                                cantidadFacturada = (int)facturadaDecimal;
                            }
                            else if (int.TryParse(cantidadFacturadaRaw.ToString(), out int facturadaInt))
                            {
                                cantidadFacturada = facturadaInt;
                            }
                        }

                        result.Add(new OrdenDetalleDto
                        {
                            OrdenId = reader["ordenid"] != DBNull.Value ? Convert.ToInt32(reader["ordenid"]) : 0,
                            OrdenInvoicen = reader["orden_invoicen"]?.ToString() ?? string.Empty,
                            Codigo = reader["codigo"]?.ToString() ?? string.Empty,
                            Descripcion = reader["descripcion"]?.ToString() ?? string.Empty,
                            CantidadSolicitada = cantidadSolicitada,
                            CantidadFacturada = cantidadFacturada,
                            InvoicesAsociadas = reader["invoices_asociadas"]?.ToString() ?? string.Empty,
                            OrigenDatos = reader["origen_datos"]?.ToString() ?? string.Empty
                        });
                    }
                }
            }

            if (result.Count == 0)
            {
                return NotFound($"No se encontraron detalles para la orden con ID: {ordenId}");
            }

            // Calcular porcentaje de cumplimiento correctamente
            var totalSolicitado = result.Sum(x => x.CantidadSolicitada);
            var totalFacturado = result.Sum(x => x.CantidadFacturada);
            var porcentajeCumplimiento = totalSolicitado > 0 ?
                Math.Round((double)totalFacturado / totalSolicitado * 100, 2) : 0;

            // Crear resumen mejorado con estadísticas de cantidades
            var resumen = new
            {
                ordenId = ordenId,
                totalItems = result.Count,
                itemsInvoiceBl = result.Count(x => x.OrigenDatos == "INVOICE_BL"),
                itemsOrdenCompra = result.Count(x => x.OrigenDatos == "ORDEN_COMPRA"),
                itemsAmbos = result.Count(x => x.OrigenDatos == "AMBOS"),
                estadisticasCantidades = new
                {
                    totalSolicitado = totalSolicitado,
                    totalFacturado = totalFacturado,
                    porcentajeCumplimiento = porcentajeCumplimiento,
                    itemsPendientes = result.Count(x => x.CantidadSolicitada > x.CantidadFacturada),
                    itemsCompletos = result.Count(x => x.CantidadSolicitada <= x.CantidadFacturada && x.CantidadSolicitada > 0)
                },
                invoicesAsociadas = result.Where(x => !string.IsNullOrEmpty(x.InvoicesAsociadas))
                                         .SelectMany(x => x.InvoicesAsociadas.Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
                                         .Distinct()
                                         .OrderBy(x => x)
                                         .ToList()
            };

            return Ok(new
            {
                success = true,
                resumen = resumen,
                detalles = result
            });
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener los detalles de la orden: {ex.Message}");
        }
    }
    */


    [HttpGet("orden-detalle/{ordenId}")]
    public async Task<IActionResult> GetOrdenDetalle(int ordenId)
    {
        List<OrdenDetalleDto> result = new List<OrdenDetalleDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Primera consulta: detalles de la orden con datos económicos y validaciones
                var commandOrden = new NpgsqlCommand(@"
        SELECT
            doc.detalle_id AS detalleid,   
            oc.orden_id AS ordenid,
            oc.invoicen AS orden_invoicen,
            doc.codigo,
            doc.descripcion,
            doc.equivalent_code,
            doc.codigovhcr,
            doc.cantidad AS cantidad_solicitada,
            doc.precio_unitario AS precio_unitario_orden,
            doc.subtotal AS subtotal_orden,
            doc.impuesto AS impuesto_orden,
            doc.total AS total_orden,
            doc.codigo_validado,
            doc.code_new_validado,
            doc.codigovhcr_validado,
            doc.es_duplicado_consolidado,
            doc.tiene_equivalente_duplicado,
            ROW_NUMBER() OVER (PARTITION BY doc.codigo ORDER BY doc.codigo) AS linea_numero
        FROM
            ordenescompra oc
        INNER JOIN
            detalleordencompra doc ON oc.orden_id = doc.orden_id
        WHERE
            oc.orden_id = @ordenId
        ORDER BY
            doc.codigo", connection);

                commandOrden.Parameters.AddWithValue("@ordenId", ordenId);

                var ordenDetalles = new List<(
                    int detalleId,
                    int ordenId,
                    string ordenInvoicen,
                    string codigo,
                    string nuevo_codigo,
                    string codigoVhcr,
                    string descripcion,
                    int cantidadSolicitada,
                    decimal precioUnitarioOrden,
                    decimal subtotalOrden,
                    decimal impuestoOrden,
                    decimal totalOrden,
                    int lineaNumero,
                    bool codigoValidado,
                    bool codeNewValidado,
                    bool codigoVhcrValidado,
                    bool esDuplicadoConsolidado,
                    bool tieneEquivalenteDuplicado
                )>();

                using (var reader = await commandOrden.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        ordenDetalles.Add((
                            detalleId: reader["detalleid"] != DBNull.Value ? Convert.ToInt32(reader["detalleid"]) : 0,
                            ordenId: reader["ordenid"] != DBNull.Value ? Convert.ToInt32(reader["ordenid"]) : 0,
                            ordenInvoicen: reader["orden_invoicen"]?.ToString() ?? string.Empty,
                            codigo: reader["codigo"]?.ToString() ?? string.Empty,
                            nuevo_codigo: reader["equivalent_code"]?.ToString() ?? string.Empty,
                            codigoVhcr: reader["codigovhcr"]?.ToString() ?? string.Empty,
                            descripcion: reader["descripcion"]?.ToString() ?? string.Empty,
                            cantidadSolicitada: reader["cantidad_solicitada"] != DBNull.Value ? Convert.ToInt32(reader["cantidad_solicitada"]) : 0,
                            precioUnitarioOrden: reader["precio_unitario_orden"] != DBNull.Value ? Convert.ToDecimal(reader["precio_unitario_orden"]) : 0m,
                            subtotalOrden: reader["subtotal_orden"] != DBNull.Value ? Convert.ToDecimal(reader["subtotal_orden"]) : 0m,
                            impuestoOrden: reader["impuesto_orden"] != DBNull.Value ? Convert.ToDecimal(reader["impuesto_orden"]) : 0m,
                            totalOrden: reader["total_orden"] != DBNull.Value ? Convert.ToDecimal(reader["total_orden"]) : 0m,
                            lineaNumero: reader["linea_numero"] != DBNull.Value ? Convert.ToInt32(reader["linea_numero"]) : 1,
                            codigoValidado: reader["codigo_validado"] != DBNull.Value && Convert.ToBoolean(reader["codigo_validado"]),
                            codeNewValidado: reader["code_new_validado"] != DBNull.Value && Convert.ToBoolean(reader["code_new_validado"]),
                            codigoVhcrValidado: reader["codigovhcr_validado"] != DBNull.Value && Convert.ToBoolean(reader["codigovhcr_validado"]),
                            esDuplicadoConsolidado: reader["es_duplicado_consolidado"] != DBNull.Value && Convert.ToBoolean(reader["es_duplicado_consolidado"]),
                            tieneEquivalenteDuplicado: reader["tiene_equivalente_duplicado"] != DBNull.Value && Convert.ToBoolean(reader["tiene_equivalente_duplicado"])
                        ));
                    }
                }

                // ═══════════════════════════════════════════════════════════════
                // Mapa de resolución de códigos de la orden:
                // (codigo | equivalent_code | codigovhcr) normalizado
                //     → codigo canónico NORMALIZADO de la orden.
                // TODAS las estructuras (invoicesData, invoicesPorCodigo,
                // blsPorCodigo) usan llaves normalizadas, y la búsqueda en el
                // foreach también normaliza. Así el match de existencia y el
                // jalón de cantidad facturada usan exactamente la misma regla.
                // ═══════════════════════════════════════════════════════════════
                var mapaCodigosOrden = new Dictionary<string, string>();
                foreach (var det in ordenDetalles)
                {
                    var canonico = NormalizarCodigoOrden(det.codigo);
                    if (canonico == null) continue;

                    foreach (var c in new[] { det.codigo, det.nuevo_codigo, det.codigoVhcr })
                    {
                        var key = NormalizarCodigoOrden(c);
                        if (key != null && !mapaCodigosOrden.ContainsKey(key))
                            mapaCodigosOrden[key] = canonico;   // canónico normalizado
                    }
                }

                // Segunda consulta: facturados por invoice y código (+ code_new y codigovhcr
                // del invoice para el cruce 3×3) ── + JOIN a bl para el nombre ──
                var commandInvoices = new NpgsqlCommand(@"
        SELECT
            ib.invoicebl,
            b.nombre                                                 AS bl_nombre,
            dib.codigo,
            dib.code_new,
            dib.codigovhcr,
            SUM(dib.cantidad)                                        AS cantidad_facturada,
            AVG(dib.precio_unitario)                                 AS precio_unitario_invoice,
            ROUND(SUM(dib.cantidad * dib.precio_unitario), 2)        AS total_facturado
        FROM
            invoicebl ib
        INNER JOIN
            detalleinvoicebl dib ON ib.id = dib.invoiceblid
        LEFT JOIN
            bl b ON ib.idbl = b.id
        WHERE
            ib.ordenid = @ordenId
        GROUP BY
            ib.invoicebl,
            b.nombre,
            dib.codigo,
            dib.code_new,
            dib.codigovhcr
        ORDER BY
            ib.invoicebl,
            dib.codigo", connection);

                commandInvoices.Parameters.AddWithValue("@ordenId", ordenId);

                // invoice -> codigo_canonico_norm -> (cantidad, precioUnitario, total)
                var invoicesData = new Dictionary<string, Dictionary<string, (int cantidad, decimal precioUnitario, decimal total)>>();
                var invoicesPorCodigo = new Dictionary<string, List<string>>();
                // codigo_canonico_norm -> conjunto de nombres de BL (distintos)
                var blsPorCodigo = new Dictionary<string, HashSet<string>>();

                using (var reader = await commandInvoices.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var invoice = reader["invoicebl"]?.ToString() ?? string.Empty;
                        var blNombre = reader["bl_nombre"]?.ToString() ?? string.Empty;
                        var codigoInv = reader["codigo"]?.ToString() ?? string.Empty;
                        var codeNewInv = reader["code_new"] == DBNull.Value ? null : reader["code_new"].ToString();
                        var vhcrInv = reader["codigovhcr"] == DBNull.Value ? null : reader["codigovhcr"].ToString();
                        var cantidad = reader["cantidad_facturada"] != DBNull.Value ? Convert.ToInt32(reader["cantidad_facturada"]) : 0;
                        var precio = reader["precio_unitario_invoice"] != DBNull.Value ? Convert.ToDecimal(reader["precio_unitario_invoice"]) : 0m;
                        var total = reader["total_facturado"] != DBNull.Value ? Convert.ToDecimal(reader["total_facturado"]) : 0m;

                        // ── Resolución 3×3: cualquiera de los 3 códigos del invoice
                        //    contra el mapa de la orden. Si matchea, se acumula bajo
                        //    el código canónico normalizado; si no, bajo el código
                        //    del invoice normalizado.
                        var codigo = ResolverCodigoCanonico(mapaCodigosOrden, codigoInv, codeNewInv, vhcrInv);

                        if (!invoicesData.ContainsKey(invoice))
                            invoicesData[invoice] = new Dictionary<string, (int, decimal, decimal)>();

                        // Acumular (varias filas del invoice pueden resolver al mismo canónico)
                        if (invoicesData[invoice].TryGetValue(codigo, out var prev))
                        {
                            var nuevaCantidad = prev.cantidad + cantidad;
                            var nuevoTotal = prev.total + total;
                            var nuevoPrecio = nuevaCantidad > 0 ? Math.Round(nuevoTotal / nuevaCantidad, 4) : 0m;
                            invoicesData[invoice][codigo] = (nuevaCantidad, nuevoPrecio, nuevoTotal);
                        }
                        else
                        {
                            invoicesData[invoice][codigo] = (cantidad, precio, total);
                        }

                        if (!invoicesPorCodigo.ContainsKey(codigo))
                            invoicesPorCodigo[codigo] = new List<string>();
                        if (!invoicesPorCodigo[codigo].Contains(invoice))
                            invoicesPorCodigo[codigo].Add(invoice);

                        if (!string.IsNullOrWhiteSpace(blNombre))
                        {
                            if (!blsPorCodigo.ContainsKey(codigo))
                                blsPorCodigo[codigo] = new HashSet<string>();
                            blsPorCodigo[codigo].Add(blNombre);
                        }
                    }
                }

                // Procesar y distribuir cantidades y montos facturados
                foreach (var detalle in ordenDetalles)
                {
                    var cantidadFacturada = 0;
                    var precioUnitarioInvoice = 0m;
                    var totalFacturadoLinea = 0m;
                    var invoicesAsociadas = new List<string>();
                    var origenDatos = "ORDEN_COMPRA";

                    // ── Búsqueda con el código de la orden NORMALIZADO, igual que
                    //    se guardaron las llaves. Aquí es donde se jala la cantidad
                    //    facturada cuando el artículo sí existe en los invoices.
                    var codigoLookup = NormalizarCodigoOrden(detalle.codigo) ?? string.Empty;

                    if (invoicesPorCodigo.ContainsKey(codigoLookup))
                    {
                        var lineasMismoCodigo = ordenDetalles.Where(x => x.codigo == detalle.codigo).ToList();
                        var totalSolicitadoCodigo = lineasMismoCodigo.Sum(x => x.cantidadSolicitada);
                        var proporcion = totalSolicitadoCodigo > 0
                            ? (double)detalle.cantidadSolicitada / totalSolicitadoCodigo
                            : 0;

                        var totalCantidadFacturadaCodigo = 0;
                        var totalMontoFacturadoCodigo = 0m;
                        var preciosUnitarios = new List<decimal>();

                        foreach (var invoice in invoicesPorCodigo[codigoLookup])
                        {
                            if (invoicesData.ContainsKey(invoice) && invoicesData[invoice].ContainsKey(codigoLookup))
                            {
                                var datos = invoicesData[invoice][codigoLookup];
                                totalCantidadFacturadaCodigo += datos.cantidad;
                                totalMontoFacturadoCodigo += datos.total;
                                preciosUnitarios.Add(datos.precioUnitario);
                                invoicesAsociadas.Add(invoice);
                            }
                        }

                        cantidadFacturada = (int)Math.Round(totalCantidadFacturadaCodigo * proporcion);
                        totalFacturadoLinea = Math.Round(totalMontoFacturadoCodigo * (decimal)proporcion, 2);
                        precioUnitarioInvoice = preciosUnitarios.Count > 0
                            ? Math.Round(preciosUnitarios.Average(), 4)
                            : 0m;
                        origenDatos = "AMBOS";
                    }

                    // Nombres de BL para este código
                    var blsAsociados = blsPorCodigo.ContainsKey(codigoLookup)
                        ? string.Join(", ", blsPorCodigo[codigoLookup].OrderBy(x => x))
                        : string.Empty;

                    result.Add(new OrdenDetalleDto
                    {
                        DetalleId = detalle.detalleId,
                        OrdenId = detalle.ordenId,
                        OrdenInvoicen = detalle.ordenInvoicen,
                        Codigo = detalle.codigo,
                        NuevoCodigo = detalle.nuevo_codigo,
                        CodigoVhcr = string.IsNullOrWhiteSpace(detalle.codigoVhcr) ? null : detalle.codigoVhcr,
                        Descripcion = detalle.descripcion,
                        CantidadSolicitada = detalle.cantidadSolicitada,
                        CantidadFacturada = cantidadFacturada,

                        PrecioUnitarioOrden = detalle.precioUnitarioOrden,
                        SubtotalOrden = detalle.subtotalOrden,
                        ImpuestoOrden = detalle.impuestoOrden,
                        TotalOrden = detalle.totalOrden,

                        PrecioUnitarioInvoice = precioUnitarioInvoice,
                        TotalFacturado = totalFacturadoLinea,

                        DiferenciaEconomica = detalle.subtotalOrden - totalFacturadoLinea,
                        InvoicesAsociadas = string.Join(", ", invoicesAsociadas.Distinct().OrderBy(x => x)),
                        BlsAsociados = blsAsociados,
                        OrigenDatos = origenDatos,

                        CodigoValidado = detalle.codigoValidado,
                        CodeNewValidado = detalle.codeNewValidado,
                        CodigoVhcrValidado = detalle.codigoVhcrValidado,
                        EsDuplicadoConsolidado = detalle.esDuplicadoConsolidado,
                        TieneEquivalenteDuplicado = detalle.tieneEquivalenteDuplicado
                    });
                }
            }

            if (result.Count == 0)
                return NotFound($"No se encontraron detalles para la orden con ID: {ordenId}");

            var totalMontoSolicitado = result.Sum(x => x.SubtotalOrden);
            var totalMontoFacturado = result.Sum(x => x.TotalFacturado);
            var totalDiferencia = totalMontoSolicitado - totalMontoFacturado;
            var totalSolicitado = result.Sum(x => x.CantidadSolicitada);
            var totalFacturado = result.Sum(x => x.CantidadFacturada);
            var porcentajeCumplimiento = totalSolicitado > 0
                ? Math.Round((double)totalFacturado / totalSolicitado * 100, 2) : 0;
            var porcentajeCumplimientoEconomico = totalMontoSolicitado > 0
                ? Math.Round((double)totalMontoFacturado / (double)totalMontoSolicitado * 100, 2) : 0;

            var totalConVhcr = result.Count(x => !string.IsNullOrEmpty(x.CodigoVhcr));
            var totalSinVhcr = result.Count(x => string.IsNullOrEmpty(x.CodigoVhcr));

            var totalCodigoValidado = result.Count(x => x.CodigoValidado);
            var totalCodeNewValidado = result.Count(x => x.CodeNewValidado);
            var totalCodigoVhcrValidado = result.Count(x => x.CodigoVhcrValidado);
            var totalDuplicadosConsolidados = result.Count(x => x.EsDuplicadoConsolidado);
            var totalConEquivalenteDuplicado = result.Count(x => x.TieneEquivalenteDuplicado);

            var resumen = new
            {
                ordenId = ordenId,
                totalItems = result.Count,
                itemsConInvoice = result.Count(x => x.OrigenDatos == "AMBOS"),
                itemsSinInvoice = result.Count(x => x.OrigenDatos == "ORDEN_COMPRA"),

                estadisticasCantidades = new
                {
                    totalSolicitado = totalSolicitado,
                    totalFacturado = totalFacturado,
                    porcentajeCumplimiento = porcentajeCumplimiento,
                    itemsPendientes = result.Count(x => x.CantidadSolicitada > x.CantidadFacturada),
                    itemsCompletos = result.Count(x => x.CantidadSolicitada <= x.CantidadFacturada && x.CantidadSolicitada > 0),
                    itemsSobrefacturados = result.Count(x => x.CantidadFacturada > x.CantidadSolicitada)
                },

                estadisticasEconomicas = new
                {
                    totalMontoSolicitado = Math.Round(totalMontoSolicitado, 2),
                    totalMontoFacturado = Math.Round(totalMontoFacturado, 2),
                    diferenciaPendiente = Math.Round(totalDiferencia, 2),
                    porcentajeCumplimientoEconomico = porcentajeCumplimientoEconomico
                },

                estadisticasVhcr = new
                {
                    totalConVhcr = totalConVhcr,
                    totalSinVhcr = totalSinVhcr,
                    porcentajeVhcr = result.Count > 0
                        ? Math.Round((double)totalConVhcr / result.Count * 100, 1)
                        : 0.0
                },

                estadisticasValidacion = new
                {
                    totalCodigoValidado = totalCodigoValidado,
                    totalCodeNewValidado = totalCodeNewValidado,
                    totalCodigoVhcrValidado = totalCodigoVhcrValidado,
                    totalDuplicadosConsolidados = totalDuplicadosConsolidados,
                    totalConEquivalenteDuplicado = totalConEquivalenteDuplicado,
                    porcentajeCodigoValidado = result.Count > 0
                        ? Math.Round((double)totalCodigoValidado / result.Count * 100, 1) : 0.0,
                    porcentajeCodeNewValidado = result.Count > 0
                        ? Math.Round((double)totalCodeNewValidado / result.Count * 100, 1) : 0.0,
                    porcentajeCodigoVhcrValidado = result.Count > 0
                        ? Math.Round((double)totalCodigoVhcrValidado / result.Count * 100, 1) : 0.0
                },

                invoicesAsociadas = result
                    .Where(x => !string.IsNullOrEmpty(x.InvoicesAsociadas))
                    .SelectMany(x => x.InvoicesAsociadas.Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList(),

                blsAsociados = result
                    .Where(x => !string.IsNullOrEmpty(x.BlsAsociados))
                    .SelectMany(x => x.BlsAsociados.Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList(),

                codigosRepetidos = result
                    .GroupBy(x => x.Codigo)
                    .Where(g => g.Count() > 1)
                    .Select(g => new {
                        codigo = g.Key,
                        veces = g.Count(),
                        totalSolicitado = g.Sum(x => x.CantidadSolicitada),
                        totalFacturado = g.Sum(x => x.CantidadFacturada),
                        totalMontoSolicitado = Math.Round(g.Sum(x => x.SubtotalOrden), 2),
                        totalMontoFacturado = Math.Round(g.Sum(x => x.TotalFacturado), 2)
                    })
                    .ToList()
            };

            return Ok(new { success = true, resumen = resumen, detalles = result });
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener los detalles de la orden: {ex.Message}");
        }
    }

    /// <summary>
    /// Normaliza un código: TRIM + mayúsculas. NULL si viene vacío.
    /// </summary>
    private static string NormalizarCodigoOrden(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        return codigo.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Resuelve los 3 códigos de una fila del invoicebl contra el mapa de la
    /// orden. Devuelve el código canónico NORMALIZADO de la orden si alguno
    /// matchea; si no, el código del invoice normalizado.
    /// </summary>
    private static string ResolverCodigoCanonico(
        Dictionary<string, string> mapaCodigosOrden,
        string codigoInv, string codeNewInv, string vhcrInv)
    {
        foreach (var c in new[] { codigoInv, codeNewInv, vhcrInv })
        {
            var key = NormalizarCodigoOrden(c);
            if (key != null && mapaCodigosOrden.TryGetValue(key, out var canonico))
                return canonico;
        }
        return NormalizarCodigoOrden(codigoInv) ?? string.Empty;
    }


    public class UpdateItemDto
    {
        public int DetalleCotizacionId { get; set; }
        public int CotizacionId { get; set; }
        public string? Codigo { get; set; }  // ← nullable
        public string? Descripcion { get; set; }  // ← nullable
        public string? Chinese { get; set; }  // ← nullable
        public string? Equivalent_Code { get; set; }  // ← nullable
        public string? Observations { get; set; }  // ← nullable
        public decimal Precio { get; set; }
        public decimal Cantidad { get; set; }
        public decimal CantidadProveedor { get; set; }
    }


    [HttpPut("update-price-qty-proveedor-bulk")]
    public async Task<IActionResult> UpdateItemPriceAndQtyProveedorBulk([FromBody] List<UpdateItemDto> items)
    {
        if (items == null || !items.Any())
            return BadRequest("No hay ítems.");
        if (items.Any(x => x.DetalleCotizacionId <= 0))
            return BadRequest("Uno o más IDs de detalle son inválidos.");
        if (items.Any(x => x.Precio < 0))
            return BadRequest("El precio no puede ser negativo.");
        if (items.Any(x => x.CantidadProveedor < 0))
            return BadRequest("La cantidad del proveedor no puede ser negativa.");

        var actualizados = new List<object>();
        var insertados = new List<object>();
        var errores = new List<object>();

        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var ids = items.Select(x => x.DetalleCotizacionId).ToList();

            await using var checkCmd = new NpgsqlCommand(
                "SELECT detallecotizacionid FROM public.detallescotizacion WHERE detallecotizacionid = ANY(@ids)",
                connection);
            checkCmd.Parameters.AddWithValue("@ids", ids.ToArray());

            var idsExistentes = new HashSet<int>();
            await using var checkReader = await checkCmd.ExecuteReaderAsync();
            while (await checkReader.ReadAsync())
                idsExistentes.Add(checkReader.GetInt32(0));
            await checkReader.CloseAsync();

            var itemsParaActualizar = items.Where(x => idsExistentes.Contains(x.DetalleCotizacionId)).ToList();
            var itemsParaInsertar = items.Where(x => !idsExistentes.Contains(x.DetalleCotizacionId)).ToList();

            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // ─────────────────────────────────────────
                // 2. BULK UPDATE — precio, cantidad_proveedor y equivalent_code
                // ─────────────────────────────────────────
                if (itemsParaActualizar.Any())
                {
                    var sqlBuilder = new System.Text.StringBuilder($@"
                UPDATE public.detallescotizacion
                SET 
                    precio = CASE {string.Join(" ", itemsParaActualizar.Select((_, i) => $"WHEN detallecotizacionid = @id{i} THEN @precio{i}"))} END,
                    cantidad_proveedor = CASE {string.Join(" ", itemsParaActualizar.Select((_, i) => $"WHEN detallecotizacionid = @id{i} THEN @qty{i}"))} END,
                    equivalent_code = CASE {string.Join(" ", itemsParaActualizar.Select((_, i) => $"WHEN detallecotizacionid = @id{i} THEN @eqcode{i}"))} END
                WHERE detallecotizacionid IN ({string.Join(",", itemsParaActualizar.Select((_, i) => $"@id{i}"))})
                RETURNING detallecotizacionid;
            ");

                    await using var updateCmd = new NpgsqlCommand(sqlBuilder.ToString(), connection, transaction);

                    for (int i = 0; i < itemsParaActualizar.Count; i++)
                    {
                        updateCmd.Parameters.AddWithValue($"@id{i}", itemsParaActualizar[i].DetalleCotizacionId);
                        updateCmd.Parameters.AddWithValue($"@precio{i}", itemsParaActualizar[i].Precio);
                        updateCmd.Parameters.AddWithValue($"@qty{i}", itemsParaActualizar[i].CantidadProveedor);
                        updateCmd.Parameters.AddWithValue($"@eqcode{i}",
                            string.IsNullOrWhiteSpace(itemsParaActualizar[i].Equivalent_Code)
                                ? (object)DBNull.Value
                                : itemsParaActualizar[i].Equivalent_Code);
                    }

                    await using var updateReader = await updateCmd.ExecuteReaderAsync();
                    while (await updateReader.ReadAsync())
                    {
                        var updatedId = updateReader.GetInt32(0);
                        var original = itemsParaActualizar.First(x => x.DetalleCotizacionId == updatedId);
                        actualizados.Add(new
                        {
                            detalleCotizacionId = updatedId,
                            code = original.Codigo,
                            status = "actualizado"
                        });
                    }
                }

                // ─────────────────────────────────────────
                // 3. INSERT individual para los nuevos
                // ─────────────────────────────────────────
                foreach (var item in itemsParaInsertar)
                {
                    if (string.IsNullOrWhiteSpace(item.Codigo))
                    {
                        errores.Add(new { item.Codigo, error = "El código es obligatorio para insertar." });
                        continue;
                    }

                    await using var checkCotizacion = new NpgsqlCommand(
                        "SELECT COUNT(1) FROM public.cotizaciones WHERE cotizacionid = @cid",
                        connection, transaction);
                    checkCotizacion.Parameters.AddWithValue("@cid", item.CotizacionId);
                    var existe = Convert.ToInt32(await checkCotizacion.ExecuteScalarAsync());

                    if (existe == 0)
                    {
                        errores.Add(new { item.Codigo, error = $"No existe la cotización {item.CotizacionId}." });
                        continue;
                    }

                    const string insertSql = @"
                INSERT INTO public.detallescotizacion (
                    cotizacionid,
                    productoid,
                    codigo,
                    descripcion,
                    chinese,
                    cantidad,
                    cantidad_proveedor,
                    unidad,
                    precio,
                    equivalent_code,
                    observations
                ) VALUES (
                    @cotizacionid,
                    NULL,
                    @codigo,
                    @descripcion,
                    @chinese,
                    @cantidad,
                    @cantidad_proveedor,
                    '',
                    @precio,
                    @equivalent_code,
                    @observations
                ) RETURNING detallecotizacionid;";

                    await using var insertCmd = new NpgsqlCommand(insertSql, connection, transaction);
                    insertCmd.Parameters.AddWithValue("@cotizacionid", item.CotizacionId);
                    insertCmd.Parameters.AddWithValue("@codigo", item.Codigo);
                    insertCmd.Parameters.AddWithValue("@descripcion", string.IsNullOrWhiteSpace(item.Descripcion) ? (object)DBNull.Value : item.Descripcion);
                    insertCmd.Parameters.AddWithValue("@chinese", string.IsNullOrWhiteSpace(item.Chinese) ? (object)DBNull.Value : item.Chinese);
                    insertCmd.Parameters.AddWithValue("@cantidad", item.Cantidad);
                    insertCmd.Parameters.AddWithValue("@cantidad_proveedor", item.CantidadProveedor);
                    insertCmd.Parameters.AddWithValue("@precio", item.Precio);
                    insertCmd.Parameters.AddWithValue("@equivalent_code", string.IsNullOrWhiteSpace(item.Equivalent_Code) ? (object)DBNull.Value : item.Equivalent_Code);
                    insertCmd.Parameters.AddWithValue("@observations", string.IsNullOrWhiteSpace(item.Observations) ? (object)DBNull.Value : item.Observations);

                    var nuevoId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
                    insertados.Add(new
                    {
                        detalleCotizacionId = nuevoId,
                        code = item.Codigo,
                        status = "insertado"
                    });
                }

                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }

            return Ok(new
            {
                totalRecibidos = items.Count,
                totalActualizados = actualizados.Count,
                totalInsertados = insertados.Count,
                totalErrores = errores.Count,
                actualizados,
                insertados,
                errores
            });
        }
        catch (NpgsqlException ex)
        {
            return StatusCode(500, $"Error de base de datos: {ex.Message}");
        }
        catch (Exception ex)
        {
            return StatusCode(500, "Error interno del servidor.");
        }
    }

    // DTO
    public record AsignacionProveedorDto(
    int DetalleCotizacionId,
    int CotizacionId,
    int CantidadAsignada,
    decimal PrecioUnitario,
    string? Observaciones
);

    // Cotigeneral ya NO es obligatorio: solo asigna, no rechaza automáticamente a nadie
    public record AsignacionRequestDto(
        string Cotigeneral,
        List<AsignacionProveedorDto> Asignaciones
    );

    // Nuevo DTO para rechazar
    public record RechazarProveedoresDto(
        List<int> CotizacionIds
    );




    [HttpPost("asignar-proveedor")]
    public async Task<IActionResult> AsignarProveedor([FromBody] AsignacionRequestDto request)
    {
        if (request?.Asignaciones == null || !request.Asignaciones.Any())
            return BadRequest("No hay asignaciones.");

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var trx = await conn.BeginTransactionAsync();

        try
        {
            // 1. Actualizar detalles: cantidad_aprobada y precio en cada detalle
            foreach (var a in request.Asignaciones)
            {
                const string sqlDet = @"
                UPDATE public.detallescotizacion
                   SET cantidad_aprobada = @cant,
                       precio            = @precio
                 WHERE detallecotizacionid = @id";

                await using var cmd = new NpgsqlCommand(sqlDet, conn, trx);
                cmd.Parameters.AddWithValue("id", a.DetalleCotizacionId);
                cmd.Parameters.AddWithValue("cant", a.CantidadAsignada);
                cmd.Parameters.AddWithValue("precio", a.PrecioUnitario);
                await cmd.ExecuteNonQueryAsync();
            }

            // 2. Cambiar estado de las cotizaciones asignadas → 'Asignada'
            var asignadosIds = request.Asignaciones
                .Select(a => a.CotizacionId)
                .Distinct()
                .ToList();

            const string sqlAsig = @"
            UPDATE public.cotizaciones
               SET estadocotizacion = 'Asignada'
             WHERE cotizacionid = ANY(@ids)";

            await using var cmdAsig = new NpgsqlCommand(sqlAsig, conn, trx);
            cmdAsig.Parameters.AddWithValue("ids", asignadosIds);
            await cmdAsig.ExecuteNonQueryAsync();

            // ──────────────────────────────────────────────────────────────────────
            // NOTA: Ya NO se rechaza automáticamente a los demás del cotigeneral.
            // Los proveedores sin decisión quedan con su estado actual (EN ESPERA).
            // El rechazo explícito se maneja por separado en POST rechazar-proveedores.
            // ──────────────────────────────────────────────────────────────────────

            await trx.CommitAsync();

            return Ok(new
            {
                message = "Asignaciones guardadas correctamente",
                filasDetalle = request.Asignaciones.Count,
                cotizacionesAsignadas = asignadosIds.Count,
                cotigeneral = request.Cotigeneral
            });
        }
        catch (Exception ex)
        {
            await trx.RollbackAsync();
            return StatusCode(500, $"Error al asignar: {ex.Message}");
        }
    }


    // ─── ENDPOINT 2: RECHAZAR ────────────────────────────────────────────────────
    // POST api/CotPro/rechazar-proveedores
    //
    // Recibe los IDs de cotizaciones que el usuario marcó explícitamente como
    // "Cancelar" en el frontend → las pone en estado 'Rechazada'.
    // Los que no se envían aquí quedan intactos (EN ESPERA).
    // ─────────────────────────────────────────────────────────────────────────────

    [HttpPost("rechazar-proveedores")]
    public async Task<IActionResult> RechazarProveedores([FromBody] RechazarProveedoresDto request)
    {
        if (request?.CotizacionIds == null || !request.CotizacionIds.Any())
            return BadRequest("No se proporcionaron IDs de cotizaciones para rechazar.");

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var trx = await conn.BeginTransactionAsync();

        try
        {
            const string sqlRech = @"
            UPDATE public.cotizaciones
               SET estadocotizacion = 'Rechazada'
             WHERE cotizacionid = ANY(@ids)";

            await using var cmd = new NpgsqlCommand(sqlRech, conn, trx);
            cmd.Parameters.AddWithValue("ids", request.CotizacionIds);
            var filasAfectadas = await cmd.ExecuteNonQueryAsync();

            await trx.CommitAsync();

            return Ok(new
            {
                message = "Cotizaciones rechazadas correctamente",
                cotizacionesRechazadas = filasAfectadas,
                ids = request.CotizacionIds
            });
        }
        catch (Exception ex)
        {
            await trx.RollbackAsync();
            return StatusCode(500, $"Error al rechazar cotizaciones: {ex.Message}");
        }
    }


    [HttpGet("orden-faltantes")]
    public async Task<IActionResult> GetOrdenDetalleF()
    {
        List<OrdenDetalleDto> result = new List<OrdenDetalleDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
           SELECT
    oc.orden_id AS ordenid,
    oc.invoicen AS orden_invoicen,
    COALESCE(dib.codigo, doc.codigo) AS codigo,
    COALESCE(dib.descripcion, doc.descripcion) AS descripcion,
    COALESCE(SUM(dib.cantidad), 0) AS cantidad_facturada,
    COALESCE(MAX(doc.cantidad), 0) AS cantidad_solicitada,
    (COALESCE(MAX(doc.cantidad), 0) - COALESCE(SUM(dib.cantidad), 0)) AS cantidad_pendiente,
    STRING_AGG(DISTINCT ib.invoicebl, ', ') FILTER (WHERE ib.invoicebl IS NOT NULL) AS invoices_asociadas,
    CASE 
        WHEN COUNT(dib.codigo) > 0 AND COUNT(doc.codigo) > 0 THEN 'AMBOS'
        WHEN COUNT(dib.codigo) > 0 THEN 'INVOICE_BL'
        ELSE 'ORDEN_COMPRA'
    END AS origen_datos
FROM
    ordenescompra oc
LEFT JOIN
    detalleordencompra doc ON oc.orden_id = doc.orden_id
LEFT JOIN
    invoicebl ib ON oc.orden_id = ib.ordenid
LEFT JOIN
    detalleinvoicebl dib ON ib.id = dib.invoiceblid AND doc.codigo = dib.codigo
WHERE
    doc.codigo IS NOT NULL OR dib.codigo IS NOT NULL
GROUP BY
    oc.orden_id,
    oc.invoicen,
    COALESCE(dib.codigo, doc.codigo),
    COALESCE(dib.descripcion, doc.descripcion)
HAVING
    COALESCE(SUM(dib.cantidad), 0) < COALESCE(MAX(doc.cantidad), 0)
    AND COALESCE(MAX(doc.cantidad), 0) > 0
ORDER BY
    oc.orden_id,
    CASE 
        WHEN COUNT(dib.codigo) > 0 AND COUNT(doc.codigo) > 0 THEN 1
        WHEN COUNT(dib.codigo) > 0 THEN 2
        ELSE 3
    END,
    COALESCE(dib.codigo, doc.codigo)", connection);

                

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        // Debug: Agregar logging para ver qué valores llegan
                        var cantidadSolicitadaRaw = reader["cantidad_solicitada"];
                        var cantidadFacturadaRaw = reader["cantidad_facturada"];

                        // Manejo más robusto de tipos numéricos
                        var cantidadSolicitada = 0;
                        var cantidadFacturada = 0;

                        // Para cantidad_solicitada
                        if (cantidadSolicitadaRaw != null && cantidadSolicitadaRaw != DBNull.Value)
                        {
                            if (decimal.TryParse(cantidadSolicitadaRaw.ToString(), out decimal solicitadaDecimal))
                            {
                                cantidadSolicitada = (int)solicitadaDecimal;
                            }
                            else if (int.TryParse(cantidadSolicitadaRaw.ToString(), out int solicitadaInt))
                            {
                                cantidadSolicitada = solicitadaInt;
                            }
                        }

                        // Para cantidad_facturada
                        if (cantidadFacturadaRaw != null && cantidadFacturadaRaw != DBNull.Value)
                        {
                            if (decimal.TryParse(cantidadFacturadaRaw.ToString(), out decimal facturadaDecimal))
                            {
                                cantidadFacturada = (int)facturadaDecimal;
                            }
                            else if (int.TryParse(cantidadFacturadaRaw.ToString(), out int facturadaInt))
                            {
                                cantidadFacturada = facturadaInt;
                            }
                        }

                        result.Add(new OrdenDetalleDto
                        {
                            OrdenId = reader["ordenid"] != DBNull.Value ? Convert.ToInt32(reader["ordenid"]) : 0,
                            OrdenInvoicen = reader["orden_invoicen"]?.ToString() ?? string.Empty,
                            Codigo = reader["codigo"]?.ToString() ?? string.Empty,
                            Descripcion = reader["descripcion"]?.ToString() ?? string.Empty,
                            CantidadSolicitada = cantidadSolicitada,
                            CantidadFacturada = cantidadFacturada,
                            InvoicesAsociadas = reader["invoices_asociadas"]?.ToString() ?? string.Empty,
                            OrigenDatos = reader["origen_datos"]?.ToString() ?? string.Empty
                        });
                    }
                }
            }

            if (result.Count == 0)
            {
                return NotFound($"No se encontraron detalles para las ordenes");
            }

            // Calcular porcentaje de cumplimiento correctamente
            var totalSolicitado = result.Sum(x => x.CantidadSolicitada);
            var totalFacturado = result.Sum(x => x.CantidadFacturada);
            var porcentajeCumplimiento = totalSolicitado > 0 ?
                Math.Round((double)totalFacturado / totalSolicitado * 100, 2) : 0;

            // Crear resumen mejorado con estadísticas de cantidades
            var resumen = new
            {
                
                totalItems = result.Count,
                itemsInvoiceBl = result.Count(x => x.OrigenDatos == "INVOICE_BL"),
                itemsOrdenCompra = result.Count(x => x.OrigenDatos == "ORDEN_COMPRA"),
                itemsAmbos = result.Count(x => x.OrigenDatos == "AMBOS"),
                estadisticasCantidades = new
                {
                    totalSolicitado = totalSolicitado,
                    totalFacturado = totalFacturado,
                    porcentajeCumplimiento = porcentajeCumplimiento,
                    itemsPendientes = result.Count(x => x.CantidadSolicitada > x.CantidadFacturada),
                    itemsCompletos = result.Count(x => x.CantidadSolicitada <= x.CantidadFacturada && x.CantidadSolicitada > 0)
                },
                invoicesAsociadas = result.Where(x => !string.IsNullOrEmpty(x.InvoicesAsociadas))
                                         .SelectMany(x => x.InvoicesAsociadas.Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
                                         .Distinct()
                                         .OrderBy(x => x)
                                         .ToList()
            };

            return Ok(new
            {
                success = true,
                resumen = resumen,
                detalles = result
            });
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener los detalles de la orden: {ex.Message}");
        }
    }




    // DTO corregido
    public class OrdenDetalleDto
    {

        public int DetalleId { get; set; }
        public int OrdenId { get; set; }
        public string BlsAsociados { get; set; } = string.Empty;
        public string OrdenInvoicen { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string? NuevoCodigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public int CantidadSolicitada { get; set; }
        public int CantidadFacturada { get; set; }
        public string InvoicesAsociadas { get; set; } = string.Empty;
        public string OrigenDatos { get; set; } = string.Empty;

        // Propiedades calculadas para facilitar el análisis
        public int CantidadPendiente => Math.Max(0, CantidadSolicitada - CantidadFacturada);
        public bool EstaCompleto => CantidadSolicitada > 0 && CantidadFacturada >= CantidadSolicitada;
        public double PorcentajeCumplimiento => CantidadSolicitada > 0 ?
            Math.Round((double)CantidadFacturada / CantidadSolicitada * 100, 2) : 0;

        // Económicos orden de compra
        public decimal PrecioUnitarioOrden { get; set; }
        public decimal SubtotalOrden { get; set; }
        public decimal ImpuestoOrden { get; set; }
        public decimal TotalOrden { get; set; }

        // Económicos invoice
        public decimal PrecioUnitarioInvoice { get; set; }
        public decimal TotalFacturado { get; set; }

        // Diferencia por línea
        public decimal DiferenciaEconomica { get; set; }

        public string? CodigoVhcr { get; set; }

        // ✅ NUEVOS CAMPOS — Validaciones y estados
        public bool CodigoValidado { get; set; }
        public bool CodeNewValidado { get; set; }
        public bool CodigoVhcrValidado { get; set; }
        public bool EsDuplicadoConsolidado { get; set; }
        public bool TieneEquivalenteDuplicado { get; set; }
    }

    // ENDPOINT ALTERNATIVO: Versión con UNION (más clara)
    [HttpGet("orden-detalle-union/{ordenId}")]
    public async Task<IActionResult> GetOrdenDetalleUnion(int ordenId)
    {
        List<OrdenDetalleDto> result = new List<OrdenDetalleDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                -- Datos de INVOICE_BL
                SELECT
                    ib.ordenid,
                    oc.invoicen AS orden_invoicen,
                    dib.codigo,
                    dib.descripcion,
                    SUM(dib.cantidad) AS total_cantidad,
                    STRING_AGG(DISTINCT ib.invoicebl, ', ') AS invoices_asociadas,
                    'INVOICE_BL' AS origen_datos
                FROM
                    ordenescompra oc
                JOIN
                    invoicebl ib ON oc.orden_id = ib.ordenid
                JOIN
                    detalleinvoicebl dib ON ib.id = dib.invoiceblid
                WHERE
                    oc.orden_id = @ordenId
                GROUP BY
                    ib.ordenid, oc.invoicen, dib.codigo, dib.descripcion

                UNION ALL

                -- Datos de ORDEN_COMPRA que NO están en INVOICE_BL
                SELECT
                    oc.orden_id AS ordenid,
                    oc.invoicen AS orden_invoicen,
                    doc.codigo,
                    doc.descripcion,
                    SUM(doc.cantidad) AS total_cantidad,
                    NULL AS invoices_asociadas,
                    'ORDEN_COMPRA' AS origen_datos
                FROM
                    ordenescompra oc
                JOIN
                    detalleordencompra doc ON oc.orden_id = doc.orden_id
                WHERE
                    oc.orden_id = @ordenId
                    AND doc.codigo NOT IN (
                        SELECT DISTINCT dib.codigo 
                        FROM invoicebl ib 
                        JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid 
                        WHERE ib.ordenid = @ordenId
                        AND dib.codigo IS NOT NULL
                    )
                GROUP BY
                    oc.orden_id, oc.invoicen, doc.codigo, doc.descripcion

                ORDER BY
                    origen_datos DESC,  -- INVOICE_BL primero, luego ORDEN_COMPRA
                    codigo,
                    descripcion", connection);

                command.Parameters.AddWithValue("@ordenId", ordenId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new OrdenDetalleDto
                        {

                            OrdenId = Convert.ToInt32(reader["ordenid"]),
                            OrdenInvoicen = reader["orden_invoicen"]?.ToString() ?? string.Empty,
                            Codigo = reader["codigo"]?.ToString() ?? string.Empty,
                            Descripcion = reader["descripcion"]?.ToString() ?? string.Empty,                            
                            InvoicesAsociadas = reader["invoices_asociadas"]?.ToString() ?? string.Empty,
                            OrigenDatos = reader["origen_datos"]?.ToString() ?? string.Empty
                        });
                    }
                }
            }

            if (result.Count == 0)
            {
                return NotFound($"No se encontraron detalles para la orden con ID: {ordenId}");
            }

            // Crear respuesta con resumen detallado
            var resumen = new
            {
                ordenId = ordenId,
                ordenInvoicen = result.FirstOrDefault()?.OrdenInvoicen ?? "",
                totalItems = result.Count,
                itemsInvoiceBl = result.Count(x => x.OrigenDatos == "INVOICE_BL"),
                itemsOrdenCompra = result.Count(x => x.OrigenDatos == "ORDEN_COMPRA"),
                invoicesAsociadas = result.Where(x => !string.IsNullOrEmpty(x.InvoicesAsociadas))
                                         .SelectMany(x => x.InvoicesAsociadas.Split(", "))
                                         .Distinct()
                                         .ToList(),
                
            };

            return Ok(new
            {
                success = true,
                mensaje = "Detalles de orden obtenidos exitosamente",
                resumen = resumen,
                detalles = result
            });
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener los detalles de la orden: {ex.Message}");
        }
    }


    // Modelos para la respuesta de análisis de faltantes
    public class FaltantesAnalysisDto
    {
        public int OrdenId { get; set; }
        public string OrdenInvoicen { get; set; } = string.Empty;
        public int? IdCotizacion { get; set; }
        public int? ProveedorId { get; set; }
        public string ProveedorNombre { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal CantidadOrdenada { get; set; }
        public decimal CantidadRecibida { get; set; }
        public decimal CantidadFaltante { get; set; }
        public string EstadoItem { get; set; } = string.Empty;
        public decimal PorcentajeRecibido { get; set; }
        public string InvoicesAsociadas { get; set; } = string.Empty;
    }

    public class ResumenFaltantesDto
    {
        public int TotalItemsOrdenados { get; set; }
        public decimal TotalCantidadOrdenada { get; set; }
        public decimal TotalCantidadRecibida { get; set; }
        public decimal TotalCantidadFaltante { get; set; }
        public int ItemsPendientesCompletos { get; set; }
        public int ItemsPendientesParciales { get; set; }
        public int ItemsCompletos { get; set; }
        public decimal PorcentajeCompletitudGeneral { get; set; }
    }

    public class FaltantesResponseDto
    {
        public List<FaltantesAnalysisDto> Detalles { get; set; } = new List<FaltantesAnalysisDto>();
        public ResumenFaltantesDto Resumen { get; set; } = new ResumenFaltantesDto();
    }

    // Endpoints en el BlController (agregar estos métodos)
    [HttpGet("analisis-faltantes")]
    public async Task<IActionResult> GetAnalisisFaltantes(
        [FromQuery] int? proveedorId = null,
        [FromQuery] int? ordenId = null,
        [FromQuery] bool soloFaltantes = true,
        [FromQuery] string? codigo = null)
    {
        try
        {
            var result = new FaltantesResponseDto();

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Construir la consulta principal con filtros dinámicos
                var whereConditions = new List<string>();
                var parameters = new List<NpgsqlParameter>();

                // Filtro por proveedor
                if (proveedorId.HasValue)
                {
                    whereConditions.Add("cot.proveedorid = @proveedorId");
                    parameters.Add(new NpgsqlParameter("@proveedorId", proveedorId.Value));
                }

                // Filtro por orden específica
                if (ordenId.HasValue)
                {
                    whereConditions.Add("oc.orden_id = @ordenId");
                    parameters.Add(new NpgsqlParameter("@ordenId", ordenId.Value));
                }

                // Filtro por código
                if (!string.IsNullOrEmpty(codigo))
                {
                    whereConditions.Add("UPPER(doc.codigo) LIKE UPPER(@codigo)");
                    parameters.Add(new NpgsqlParameter("@codigo", $"%{codigo}%"));
                }

                var baseQuery = @"
                SELECT
                    ordenado.orden_id AS ordenid,
                    ordenado.invoicen AS orden_invoicen,
                    ordenado.idcotizacion,
                    ordenado.proveedorid,
                    ordenado.proveedor_nombre,
                    ordenado.codigo,
                    ordenado.descripcion,
                    ordenado.cantidad_ordenada,
                    COALESCE(recibido.cantidad_recibida, 0) AS cantidad_recibida,
                    (ordenado.cantidad_ordenada - COALESCE(recibido.cantidad_recibida, 0)) AS cantidad_faltante,
                    CASE 
                        WHEN COALESCE(recibido.cantidad_recibida, 0) = 0 THEN 'PENDIENTE_COMPLETO'
                        WHEN ordenado.cantidad_ordenada > COALESCE(recibido.cantidad_recibida, 0) THEN 'PENDIENTE_PARCIAL'
                        WHEN ordenado.cantidad_ordenada = COALESCE(recibido.cantidad_recibida, 0) THEN 'COMPLETO'
                        ELSE 'EXCEDENTE'
                    END AS estado_item,
                    CASE 
                        WHEN ordenado.cantidad_ordenada > 0 
                        THEN ROUND((COALESCE(recibido.cantidad_recibida, 0) * 100.0 / ordenado.cantidad_ordenada), 2)
                        ELSE 0 
                    END AS porcentaje_recibido,
                    COALESCE(recibido.invoices_asociadas, '') AS invoices_asociadas
                FROM (
                    SELECT 
                        oc.orden_id,
                        oc.invoicen,
                        oc.idcotizacion,
                        cot.proveedorid,
                        p.nombre AS proveedor_nombre,
                        doc.codigo,
                        doc.descripcion,
                        SUM(doc.cantidad) AS cantidad_ordenada
                    FROM ordenescompra oc
                    JOIN detalleordencompra doc ON oc.orden_id = doc.orden_id
                    LEFT JOIN cotizaciones cot ON oc.idcotizacion = cot.cotizacionid
                    LEFT JOIN proveedores p ON cot.proveedorid = p.proveedor_id
                    WHERE doc.codigo IS NOT NULL
                      AND doc.cantidad > 0";

                // Agregar condiciones WHERE para la subquery
                if (whereConditions.Any())
                {
                    baseQuery += " AND " + string.Join(" AND ", whereConditions);
                }

                baseQuery += @"
                    GROUP BY oc.orden_id, oc.invoicen, oc.idcotizacion, cot.proveedorid, p.nombre, doc.codigo, doc.descripcion
                ) ordenado
                LEFT JOIN (
                    SELECT
                        ib.ordenid,
                        dib.codigo,
                        SUM(dib.cantidad) AS cantidad_recibida,
                        STRING_AGG(DISTINCT ib.invoicebl, ', ') AS invoices_asociadas
                    FROM invoicebl ib
                    JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid
                    WHERE dib.codigo IS NOT NULL
                      AND dib.cantidad > 0
                    GROUP BY ib.ordenid, dib.codigo
                ) recibido ON ordenado.codigo = recibido.codigo AND ordenado.orden_id = recibido.ordenid";

                // Filtrar solo faltantes si se solicita
                if (soloFaltantes)
                {
                    baseQuery += " WHERE (ordenado.cantidad_ordenada - COALESCE(recibido.cantidad_recibida, 0)) > 0";
                }

                baseQuery += @"
                ORDER BY 
                    ordenado.proveedor_nombre,
                    ordenado.orden_id,
                    cantidad_faltante DESC,
                    ordenado.codigo";

                var command = new NpgsqlCommand(baseQuery, connection);
                parameters.ForEach(p => command.Parameters.Add(p));

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Detalles.Add(new FaltantesAnalysisDto
                        {
                            OrdenId = Convert.ToInt32(reader["ordenid"]),
                            OrdenInvoicen = reader["orden_invoicen"]?.ToString() ?? string.Empty,
                            IdCotizacion = reader["idcotizacion"] as int?,
                            ProveedorId = reader["proveedorid"] as int?,
                            ProveedorNombre = reader["proveedor_nombre"]?.ToString() ?? string.Empty,
                            Codigo = reader["codigo"]?.ToString() ?? string.Empty,
                            Descripcion = reader["descripcion"]?.ToString() ?? string.Empty,
                            CantidadOrdenada = Convert.ToDecimal(reader["cantidad_ordenada"]),
                            CantidadRecibida = Convert.ToDecimal(reader["cantidad_recibida"]),
                            CantidadFaltante = Convert.ToDecimal(reader["cantidad_faltante"]),
                            EstadoItem = reader["estado_item"]?.ToString() ?? string.Empty,
                            PorcentajeRecibido = Convert.ToDecimal(reader["porcentaje_recibido"]),
                            InvoicesAsociadas = reader["invoices_asociadas"]?.ToString() ?? string.Empty
                        });
                    }
                }

                // Calcular resumen
                if (result.Detalles.Any())
                {
                    result.Resumen = new ResumenFaltantesDto
                    {
                        TotalItemsOrdenados = result.Detalles.Count,
                        TotalCantidadOrdenada = result.Detalles.Sum(d => d.CantidadOrdenada),
                        TotalCantidadRecibida = result.Detalles.Sum(d => d.CantidadRecibida),
                        TotalCantidadFaltante = result.Detalles.Sum(d => d.CantidadFaltante),
                        ItemsPendientesCompletos = result.Detalles.Count(d => d.EstadoItem == "PENDIENTE_COMPLETO"),
                        ItemsPendientesParciales = result.Detalles.Count(d => d.EstadoItem == "PENDIENTE_PARCIAL"),
                        ItemsCompletos = result.Detalles.Count(d => d.EstadoItem == "COMPLETO")
                    };

                    result.Resumen.PorcentajeCompletitudGeneral = result.Resumen.TotalCantidadOrdenada > 0
                        ? Math.Round((result.Resumen.TotalCantidadRecibida * 100m / result.Resumen.TotalCantidadOrdenada), 2)
                        : 0;
                }
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener análisis de faltantes: {ex.Message}");
        }
    }

    [HttpGet("resumen-faltantes")]
    public async Task<IActionResult> GetResumenFaltantes([FromQuery] int? proveedorId = null)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var whereClause = proveedorId.HasValue ? "WHERE cot.proveedorid = @proveedorId" : "";
                var resumenQuery = $@"
                SELECT 
                    COUNT(*) AS total_items_ordenados,
                    SUM(ordenado.cantidad_ordenada) AS total_cantidad_ordenada,
                    SUM(COALESCE(recibido.cantidad_recibida, 0)) AS total_cantidad_recibida,
                    SUM(ordenado.cantidad_ordenada - COALESCE(recibido.cantidad_recibida, 0)) AS total_cantidad_faltante,
                    COUNT(CASE WHEN COALESCE(recibido.cantidad_recibida, 0) = 0 THEN 1 END) AS items_pendientes_completos,
                    COUNT(CASE WHEN ordenado.cantidad_ordenada > COALESCE(recibido.cantidad_recibida, 0) AND COALESCE(recibido.cantidad_recibida, 0) > 0 THEN 1 END) AS items_pendientes_parciales,
                    COUNT(CASE WHEN ordenado.cantidad_ordenada = COALESCE(recibido.cantidad_recibida, 0) THEN 1 END) AS items_completos
                FROM (
                    SELECT 
                        oc.orden_id,
                        doc.codigo,
                        SUM(doc.cantidad) AS cantidad_ordenada
                    FROM ordenescompra oc
                    JOIN detalleordencompra doc ON oc.orden_id = doc.orden_id
                    LEFT JOIN cotizaciones cot ON oc.idcotizacion = cot.cotizacionid
                    {whereClause}
                    GROUP BY oc.orden_id, doc.codigo
                ) ordenado
                LEFT JOIN (
                    SELECT
                        ib.ordenid,
                        dib.codigo,
                        SUM(dib.cantidad) AS cantidad_recibida
                    FROM invoicebl ib
                    JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid
                    GROUP BY ib.ordenid, dib.codigo
                ) recibido ON ordenado.codigo = recibido.codigo AND ordenado.orden_id = recibido.ordenid";

                var command = new NpgsqlCommand(resumenQuery, connection);
                if (proveedorId.HasValue)
                {
                    command.Parameters.AddWithValue("@proveedorId", proveedorId.Value);
                }

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        var resumen = new ResumenFaltantesDto
                        {
                            TotalItemsOrdenados = Convert.ToInt32(reader["total_items_ordenados"]),
                            TotalCantidadOrdenada = Convert.ToDecimal(reader["total_cantidad_ordenada"]),
                            TotalCantidadRecibida = Convert.ToDecimal(reader["total_cantidad_recibida"]),
                            TotalCantidadFaltante = Convert.ToDecimal(reader["total_cantidad_faltante"]),
                            ItemsPendientesCompletos = Convert.ToInt32(reader["items_pendientes_completos"]),
                            ItemsPendientesParciales = Convert.ToInt32(reader["items_pendientes_parciales"]),
                            ItemsCompletos = Convert.ToInt32(reader["items_completos"])
                        };

                        resumen.PorcentajeCompletitudGeneral = resumen.TotalCantidadOrdenada > 0
                            ? Math.Round((resumen.TotalCantidadRecibida * 100m / resumen.TotalCantidadOrdenada), 2)
                            : 0;

                        return Ok(resumen);
                    }
                }
            }

            return NotFound("No se encontraron datos para generar el resumen.");
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener resumen de faltantes: {ex.Message}");
        }
    }

    [HttpGet("faltantes-por-orden/{ordenId}")]
    public async Task<IActionResult> GetFaltantesPorOrden(int ordenId)
    {
        try
        {
            var result = new List<FaltantesAnalysisDto>();

            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT
                    ordenado.orden_id AS ordenid,
                    ordenado.invoicen AS orden_invoicen,
                    ordenado.codigo,
                    ordenado.descripcion,
                    ordenado.cantidad_ordenada,
                    COALESCE(recibido.cantidad_recibida, 0) AS cantidad_recibida,
                    GREATEST(ordenado.cantidad_ordenada - COALESCE(recibido.cantidad_recibida, 0), 0) AS cantidad_faltante,
                    GREATEST(COALESCE(recibido.cantidad_recibida, 0) - ordenado.cantidad_ordenada, 0) AS cantidad_excedente,
                    CASE 
                        WHEN COALESCE(recibido.cantidad_recibida, 0) = 0 THEN 'PENDIENTE_COMPLETO'
                        WHEN ordenado.cantidad_ordenada > COALESCE(recibido.cantidad_recibida, 0) THEN 'PENDIENTE_PARCIAL'
                        WHEN ordenado.cantidad_ordenada = COALESCE(recibido.cantidad_recibida, 0) THEN 'COMPLETO'
                        WHEN ordenado.cantidad_ordenada < COALESCE(recibido.cantidad_recibida, 0) THEN 'EXCEDENTE'
                        ELSE 'REVISAR'
                    END AS estado_item,
                    CASE 
                        WHEN ordenado.cantidad_ordenada > 0 
                        THEN ROUND((COALESCE(recibido.cantidad_recibida, 0) * 100.0 / ordenado.cantidad_ordenada), 2)
                        ELSE 0 
                    END AS porcentaje_recibido,
                    COALESCE(recibido.invoices_asociadas, '') AS invoices_asociadas
                FROM (
                    SELECT 
                        oc.orden_id,
                        oc.invoicen,
                        doc.codigo,
                        doc.descripcion,
                        SUM(doc.cantidad) AS cantidad_ordenada
                    FROM ordenescompra oc
                    JOIN detalleordencompra doc ON oc.orden_id = doc.orden_id
                    WHERE oc.orden_id = @ordenId
                    GROUP BY oc.orden_id, oc.invoicen, doc.codigo, doc.descripcion
                ) ordenado
                LEFT JOIN (
                    SELECT
                        dib.codigo,
                        SUM(dib.cantidad) AS cantidad_recibida,
                        STRING_AGG(DISTINCT ib.invoicebl, ', ') AS invoices_asociadas
                    FROM invoicebl ib
                    JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid
                    WHERE ib.ordenid = @ordenId
                    GROUP BY dib.codigo
                ) recibido ON ordenado.codigo = recibido.codigo
                ORDER BY 
                    CASE 
                        WHEN ordenado.cantidad_ordenada > COALESCE(recibido.cantidad_recibida, 0) THEN 1  -- Faltantes primero
                        WHEN ordenado.cantidad_ordenada = COALESCE(recibido.cantidad_recibida, 0) THEN 2  -- Completos después
                        ELSE 3  -- Excedentes al final
                    END,
                    (ordenado.cantidad_ordenada - COALESCE(recibido.cantidad_recibida, 0)) DESC,
                    ordenado.codigo", connection);

                command.Parameters.AddWithValue("@ordenId", ordenId);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new FaltantesAnalysisDto
                        {
                            OrdenId = Convert.ToInt32(reader["ordenid"]),
                            OrdenInvoicen = reader["orden_invoicen"]?.ToString() ?? string.Empty,
                            Codigo = reader["codigo"]?.ToString() ?? string.Empty,
                            Descripcion = reader["descripcion"]?.ToString() ?? string.Empty,
                            CantidadOrdenada = Convert.ToDecimal(reader["cantidad_ordenada"]),
                            CantidadRecibida = Convert.ToDecimal(reader["cantidad_recibida"]),
                            CantidadFaltante = Convert.ToDecimal(reader["cantidad_faltante"]),
                            EstadoItem = reader["estado_item"]?.ToString() ?? string.Empty,
                            PorcentajeRecibido = Convert.ToDecimal(reader["porcentaje_recibido"]),
                            InvoicesAsociadas = reader["invoices_asociadas"]?.ToString() ?? string.Empty
                        });
                    }
                }
            }

            if (!result.Any())
            {
                return NotFound($"No se encontraron datos para la orden ID: {ordenId}");
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener faltantes por orden: {ex.Message}");
        }
    }

}

// Modelos
public class ProveedorUsuario
{
    public int id { get; set; }
    public int id_proveedor { get; set; }
    public int id_usuario { get; set; }
    public string nombre { get; set; }
    public DateTime fecha { get; set; }
}

public class ProveedorUsuarioDto
{
    public int IdProveedor { get; set; }
    public int IdUsuario { get; set; }
    public string Nombre { get; set; }
}
