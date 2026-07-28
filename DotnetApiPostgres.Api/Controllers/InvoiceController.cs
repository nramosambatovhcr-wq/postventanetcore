using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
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
using Microsoft.AspNetCore.Mvc;
 
using Npgsql;
using System.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using NpgsqlTypes;
using Oracle.ManagedDataAccess.Client;
using Microsoft.EntityFrameworkCore;
using Dapper;
using ClosedXML.Excel;


[Route("api/[controller]")]
[ApiController]

public class InvoiceController : ControllerBase
{
    private readonly string _connectionString;
    private readonly string _oraclePedidosConnectionString;

    public InvoiceController(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta 'DefaultConnection' en ConnectionStrings");
        _oraclePedidosConnectionString = configuration.GetConnectionString("OraclePedidos")
            ?? throw new InvalidOperationException("Falta 'OraclePedidos' en ConnectionStrings");
    }

    // GET: api/invoice
    [HttpGet]
    public async Task<IActionResult> GetData()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                var command = new NpgsqlCommand(@"
                    SELECT a.*, b.*, pro.*, usu.*
                    FROM ordenescompra a 
                    INNER JOIN cotizaciones b ON a.idcotizacion = b.cotizacionid 
                    LEFT JOIN proveedores pro ON b.proveedorid = pro.proveedor_id
                    LEFT JOIN usuarios usu ON b.usuario = usu.id
                    WHERE a.estado != 'liquidado' 
                    ORDER BY a.orden_id DESC", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var ordenId = Convert.ToInt32(reader["orden_id"]);
                        var row = new Dictionary<string, object>
                        {
                            { "ordenid",   ordenId },
                            { "invoice",   reader["invoicen"] },
                            { "idcot",     reader["idcotizacion"] },
                            { "estado",    reader["estado"] },
                            { "cot",       reader["codigocot"] },
                            { "userid",    reader["usuario"] },
                            { "usuario",   reader["nombre_usuario"] },
                            { "proveedor", reader["nombre"] },
                        };
                        result.Add(row);
                    }
                }

                foreach (var row in result)
                {
                    var ordenId = Convert.ToInt32(row["ordenid"]);
                    var resumen = await GetOrdenResumen(connection, ordenId);
                    row.Add("resumen", resumen);
                    var invoicesBL = await GetInvoicesBL(connection, ordenId);
                    row.Add("invoicesBL", invoicesBL);
                    var bls = await GetBLs(connection, ordenId);
                    row.Add("bls", bls);
                }
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error: {ex.Message}");
        }
    }

    public class BajaItemRequest
    {
        public int DetalleId { get; set; }
        public int CantidadBaja { get; set; }
        public decimal? FobUnitario { get; set; } // opcional: si no viene, usa precio_unitario
        public string? Motivo { get; set; }
        public int IdUsuario { get; set; }
    }

    // POST: api/invoice/dar-de-baja
    [HttpPost("dar-de-baja")]
    public async Task<IActionResult> DarDeBaja([FromBody] List<BajaItemRequest> items)
    {
        if (items == null || items.Count == 0)
            return BadRequest("No se enviaron items para dar de baja.");

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        var resultados = new List<object>();

        try
        {
            foreach (var item in items)
            {
                if (item.CantidadBaja <= 0)
                    throw new InvalidOperationException(
                        $"Detalle {item.DetalleId}: la cantidad a dar de baja debe ser mayor a 0.");

                // 1) Detalle + datos de la orden (bloqueo la fila del detalle)
                const string selSql = @"
                SELECT d.orden_id, d.producto_id, d.codigo, d.equivalent_code,
                       d.codigovhcr, d.descripcion, d.chino, d.cantidad,
                       d.precio_unitario, d.subtotal, d.impuesto,
                       o.invoicen, o.idproveedor, o.idcotizacion
                FROM detalleordencompra d
                JOIN ordenescompra o ON o.orden_id = d.orden_id
                WHERE d.detalle_id = @id
                FOR UPDATE OF d;";

                int ordenId, idCotizacion;
                int? productoId, idProveedor;
                int cantidadActual;
                string codigo, equivalentCode, codigovhcr, descripcion, chino, invoicen;
                decimal precioUnitario, subtotalActual, impuestoActual;

                using (var sel = new NpgsqlCommand(selSql, connection, transaction))
                {
                    sel.Parameters.AddWithValue("@id", item.DetalleId);
                    using var r = await sel.ExecuteReaderAsync();
                    if (!await r.ReadAsync())
                        throw new InvalidOperationException($"No existe el detalle {item.DetalleId}.");

                    ordenId = r.GetInt32(r.GetOrdinal("orden_id"));
                    productoId = r.IsDBNull(r.GetOrdinal("producto_id")) ? (int?)null : r.GetInt32(r.GetOrdinal("producto_id"));
                    codigo = r.IsDBNull(r.GetOrdinal("codigo")) ? null : r.GetString(r.GetOrdinal("codigo"));
                    equivalentCode = r.IsDBNull(r.GetOrdinal("equivalent_code")) ? null : r.GetString(r.GetOrdinal("equivalent_code"));
                    codigovhcr = r.IsDBNull(r.GetOrdinal("codigovhcr")) ? null : r.GetString(r.GetOrdinal("codigovhcr"));
                    descripcion = r.IsDBNull(r.GetOrdinal("descripcion")) ? null : r.GetString(r.GetOrdinal("descripcion"));
                    chino = r.IsDBNull(r.GetOrdinal("chino")) ? null : r.GetString(r.GetOrdinal("chino"));
                    cantidadActual = r.GetInt32(r.GetOrdinal("cantidad"));
                    precioUnitario = r.GetDecimal(r.GetOrdinal("precio_unitario"));
                    subtotalActual = r.IsDBNull(r.GetOrdinal("subtotal")) ? precioUnitario * cantidadActual : r.GetDecimal(r.GetOrdinal("subtotal"));
                    impuestoActual = r.IsDBNull(r.GetOrdinal("impuesto")) ? 0m : r.GetDecimal(r.GetOrdinal("impuesto"));
                    invoicen = r.IsDBNull(r.GetOrdinal("invoicen")) ? null : r.GetString(r.GetOrdinal("invoicen"));
                    idProveedor = r.IsDBNull(r.GetOrdinal("idproveedor")) ? (int?)null : r.GetInt32(r.GetOrdinal("idproveedor"));
                    idCotizacion = r.GetInt32(r.GetOrdinal("idcotizacion"));
                }

                if (item.CantidadBaja > cantidadActual)
                    throw new InvalidOperationException(
                        $"Detalle {item.DetalleId}: no puedes dar de baja {item.CantidadBaja}, solo hay {cantidadActual}.");

                var fobUnit = item.FobUnitario ?? precioUnitario;
                var valorFobBaja = fobUnit * item.CantidadBaja;
                var subtotalBaja = precioUnitario * item.CantidadBaja;
                var cantidadRestante = cantidadActual - item.CantidadBaja;

                // 2) Snapshot en bajas_detalle_orden
                const string insSql = @"
                INSERT INTO bajas_detalle_orden
                    (detalle_id, orden_id, invoicen, idproveedor, idcotizacion,
                     producto_id, codigo, equivalent_code, codigovhcr, descripcion, chino,
                     cantidad_anterior, cantidad_baja, cantidad_restante,
                     precio_unitario, fob_unitario, valor_fob_baja, subtotal_baja,
                     motivo, idusuario)
                VALUES
                    (@detalle_id, @orden_id, @invoicen, @idproveedor, @idcotizacion,
                     @producto_id, @codigo, @equivalent_code, @codigovhcr, @descripcion, @chino,
                     @cant_ant, @cant_baja, @cant_rest,
                     @precio, @fob, @valor_fob, @subtotal_baja,
                     @motivo, @idusuario)
                RETURNING baja_id;";

                int bajaId;
                using (var ins = new NpgsqlCommand(insSql, connection, transaction))
                {
                    ins.Parameters.AddWithValue("@detalle_id", item.DetalleId);
                    ins.Parameters.AddWithValue("@orden_id", ordenId);
                    ins.Parameters.AddWithValue("@invoicen", (object)invoicen ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@idproveedor", (object)idProveedor ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@idcotizacion", idCotizacion);
                    ins.Parameters.AddWithValue("@producto_id", (object)productoId ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@codigo", (object)codigo ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@equivalent_code", (object)equivalentCode ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@codigovhcr", (object)codigovhcr ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@descripcion", (object)descripcion ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@chino", (object)chino ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@cant_ant", cantidadActual);
                    ins.Parameters.AddWithValue("@cant_baja", item.CantidadBaja);
                    ins.Parameters.AddWithValue("@cant_rest", cantidadRestante);
                    ins.Parameters.AddWithValue("@precio", precioUnitario);
                    ins.Parameters.AddWithValue("@fob", fobUnit);
                    ins.Parameters.AddWithValue("@valor_fob", valorFobBaja);
                    ins.Parameters.AddWithValue("@subtotal_baja", subtotalBaja);
                    ins.Parameters.AddWithValue("@motivo", (object)item.Motivo ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@idusuario", item.IdUsuario);
                    bajaId = Convert.ToInt32(await ins.ExecuteScalarAsync());
                }

                // 3) Actualizar el detalle (o borrarlo si queda en 0)
                if (cantidadRestante == 0)
                {
                    var del = new NpgsqlCommand("DELETE FROM detalleordencompra WHERE detalle_id = @id;", connection, transaction);
                    del.Parameters.AddWithValue("@id", item.DetalleId);
                    await del.ExecuteNonQueryAsync();
                }
                else
                {
                    var tasa = subtotalActual > 0 ? impuestoActual / subtotalActual : 0m;
                    var nuevoSubtotal = precioUnitario * cantidadRestante;
                    var nuevoImpuesto = Math.Round(nuevoSubtotal * tasa, 2);
                    var nuevoTotal = nuevoSubtotal + nuevoImpuesto;

                    var upd = new NpgsqlCommand(@"
                    UPDATE detalleordencompra
                    SET cantidad = @cant, subtotal = @subtotal, impuesto = @impuesto, total = @total
                    WHERE detalle_id = @id;", connection, transaction);
                    upd.Parameters.AddWithValue("@cant", cantidadRestante);
                    upd.Parameters.AddWithValue("@subtotal", nuevoSubtotal);
                    upd.Parameters.AddWithValue("@impuesto", nuevoImpuesto);
                    upd.Parameters.AddWithValue("@total", nuevoTotal);
                    upd.Parameters.AddWithValue("@id", item.DetalleId);
                    await upd.ExecuteNonQueryAsync();
                }

                resultados.Add(new
                {
                    bajaId,
                    detalleId = item.DetalleId,
                    cantidadBaja = item.CantidadBaja,
                    cantidadRestante,
                    valorFobBaja,
                    eliminado = cantidadRestante == 0
                });
            }

            await transaction.CommitAsync();
            return Ok(new { ok = true, bajas = resultados });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return BadRequest($"Error al dar de baja: {ex.Message}");
        }
    }

    private async Task<List<object>> GetInvoicesBL(NpgsqlConnection connection, int ordenId)
    {
        var lista = new List<object>();
        try
        {
            var cmd = new NpgsqlCommand(@"
                SELECT
                    ibl.id, ibl.ordenid, ibl.invoicebl, ibl.bl,
                    ibl.contenedor, ibl.liquidacion, ibl.estado, ibl.idbl,
                    COUNT(dib.id)                          AS total_items,
                    COALESCE(SUM(dib.cantidad), 0)         AS total_cantidad,
                    COALESCE(SUM(dib.total), 0)            AS total_monto
                FROM invoicebl ibl
                LEFT JOIN detalleinvoicebl dib ON dib.invoiceblid = ibl.id
                WHERE ibl.ordenid = @ordenId
                GROUP BY ibl.id, ibl.ordenid, ibl.invoicebl, ibl.bl,
                         ibl.contenedor, ibl.liquidacion, ibl.estado, ibl.idbl
                ORDER BY ibl.id", connection);
            cmd.Parameters.AddWithValue("@ordenId", ordenId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new
                {
                    id = reader["id"] != DBNull.Value ? Convert.ToInt32(reader["id"]) : 0,
                    ordenid = ordenId,
                    invoicebl = reader["invoicebl"]?.ToString() ?? string.Empty,
                    bl = reader["bl"]?.ToString() ?? string.Empty,
                    contenedor = reader["contenedor"]?.ToString() ?? string.Empty,
                    liquidacion = reader["liquidacion"]?.ToString() ?? string.Empty,
                    estado = reader["estado"]?.ToString() ?? string.Empty,
                    idbl = reader["idbl"] != DBNull.Value ? Convert.ToInt32(reader["idbl"]) : (int?)null,
                    totalItems = Convert.ToInt32(reader["total_items"]),
                    totalCantidad = Convert.ToInt64(reader["total_cantidad"]),
                    totalMonto = Convert.ToDecimal(reader["total_monto"])
                });
            }
        }
        catch (Exception ex) { Console.WriteLine($"Error GetInvoicesBL orden {ordenId}: {ex.Message}"); }
        return lista;
    }

    private async Task<List<object>> GetBLs(NpgsqlConnection connection, int ordenId)
    {
        var lista = new List<object>();
        try
        {
            var cmd = new NpgsqlCommand(@"
                SELECT DISTINCT b.id, b.nombre, b.estado, b.sc, b.contenedores
                FROM bl b
                INNER JOIN invoicebl ibl ON ibl.idbl = b.id
                WHERE ibl.ordenid = @ordenId
                ORDER BY b.id", connection);
            cmd.Parameters.AddWithValue("@ordenId", ordenId);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new
                {
                    id = reader["id"] != DBNull.Value ? Convert.ToInt32(reader["id"]) : 0,
                    nombre = reader["nombre"]?.ToString() ?? string.Empty,
                    estado = reader["estado"]?.ToString() ?? string.Empty,
                    sc = reader["sc"]?.ToString() ?? string.Empty,
                    contenedores = reader["contenedores"] != DBNull.Value
                                    ? Convert.ToInt32(reader["contenedores"]) : (int?)null
                });
            }
        }
        catch (Exception ex) { Console.WriteLine($"Error GetBLs orden {ordenId}: {ex.Message}"); }
        return lista;
    }

    private async Task<object> GetOrdenResumen(NpgsqlConnection connection, int ordenId)
    {
        try
        {
            List<OrdenDetalleDto> detalles = new List<OrdenDetalleDto>();

            var commandOrden = new NpgsqlCommand(@"
                SELECT oc.orden_id AS ordenid, oc.invoicen AS orden_invoicen,
                       doc.codigo, doc.descripcion, doc.cantidad AS cantidad_solicitada,
                       ROW_NUMBER() OVER (PARTITION BY doc.codigo ORDER BY doc.codigo) AS linea_numero
                FROM ordenescompra oc
                INNER JOIN detalleordencompra doc ON oc.orden_id = doc.orden_id
                WHERE oc.orden_id = @ordenId
                ORDER BY doc.codigo", connection);
            commandOrden.Parameters.AddWithValue("@ordenId", ordenId);

            var ordenDetalles = new List<(int ordenId, string ordenInvoicen, string codigo, string descripcion, int cantidadSolicitada, int lineaNumero)>();
            using (var reader = await commandOrden.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    ordenDetalles.Add((
                        ordenId: reader["ordenid"] != DBNull.Value ? Convert.ToInt32(reader["ordenid"]) : 0,
                        ordenInvoicen: reader["orden_invoicen"]?.ToString() ?? string.Empty,
                        codigo: reader["codigo"]?.ToString() ?? string.Empty,
                        descripcion: reader["descripcion"]?.ToString() ?? string.Empty,
                        cantidadSolicitada: reader["cantidad_solicitada"] != DBNull.Value ? Convert.ToInt32(reader["cantidad_solicitada"]) : 0,
                        lineaNumero: reader["linea_numero"] != DBNull.Value ? Convert.ToInt32(reader["linea_numero"]) : 1
                    ));
                }
            }

            var commandInvoices = new NpgsqlCommand(@"
                SELECT ib.invoicebl, dib.codigo, SUM(dib.cantidad) AS cantidad_facturada
                FROM invoicebl ib
                INNER JOIN detalleinvoicebl dib ON ib.id = dib.invoiceblid
                WHERE ib.ordenid = @ordenId
                GROUP BY ib.invoicebl, dib.codigo
                ORDER BY ib.invoicebl, dib.codigo", connection);
            commandInvoices.Parameters.AddWithValue("@ordenId", ordenId);

            var invoicesData = new Dictionary<string, Dictionary<string, int>>();
            var invoicesPorCodigo = new Dictionary<string, List<string>>();

            using (var reader = await commandInvoices.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var invoice = reader["invoicebl"]?.ToString() ?? string.Empty;
                    var codigo = reader["codigo"]?.ToString() ?? string.Empty;
                    var cantidad = reader["cantidad_facturada"] != DBNull.Value ? Convert.ToInt32(reader["cantidad_facturada"]) : 0;

                    if (!invoicesData.ContainsKey(invoice))
                        invoicesData[invoice] = new Dictionary<string, int>();
                    invoicesData[invoice][codigo] = cantidad;

                    if (!invoicesPorCodigo.ContainsKey(codigo))
                        invoicesPorCodigo[codigo] = new List<string>();
                    if (!invoicesPorCodigo[codigo].Contains(invoice))
                        invoicesPorCodigo[codigo].Add(invoice);
                }
            }

            foreach (var detalle in ordenDetalles)
            {
                var cantidadFacturada = 0;
                var invoicesAsociadas = new List<string>();
                var origenDatos = "ORDEN_COMPRA";

                if (invoicesPorCodigo.ContainsKey(detalle.codigo))
                {
                    var lineasMismoCodigo = ordenDetalles.Where(x => x.codigo == detalle.codigo).ToList();
                    var totalSolicitadoCodigo = lineasMismoCodigo.Sum(x => x.cantidadSolicitada);
                    var proporcion = totalSolicitadoCodigo > 0
                        ? (double)detalle.cantidadSolicitada / totalSolicitadoCodigo : 0;

                    var totalFacturadoCodigo = 0;
                    foreach (var invoice in invoicesPorCodigo[detalle.codigo])
                    {
                        if (invoicesData.ContainsKey(invoice) && invoicesData[invoice].ContainsKey(detalle.codigo))
                        {
                            totalFacturadoCodigo += invoicesData[invoice][detalle.codigo];
                            invoicesAsociadas.Add(invoice);
                        }
                    }

                    cantidadFacturada = (int)Math.Round(totalFacturadoCodigo * proporcion);
                    origenDatos = "AMBOS";
                }

                detalles.Add(new OrdenDetalleDto
                {
                    OrdenId = detalle.ordenId,
                    OrdenInvoicen = detalle.ordenInvoicen,
                    Codigo = detalle.codigo,
                    Descripcion = detalle.descripcion,
                    CantidadSolicitada = detalle.cantidadSolicitada,
                    CantidadFacturada = cantidadFacturada,
                    InvoicesAsociadas = string.Join(", ", invoicesAsociadas.Distinct().OrderBy(x => x)),
                    OrigenDatos = origenDatos
                });
            }

            if (detalles.Count == 0)
                return new
                {
                    totalItems = 0,
                    totalSolicitado = 0,
                    totalFacturado = 0,
                    porcentajeCumplimiento = 0.0,
                    estadoOrden = "SIN_DATOS",
                    itemsPendientes = 0,
                    itemsCompletos = 0,
                    itemsSobrefacturados = 0,
                    invoicesAsociadas = new List<string>()
                };

            var totalSolicitado = detalles.Sum(x => x.CantidadSolicitada);
            var totalFacturado = detalles.Sum(x => x.CantidadFacturada);
            var porcentajeCumplimiento = totalSolicitado > 0
                ? Math.Round((double)totalFacturado / totalSolicitado * 100, 2) : 0;
            var estadoOrden = porcentajeCumplimiento >= 100 ? "COMPLETA"
                            : porcentajeCumplimiento > 0 ? "PARCIAL" : "PENDIENTE";

            return new
            {
                totalItems = detalles.Count,
                totalSolicitado,
                totalFacturado,
                porcentajeCumplimiento,
                estadoOrden,
                itemsPendientes = detalles.Count(x => x.CantidadSolicitada > x.CantidadFacturada),
                itemsCompletos = detalles.Count(x => x.CantidadSolicitada <= x.CantidadFacturada && x.CantidadSolicitada > 0),
                itemsSobrefacturados = detalles.Count(x => x.CantidadFacturada > x.CantidadSolicitada),
                invoicesAsociadas = detalles
                    .Where(x => !string.IsNullOrEmpty(x.InvoicesAsociadas))
                    .SelectMany(x => x.InvoicesAsociadas.Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
                    .Distinct().OrderBy(x => x).ToList()
            };
        }
        catch (Exception ex)
        {
            return new
            {
                error = $"Error al obtener resumen: {ex.Message}",
                totalItems = 0,
                totalSolicitado = 0,
                totalFacturado = 0,
                porcentajeCumplimiento = 0.0,
                estadoOrden = "ERROR",
                itemsPendientes = 0,
                itemsCompletos = 0,
                itemsSobrefacturados = 0,
                invoicesAsociadas = new List<string>()
            };
        }
    }

    public class OrdenDetalleDto
    {
        public int OrdenId { get; set; }
        public string OrdenInvoicen { get; set; }
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public int CantidadSolicitada { get; set; }
        public int CantidadFacturada { get; set; }
        public string InvoicesAsociadas { get; set; }
        public string OrigenDatos { get; set; }
    }

    // GET: api/invoice/user/{userId}
    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetDataByUser(int userId)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
            SELECT a.*, b.*, pro.*, usu.*,
                   (SELECT COALESCE(SUM(doc.precio_unitario * doc.cantidad), 0)
                    FROM detalleordencompra doc
                    WHERE doc.orden_id = a.orden_id) AS valor_orden
            FROM ordenescompra a 
            INNER JOIN cotizaciones b ON a.idcotizacion = b.cotizacionid 
            LEFT JOIN proveedores pro ON b.proveedorid = pro.proveedor_id
            LEFT JOIN usuarios usu ON b.usuario = usu.id
            WHERE a.estado != 'liquidado' AND b.usuario = @userId 
            ORDER BY a.orden_id DESC", connection);
                command.Parameters.AddWithValue("@userId", userId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                    {
                        { "ordenid",    Convert.ToInt32(reader["orden_id"]) },
                        { "invoice",    reader["invoicen"] },
                        { "idcot",      reader["idcotizacion"] },
                        { "estado",     reader["estado"] },
                        { "cot",        reader["codigocot"] },
                        { "userid",     reader["usuario"] },
                        { "usuario",    reader["nombre_usuario"] },
                        { "proveedor",  reader["nombre"] },
                        { "valorOrden", Convert.ToDecimal(reader["valor_orden"]) },
                    };
                        result.Add(row);
                    }
                }
                foreach (var row in result)
                {
                    var ordenId = Convert.ToInt32(row["ordenid"]);
                    row.Add("resumen", await GetOrdenResumen(connection, ordenId));
                    row.Add("invoicesBL", await GetInvoicesBL(connection, ordenId));
                    row.Add("bls", await GetBLs(connection, ordenId));
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    // ════════════════════════════════════════════════════════════════════════════
    //  HISTÓRICO DE BAJAS — pega estos métodos dentro de InvoiceController
    //  (junto a DarDeBaja). Usan _connectionString como el resto del controller.
    // ════════════════════════════════════════════════════════════════════════════

    // GET: api/invoice/bajas/usuario/{idUsuario}
    // Lista global de bajas registradas por un usuario.
    [HttpGet("bajas/usuario/{idUsuario}")]
    public async Task<IActionResult> GetBajasPorUsuario(int idUsuario)
    {
        var lista = new List<object>();
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
            SELECT b.baja_id, b.detalle_id, b.orden_id, b.invoicen, b.idproveedor,
                   b.idcotizacion, b.producto_id, b.codigo, b.equivalent_code, b.codigovhcr,
                   b.descripcion, b.chino, b.cantidad_anterior, b.cantidad_baja,
                   b.cantidad_restante, b.precio_unitario, b.fob_unitario, b.valor_fob_baja,
                   b.subtotal_baja, b.motivo, b.idusuario, b.fecha_baja,
                   pro.nombre AS proveedor_nombre,
                   usu.nombre_usuario AS usuario_nombre
            FROM bajas_detalle_orden b
            LEFT JOIN proveedores pro ON b.idproveedor = pro.proveedor_id
            LEFT JOIN usuarios usu   ON b.idusuario   = usu.id
            WHERE b.idusuario = @idUsuario
            ORDER BY b.fecha_baja DESC, b.baja_id DESC;";

            using var cmd = new NpgsqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@idUsuario", idUsuario);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lista.Add(new
                {
                    bajaId = reader.GetInt32(reader.GetOrdinal("baja_id")),
                    detalleId = reader.IsDBNull(reader.GetOrdinal("detalle_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("detalle_id")),
                    ordenId = reader.GetInt32(reader.GetOrdinal("orden_id")),
                    invoicen = reader.IsDBNull(reader.GetOrdinal("invoicen")) ? "" : reader.GetString(reader.GetOrdinal("invoicen")),
                    idProveedor = reader.IsDBNull(reader.GetOrdinal("idproveedor")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("idproveedor")),
                    proveedor = reader.IsDBNull(reader.GetOrdinal("proveedor_nombre")) ? "" : reader.GetString(reader.GetOrdinal("proveedor_nombre")),
                    idCotizacion = reader.IsDBNull(reader.GetOrdinal("idcotizacion")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("idcotizacion")),
                    productoId = reader.IsDBNull(reader.GetOrdinal("producto_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("producto_id")),
                    codigo = reader.IsDBNull(reader.GetOrdinal("codigo")) ? "" : reader.GetString(reader.GetOrdinal("codigo")),
                    equivalentCode = reader.IsDBNull(reader.GetOrdinal("equivalent_code")) ? "" : reader.GetString(reader.GetOrdinal("equivalent_code")),
                    codigoVhcr = reader.IsDBNull(reader.GetOrdinal("codigovhcr")) ? "" : reader.GetString(reader.GetOrdinal("codigovhcr")),
                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? "" : reader.GetString(reader.GetOrdinal("descripcion")),
                    chino = reader.IsDBNull(reader.GetOrdinal("chino")) ? "" : reader.GetString(reader.GetOrdinal("chino")),
                    cantidadAnterior = reader.GetInt32(reader.GetOrdinal("cantidad_anterior")),
                    cantidadBaja = reader.GetInt32(reader.GetOrdinal("cantidad_baja")),
                    cantidadRestante = reader.GetInt32(reader.GetOrdinal("cantidad_restante")),
                    precioUnitario = reader.IsDBNull(reader.GetOrdinal("precio_unitario")) ? 0m : reader.GetDecimal(reader.GetOrdinal("precio_unitario")),
                    fobUnitario = reader.IsDBNull(reader.GetOrdinal("fob_unitario")) ? 0m : reader.GetDecimal(reader.GetOrdinal("fob_unitario")),
                    valorFobBaja = reader.IsDBNull(reader.GetOrdinal("valor_fob_baja")) ? 0m : reader.GetDecimal(reader.GetOrdinal("valor_fob_baja")),
                    subtotalBaja = reader.IsDBNull(reader.GetOrdinal("subtotal_baja")) ? 0m : reader.GetDecimal(reader.GetOrdinal("subtotal_baja")),
                    motivo = reader.IsDBNull(reader.GetOrdinal("motivo")) ? "" : reader.GetString(reader.GetOrdinal("motivo")),
                    idUsuario = reader.IsDBNull(reader.GetOrdinal("idusuario")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("idusuario")),
                    usuario = reader.IsDBNull(reader.GetOrdinal("usuario_nombre")) ? "" : reader.GetString(reader.GetOrdinal("usuario_nombre")),
                    fechaBaja = reader.GetDateTime(reader.GetOrdinal("fecha_baja"))
                });
            }

            return Ok(lista);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener el histórico de bajas: {ex.Message}");
        }
    }

    // GET: api/invoice/bajas   (todas, opcional para admin)
    [HttpGet("bajas")]
    public async Task<IActionResult> GetTodasLasBajas()
    {
        var lista = new List<object>();
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
            SELECT b.baja_id, b.detalle_id, b.orden_id, b.invoicen, b.codigo,
                   b.descripcion, b.cantidad_anterior, b.cantidad_baja, b.cantidad_restante,
                   b.fob_unitario, b.valor_fob_baja, b.motivo, b.idusuario, b.fecha_baja,
                   pro.nombre AS proveedor_nombre, usu.nombre_usuario AS usuario_nombre
            FROM bajas_detalle_orden b
            LEFT JOIN proveedores pro ON b.idproveedor = pro.proveedor_id
            LEFT JOIN usuarios usu   ON b.idusuario   = usu.id
            ORDER BY b.fecha_baja DESC, b.baja_id DESC;";

            using var cmd = new NpgsqlCommand(sql, connection);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(new
                {
                    bajaId = reader.GetInt32(reader.GetOrdinal("baja_id")),
                    detalleId = reader.IsDBNull(reader.GetOrdinal("detalle_id")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("detalle_id")),
                    ordenId = reader.GetInt32(reader.GetOrdinal("orden_id")),
                    invoicen = reader.IsDBNull(reader.GetOrdinal("invoicen")) ? "" : reader.GetString(reader.GetOrdinal("invoicen")),
                    codigo = reader.IsDBNull(reader.GetOrdinal("codigo")) ? "" : reader.GetString(reader.GetOrdinal("codigo")),
                    descripcion = reader.IsDBNull(reader.GetOrdinal("descripcion")) ? "" : reader.GetString(reader.GetOrdinal("descripcion")),
                    cantidadAnterior = reader.GetInt32(reader.GetOrdinal("cantidad_anterior")),
                    cantidadBaja = reader.GetInt32(reader.GetOrdinal("cantidad_baja")),
                    cantidadRestante = reader.GetInt32(reader.GetOrdinal("cantidad_restante")),
                    fobUnitario = reader.IsDBNull(reader.GetOrdinal("fob_unitario")) ? 0m : reader.GetDecimal(reader.GetOrdinal("fob_unitario")),
                    valorFobBaja = reader.IsDBNull(reader.GetOrdinal("valor_fob_baja")) ? 0m : reader.GetDecimal(reader.GetOrdinal("valor_fob_baja")),
                    motivo = reader.IsDBNull(reader.GetOrdinal("motivo")) ? "" : reader.GetString(reader.GetOrdinal("motivo")),
                    idUsuario = reader.IsDBNull(reader.GetOrdinal("idusuario")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("idusuario")),
                    usuario = reader.IsDBNull(reader.GetOrdinal("usuario_nombre")) ? "" : reader.GetString(reader.GetOrdinal("usuario_nombre")),
                    fechaBaja = reader.GetDateTime(reader.GetOrdinal("fecha_baja"))
                });
            }
            return Ok(lista);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al obtener bajas: {ex.Message}");
        }
    }

    // POST: api/invoice/bajas/{bajaId}/revertir
    // Devuelve la cantidad dada de baja al detalle. Si el detalle fue eliminado
    // (baja total), lo recrea desde el snapshot. Luego borra el registro de baja.
    [HttpPost("bajas/{bajaId}/revertir")]
    public async Task<IActionResult> RevertirBaja(int bajaId)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // 1) Leer y bloquear el registro de baja
            const string selBaja = @"
            SELECT detalle_id, orden_id, producto_id, codigo, equivalent_code, codigovhcr,
                   descripcion, chino, cantidad_baja, precio_unitario
            FROM bajas_detalle_orden
            WHERE baja_id = @id
            FOR UPDATE;";

            int ordenId, cantidadBaja;
            int? detalleId, productoId;
            string codigo, equivalentCode, codigovhcr, descripcion, chino;
            decimal precioUnitario;

            using (var cmd = new NpgsqlCommand(selBaja, connection, transaction))
            {
                cmd.Parameters.AddWithValue("@id", bajaId);
                using var r = await cmd.ExecuteReaderAsync();
                if (!await r.ReadAsync())
                    return NotFound($"No existe la baja #{bajaId}.");

                detalleId = r.IsDBNull(0) ? (int?)null : r.GetInt32(0);
                ordenId = r.GetInt32(1);
                productoId = r.IsDBNull(2) ? (int?)null : r.GetInt32(2);
                codigo = r.IsDBNull(3) ? null : r.GetString(3);
                equivalentCode = r.IsDBNull(4) ? null : r.GetString(4);
                codigovhcr = r.IsDBNull(5) ? null : r.GetString(5);
                descripcion = r.IsDBNull(6) ? null : r.GetString(6);
                chino = r.IsDBNull(7) ? null : r.GetString(7);
                cantidadBaja = r.GetInt32(8);
                precioUnitario = r.IsDBNull(9) ? 0m : r.GetDecimal(9);
            }

            // 2) ¿El detalle sigue existiendo?
            bool detalleExiste = false;
            if (detalleId.HasValue)
            {
                using var chk = new NpgsqlCommand(
                    "SELECT 1 FROM detalleordencompra WHERE detalle_id = @id AND orden_id = @oid;",
                    connection, transaction);
                chk.Parameters.AddWithValue("@id", detalleId.Value);
                chk.Parameters.AddWithValue("@oid", ordenId);
                detalleExiste = (await chk.ExecuteScalarAsync()) != null;
            }

            int detalleFinal;

            if (detalleExiste)
            {
                // 3a) Baja parcial → devolver la cantidad y recalcular montos
                const string upd = @"
                UPDATE detalleordencompra
                SET cantidad = cantidad + @cant,
                    subtotal = (cantidad + @cant) * precio_unitario,
                    impuesto = (cantidad + @cant) * precio_unitario * 0.15,
                    total    = (cantidad + @cant) * precio_unitario * 1.15
                WHERE detalle_id = @id
                RETURNING detalle_id;";
                using var cmd = new NpgsqlCommand(upd, connection, transaction);
                cmd.Parameters.AddWithValue("@cant", cantidadBaja);
                cmd.Parameters.AddWithValue("@id", detalleId.Value);
                detalleFinal = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
            else
            {
                // 3b) Baja total (detalle eliminado) → recrear desde snapshot
                const string ins = @"
                INSERT INTO detalleordencompra
                    (orden_id, producto_id, codigo, descripcion, chino, cantidad,
                     precio_unitario, subtotal, impuesto, total, equivalent_code, codigovhcr)
                VALUES
                    (@orden_id, @producto_id, @codigo, @descripcion, @chino, @cant,
                     @precio, @cant*@precio, @cant*@precio*0.15, @cant*@precio*1.15,
                     @equivalent_code, @codigovhcr)
                RETURNING detalle_id;";
                using var cmd = new NpgsqlCommand(ins, connection, transaction);
                cmd.Parameters.AddWithValue("@orden_id", ordenId);
                cmd.Parameters.AddWithValue("@producto_id", (object)productoId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@codigo", (object)codigo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@descripcion", (object)descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@chino", (object)chino ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@cant", cantidadBaja);
                cmd.Parameters.AddWithValue("@precio", precioUnitario);
                cmd.Parameters.AddWithValue("@equivalent_code", (object)equivalentCode ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@codigovhcr", (object)codigovhcr ?? DBNull.Value);
                detalleFinal = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            // 4) Borrar el registro de baja
            using (var del = new NpgsqlCommand("DELETE FROM bajas_detalle_orden WHERE baja_id = @id;", connection, transaction))
            {
                del.Parameters.AddWithValue("@id", bajaId);
                await del.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return Ok(new
            {
                ok = true,
                bajaId,
                ordenId,
                detalleId = detalleFinal,
                cantidadRevertida = cantidadBaja,
                recreado = !detalleExiste,
                mensaje = $"Baja #{bajaId} revertida: se devolvieron {cantidadBaja} unidad(es) al detalle."
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return BadRequest($"Error al revertir la baja: {ex.Message}");
        }
    }

    // GET: api/invoice/all1
    [HttpGet("all1")]
    public async Task<IActionResult> GetData1()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(
                    "SELECT a.*, b.* FROM ordenescompra a , cotizaciones b where a.idcotizacion=b.cotizacionid and a.estado!='liquidado' order by a.orden_id desc",
                    connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                        {
                            { "ordenid", reader["orden_id"] },
                            { "invoice", reader["invoicen"] },
                            { "idcot",   reader["idcotizacion"] },
                            { "estado",  reader["estado"] },
                            { "cot",     reader["codigocot"] },
                        };
                        result.Add(row);
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    // GET: api/invoice/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrdenCompraById(int id)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = "SELECT orden_id, invoicen, idcotizacion, estado FROM public.ordenescompra WHERE orden_id = @id";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@id", id);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return Ok(new OrdenCompra
                            {
                                OrdenId = reader.GetInt32("orden_id"),
                                InvoiceN = reader.IsDBNull("invoicen") ? null : reader.GetString("invoicen"),
                                IdCotizacion = reader.GetInt32("idcotizacion"),
                                Estado = reader.IsDBNull("estado") ? null : reader.GetString("estado")
                            });
                        }
                        return NotFound($"Orden de compra con ID {id} no encontrada.");
                    }
                }
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener orden de compra: {ex.Message}"); }
    }

    // GET: api/invoice/by-cotizacion/{cotizacionId}
    [HttpGet("by-cotizacion/{cotizacionId}")]
    public async Task<IActionResult> GetOrdenCompraByCotizacion(int cotizacionId)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = "SELECT orden_id, invoicen, idcotizacion, estado FROM public.ordenescompra WHERE idcotizacion = @cotizacionId";
                using (var command = new NpgsqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@cotizacionId", cotizacionId);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return Ok(new OrdenCompra
                            {
                                OrdenId = reader.GetInt32("orden_id"),
                                InvoiceN = reader.IsDBNull("invoicen") ? null : reader.GetString("invoicen"),
                                IdCotizacion = reader.GetInt32("idcotizacion"),
                                Estado = reader.IsDBNull("estado") ? null : reader.GetString("estado")
                            });
                        }
                        return NotFound($"No se encontró orden de compra para la cotización {cotizacionId}.");
                    }
                }
            }
        }
        catch (Exception ex) { return BadRequest($"Error al obtener orden de compra por cotización: {ex.Message}"); }
    }

    // GET: api/invoice/detalles/{id}
    [HttpGet("detalles/{id}")]
    public async Task<ActionResult<List<DetalleOrdenCompra>>> GetDetallesByOrdenId(int id)
    {
        List<DetalleOrdenCompra> detalles = new List<DetalleOrdenCompra>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var selectDetailsSql = @"
                    SELECT detalle_id, orden_id, producto_id, codigo,
                           descripcion, chino, cantidad, precio_unitario, subtotal, impuesto, total
                    FROM public.detalleordencompra
                    WHERE orden_id = @ordenId";
                using (var selectDetailCommand = new NpgsqlCommand(selectDetailsSql, connection))
                {
                    selectDetailCommand.Parameters.AddWithValue("@ordenId", id);
                    using (var detailReader = await selectDetailCommand.ExecuteReaderAsync())
                    {
                        while (await detailReader.ReadAsync())
                        {
                            detalles.Add(new DetalleOrdenCompra
                            {
                                DetalleId = detailReader.GetInt32(detailReader.GetOrdinal("detalle_id")),
                                OrdenId = detailReader.GetInt32(detailReader.GetOrdinal("orden_id")),
                                ProductoId = detailReader.IsDBNull(detailReader.GetOrdinal("producto_id")) ? (int?)null : detailReader.GetInt32(detailReader.GetOrdinal("producto_id")),
                                Codigo = detailReader.IsDBNull(detailReader.GetOrdinal("codigo")) ? null : detailReader.GetString(detailReader.GetOrdinal("codigo")),
                                Descripcion = detailReader.IsDBNull(detailReader.GetOrdinal("descripcion")) ? null : detailReader.GetString(detailReader.GetOrdinal("descripcion")),
                                Chino = detailReader.IsDBNull(detailReader.GetOrdinal("chino")) ? null : detailReader.GetString(detailReader.GetOrdinal("chino")),
                                Cantidad = detailReader.GetInt32(detailReader.GetOrdinal("cantidad")),
                                PrecioUnitario = detailReader.GetDecimal(detailReader.GetOrdinal("precio_unitario")),
                                Subtotal = detailReader.GetDecimal(detailReader.GetOrdinal("subtotal")),
                                Impuesto = detailReader.GetDecimal(detailReader.GetOrdinal("impuesto")),
                                Total = detailReader.GetDecimal(detailReader.GetOrdinal("total"))
                            });
                        }
                    }
                }
            }
            return Ok(detalles);
        }
        catch (Exception ex) { return BadRequest($"Error al obtener detalles de orden de compra: {ex.Message}"); }
    }

    // POST: api/invoice/p  (legacy)
    [HttpPost("p")]
    public async Task<IActionResult> CreateOrdenCompra([FromBody] OrdenCompra ordenCompra)
    {
        using (var connection = new NpgsqlConnection(_connectionString))
        {
            await connection.OpenAsync();
            using (var transaction = await connection.BeginTransactionAsync())
            {
                try
                {
                    var checkCotizacionCmd = new NpgsqlCommand("SELECT COUNT(*) FROM cotizaciones WHERE cotizacionid = @idcotizacion", connection, transaction);
                    checkCotizacionCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                    if (Convert.ToInt32(await checkCotizacionCmd.ExecuteScalarAsync()) == 0)
                        return BadRequest($"La cotización con ID {ordenCompra.IdCotizacion} no existe.");

                    var checkInvoiceCmd = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE invoicen = @invoicen", connection, transaction);
                    checkInvoiceCmd.Parameters.AddWithValue("@invoicen", ordenCompra.InvoiceN ?? string.Empty);
                    if (Convert.ToInt32(await checkInvoiceCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest($"Ya existe una orden de compra con el código {ordenCompra.InvoiceN}.");

                    var checkOrderCmd = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE idcotizacion = @idcotizacion", connection, transaction);
                    checkOrderCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                    if (Convert.ToInt32(await checkOrderCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest($"Ya existe una orden de compra para la cotización {ordenCompra.IdCotizacion}.");

                    var insertOrdenSql = @"
                        INSERT INTO public.ordenescompra(invoicen, idcotizacion, estado)
                        VALUES (@invoicen, @idcotizacion, @estado) RETURNING orden_id;";
                    using (var insertOrdenCmd = new NpgsqlCommand(insertOrdenSql, connection, transaction))
                    {
                        insertOrdenCmd.Parameters.AddWithValue("@invoicen", string.IsNullOrEmpty(ordenCompra.InvoiceN) ? DBNull.Value : (object)ordenCompra.InvoiceN);
                        insertOrdenCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                        insertOrdenCmd.Parameters.AddWithValue("@estado", string.IsNullOrEmpty(ordenCompra.Estado) ? DBNull.Value : (object)ordenCompra.Estado);
                        var ordenIdResult = await insertOrdenCmd.ExecuteScalarAsync();
                        if (ordenIdResult == null) throw new Exception("No se pudo obtener el ID de la orden creada");
                        int ordenId = Convert.ToInt32(ordenIdResult);
                        ordenCompra.OrdenId = ordenId;

                        var copyDetallesSql = @"
                            INSERT INTO public.detalleordencompra(orden_id, producto_id, codigo, descripcion, chino, cantidad, precio_unitario, subtotal, impuesto, total)
                            SELECT @orden_id::integer,
                                CASE WHEN dc.productoid IS NULL THEN NULL::integer ELSE dc.productoid::integer END,
                                dc.codigo::varchar, dc.descripcion::varchar, dc.chinese::varchar,
                                dc.cantidad::integer, dc.precio::numeric,
                                (dc.cantidad * dc.precio)::numeric, ((dc.cantidad * dc.precio) * 0.15)::numeric, ((dc.cantidad * dc.precio) * 1.15)::numeric
                            FROM public.detallescotizacion dc WHERE dc.cotizacionid = @idcotizacion;";
                        using (var copyDetallesCmd = new NpgsqlCommand(copyDetallesSql, connection, transaction))
                        {
                            copyDetallesCmd.Parameters.AddWithValue("@orden_id", ordenId);
                            copyDetallesCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                            await copyDetallesCmd.ExecuteNonQueryAsync();
                        }
                        await transaction.CommitAsync();
                        var ordenCompleta = await GetOrdenCompraConDetalles(ordenId);
                        return CreatedAtAction(nameof(GetOrdenCompraById), new { id = ordenId }, ordenCompleta);
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == "23505") { return Conflict($"Error de restricción única: {ex.ConstraintName}"); }
                catch (Exception ex) { return BadRequest($"Error al crear orden de compra: {ex.Message}"); }
            }
        }
    }

    // POST: api/invoice
    [HttpPost]
    public async Task<IActionResult> CreateOrdenCompra1([FromBody] OrdenCompra ordenCompra)
    {
        using (var connection = new NpgsqlConnection(_connectionString))
        {
            await connection.OpenAsync();
            using (var transaction = await connection.BeginTransactionAsync())
            {
                try
                {
                    var checkCotizacionCmd = new NpgsqlCommand("SELECT COUNT(*) FROM cotizaciones WHERE cotizacionid = @idcotizacion", connection, transaction);
                    checkCotizacionCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                    if (Convert.ToInt32(await checkCotizacionCmd.ExecuteScalarAsync()) == 0)
                        return BadRequest($"La cotización con ID {ordenCompra.IdCotizacion} no existe.");

                    var checkInvoiceCmd = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE invoicen = @invoicen", connection, transaction);
                    checkInvoiceCmd.Parameters.AddWithValue("@invoicen", ordenCompra.InvoiceN ?? string.Empty);
                    if (Convert.ToInt32(await checkInvoiceCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest($"Ya existe una orden de compra con el código {ordenCompra.InvoiceN}.");

                    var checkOrderCmd = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE idcotizacion = @idcotizacion", connection, transaction);
                    checkOrderCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                    if (Convert.ToInt32(await checkOrderCmd.ExecuteScalarAsync()) > 0)
                        return BadRequest($"Ya existe una orden de compra para la cotización {ordenCompra.IdCotizacion}.");

                    var checkAprobadosCmd = new NpgsqlCommand(@"
                        SELECT COUNT(*) FROM detallescotizacion 
                        WHERE cotizacionid = @idcotizacion AND cantidad_aprobada IS NOT NULL AND cantidad_aprobada > 0",
                        connection, transaction);
                    checkAprobadosCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                    if (Convert.ToInt32(await checkAprobadosCmd.ExecuteScalarAsync()) == 0)
                        return BadRequest($"La cotización {ordenCompra.IdCotizacion} no tiene ítems con cantidad aprobada.");

                    const string insertOrdenSql = @"
                        INSERT INTO public.ordenescompra(invoicen, idcotizacion, estado)
                        VALUES (@invoicen, @idcotizacion, @estado) RETURNING orden_id;";
                    int ordenId;
                    using (var insertOrdenCmd = new NpgsqlCommand(insertOrdenSql, connection, transaction))
                    {
                        insertOrdenCmd.Parameters.AddWithValue("@invoicen", string.IsNullOrEmpty(ordenCompra.InvoiceN) ? DBNull.Value : (object)ordenCompra.InvoiceN);
                        insertOrdenCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                        insertOrdenCmd.Parameters.AddWithValue("@estado", string.IsNullOrEmpty(ordenCompra.Estado) ? DBNull.Value : (object)ordenCompra.Estado);
                        var ordenIdResult = await insertOrdenCmd.ExecuteScalarAsync();
                        if (ordenIdResult == null) throw new Exception("No se pudo obtener el ID de la orden creada");
                        ordenId = Convert.ToInt32(ordenIdResult);
                        ordenCompra.OrdenId = ordenId;
                    }

                    const string copyDetallesSql = @"
                        INSERT INTO public.detalleordencompra
                            (orden_id, producto_id, codigo, descripcion, chino,
                             cantidad, precio_unitario, subtotal, impuesto, total, equivalent_code)
                        SELECT @orden_id::integer,
                            CASE WHEN dc.productoid IS NULL THEN NULL::integer ELSE dc.productoid::integer END,
                            dc.codigo::varchar, dc.descripcion::varchar, dc.chinese::varchar,
                            dc.cantidad_aprobada::integer, dc.precio::numeric,
                            (dc.cantidad_aprobada * dc.precio)::numeric,
                            ((dc.cantidad_aprobada * dc.precio) * 0.15)::numeric,
                            ((dc.cantidad_aprobada * dc.precio) * 1.15)::numeric,
                            dc.equivalent_code::varchar
                        FROM public.detallescotizacion dc
                        WHERE dc.cotizacionid = @idcotizacion
                          AND dc.cantidad_aprobada IS NOT NULL AND dc.cantidad_aprobada > 0;";
                    using (var copyDetallesCmd = new NpgsqlCommand(copyDetallesSql, connection, transaction))
                    {
                        copyDetallesCmd.Parameters.AddWithValue("@orden_id", ordenId);
                        copyDetallesCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                        await copyDetallesCmd.ExecuteNonQueryAsync();
                    }

                    var updCtzCmd = new NpgsqlCommand("UPDATE cotizaciones SET estadocotizacion = @estado WHERE cotizacionid = @idcotizacion", connection, transaction);
                    updCtzCmd.Parameters.AddWithValue("@estado", "Aprobada");
                    updCtzCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
                    await updCtzCmd.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();
                    var ordenCompleta = await GetOrdenCompraConDetalles(ordenId);
                    return CreatedAtAction(nameof(GetOrdenCompraById), new { id = ordenId }, ordenCompleta);
                }
                catch (PostgresException ex) when (ex.SqlState == "23505") { await transaction.RollbackAsync(); return Conflict($"Error de restricción única: {ex.ConstraintName}"); }
                catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al crear orden de compra: {ex.Message}"); }
            }
        }
    }

    // POST: api/invoice/crear-completa
    [HttpPost("crear-completa")]
    public async Task<IActionResult> CrearCotizacionYOrden([FromBody] CrearOrdenCompletaDto dto)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var checkInvoiceCmd = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE invoicen = @invoicen", connection, transaction);
            checkInvoiceCmd.Parameters.AddWithValue("@invoicen", dto.InvoiceN ?? string.Empty);
            if (Convert.ToInt32(await checkInvoiceCmd.ExecuteScalarAsync()) > 0)
                return BadRequest($"Ya existe una orden de compra con el código {dto.InvoiceN}.");

            const string insertCotizacionSql = @"
                INSERT INTO public.cotizaciones (proveedorid, fechasolicitud, estadocotizacion, usuario, codigocot, cotigeneral)
                VALUES (@proveedorid, NOW(), 'Aprobada', @idusuario, @invoicen, @invoicen)
                RETURNING cotizacionid;";
            int cotizacionId;
            using (var insertCotizacionCmd = new NpgsqlCommand(insertCotizacionSql, connection, transaction))
            {
                insertCotizacionCmd.Parameters.AddWithValue("@proveedorid", dto.ProveedorId);
                insertCotizacionCmd.Parameters.AddWithValue("@idusuario", dto.IdUsuario);
                insertCotizacionCmd.Parameters.AddWithValue("@invoicen", string.IsNullOrEmpty(dto.InvoiceN) ? DBNull.Value : (object)dto.InvoiceN);
                var result = await insertCotizacionCmd.ExecuteScalarAsync();
                if (result == null) throw new Exception("No se pudo crear la cotización.");
                cotizacionId = Convert.ToInt32(result);
            }

            const string insertOrdenSql = @"
                INSERT INTO public.ordenescompra (invoicen, idcotizacion, estado, idproveedor, idusuario)
                VALUES (@invoicen, @idcotizacion, 'Pendiente', @idproveedor, @idusuario)
                RETURNING orden_id;";
            int ordenId;
            using (var insertOrdenCmd = new NpgsqlCommand(insertOrdenSql, connection, transaction))
            {
                insertOrdenCmd.Parameters.AddWithValue("@invoicen", string.IsNullOrEmpty(dto.InvoiceN) ? DBNull.Value : (object)dto.InvoiceN);
                insertOrdenCmd.Parameters.AddWithValue("@idcotizacion", cotizacionId);
                insertOrdenCmd.Parameters.AddWithValue("@idproveedor", dto.ProveedorId);
                insertOrdenCmd.Parameters.AddWithValue("@idusuario", dto.IdUsuario);
                var result = await insertOrdenCmd.ExecuteScalarAsync();
                if (result == null) throw new Exception("No se pudo crear la orden de compra.");
                ordenId = Convert.ToInt32(result);
            }

            await transaction.CommitAsync();
            return Ok(new { mensaje = "Cotización y orden creadas exitosamente.", cotizacionId, ordenId, invoiceN = dto.InvoiceN, proveedorId = dto.ProveedorId });
        }
        catch (PostgresException ex) when (ex.SqlState == "23505") { await transaction.RollbackAsync(); return Conflict($"Error de restricción única: {ex.ConstraintName}"); }
        catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al crear: {ex.Message}"); }
    }

    // ════════════════════════════════════════════════════════════════════════════
    // HELPERS COMPARTIDOS — Oracle, consolidación, equivalentes duplicados
    // ════════════════════════════════════════════════════════════════════════════

    // ── OracleMatchResult: incluye DescripcionOracle para actualizar la descripción
    //    del ítem cuando el código fue validado en VW_MAESTRO_PARTES ──────────────
    private record OracleMatchResult(
        string? CodigoVhcrResuelto,
        string? ValorMatch,
        string? CampoMatch,
        bool CodigoValidado,
        bool CodeNewValidado,
        bool CodigoVhcrValidado,
        string? DescripcionOracle = null)
    {
        public bool Encontrado => CodigoVhcrResuelto != null;
    }

    private async Task<bool> ExisteEnMaestroPartesAsync(OracleConnection oraConn, string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return false;
        using var cmd = new OracleCommand(
            "SELECT ARTICULO FROM VW_MAESTRO_PARTES WHERE ARTICULO = :articulo AND ROWNUM = 1", oraConn);
        cmd.Parameters.Add("articulo", OracleDbType.Varchar2).Value = valor.Trim().ToUpper();
        var result = await cmd.ExecuteScalarAsync();
        return result != null && result != DBNull.Value;
    }

    // ── ValidarEnOracleAsync: valida los 3 campos y trae la descripción oficial ──
    private async Task<OracleMatchResult> ValidarEnOracleAsync(DetalleOrdenDto d)
    {
        using var oraConn = new OracleConnection(_oraclePedidosConnectionString);
        await oraConn.OpenAsync();

        var codigoNorm = d.Codigo?.Trim().ToUpper();
        var equivalentNorm = d.EquivalentCode?.Trim().ToUpper();
        var vhcrNorm = d.CodigoVhcr?.Trim().ToUpper();

        bool codigoValidado = await ExisteEnMaestroPartesAsync(oraConn, codigoNorm);
        bool codeNewValidado = await ExisteEnMaestroPartesAsync(oraConn, equivalentNorm);
        bool codigoVhcrValidado = await ExisteEnMaestroPartesAsync(oraConn, vhcrNorm);

        string? vhcrResuelto = codigoVhcrValidado ? vhcrNorm
                             : codeNewValidado ? equivalentNorm
                             : codigoValidado ? codigoNorm
                             : null;

        bool vhcrResueltoEsValido = vhcrResuelto != null;
        string? campoMatch = codigoVhcrValidado ? "codigovhcr"
                                     : codeNewValidado ? "equivalent_code"
                                     : codigoValidado ? "codigo"
                                     : null;

        // ── Traer descripción oficial de Oracle cuando algún código fue validado ──
        string? descripcionOracle = null;
        if (vhcrResuelto != null)
        {
            try
            {
                using var cmdDesc = new OracleCommand(@"
                    SELECT NOMBRE
                    FROM VW_MAESTRO_PARTES
                    WHERE ARTICULO = :codigo
                      AND ROWNUM = 1",
                    oraConn);
                cmdDesc.Parameters.Add("codigo", OracleDbType.Varchar2).Value = vhcrResuelto;
                var descObj = await cmdDesc.ExecuteScalarAsync();
                descripcionOracle = descObj == null || descObj == DBNull.Value
                    ? null
                    : descObj.ToString()?.Trim();
            }
            catch (Exception exDesc)
            {
                // Si falla, no bloquear el proceso — se usa la descripción del usuario
                Console.WriteLine($"[Oracle DESC] No se pudo obtener descripción para '{vhcrResuelto}': {exDesc.Message}");
                descripcionOracle = null;
            }
        }

        return new OracleMatchResult(
            CodigoVhcrResuelto: vhcrResuelto,
            ValorMatch: vhcrResuelto,
            CampoMatch: campoMatch,
            CodigoValidado: codigoValidado,
            CodeNewValidado: codeNewValidado,
            CodigoVhcrValidado: vhcrResueltoEsValido,
            DescripcionOracle: descripcionOracle);
    }

    private record FilaConsolidada(
        DetalleOrdenDto Detalle,
        OracleMatchResult Oracle,
        bool EsDuplicadoConsolidado,
        bool EsAnomalia,
        List<int?> DetalleIdsOriginales);

    private static string NormalizarCodigo(string? valor) => (valor ?? string.Empty).Trim().ToUpperInvariant();

    private List<FilaConsolidada> ConsolidarPorCodigo(List<DetalleOrdenDto> detalles, OracleMatchResult[] oracleResults)
    {
        var grupos = detalles
            .Select((d, i) => (detalle: d, oracle: oracleResults[i]))
            .GroupBy(x => NormalizarCodigo(x.detalle.Codigo))
            .ToList();

        var resultado = new List<FilaConsolidada>();

        foreach (var grupo in grupos)
        {
            var items = grupo.ToList();
            var primero = items[0];

            if (items.Count == 1)
            {
                resultado.Add(new FilaConsolidada(primero.detalle, primero.oracle,
                    EsDuplicadoConsolidado: false, EsAnomalia: false,
                    DetalleIdsOriginales: new List<int?> { primero.detalle.DetalleId }));
                continue;
            }

            var detalleIds = items.Select(x => x.detalle.DetalleId).ToList();
            bool hayConId = detalleIds.Any(id => id.HasValue);
            bool haySinId = detalleIds.Any(id => !id.HasValue);
            bool esAnomalia = hayConId && haySinId;

            if (esAnomalia)
            {
                foreach (var item in items)
                    resultado.Add(new FilaConsolidada(item.detalle, item.oracle,
                        EsDuplicadoConsolidado: false, EsAnomalia: true,
                        DetalleIdsOriginales: new List<int?> { item.detalle.DetalleId }));
                continue;
            }

            long cantidadTotal = items.Sum(x => (long)x.detalle.Cantidad);
            decimal sumaPonderada = items.Sum(x => x.detalle.Cantidad * x.detalle.PrecioUnitario);
            decimal precioPromedioPonderado = cantidadTotal > 0
                ? sumaPonderada / cantidadTotal : primero.detalle.PrecioUnitario;

            var consolidado = new DetalleOrdenDto
            {
                DetalleId = primero.detalle.DetalleId,
                ProductoId = primero.detalle.ProductoId,
                Codigo = primero.detalle.Codigo,
                Descripcion = primero.detalle.Descripcion,
                Chino = primero.detalle.Chino,
                Cantidad = (int)cantidadTotal,
                PrecioUnitario = precioPromedioPonderado,
                EquivalentCode = primero.detalle.EquivalentCode,
                CodigoVhcr = primero.detalle.CodigoVhcr,
            };

            resultado.Add(new FilaConsolidada(consolidado, primero.oracle,
                EsDuplicadoConsolidado: true, EsAnomalia: false,
                DetalleIdsOriginales: detalleIds));
        }
        return resultado;
    }

    private Dictionary<DetalleOrdenDto, bool> DetectarEquivalentesDuplicados(List<FilaConsolidada> filas)
    {
        var candidatas = filas.Where(f => !f.EsAnomalia).Select(f => f.Detalle).ToList();

        var conteoEquivalentCode = candidatas
            .Select(d => NormalizarCodigo(d.EquivalentCode))
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());

        var conteoCodigoVhcr = candidatas
            .Select(d => NormalizarCodigo(d.CodigoVhcr))
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());

        var resultado = new Dictionary<DetalleOrdenDto, bool>();
        foreach (var d in candidatas)
        {
            var equivalentCode = NormalizarCodigo(d.EquivalentCode);
            var codigoVhcr = NormalizarCodigo(d.CodigoVhcr);
            bool dup = (!string.IsNullOrWhiteSpace(equivalentCode) &&
                            conteoEquivalentCode.TryGetValue(equivalentCode, out var c1) && c1 > 1) ||
                       (!string.IsNullOrWhiteSpace(codigoVhcr) &&
                            conteoCodigoVhcr.TryGetValue(codigoVhcr, out var c2) && c2 > 1);
            resultado[d] = dup;
        }
        return resultado;
    }



    // ════════════════════════════════════════════════════════════════════════════
    // ACTUALIZAR ORDEN COMPLETA — re-subida de archivo
    // Compara contra los ítems existentes usando matching cruzado 3×3
    // (codigo / equivalent_code (code_new) / codigovhcr), actualiza los 3 códigos
    // + descripción oficial de Oracle, e inserta los ítems que no existan.
    //
    // ⚠️ AJUSTAR: nombre de la tabla de detalles y columnas si difieren.
    //    Aquí se asume: detallesordencompra (detalle_id, orden_id, codigo,
    //    descripcion, chino, cantidad, preciounitario, equivalent_code, codigovhcr)
    // ════════════════════════════════════════════════════════════════════════════

    public class ActualizarOrdenCompletaDto
    {
        public int OrdenId { get; set; }                  // opcional si se envía InvoiceN
        public string? InvoiceN { get; set; }             // opcional si se envía OrdenId
        public int IdUsuario { get; set; }
        public bool ActualizarCantidades { get; set; } = false; // true = también actualiza cantidad y precio
        public List<DetalleOrdenDto> Detalles { get; set; } = new();
    }



    // ════════════════════════════════════════════════════════════════════════════
    // ACTUALIZAR DETALLES DE ORDEN — Excel  [V3: con REUBICACIÓN de códigos]
    //
    // Regla de reubicación fila por fila:
    //   1. codigovhcr  → el código que SÍ existe en VW_MAESTRO_PARTES, venga de la
    //                    columna que venga (CODIGO, NUEVO_CODIGO o CODIGO_VHCR).
    //   2. codigo      → el mejor valor restante (prefiere el de la columna CODIGO
    //                    del archivo; si ese fue el que se movió a vhcr, toma el
    //                    existente en BD o el que quedó libre de otra columna).
    //   3. equivalent_code → lo que quede sin ubicar, sin duplicar los anteriores.
    //   Ningún código se pierde: si un valor estaba en CODIGO_VHCR pero no validó,
    //   se reubica en codigo o equivalent_code. Cada movimiento se reporta.
    //
    // Tabla: detalleordencompra | Plantilla:
    //   CODIGO | CODIGO_VHCR | NUEVO_CODIGO | NOMBRE | CHINO | CANTIDAD_IMP | FOB | TOTAL
    // ════════════════════════════════════════════════════════════════════════════
    // ════════════════════════════════════════════════════════════════════════════
    // ACTUALIZAR DETALLES DE ORDEN — Excel  [VERSIÓN FINAL COMPLETA]
    //
    // Incluye TODO lo necesario (endpoint + parser + reubicación + helpers).
    // Requiere que ya existan en el controller (del flujo de crear):
    //   OracleMatchResult, ExisteEnMaestroPartesAsync, ConsolidarPorCodigo,
    //   DetectarEquivalentesDuplicados, NormalizarCodigo, FilaConsolidada,
    //   DetalleOrdenDto
    //
    // using ClosedXML.Excel;   ← agregar arriba del archivo si no está
    //
    // Tabla: detalleordencompra
    // Plantilla: CODIGO | CODIGO_VHCR | NUEVO_CODIGO | NOMBRE | CHINO |
    //            CANTIDAD_IMP | FOB | TOTAL (TOTAL se ignora, es fórmula)
    // ════════════════════════════════════════════════════════════════════════════

    public class ActualizarOrdenExcelForm
    {
        public IFormFile Archivo { get; set; } = null!;
        public int? OrdenId { get; set; }
        public string? Invoicen { get; set; }
        public bool ActualizarCantidades { get; set; } = true;
    }

    [HttpPost("actualizar-completa")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> ActualizarOrdenCompleta([FromForm] ActualizarOrdenExcelForm form)
    {
        var archivo = form.Archivo;
        var actualizarCantidades = form.ActualizarCantidades;

        if (archivo == null || archivo.Length == 0)
            return BadRequest("Debe subir un archivo Excel con los detalles de la orden.");

        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xlsm")
            return BadRequest("El archivo debe ser un Excel (.xlsx o .xlsm).");

        // ── 1. Parsear el Excel → List<DetalleOrdenDto> ──────────────────────────
        List<DetalleOrdenDto> detalles;
        List<string> erroresParseo;
        try
        {
            (detalles, erroresParseo) = ParsearExcelDetalles(archivo);
        }
        catch (Exception ex)
        {
            return BadRequest($"No se pudo leer el archivo Excel: {ex.Message}");
        }

        if (detalles.Count == 0)
            return BadRequest("El archivo no contiene filas válidas con código. " +
                (erroresParseo.Count > 0 ? string.Join(" | ", erroresParseo.Take(5)) : ""));

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // ── 2. Resolver la orden (por OrdenId o Invoicen) ────────────────────────
        int ordenIdResuelto;
        if (form.OrdenId.HasValue && form.OrdenId.Value > 0)
        {
            using var checkCmd = new NpgsqlCommand(
                "SELECT COUNT(*) FROM ordenescompra WHERE orden_id = @ordenId", connection);
            checkCmd.Parameters.AddWithValue("@ordenId", form.OrdenId.Value);
            if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                return NotFound($"No existe la orden de compra con id {form.OrdenId.Value}.");
            ordenIdResuelto = form.OrdenId.Value;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(form.Invoicen))
                return BadRequest("Debe enviar OrdenId o Invoicen para identificar la orden.");

            using var findCmd = new NpgsqlCommand(
                "SELECT orden_id FROM ordenescompra WHERE invoicen = @invoicen", connection);
            findCmd.Parameters.AddWithValue("@invoicen", form.Invoicen.Trim());
            var found = await findCmd.ExecuteScalarAsync();
            if (found == null || found == DBNull.Value)
                return NotFound($"No existe una orden de compra con el código {form.Invoicen}.");
            ordenIdResuelto = Convert.ToInt32(found);
        }

        // ── 3. Cargar detalles existentes de la orden ────────────────────────────
        var existentes = new List<DetalleExistente>();
        const string selectDetallesSql = @"
        SELECT detalle_id, codigo, descripcion, chino, cantidad, precio_unitario,
               equivalent_code, codigovhcr
        FROM detalleordencompra
        WHERE orden_id = @ordenId;";
        using (var selCmd = new NpgsqlCommand(selectDetallesSql, connection))
        {
            selCmd.Parameters.AddWithValue("@ordenId", ordenIdResuelto);
            using var reader = await selCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                existentes.Add(new DetalleExistente(
                    DetalleId: reader.GetInt32(0),
                    Codigo: reader.IsDBNull(1) ? null : reader.GetString(1),
                    Descripcion: reader.IsDBNull(2) ? null : reader.GetString(2),
                    Chino: reader.IsDBNull(3) ? null : reader.GetString(3),
                    Cantidad: reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    PrecioUnitario: reader.IsDBNull(5) ? 0m : reader.GetDecimal(5),
                    EquivalentCode: reader.IsDBNull(6) ? null : reader.GetString(6),
                    CodigoVhcr: reader.IsDBNull(7) ? null : reader.GetString(7)));
            }
        }

        // ── 4. Validar TODOS los códigos del archivo en Oracle (una conexión) ────
        var oracleResults = new OracleMatchResult[detalles.Count];
        await using (var oraConn = new OracleConnection(_oraclePedidosConnectionString))
        {
            await oraConn.OpenAsync();
            for (int i = 0; i < detalles.Count; i++)
                oracleResults[i] = await ValidarEnOracleConConexionAsync(oraConn, detalles[i]);
        }

        // ── 5. Consolidar duplicados + detectar equivalentes duplicados ──────────
        var filas = ConsolidarPorCodigo(detalles, oracleResults);
        var equivalentesDuplicados = DetectarEquivalentesDuplicados(filas);

        // ── 6. Matching cruzado 3×3 + reubicación + aplicar cambios ──────────────
        var actualizados = new List<object>();
        var insertados = new List<object>();
        var sinCambios = new List<object>();
        var anomalias = new List<object>();
        var noValidadosOracle = new List<object>();

        var indiceExistentes = new Dictionary<string, DetalleExistente>();
        foreach (var e in existentes)
            foreach (var codigo in e.TodosLosCodigos())
                if (!indiceExistentes.ContainsKey(codigo))
                    indiceExistentes[codigo] = e;

        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var detallesYaProcesados = new HashSet<int>();

            foreach (var fila in filas)
            {
                if (fila.EsAnomalia)
                {
                    anomalias.Add(new
                    {
                        codigo = fila.Detalle.Codigo,
                        motivo = "Consolidación ambigua de filas duplicadas en el archivo."
                    });
                    continue;
                }

                var d = fila.Detalle;
                var ora = fila.Oracle;
                bool tieneEquivalenteDuplicado =
                    equivalentesDuplicados.TryGetValue(d, out var dup) && dup;

                if (!ora.Encontrado)
                {
                    noValidadosOracle.Add(new
                    {
                        codigo = d.Codigo,
                        equivalentCode = d.EquivalentCode,
                        codigoVhcr = d.CodigoVhcr,
                        motivo = "Ningún código existe en VW_MAESTRO_PARTES."
                    });
                }

                // Matching cruzado 3×3 contra los existentes
                var codigosEntrantes = new List<string?>
                {
                    d.Codigo, d.EquivalentCode, d.CodigoVhcr, ora.CodigoVhcrResuelto
                }
                    .Select(NormalizarCodigo)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Distinct()
                    .ToList();

                DetalleExistente? match = null;
                string? codigoMatch = null;
                foreach (var c in codigosEntrantes)
                {
                    if (indiceExistentes.TryGetValue(c, out var encontrado))
                    {
                        match = encontrado;
                        codigoMatch = c;
                        break;
                    }
                }

                // Reubicación fila por fila (archivo + BD si hay match)
                var reubicado = ReubicarCodigos(d, ora, match);

                if (match != null)
                {
                    if (detallesYaProcesados.Contains(match.DetalleId))
                    {
                        anomalias.Add(new
                        {
                            codigo = d.Codigo,
                            detalleId = match.DetalleId,
                            motivo = "Varias filas del archivo hacen match con el mismo detalle existente."
                        });
                        continue;
                    }
                    detallesYaProcesados.Add(match.DetalleId);

                    string? nuevaDescripcion = FirstNonEmpty(ora.DescripcionOracle, d.Descripcion, match.Descripcion);
                    string? nuevoChino = FirstNonEmpty(d.Chino, match.Chino);

                    bool cambioCodigos =
                        !CodigosIguales(reubicado.Codigo, match.Codigo) ||
                        !CodigosIguales(reubicado.EquivalentCode, match.EquivalentCode) ||
                        !CodigosIguales(reubicado.CodigoVhcr, match.CodigoVhcr) ||
                        !string.Equals(nuevaDescripcion ?? "", match.Descripcion ?? "", StringComparison.Ordinal) ||
                        !string.Equals(nuevoChino ?? "", match.Chino ?? "", StringComparison.Ordinal);

                    bool cambioCantidades = actualizarCantidades &&
                        (d.Cantidad != match.Cantidad || d.PrecioUnitario != match.PrecioUnitario);

                    var updateSql = @"
                    UPDATE detalleordencompra
                    SET codigo = @codigo,
                        equivalent_code = @equivalent,
                        codigovhcr = @vhcr,
                        descripcion = @descripcion,
                        chino = @chino,
                        codigo_validado = @codigoValidado,
                        code_new_validado = @codeNewValidado,
                        codigovhcr_validado = @vhcrValidado,
                        es_duplicado_consolidado = @esDuplicado,
                        tiene_equivalente_duplicado = @tieneEquivDup"
                        + (actualizarCantidades
                            ? @",
                        cantidad = @cantidad,
                        precio_unitario = @precio,
                        subtotal = @cantidad * @precio,
                        total = (@cantidad * @precio) + COALESCE(impuesto, 0)"
                            : "")
                        + " WHERE detalle_id = @detalleId;";

                    using var updCmd = new NpgsqlCommand(updateSql, connection, transaction);
                    updCmd.Parameters.AddWithValue("@codigo", (object?)reubicado.Codigo ?? DBNull.Value);
                    updCmd.Parameters.AddWithValue("@equivalent", (object?)reubicado.EquivalentCode ?? DBNull.Value);
                    updCmd.Parameters.AddWithValue("@vhcr", (object?)reubicado.CodigoVhcr ?? DBNull.Value);
                    updCmd.Parameters.AddWithValue("@descripcion", (object?)nuevaDescripcion ?? DBNull.Value);
                    updCmd.Parameters.AddWithValue("@chino", (object?)nuevoChino ?? DBNull.Value);
                    updCmd.Parameters.AddWithValue("@codigoValidado", ora.CodigoValidado);
                    updCmd.Parameters.AddWithValue("@codeNewValidado", ora.CodeNewValidado);
                    updCmd.Parameters.AddWithValue("@vhcrValidado", ora.CodigoVhcrValidado);
                    updCmd.Parameters.AddWithValue("@esDuplicado", fila.EsDuplicadoConsolidado);
                    updCmd.Parameters.AddWithValue("@tieneEquivDup", tieneEquivalenteDuplicado);
                    if (actualizarCantidades)
                    {
                        updCmd.Parameters.AddWithValue("@cantidad", d.Cantidad);
                        updCmd.Parameters.AddWithValue("@precio", d.PrecioUnitario);
                    }
                    updCmd.Parameters.AddWithValue("@detalleId", match.DetalleId);
                    await updCmd.ExecuteNonQueryAsync();

                    if (!cambioCodigos && !cambioCantidades)
                    {
                        sinCambios.Add(new { detalleId = match.DetalleId, codigo = match.Codigo });
                    }
                    else
                    {
                        actualizados.Add(new
                        {
                            detalleId = match.DetalleId,
                            codigoMatch,
                            campoMatchOracle = ora.CampoMatch,
                            codigo = reubicado.Codigo,
                            equivalentCode = reubicado.EquivalentCode,
                            codigoVhcr = reubicado.CodigoVhcr,
                            movimientosCodigos = reubicado.Movimientos,
                            validadoEnOracle = ora.Encontrado,
                            cantidadesActualizadas = cambioCantidades
                        });
                    }
                }
                else
                {
                    // ── No existe en la orden → insertar ─────────────────────────
                    const string insertSql = @"
                    INSERT INTO detalleordencompra
                        (orden_id, producto_id, codigo, descripcion, chino,
                         cantidad, precio_unitario, subtotal, impuesto, total,
                         equivalent_code, codigovhcr,
                         codigo_validado, code_new_validado, codigovhcr_validado,
                         es_duplicado_consolidado, tiene_equivalente_duplicado)
                    VALUES
                        (@ordenId, @productoId, @codigo, @descripcion, @chino,
                         @cantidad, @precio, @subtotal, 0, @subtotal,
                         @equivalent, @vhcr,
                         @codigoValidado, @codeNewValidado, @vhcrValidado,
                         @esDuplicado, @tieneEquivDup)
                    RETURNING detalle_id;";

                    string? descInsert = FirstNonEmpty(ora.DescripcionOracle, d.Descripcion);
                    decimal subtotal = d.Cantidad * d.PrecioUnitario;

                    using var insCmd = new NpgsqlCommand(insertSql, connection, transaction);
                    insCmd.Parameters.AddWithValue("@ordenId", ordenIdResuelto);
                    insCmd.Parameters.AddWithValue("@productoId",
                        d.ProductoId > 0 ? d.ProductoId : (object)DBNull.Value);
                    insCmd.Parameters.AddWithValue("@codigo", (object?)reubicado.Codigo ?? DBNull.Value);
                    insCmd.Parameters.AddWithValue("@descripcion", (object?)descInsert ?? DBNull.Value);
                    insCmd.Parameters.AddWithValue("@chino", (object?)d.Chino ?? DBNull.Value);
                    insCmd.Parameters.AddWithValue("@cantidad", d.Cantidad);
                    insCmd.Parameters.AddWithValue("@precio", d.PrecioUnitario);
                    insCmd.Parameters.AddWithValue("@subtotal", subtotal);
                    insCmd.Parameters.AddWithValue("@equivalent", (object?)reubicado.EquivalentCode ?? DBNull.Value);
                    insCmd.Parameters.AddWithValue("@vhcr", (object?)reubicado.CodigoVhcr ?? DBNull.Value);
                    insCmd.Parameters.AddWithValue("@codigoValidado", ora.CodigoValidado);
                    insCmd.Parameters.AddWithValue("@codeNewValidado", ora.CodeNewValidado);
                    insCmd.Parameters.AddWithValue("@vhcrValidado", ora.CodigoVhcrValidado);
                    insCmd.Parameters.AddWithValue("@esDuplicado", fila.EsDuplicadoConsolidado);
                    insCmd.Parameters.AddWithValue("@tieneEquivDup", tieneEquivalenteDuplicado);

                    var nuevoId = Convert.ToInt32(await insCmd.ExecuteScalarAsync());

                    insertados.Add(new
                    {
                        detalleId = nuevoId,
                        codigo = reubicado.Codigo,
                        equivalentCode = reubicado.EquivalentCode,
                        codigoVhcr = reubicado.CodigoVhcr,
                        movimientosCodigos = reubicado.Movimientos,
                        validadoEnOracle = ora.Encontrado,
                        campoMatchOracle = ora.CampoMatch
                    });
                }
            }

            await transaction.CommitAsync();

            return Ok(new
            {
                mensaje = "Detalles de la orden actualizados correctamente.",
                ordenId = ordenIdResuelto,
                archivo = archivo.FileName,
                resumen = new
                {
                    filasArchivo = detalles.Count,
                    filasConsolidadas = filas.Count,
                    actualizados = actualizados.Count,
                    insertados = insertados.Count,
                    sinCambios = sinCambios.Count,
                    anomalias = anomalias.Count,
                    noValidadosOracle = noValidadosOracle.Count,
                    erroresParseo = erroresParseo.Count
                },
                actualizados,
                insertados,
                sinCambios,
                anomalias,
                noValidadosOracle,
                erroresParseo
            });
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            await transaction.RollbackAsync();
            return Conflict($"Error de restricción única: {ex.ConstraintName}");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return BadRequest($"Error al actualizar la orden: {ex.Message}");
        }
    }

    // ════════════════════════════════════════════════════════════════════════════
    // PARSER DE EXCEL — plantilla real:
    // CODIGO | CODIGO_VHCR | NUEVO_CODIGO | NOMBRE | CHINO | CANTIDAD_IMP | FOB | TOTAL
    // ════════════════════════════════════════════════════════════════════════════

    private (List<DetalleOrdenDto> detalles, List<string> errores) ParsearExcelDetalles(IFormFile archivo)
    {
        var detalles = new List<DetalleOrdenDto>();
        var errores = new List<string>();

        using var stream = archivo.OpenReadStream();
        using var workbook = new XLWorkbook(stream);
        var ws = workbook.Worksheet(1);

        var firstRow = ws.FirstRowUsed();
        if (firstRow == null)
            return (detalles, errores);

        int colCodigo = -1, colDescripcion = -1, colChino = -1,
            colCantidad = -1, colPrecio = -1, colEquivalent = -1, colVhcr = -1;

        foreach (var cell in firstRow.CellsUsed())
        {
            var header = cell.GetString().Trim().ToUpperInvariant()
                .Replace("_", " ").Replace("-", " ");
            int col = cell.Address.ColumnNumber;

            if (colVhcr < 0 && header.Contains("VHCR"))
                colVhcr = col;                                            // CODIGO_VHCR
            else if (colEquivalent < 0 && (header.Contains("NUEVO") ||
                     header.Contains("CODE NEW") || header.Contains("CODENEW") ||
                     header.Contains("EQUIVALENT")))
                colEquivalent = col;                                      // NUEVO_CODIGO
            else if (colCodigo < 0 && (header == "CODIGO" || header == "CÓDIGO" || header == "CODE"))
                colCodigo = col;                                          // CODIGO
            else if (colDescripcion < 0 && (header.Contains("NOMBRE") ||
                     header.Contains("DESCRIP") || header.Contains("DESCRIPTION")))
                colDescripcion = col;                                     // NOMBRE
            else if (colChino < 0 && (header.Contains("CHINO") || header.Contains("CHINESE")))
                colChino = col;                                           // CHINO
            else if (colCantidad < 0 && (header.Contains("CANTIDAD") ||
                     header.Contains("QTY") || header.Contains("QUANTITY")))
                colCantidad = col;                                        // CANTIDAD_IMP
            else if (colPrecio < 0 && (header == "FOB" || header.Contains("PRECIO") ||
                     header.Contains("PRICE") || header.Contains("P.U")))
                colPrecio = col;                                          // FOB
                                                                          // TOTAL se ignora a propósito (es fórmula, se recalcula en BD)
        }

        // ── Avisos de columnas no detectadas (para que nada falle en silencio) ────
        if (colEquivalent < 0)
            errores.Add("⚠ No se encontró la columna NUEVO_CODIGO/CODE NEW — los códigos nuevos NO se leerán.");
        if (colPrecio < 0)
            errores.Add("⚠ No se encontró la columna FOB/PRECIO — los precios se leerán como 0.");
        if (colVhcr < 0)
            errores.Add("⚠ No se encontró la columna CODIGO_VHCR.");
        if (colCantidad < 0)
            errores.Add("⚠ No se encontró la columna CANTIDAD_IMP/CANTIDAD.");

        if (colCodigo < 0)
            throw new Exception("No se encontró la columna CODIGO en el encabezado del archivo.");

        int headerRowNum = firstRow.RowNumber();
        foreach (var row in ws.RowsUsed().Where(r => r.RowNumber() > headerRowNum))
        {
            var codigo = row.Cell(colCodigo).GetString().Trim();
            var equivalent = colEquivalent > 0 ? row.Cell(colEquivalent).GetString().Trim() : "";
            var vhcr = colVhcr > 0 ? row.Cell(colVhcr).GetString().Trim() : "";

            if (string.IsNullOrWhiteSpace(codigo) &&
                string.IsNullOrWhiteSpace(equivalent) &&
                string.IsNullOrWhiteSpace(vhcr))
                continue; // fila vacía o de totales

            int cantidad = 0;
            if (colCantidad > 0)
            {
                var cellCant = row.Cell(colCantidad);
                if (!cellCant.TryGetValue(out cantidad))
                {
                    var txt = cellCant.GetString().Trim();
                    if (!int.TryParse(txt, out cantidad))
                        errores.Add($"Fila {row.RowNumber()}: cantidad inválida '{txt}', se usó 0.");
                }
            }

            decimal precio = 0m;
            if (colPrecio > 0)
            {
                var cellPrecio = row.Cell(colPrecio);
                if (!cellPrecio.TryGetValue(out precio))
                {
                    var txt = cellPrecio.GetString().Trim()
                        .Replace("$", "").Replace(",", ".");
                    if (!decimal.TryParse(txt, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out precio))
                        errores.Add($"Fila {row.RowNumber()}: precio inválido '{txt}', se usó 0.");
                }
            }

            detalles.Add(new DetalleOrdenDto
            {
                DetalleId = null,
                Codigo = string.IsNullOrWhiteSpace(codigo) ? null : codigo,
                Descripcion = colDescripcion > 0 ? row.Cell(colDescripcion).GetString().Trim() : null,
                Chino = colChino > 0 ? row.Cell(colChino).GetString().Trim() : null,
                Cantidad = cantidad,
                PrecioUnitario = precio,
                EquivalentCode = string.IsNullOrWhiteSpace(equivalent) ? null : equivalent,
                CodigoVhcr = string.IsNullOrWhiteSpace(vhcr) ? null : vhcr
            });
        }

        return (detalles, errores);
    }

    // ════════════════════════════════════════════════════════════════════════════
    // REUBICACIÓN v2 — codigovhcr es columna RESUELTA (se copia, no se mueve).
    // codigo y equivalent_code CONSERVAN sus valores; solo se reubican valores
    // desplazados de CODIGO_VHCR que no validaron, para que no se pierdan.
    // ════════════════════════════════════════════════════════════════════════════

    private record CodigosReubicados(
        string? Codigo,
        string? EquivalentCode,
        string? CodigoVhcr,
        List<string> Movimientos);

    private CodigosReubicados ReubicarCodigos(
        DetalleOrdenDto d,
        OracleMatchResult ora,
        DetalleExistente? existente)
    {
        var movimientos = new List<string>();

        string? cArchivo = FirstNonEmpty(d.Codigo);
        string? eArchivo = FirstNonEmpty(d.EquivalentCode);
        string? vArchivo = FirstNonEmpty(d.CodigoVhcr);
        string? cBd = FirstNonEmpty(existente?.Codigo);
        string? eBd = FirstNonEmpty(existente?.EquivalentCode);
        string? vBd = FirstNonEmpty(existente?.CodigoVhcr);

        // ── 1. codigo y equivalent_code CONSERVAN su columna ──────────────────────
        //    (el archivo manda; si viene vacío se mantiene lo de la BD)
        string? codigoFinal = cArchivo ?? cBd;
        string? equivalentFinal = eArchivo ?? eBd;

        // ── 2. codigovhcr = COPIA del código que validó en el maestro ─────────────
        //    (prioridad: codigovhcr > code_new > codigo, según ValidarEnOracle)
        string? vhcrFinal = ora.CodigoVhcrResuelto ?? vArchivo ?? vBd;

        if (ora.CodigoVhcrResuelto != null && ora.CampoMatch == "equivalent_code")
            movimientos.Add($"'{ora.CodigoVhcrResuelto}' de NUEVO_CODIGO validó en maestro → copiado a codigovhcr (se conserva en código nuevo).");
        else if (ora.CodigoVhcrResuelto != null && ora.CampoMatch == "codigo")
            movimientos.Add($"'{ora.CodigoVhcrResuelto}' de CODIGO validó en maestro → copiado a codigovhcr (se conserva en codigo).");

        // ── 3. Rescatar valores desplazados de la columna vhcr ────────────────────
        //    Si CODIGO_VHCR (archivo o BD) traía un código distinto al resuelto,
        //    ese valor sería pisado: se reubica en la primera columna libre.
        bool YaEstaEnAlgunaColumna(string? v) =>
            v != null && (CodigosIguales(v, codigoFinal) ||
                          CodigosIguales(v, equivalentFinal) ||
                          CodigosIguales(v, vhcrFinal));

        foreach (var desplazado in new[] { vArchivo, vBd })
        {
            if (desplazado == null || YaEstaEnAlgunaColumna(desplazado))
                continue;

            if (codigoFinal == null)
            {
                codigoFinal = desplazado;
                movimientos.Add($"'{desplazado}' estaba en CODIGO_VHCR pero no validó → reubicado en codigo.");
            }
            else if (equivalentFinal == null)
            {
                equivalentFinal = desplazado;
                movimientos.Add($"'{desplazado}' estaba en CODIGO_VHCR pero no validó → reubicado en código nuevo.");
            }
            else
            {
                movimientos.Add($"⚠ '{desplazado}' estaba en CODIGO_VHCR, no validó y no había columna libre → revisar manualmente.");
            }
        }

        return new CodigosReubicados(codigoFinal, equivalentFinal, vhcrFinal, movimientos);
    }

    // ════════════════════════════════════════════════════════════════════════════
    // HELPERS DE APOYO
    // ════════════════════════════════════════════════════════════════════════════

    // Fila existente en la BD con sus 3 códigos para el matching cruzado
    private record DetalleExistente(
        int DetalleId,
        string? Codigo,
        string? Descripcion,
        string? Chino,
        int Cantidad,
        decimal PrecioUnitario,
        string? EquivalentCode,
        string? CodigoVhcr)
    {
        public IEnumerable<string> TodosLosCodigos()
        {
            var codigos = new[] { Codigo, EquivalentCode, CodigoVhcr };
            foreach (var c in codigos)
            {
                var norm = (c ?? string.Empty).Trim().ToUpperInvariant();
                if (!string.IsNullOrWhiteSpace(norm))
                    yield return norm;
            }
        }
    }

    private static string? FirstNonEmpty(params string?[] valores)
    {
        foreach (var v in valores)
            if (!string.IsNullOrWhiteSpace(v))
                return v.Trim();
        return null;
    }

    private static bool CodigosIguales(string? a, string? b) =>
        string.Equals((a ?? "").Trim().ToUpperInvariant(),
                      (b ?? "").Trim().ToUpperInvariant(),
                      StringComparison.Ordinal);

    // Igual que ValidarEnOracleAsync pero reutiliza una conexión abierta
    // (para no abrir/cerrar N conexiones al validar un archivo completo)
    private async Task<OracleMatchResult> ValidarEnOracleConConexionAsync(OracleConnection oraConn, DetalleOrdenDto d)
    {
        var codigoNorm = d.Codigo?.Trim().ToUpper();
        var equivalentNorm = d.EquivalentCode?.Trim().ToUpper();
        var vhcrNorm = d.CodigoVhcr?.Trim().ToUpper();

        bool codigoValidado = await ExisteEnMaestroPartesAsync(oraConn, codigoNorm);
        bool codeNewValidado = await ExisteEnMaestroPartesAsync(oraConn, equivalentNorm);
        bool codigoVhcrValidado = await ExisteEnMaestroPartesAsync(oraConn, vhcrNorm);

        string? vhcrResuelto = codigoVhcrValidado ? vhcrNorm
                             : codeNewValidado ? equivalentNorm
                             : codigoValidado ? codigoNorm
                             : null;

        string? campoMatch = codigoVhcrValidado ? "codigovhcr"
                           : codeNewValidado ? "equivalent_code"
                           : codigoValidado ? "codigo"
                           : null;

        string? descripcionOracle = null;
        if (vhcrResuelto != null)
        {
            try
            {
                using var cmdDesc = new OracleCommand(@"
                SELECT NOMBRE
                FROM VW_MAESTRO_PARTES
                WHERE ARTICULO = :codigo
                  AND ROWNUM = 1",
                    oraConn);
                cmdDesc.Parameters.Add("codigo", OracleDbType.Varchar2).Value = vhcrResuelto;
                var descObj = await cmdDesc.ExecuteScalarAsync();
                descripcionOracle = descObj == null || descObj == DBNull.Value
                    ? null
                    : descObj.ToString()?.Trim();
            }
            catch (Exception exDesc)
            {
                Console.WriteLine($"[Oracle DESC] No se pudo obtener descripción para '{vhcrResuelto}': {exDesc.Message}");
                descripcionOracle = null;
            }
        }

        return new OracleMatchResult(
            CodigoVhcrResuelto: vhcrResuelto,
            ValorMatch: vhcrResuelto,
            CampoMatch: campoMatch,
            CodigoValidado: codigoValidado,
            CodeNewValidado: codeNewValidado,
            CodigoVhcrValidado: vhcrResuelto != null,
            DescripcionOracle: descripcionOracle);
    }

    // POST: api/invoice/{ordenId}/detalles1  (legacy sin Oracle)
    [HttpPost("{ordenId}/detalles1")]
    public async Task<IActionResult> AgregarDetalles1(int ordenId, [FromBody] List<DetalleOrdenDto> detalles)
    {
        if (detalles == null || detalles.Count == 0) return BadRequest("No se enviaron detalles.");

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var getCotizacionCmd = new NpgsqlCommand("SELECT idcotizacion FROM ordenescompra WHERE orden_id = @ordenId", connection, transaction);
            getCotizacionCmd.Parameters.AddWithValue("@ordenId", ordenId);
            var cotizacionResult = await getCotizacionCmd.ExecuteScalarAsync();
            if (cotizacionResult == null) return NotFound($"No existe una orden de compra con ID {ordenId}.");
            int cotizacionId = Convert.ToInt32(cotizacionResult);

            await new NpgsqlCommand(@"
                CREATE TEMP TABLE tmp_detalles (
                    productoid integer, codigo varchar, descripcion varchar,
                    chinese varchar, cantidad integer, precio numeric(12,2), equivalent_code varchar
                ) ON COMMIT DROP;", connection, transaction).ExecuteNonQueryAsync();

            using (var writer = await connection.BeginBinaryImportAsync(
                "COPY tmp_detalles (productoid, codigo, descripcion, chinese, cantidad, precio, equivalent_code) FROM STDIN (FORMAT BINARY)"))
            {
                foreach (var d in detalles)
                {
                    await writer.StartRowAsync();
                    if (d.ProductoId.HasValue) await writer.WriteAsync(d.ProductoId.Value, NpgsqlDbType.Integer);
                    else await writer.WriteNullAsync();
                    await writer.WriteAsync(d.Codigo ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(d.Descripcion ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(d.Chino ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(d.Cantidad, NpgsqlDbType.Integer);
                    await writer.WriteAsync(d.PrecioUnitario, NpgsqlDbType.Numeric);
                    await writer.WriteAsync(d.EquivalentCode ?? string.Empty, NpgsqlDbType.Varchar);
                }
                await writer.CompleteAsync();
            }

            await new NpgsqlCommand($@"
                INSERT INTO public.detallescotizacion
                    (cotizacionid, productoid, codigo, descripcion, chinese, cantidad, precio, cantidad_aprobada, equivalent_code)
                SELECT {cotizacionId}, productoid,
                    COALESCE(codigo,''), COALESCE(descripcion,''), COALESCE(chinese,''),
                    cantidad, precio, cantidad, COALESCE(equivalent_code,'')
                FROM tmp_detalles;", connection, transaction).ExecuteNonQueryAsync();

            await new NpgsqlCommand($@"
                INSERT INTO public.detalleordencompra
                    (orden_id, producto_id, codigo, descripcion, chino, cantidad, precio_unitario, subtotal, impuesto, total, equivalent_code)
                SELECT {ordenId}, productoid,
                    COALESCE(codigo,''), COALESCE(descripcion,''), COALESCE(chinese,''),
                    cantidad, precio, (cantidad*precio), (cantidad*precio)*0.15, (cantidad*precio)*1.15, COALESCE(equivalent_code,'')
                FROM tmp_detalles;", connection, transaction).ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return Ok(new { mensaje = $"{detalles.Count} detalle(s) guardados correctamente.", ordenId, cotizacionId });
        }
        catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al guardar detalles: {ex.Message}"); }
    }

    // POST: api/invoice/{ordenId}/detalles  (con Oracle + consolidación + descripción Oracle)
    [HttpPost("{ordenId}/detalles")]
    public async Task<IActionResult> AgregarDetalles(int ordenId, [FromBody] List<DetalleOrdenDto> detalles)
    {
        if (detalles == null || detalles.Count == 0) return BadRequest("No se enviaron detalles.");

        var oracleResults = await Task.WhenAll(detalles.Select(ValidarEnOracleAsync));
        var filasConsolidadas = ConsolidarPorCodigo(detalles, oracleResults);
        var filasAInsertar = filasConsolidadas.Where(f => !f.EsAnomalia).ToList();
        var filasAnomalas = filasConsolidadas.Where(f => f.EsAnomalia).ToList();
        var equivalentesDuplicados = DetectarEquivalentesDuplicados(filasConsolidadas);

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var getCotizacionCmd = new NpgsqlCommand("SELECT idcotizacion FROM ordenescompra WHERE orden_id = @ordenId", connection, transaction);
            getCotizacionCmd.Parameters.AddWithValue("@ordenId", ordenId);
            var cotizacionResult = await getCotizacionCmd.ExecuteScalarAsync();
            if (cotizacionResult == null) return NotFound($"No existe una orden de compra con ID {ordenId}.");
            int cotizacionId = Convert.ToInt32(cotizacionResult);

            await new NpgsqlCommand(@"
                CREATE TEMP TABLE tmp_detalles (
                    productoid integer, codigo varchar, descripcion varchar,
                    chinese varchar, cantidad integer, precio numeric(12,2),
                    equivalent_code varchar, codigovhcr varchar,
                    codigo_validado boolean, code_new_validado boolean, codigovhcr_validado boolean,
                    es_duplicado_consolidado boolean, tiene_equivalente_duplicado boolean
                ) ON COMMIT DROP;", connection, transaction).ExecuteNonQueryAsync();

            using (var writer = await connection.BeginBinaryImportAsync(
                "COPY tmp_detalles (productoid, codigo, descripcion, chinese, cantidad, precio, equivalent_code, codigovhcr, " +
                "codigo_validado, code_new_validado, codigovhcr_validado, es_duplicado_consolidado, tiene_equivalente_duplicado) FROM STDIN (FORMAT BINARY)"))
            {
                foreach (var f in filasAInsertar)
                {
                    var d = f.Detalle;
                    bool tieneEquivalenteDuplicado = equivalentesDuplicados.TryGetValue(d, out var dup) && dup;

                    // ── Descripción: Oracle tiene prioridad si el código fue validado ──
                    string descripcionFinal = !string.IsNullOrWhiteSpace(f.Oracle.DescripcionOracle)
                        ? f.Oracle.DescripcionOracle
                        : d.Descripcion ?? string.Empty;

                    await writer.StartRowAsync();
                    if (d.ProductoId.HasValue) await writer.WriteAsync(d.ProductoId.Value, NpgsqlDbType.Integer);
                    else await writer.WriteNullAsync();
                    await writer.WriteAsync(d.Codigo ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(descripcionFinal, NpgsqlDbType.Varchar); // ← Oracle o fallback
                    await writer.WriteAsync(d.Chino ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(d.Cantidad, NpgsqlDbType.Integer);
                    await writer.WriteAsync(d.PrecioUnitario, NpgsqlDbType.Numeric);
                    await writer.WriteAsync(d.EquivalentCode ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(f.Oracle.CodigoVhcrResuelto ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(f.Oracle.CodigoValidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(f.Oracle.CodeNewValidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(f.Oracle.CodigoVhcrValidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(f.EsDuplicadoConsolidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(tieneEquivalenteDuplicado, NpgsqlDbType.Boolean);
                }
                await writer.CompleteAsync();
            }

            await new NpgsqlCommand($@"
                INSERT INTO public.detallescotizacion
                    (cotizacionid, productoid, codigo, descripcion, chinese, cantidad, precio, cantidad_aprobada, equivalent_code)
                SELECT {cotizacionId}, productoid,
                    COALESCE(codigo,''), COALESCE(descripcion,''), COALESCE(chinese,''),
                    cantidad, precio, cantidad, COALESCE(equivalent_code,'')
                FROM tmp_detalles;", connection, transaction).ExecuteNonQueryAsync();

            await new NpgsqlCommand($@"
                INSERT INTO public.detalleordencompra
                    (orden_id, producto_id, codigo, descripcion, chino, cantidad, precio_unitario,
                     subtotal, impuesto, total, equivalent_code, codigovhcr,
                     codigo_validado, code_new_validado, codigovhcr_validado,
                     es_duplicado_consolidado, tiene_equivalente_duplicado)
                SELECT {ordenId}, productoid,
                    COALESCE(codigo,''), COALESCE(descripcion,''), COALESCE(chinese,''),
                    cantidad, precio, (cantidad*precio), (cantidad*precio)*0.15, (cantidad*precio)*1.15,
                    COALESCE(equivalent_code,''), COALESCE(codigovhcr,''),
                    codigo_validado, code_new_validado, codigovhcr_validado,
                    es_duplicado_consolidado, tiene_equivalente_duplicado
                FROM tmp_detalles;", connection, transaction).ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            var matchInfo = detalles.Select((d, i) =>
            {
                var oracle = oracleResults[i];
                return new
                {
                    codigo = d.Codigo,
                    equivalent_code = d.EquivalentCode,
                    codigovhcr_input = d.CodigoVhcr,
                    codigovhcr = oracle.CodigoVhcrResuelto,
                    encontrado = oracle.Encontrado,
                    campo_match = oracle.CampoMatch,
                    valor_match = oracle.ValorMatch,
                    codigo_validado = oracle.CodigoValidado,
                    code_new_validado = oracle.CodeNewValidado,
                    codigovhcr_validado = oracle.CodigoVhcrValidado,
                    descripcion_oracle = oracle.DescripcionOracle,   // ← nuevo
                };
            }).ToList();

            var resumenConsolidacion = filasAInsertar
                .Where(f => f.EsDuplicadoConsolidado)
                .Select(f => new {
                    codigo = f.Detalle.Codigo,
                    cantidad_total = f.Detalle.Cantidad,
                    precio_promedio_ponderado = f.Detalle.PrecioUnitario,
                    filas_originales = f.DetalleIdsOriginales.Count
                }).ToList();

            var resumenEquivalentesDuplicados = filasAInsertar
                .Where(f => equivalentesDuplicados.TryGetValue(f.Detalle, out var dup) && dup)
                .Select(f => new {
                    codigo = f.Detalle.Codigo,
                    equivalent_code = f.Detalle.EquivalentCode,
                    codigovhcr = f.Detalle.CodigoVhcr
                }).ToList();

            var resumenAnomalias = filasAnomalas
                .Select(f => new {
                    codigo = f.Detalle.Codigo,
                    detalle_id = f.Detalle.DetalleId,
                    mensaje = "Código repetido en el lote con filas mixtas (con y sin DetalleId); no se consolidó, requiere revisión manual."
                }).ToList();

            return Ok(new
            {
                mensaje = $"{filasAInsertar.Count} detalle(s) guardados correctamente " +
                          $"({detalles.Count} recibidos, {resumenConsolidacion.Count} código(s) consolidados por duplicado" +
                          (resumenAnomalias.Count > 0 ? $", {resumenAnomalias.Count} fila(s) en conflicto sin guardar" : "") + ").",
                ordenId,
                cotizacionId,
                oracle_matches = new
                {
                    total = matchInfo.Count,
                    encontrados = matchInfo.Count(x => x.encontrado),
                    no_encontrados = matchInfo.Count(x => !x.encontrado),
                    detalles = matchInfo
                },
                alertas = new
                {
                    codigos_consolidados = new { total = resumenConsolidacion.Count, detalles = resumenConsolidacion },
                    equivalentes_duplicados = new { total = resumenEquivalentesDuplicados.Count, detalles = resumenEquivalentesDuplicados },
                    duplicados_anomalos = new { total = resumenAnomalias.Count, detalles = resumenAnomalias }
                }
            });
        }
        catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al guardar detalles: {ex.Message}"); }
    }

    // PUT: api/invoice/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrdenCompra(int id, [FromBody] OrdenCompra ordenCompra)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE orden_id = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", id);
            if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0) return NotFound($"Orden de compra con ID {id} no encontrada.");
            var checkCotCmd = new NpgsqlCommand("SELECT COUNT(*) FROM cotizaciones WHERE cotizacionid = @idcotizacion", connection);
            checkCotCmd.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
            if (Convert.ToInt32(await checkCotCmd.ExecuteScalarAsync()) == 0) return BadRequest($"La cotización con ID {ordenCompra.IdCotizacion} no existe.");
            var updateSql = @"UPDATE public.ordenescompra SET invoicen = @invoicen, idcotizacion = @idcotizacion, estado = @estado WHERE orden_id = @id";
            using var updateCommand = new NpgsqlCommand(updateSql, connection);
            updateCommand.Parameters.AddWithValue("@id", id);
            updateCommand.Parameters.AddWithValue("@invoicen", string.IsNullOrEmpty(ordenCompra.InvoiceN) ? DBNull.Value : (object)ordenCompra.InvoiceN);
            updateCommand.Parameters.AddWithValue("@idcotizacion", ordenCompra.IdCotizacion);
            updateCommand.Parameters.AddWithValue("@estado", string.IsNullOrEmpty(ordenCompra.Estado) ? DBNull.Value : (object)ordenCompra.Estado);
            int rowsAffected = await updateCommand.ExecuteNonQueryAsync();
            if (rowsAffected > 0) { ordenCompra.OrdenId = id; return Ok(ordenCompra); }
            return NotFound($"No se pudo actualizar la orden de compra con ID {id}.");
        }
        catch (Exception ex) { return BadRequest($"Error al actualizar orden de compra: {ex.Message}"); }
    }

    // PATCH: api/invoice/{id}/estado
    [HttpPatch("{id}/estado")]
    public async Task<IActionResult> CambiarEstadoOrden(int id, [FromBody] CambiarEstadoDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Estado)) return BadRequest("El estado no puede estar vacío.");
        var estadosValidos = new[] { "Pendiente", "En proceso", "Cancelado", "Completado", "liquidado" };
        if (!estadosValidos.Contains(dto.Estado, StringComparer.OrdinalIgnoreCase))
            return BadRequest($"Estado inválido. Valores permitidos: {string.Join(", ", estadosValidos)}");
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var checkCmd = new NpgsqlCommand("SELECT estado FROM public.ordenescompra WHERE orden_id = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", id);
            var estadoActual = await checkCmd.ExecuteScalarAsync();
            if (estadoActual == null || estadoActual == DBNull.Value) return NotFound($"Orden con ID {id} no encontrada.");
            if (estadoActual.ToString()?.ToLower() == "liquidado") return BadRequest($"La orden #{id} está liquidada y no puede cambiar de estado.");
            var cmd = new NpgsqlCommand(@"UPDATE public.ordenescompra SET estado = @estado WHERE orden_id = @id RETURNING orden_id, invoicen, estado", connection);
            cmd.Parameters.AddWithValue("@estado", dto.Estado);
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return Ok(new
                {
                    ordenId = reader.GetInt32("orden_id"),
                    invoiceN = reader.IsDBNull("invoicen") ? null : reader.GetString("invoicen"),
                    estadoAnterior = estadoActual.ToString(),
                    estadoNuevo = reader.GetString("estado"),
                    mensaje = $"Orden #{id} actualizada de '{estadoActual}' → '{dto.Estado}'."
                });
            return NotFound($"Orden con ID {id} no encontrada.");
        }
        catch (Exception ex) { return BadRequest($"Error al cambiar estado: {ex.Message}"); }
    }

    // DELETE: api/invoice/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrdenCompra(int id)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();
            try
            {
                var checkCmd = new NpgsqlCommand("SELECT estado FROM public.ordenescompra WHERE orden_id = @id", connection, transaction);
                checkCmd.Parameters.AddWithValue("@id", id);
                var estadoActual = await checkCmd.ExecuteScalarAsync();
                if (estadoActual == null || estadoActual == DBNull.Value) return NotFound($"Orden con ID {id} no encontrada.");
                if (estadoActual.ToString()?.ToLower() == "liquidado") return BadRequest($"La orden #{id} está liquidada y no puede eliminarse.");
                var deleteDetallesCmd = new NpgsqlCommand("DELETE FROM public.detalleordencompra WHERE orden_id = @id", connection, transaction);
                deleteDetallesCmd.Parameters.AddWithValue("@id", id);
                int detallesEliminados = await deleteDetallesCmd.ExecuteNonQueryAsync();
                var deleteOrdenCmd = new NpgsqlCommand("DELETE FROM public.ordenescompra WHERE orden_id = @id", connection, transaction);
                deleteOrdenCmd.Parameters.AddWithValue("@id", id);
                int rowsAffected = await deleteOrdenCmd.ExecuteNonQueryAsync();
                if (rowsAffected > 0) { await transaction.CommitAsync(); return Ok(new { mensaje = $"Orden #{id} eliminada correctamente.", ordenId = id, detallesEliminados }); }
                await transaction.RollbackAsync();
                return NotFound($"Orden con ID {id} no encontrada.");
            }
            catch (Exception) { await transaction.RollbackAsync(); throw; }
        }
        catch (Exception ex) { return BadRequest($"Error al eliminar orden de compra: {ex.Message}"); }
    }

    // PATCH: api/invoice/{ordenId}/detalles/sync  (con Oracle + consolidación + descripción Oracle)
    [HttpPatch("{ordenId}/detalles/sync")]
    public async Task<IActionResult> SyncDetalles(int ordenId, [FromBody] List<DetalleOrdenDto> detalles)
    {
        if (detalles == null || detalles.Count == 0) return BadRequest("No se enviaron detalles.");

        var oracleResults = await Task.WhenAll(detalles.Select(ValidarEnOracleAsync));
        var filasConsolidadas = ConsolidarPorCodigo(detalles, oracleResults);
        var filasAProcesar = filasConsolidadas.Where(f => !f.EsAnomalia).ToList();
        var filasAnomalas = filasConsolidadas.Where(f => f.EsAnomalia).ToList();
        var equivalentesDuplicados = DetectarEquivalentesDuplicados(filasConsolidadas);

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var getCotizacionCmd = new NpgsqlCommand("SELECT idcotizacion FROM ordenescompra WHERE orden_id = @ordenId", connection, transaction);
            getCotizacionCmd.Parameters.AddWithValue("@ordenId", ordenId);
            var cotizacionResult = await getCotizacionCmd.ExecuteScalarAsync();
            if (cotizacionResult == null) return NotFound($"No existe una orden de compra con ID {ordenId}.");
            int cotizacionId = Convert.ToInt32(cotizacionResult);

            await new NpgsqlCommand(@"
            CREATE TEMP TABLE tmp_sync_detalles (
                detalleid       integer, productoid integer, codigo varchar, descripcion varchar,
                chinese         varchar, cantidad integer, precio numeric(12,2),
                equivalent_code varchar, codigovhcr varchar,
                codigo_validado boolean, code_new_validado boolean, codigovhcr_validado boolean,
                es_duplicado_consolidado boolean, tiene_equivalente_duplicado boolean
            ) ON COMMIT DROP;", connection, transaction).ExecuteNonQueryAsync();

            using (var writer = await connection.BeginBinaryImportAsync(
                "COPY tmp_sync_detalles (detalleid, productoid, codigo, descripcion, chinese, cantidad, precio, equivalent_code, codigovhcr, " +
                "codigo_validado, code_new_validado, codigovhcr_validado, es_duplicado_consolidado, tiene_equivalente_duplicado) FROM STDIN (FORMAT BINARY)"))
            {
                foreach (var f in filasAProcesar)
                {
                    var d = f.Detalle;
                    bool tieneEquivalenteDuplicado = equivalentesDuplicados.TryGetValue(d, out var dup) && dup;

                    // ── Descripción: Oracle tiene prioridad si el código fue validado ──
                    string descripcionFinal = !string.IsNullOrWhiteSpace(f.Oracle.DescripcionOracle)
                        ? f.Oracle.DescripcionOracle
                        : d.Descripcion ?? string.Empty;

                    // ── CodigoVhcr: Oracle tiene prioridad; si no resolvió, conservar lo que ingresó el usuario ──
                    string codigoVhcrFinal = !string.IsNullOrWhiteSpace(f.Oracle.CodigoVhcrResuelto)
                        ? f.Oracle.CodigoVhcrResuelto
                        : d.CodigoVhcr ?? string.Empty;

                    await writer.StartRowAsync();
                    if (d.DetalleId.HasValue) await writer.WriteAsync(d.DetalleId.Value, NpgsqlDbType.Integer);
                    else await writer.WriteNullAsync();
                    if (d.ProductoId.HasValue) await writer.WriteAsync(d.ProductoId.Value, NpgsqlDbType.Integer);
                    else await writer.WriteNullAsync();
                    await writer.WriteAsync(d.Codigo ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(descripcionFinal, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(d.Chino ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(d.Cantidad, NpgsqlDbType.Integer);
                    await writer.WriteAsync(d.PrecioUnitario, NpgsqlDbType.Numeric);
                    await writer.WriteAsync(d.EquivalentCode ?? string.Empty, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(codigoVhcrFinal, NpgsqlDbType.Varchar);
                    await writer.WriteAsync(f.Oracle.CodigoValidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(f.Oracle.CodeNewValidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(f.Oracle.CodigoVhcrValidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(f.EsDuplicadoConsolidado, NpgsqlDbType.Boolean);
                    await writer.WriteAsync(tieneEquivalenteDuplicado, NpgsqlDbType.Boolean);
                }
                await writer.CompleteAsync();
            }

            int actualizados = await new NpgsqlCommand($@"
            UPDATE public.detalleordencompra d SET
                producto_id = t.productoid, codigo = COALESCE(t.codigo,''), descripcion = COALESCE(t.descripcion,''),
                chino = COALESCE(t.chinese,''), cantidad = t.cantidad, precio_unitario = t.precio,
                subtotal = t.cantidad * t.precio, impuesto = t.cantidad * t.precio * 0.15, total = t.cantidad * t.precio * 1.15,
                equivalent_code = COALESCE(t.equivalent_code,''), codigovhcr = COALESCE(t.codigovhcr,''),
                codigo_validado = t.codigo_validado, code_new_validado = t.code_new_validado,
                codigovhcr_validado = t.codigovhcr_validado,
                es_duplicado_consolidado = t.es_duplicado_consolidado, tiene_equivalente_duplicado = t.tiene_equivalente_duplicado
            FROM tmp_sync_detalles t
            WHERE t.detalleid IS NOT NULL AND d.detalle_id = t.detalleid AND d.orden_id = {ordenId};",
                connection, transaction).ExecuteNonQueryAsync();

            int insertados = await new NpgsqlCommand($@"
            INSERT INTO public.detalleordencompra
                (orden_id, producto_id, codigo, descripcion, chino, cantidad, precio_unitario,
                 subtotal, impuesto, total, equivalent_code, codigovhcr,
                 codigo_validado, code_new_validado, codigovhcr_validado,
                 es_duplicado_consolidado, tiene_equivalente_duplicado)
            SELECT {ordenId}, t.productoid,
                COALESCE(t.codigo,''), COALESCE(t.descripcion,''), COALESCE(t.chinese,''),
                t.cantidad, t.precio, (t.cantidad*t.precio), (t.cantidad*t.precio)*0.15, (t.cantidad*t.precio)*1.15,
                COALESCE(t.equivalent_code,''), COALESCE(t.codigovhcr,''),
                t.codigo_validado, t.code_new_validado, t.codigovhcr_validado,
                t.es_duplicado_consolidado, t.tiene_equivalente_duplicado
            FROM tmp_sync_detalles t WHERE t.detalleid IS NULL;",
                connection, transaction).ExecuteNonQueryAsync();

            await new NpgsqlCommand($@"
            INSERT INTO public.detallescotizacion
                (cotizacionid, productoid, codigo, descripcion, chinese, cantidad, precio, cantidad_aprobada, equivalent_code)
            SELECT {cotizacionId}, t.productoid,
                COALESCE(t.codigo,''), COALESCE(t.descripcion,''), COALESCE(t.chinese,''),
                t.cantidad, t.precio, t.cantidad, COALESCE(t.equivalent_code,'')
            FROM tmp_sync_detalles t
            ON CONFLICT (cotizacionid, codigo)
            DO UPDATE SET cantidad = EXCLUDED.cantidad, precio = EXCLUDED.precio, cantidad_aprobada = EXCLUDED.cantidad;",
                connection, transaction).ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            var matchInfo = detalles.Select((d, i) =>
            {
                var oracle = oracleResults[i];
                return new
                {
                    detalleId = d.DetalleId,
                    codigo = d.Codigo,
                    equivalent_code = d.EquivalentCode,
                    codigovhcr_input = d.CodigoVhcr,
                    codigovhcr = oracle.CodigoVhcrResuelto,
                    encontrado = oracle.Encontrado,
                    campo_match = oracle.CampoMatch,
                    valor_match = oracle.ValorMatch,
                    codigo_validado = oracle.CodigoValidado,
                    code_new_validado = oracle.CodeNewValidado,
                    codigovhcr_validado = oracle.CodigoVhcrValidado,
                    descripcion_oracle = oracle.DescripcionOracle,
                };
            }).ToList();

            var resumenConsolidacion = filasAProcesar
                .Where(f => f.EsDuplicadoConsolidado)
                .Select(f => new {
                    codigo = f.Detalle.Codigo,
                    cantidad_total = f.Detalle.Cantidad,
                    precio_promedio_ponderado = f.Detalle.PrecioUnitario,
                    filas_originales = f.DetalleIdsOriginales.Count
                }).ToList();

            var resumenEquivalentesDuplicados = filasAProcesar
                .Where(f => equivalentesDuplicados.TryGetValue(f.Detalle, out var dup) && dup)
                .Select(f => new {
                    codigo = f.Detalle.Codigo,
                    equivalent_code = f.Detalle.EquivalentCode,
                    codigovhcr = f.Detalle.CodigoVhcr
                }).ToList();

            var resumenAnomalias = filasAnomalas
                .Select(f => new {
                    codigo = f.Detalle.Codigo,
                    detalle_id = f.Detalle.DetalleId,
                    mensaje = "Código repetido en el lote con filas mixtas (con y sin DetalleId); no se procesó, requiere revisión manual."
                }).ToList();

            return Ok(new
            {
                mensaje = $"{detalles.Count} detalle(s) recibidos, {filasAProcesar.Count} procesados: " +
                          $"{insertados} nuevo(s), {actualizados} actualizado(s)" +
                          (resumenAnomalias.Count > 0 ? $", {resumenAnomalias.Count} en conflicto sin procesar" : "") + ".",
                ordenId,
                cotizacionId,
                insertados,
                actualizados,
                oracle_matches = new
                {
                    total = matchInfo.Count,
                    encontrados = matchInfo.Count(x => x.encontrado),
                    no_encontrados = matchInfo.Count(x => !x.encontrado),
                    detalles = matchInfo
                },
                alertas = new
                {
                    codigos_consolidados = new { total = resumenConsolidacion.Count, detalles = resumenConsolidacion },
                    equivalentes_duplicados = new { total = resumenEquivalentesDuplicados.Count, detalles = resumenEquivalentesDuplicados },
                    duplicados_anomalos = new { total = resumenAnomalias.Count, detalles = resumenAnomalias }
                }
            });
        }
        catch (Exception ex) { await transaction.RollbackAsync(); return BadRequest($"Error al sincronizar detalles: {ex.Message}"); }
    }


    [HttpPatch("ordenes/{ordenId}/validar-detalles")]
    public async Task<IActionResult> ValidarYActualizarDetalles(int ordenId)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // 1. Traer detalles mapeados a DetalleOrdenDto (lo que espera ValidarEnOracleAsync).
        //    Alias explícitos para NO depender de MatchNamesWithUnderscores.
        var detalles = (await connection.QueryAsync<DetalleOrdenDto>(@"
        SELECT detalle_id      AS DetalleId,
               producto_id     AS ProductoId,
               codigo          AS Codigo,
               descripcion     AS Descripcion,
               chino           AS Chino,
               cantidad        AS Cantidad,
               precio_unitario AS PrecioUnitario,
               equivalent_code AS EquivalentCode,
               codigovhcr      AS CodigoVhcr
        FROM public.detalleordencompra
        WHERE orden_id = @ordenId",
            new { ordenId })).ToList();

        if (detalles.Count == 0)
            return NotFound("No se encontraron detalles para esta orden.");

        // 2. Validar contra Oracle en paralelo (cada llamada abre su propia conexión Oracle).
        var oracleResults = await Task.WhenAll(detalles.Select(ValidarEnOracleAsync));

        // 3. Lista tipada (evita los problemas de List<dynamic> en el multi-exec de Dapper).
        var actualizaciones = detalles.Select((d, i) =>
        {
            var o = oracleResults[i];
            return new ActualizacionValidacion
            {
                DetalleId = d.DetalleId ?? 0,
                Descripcion = !string.IsNullOrWhiteSpace(o.DescripcionOracle) ? o.DescripcionOracle : d.Descripcion,
                CodigoVhcr = !string.IsNullOrWhiteSpace(o.CodigoVhcrResuelto) ? o.CodigoVhcrResuelto : d.CodigoVhcr,
                CodigoValidado = o.CodigoValidado,
                CodeNewValidado = o.CodeNewValidado,
                CodigoVhcrValidado = o.CodigoVhcrValidado
            };
        })
        .Where(a => a.DetalleId > 0)   // solo filas con detalle_id real
        .ToList();

        if (actualizaciones.Count == 0)
            return BadRequest("Ningún detalle tenía un detalle_id válido para actualizar.");

        // 4. Transacción: tabla temporal + UPDATE masivo.
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await connection.ExecuteAsync(@"
            CREATE TEMP TABLE tmp_actualizacion (
                detalleid           integer,
                descripcion         varchar,
                codigovhcr          varchar,
                codigo_validado     boolean,
                code_new_validado   boolean,
                codigovhcr_validado boolean
            ) ON COMMIT DROP;",
                transaction: transaction);

            await connection.ExecuteAsync(@"
            INSERT INTO tmp_actualizacion
                (detalleid, descripcion, codigovhcr, codigo_validado, code_new_validado, codigovhcr_validado)
            VALUES
                (@DetalleId, @Descripcion, @CodigoVhcr, @CodigoValidado, @CodeNewValidado, @CodigoVhcrValidado);",
                actualizaciones,                 // multi-exec sobre la lista tipada
                transaction: transaction);

            var afectados = await connection.ExecuteAsync(@"
            UPDATE public.detalleordencompra d
            SET descripcion         = COALESCE(t.descripcion, d.descripcion),
                codigovhcr          = COALESCE(t.codigovhcr, d.codigovhcr),
                codigo_validado     = t.codigo_validado,
                code_new_validado   = t.code_new_validado,
                codigovhcr_validado = t.codigovhcr_validado
            FROM tmp_actualizacion t
            WHERE d.detalle_id = t.detalleid
              AND d.orden_id   = @ordenId;",
                new { ordenId },
                transaction: transaction);

            await transaction.CommitAsync();

            return Ok(new
            {
                mensaje = "Actualización exitosa.",
                ordenId,
                detallesProcesados = actualizaciones.Count,
                filasActualizadas = afectados,
                oracle = new
                {
                    encontrados = oracleResults.Count(x => x.Encontrado),
                    no_encontrados = oracleResults.Count(x => !x.Encontrado)
                }
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, $"Error al validar/actualizar detalles: {ex.Message}");
        }
    }

    private class ActualizacionValidacion
    {
        public int DetalleId { get; set; }
        public string? Descripcion { get; set; }
        public string? CodigoVhcr { get; set; }
        public bool CodigoValidado { get; set; }
        public bool CodeNewValidado { get; set; }
        public bool CodigoVhcrValidado { get; set; }
    }

    // ─── GetOrdenCompraConDetalles ───────────────────────────────────────────────
    private async Task<object> GetOrdenCompraConDetalles(int ordenId)
    {
        var sql = @"
            SELECT oc.orden_id, oc.invoicen, oc.idcotizacion, oc.estado,
                   doc.detalle_id, doc.producto_id, doc.codigo, doc.descripcion, doc.chino,
                   doc.cantidad, doc.precio_unitario, doc.subtotal, doc.impuesto, doc.total
            FROM public.ordenescompra oc
            LEFT JOIN public.detalleordencompra doc ON oc.orden_id = doc.orden_id
            WHERE oc.orden_id = @ordenId";

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var cmd = new NpgsqlCommand(sql, connection);
        cmd.Parameters.AddWithValue("@ordenId", ordenId);
        using var reader = await cmd.ExecuteReaderAsync();

        object? ordenInfo = null;
        var detalles = new List<object>();

        while (await reader.ReadAsync())
        {
            if (ordenInfo == null)
                ordenInfo = new
                {
                    OrdenId = reader.GetInt32("orden_id"),
                    InvoiceN = reader.IsDBNull("invoicen") ? string.Empty : reader.GetString("invoicen"),
                    IdCotizacion = reader.GetInt32("idcotizacion"),
                    Estado = reader.IsDBNull("estado") ? string.Empty : reader.GetString("estado"),
                    Detalles = detalles
                };

            if (!reader.IsDBNull("detalle_id"))
                detalles.Add(new
                {
                    DetalleId = reader.GetInt32("detalle_id"),
                    ProductoId = reader.IsDBNull("producto_id") ? (int?)null : reader.GetInt32("producto_id"),
                    Codigo = reader.IsDBNull("codigo") ? string.Empty : reader.GetString("codigo"),
                    Descripcion = reader.IsDBNull("descripcion") ? string.Empty : reader.GetString("descripcion"),
                    Chino = reader.IsDBNull("chino") ? string.Empty : reader.GetString("chino"),
                    Cantidad = reader.GetInt32("cantidad"),
                    PrecioUnitario = reader.GetDecimal("precio_unitario"),
                    Subtotal = reader.GetDecimal("subtotal"),
                    Impuesto = reader.GetDecimal("impuesto"),
                    Total = reader.GetDecimal("total")
                });
        }

        return ordenInfo ?? new
        {
            OrdenId = 0,
            InvoiceN = string.Empty,
            IdCotizacion = 0,
            Estado = string.Empty,
            Detalles = new List<object>()
        };
    }

    // ─── DTOs y modelos ──────────────────────────────────────────────────────────

    public class DetalleOrdenDto
    {
        public int? DetalleId { get; set; }
        public int? ProductoId { get; set; }
        public string? Codigo { get; set; }
        public string? Descripcion { get; set; }
        public string Chino { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string? EquivalentCode { get; set; }
        public string? CodigoVhcr { get; set; }
    }

    public class DetalleOrdenCompra
    {
        public int DetalleId { get; set; }
        public int OrdenId { get; set; }
        public int? ProductoId { get; set; }
        public string? Codigo { get; set; }
        public string? Descripcion { get; set; }
        public string? Chino { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Impuesto { get; set; }
        public decimal Total { get; set; }
    }

    public class OrdenCompra
    {
        public int OrdenId { get; set; }
        public string InvoiceN { get; set; }
        public int IdCotizacion { get; set; }
        public string Estado { get; set; }
    }

    public class CrearOrdenCompletaDto
    {
        public string? InvoiceN { get; set; }
        public int ProveedorId { get; set; }
        public int IdUsuario { get; set; }
    }

    public class CambiarEstadoDto
    {
        public string Estado { get; set; } = string.Empty;
    }
}