using OfficeOpenXml;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DotnetApiPostgres.Api.Models.Subca;
using System.ComponentModel.DataAnnotations;
using System;
using System.Text.Json;
using System.ComponentModel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

public class BlModel
{
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class BlUpdateModel
{
    [Required]
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class InvoiceBlModel
{
    [Required] public int Ordenid { get; set; }
    [Required] public string Invoicebl { get; set; } = string.Empty;
    public string Bl { get; set; } = string.Empty;
    public string Contenedor { get; set; } = string.Empty;
    public string Liquidacion { get; set; } = string.Empty;
    [Required] public string Estado { get; set; } = string.Empty;
    [Required] public int Idbl { get; set; }
}


[Route("api/[controller]")]
[ApiController]
public class BlController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";
    private readonly string _uploadPath = "uploads/bls";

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
                SELECT  
                    a.*, 
                    b.invoicen, 
                    c.invoicebl, 
                    c.id AS invoid, 
                    pro.nombre AS proveedor,
                    fe.fpedidocont,
                    fe.fembarque,
                    fe.ftransito,
                    fe.farrivop,
                    fe.faduana,
                    fe.faduanas AS faduanas_date_alt,
                    fe.farribob,
                    fe.fpreliquidacion,
                    fe.fliquidacion
                FROM bl a 
                LEFT JOIN invoicebl c ON a.id = c.idbl 
                LEFT JOIN fechasbl fe ON fe.idbl = a.id 
                INNER JOIN ordenescompra b ON b.orden_id = c.ordenid 
                INNER JOIN cotizaciones cot ON b.idcotizacion = cot.cotizacionid  
                LEFT JOIN proveedores pro ON cot.proveedorid = pro.proveedor_id 
                ORDER BY a.id desc", connection);

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var row = new Dictionary<string, object>
                        {
                            { "id", reader["id"] },
                            { "nombre", reader["nombre"] },
                            { "invoice", reader["invoicen"] },
                            { "invoicebl", reader["invoicebl"] },
                            { "idinvoicebl", reader["invoid"] },
                            { "estado", reader["estado"] },
                            { "proveedor", reader["proveedor"] ?? DBNull.Value },
                            { "fpedidocont", reader["fpedidocont"] ?? DBNull.Value },
                            { "fembarque", reader["fembarque"] ?? DBNull.Value },
                            { "ftransito", reader["ftransito"] ?? DBNull.Value },
                            { "farrivop", reader["farrivop"] ?? DBNull.Value },
                            { "faduana", reader["faduana"] ?? DBNull.Value },
                            { "farribob", reader["farribob"] ?? DBNull.Value },
                            { "fpreliquidacion", reader["fpreliquidacion"] ?? DBNull.Value },
                            { "fliquidacion", reader["fliquidacion"] ?? DBNull.Value }
                        };
                        result.Add(row);
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("usuario/{usuarioId}")]
    public async Task<IActionResult> GetDataByUsuario(int usuarioId)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
        WITH detalle_tot AS (
            -- Valor de cada invoice: suma de sus líneas en detalleinvoicebl.
            -- Se usa 'total' si viene poblado; si es NULL se reconstruye
            -- con cantidad * precio_unitario.
            SELECT  d.invoiceblid,
                    SUM(COALESCE(d.total, d.cantidad * d.precio_unitario, 0)) AS valor_invoice,
                    SUM(COALESCE(d.cantidad, 0))                              AS unidades_invoice,
                    COUNT(*)                                                  AS items_invoice
            FROM detalleinvoicebl d
            GROUP BY d.invoiceblid
        ),
        bl_tot AS (
            -- Valor total del BL: suma de todos sus invoices.
            -- Se pre-agrega aparte para no multiplicar filas en el SELECT
            -- principal (que ya devuelve una fila por invoicebl).
            SELECT  c2.idbl,
                    SUM(dt2.valor_invoice)    AS valor_bl,
                    SUM(dt2.unidades_invoice) AS unidades_bl,
                    SUM(dt2.items_invoice)    AS items_bl
            FROM invoicebl c2
            INNER JOIN detalle_tot dt2 ON dt2.invoiceblid = c2.id
            GROUP BY c2.idbl
        )
        SELECT
            a.*, b.invoicen, c.invoicebl, c.id AS invoid, c.ordenid AS ordenid, pro.nombre AS proveedor,
            fe.fpedidocont, fe.fembarque, fe.ftransito, fe.farrivop,
            fe.faduana, fe.faduanas AS faduanas_date_alt, fe.farribob,
            fe.fpreliquidacion, fe.fliquidacion,
            COALESCE(dt.valor_invoice, 0)    AS valor_invoice,
            COALESCE(dt.items_invoice, 0)    AS items_invoice,
            COALESCE(dt.unidades_invoice, 0) AS unidades_invoice,
            COALESCE(bt.valor_bl, 0)         AS valor_bl,
            COALESCE(bt.items_bl, 0)         AS items_bl,
            COALESCE(bt.unidades_bl, 0)      AS unidades_bl
        FROM bl a
        LEFT JOIN invoicebl c   ON a.id = c.idbl
        LEFT JOIN detalle_tot dt ON dt.invoiceblid = c.id
        LEFT JOIN bl_tot bt      ON bt.idbl = a.id
        LEFT JOIN fechasbl fe    ON fe.idbl = a.id
        INNER JOIN ordenescompra b ON b.orden_id = c.ordenid
        INNER JOIN cotizaciones cot ON b.idcotizacion = cot.cotizacionid
        LEFT JOIN proveedores pro ON cot.proveedorid = pro.proveedor_id
        WHERE cot.usuario = @usuarioId
        ORDER BY a.id DESC", connection);
                command.Parameters.AddWithValue("@usuarioId", usuarioId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                {
                    { "id", reader["id"] }, { "nombre", reader["nombre"] },
                    { "invoice", reader["invoicen"] }, { "invoicebl", reader["invoicebl"] },
                    { "idinvoicebl", reader["invoid"] },
                    { "ordenid",    reader["ordenid"] },
                    { "estado", reader["estado"] },
                    { "proveedor", reader["proveedor"] ?? DBNull.Value },
                    { "fpedidocont", reader["fpedidocont"] ?? DBNull.Value },
                    { "fembarque", reader["fembarque"] ?? DBNull.Value },
                    { "ftransito", reader["ftransito"] ?? DBNull.Value },
                    { "farrivop", reader["farrivop"] ?? DBNull.Value },
                    { "faduana", reader["faduana"] ?? DBNull.Value },
                    { "farribob", reader["farribob"] ?? DBNull.Value },
                    { "fpreliquidacion", reader["fpreliquidacion"] ?? DBNull.Value },
                    { "fliquidacion", reader["fliquidacion"] ?? DBNull.Value },
                    // ── Valores económicos ────────────────────────────────
                    // valor_invoice: FOB total del invoice de ESTA fila.
                    // valor_bl:      FOB total de TODOS los invoices del BL
                    //                (se repite en cada fila del mismo BL).
                    { "valorInvoice",    reader["valor_invoice"] },
                    { "itemsInvoice",    reader["items_invoice"] },
                    { "unidadesInvoice", reader["unidades_invoice"] },
                    { "valorBl",         reader["valor_bl"] },
                    { "itemsBl",         reader["items_bl"] },
                    { "unidadesBl",      reader["unidades_bl"] }
                });
                    }
                }
            }
            if (result.Count > 0) return Ok(result);
            return NotFound($"No se encontraron BLs para el usuario con ID: {usuarioId}");
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("all")]
    public async Task<IActionResult> GetDataAll()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT a.*, b.invoicen, c.invoicebl, c.id AS invoid, pro.nombre AS proveedor,
                    fe.fpedidocont, fe.fembarque, fe.ftransito, fe.farrivop,
                    fe.faduana, fe.faduanas AS faduanas_date_alt, fe.farribob,
                    fe.fpreliquidacion, fe.fliquidacion
                FROM bl a 
                LEFT JOIN invoicebl c ON a.id = c.idbl 
                LEFT JOIN fechasbl fe ON fe.idbl = a.id 
                INNER JOIN ordenescompra b ON b.orden_id = c.ordenid 
                INNER JOIN cotizaciones cot ON b.idcotizacion = cot.cotizacionid  
                LEFT JOIN proveedores pro ON cot.proveedorid = pro.proveedor_id 
                ORDER BY a.id", connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                        {
                            { "id", reader["id"] }, { "nombre", reader["nombre"] },
                            { "invoice", reader["invoicen"] }, { "invoicebl", reader["invoicebl"] },
                            { "idinvoicebl", reader["invoid"] }, { "estado", reader["estado"] },
                            { "proveedor", reader["proveedor"] ?? DBNull.Value },
                            { "fpedidocont", reader["fpedidocont"] ?? DBNull.Value },
                            { "fembarque", reader["fembarque"] ?? DBNull.Value },
                            { "ftransito", reader["ftransito"] ?? DBNull.Value },
                            { "farrivop", reader["farrivop"] ?? DBNull.Value },
                            { "faduana", reader["faduana"] ?? DBNull.Value },
                            { "farribob", reader["farribob"] ?? DBNull.Value },
                            { "fpreliquidacion", reader["fpreliquidacion"] ?? DBNull.Value },
                            { "fliquidacion", reader["fliquidacion"] ?? DBNull.Value }
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("proveedor/{proveedorId}")]
    public async Task<IActionResult> GetBlsByProveedorId(int proveedorId)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT a.*, b.invoicen, c.invoicebl, c.id AS invoid FROM bl a 
                INNER JOIN invoicebl c ON a.id = c.idbl 
                INNER JOIN ordenescompra b ON b.orden_id = c.ordenid 
                INNER JOIN cotizaciones d ON b.idcotizacion = d.cotizacionid 
                WHERE d.proveedorid = @proveedorId ORDER BY a.id desc", connection);
                command.Parameters.AddWithValue("proveedorId", proveedorId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                        {
                            { "id", reader["id"] }, { "nombre", reader["nombre"] },
                            { "invoice", reader["invoicen"] }, { "invoicebl", reader["invoicebl"] },
                            { "invoid", reader["invoid"] }, { "estado", reader["estado"] }
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("proveedortra/{proveedorId}")]
    public async Task<IActionResult> GetBlsByProveedortraId(int proveedorId)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT a.*, b.invoicen, c.invoicebl, c.id AS invoid FROM bl a 
                INNER JOIN invoicebl c ON a.id = c.idbl
                INNER JOIN ordenescompra b ON b.orden_id = c.ordenid
                INNER JOIN cotizaciones d ON b.idcotizacion = d.cotizacionid 
                INNER JOIN proveedores p ON p.proveedor_id = d.proveedorid
                WHERE p.proveedor_id = @proveedorId and a.estado='transito' 
                ORDER BY a.id desc", connection);
                command.Parameters.AddWithValue("proveedorId", proveedorId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                        {
                            { "id", reader["id"] }, { "nombre", reader["nombre"] },
                            { "invoice", reader["invoicen"] }, { "invoicebl", reader["invoicebl"] },
                            { "invoid", reader["invoid"] }, { "estado", reader["estado"] }
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("proveedorin/{proveedorId}")]
    public async Task<IActionResult> GetBlsByProveedorInId(int proveedorId)
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT b.*, d.* FROM ordenescompra b 
                INNER JOIN cotizaciones d ON b.idcotizacion = d.cotizacionid 
                WHERE d.proveedorid = @proveedorId ORDER BY b.orden_id desc", connection);
                command.Parameters.AddWithValue("proveedorId", proveedorId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                        {
                            { "id", reader["orden_id"] }, { "invoice", reader["invoicen"] },
                            { "estado", reader["estado"] }, { "cotizacion", reader["codigocot"] }
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("todo")]
    public async Task<IActionResult> GetData2()
    {
        List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT * FROM bl a ORDER BY id asc", connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new Dictionary<string, object>
                        {
                            { "id", reader["id"] }, { "nombre", reader["nombre"] }, { "estado", reader["estado"] }
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT * FROM bl WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                        return Ok(new Dictionary<string, object>
                        {
                            { "id", reader["id"] }, { "nombre", reader["nombre"] }, { "estado", reader["estado"] }
                        });
                    return NotFound($"No se encontró el registro con ID: {id}");
                }
            }
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BlModel model)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(
                    "INSERT INTO bl (nombre, estado) VALUES (@nombre, @estado) RETURNING id", connection);
                command.Parameters.AddWithValue("@nombre", model.Nombre ?? string.Empty);
                command.Parameters.AddWithValue("@estado", model.Estado ?? string.Empty);
                var newId = await command.ExecuteScalarAsync();
                return Ok(new { success = true, message = "Registro creado exitosamente", id = newId, data = new { id = newId, nombre = model.Nombre, estado = model.Estado } });
            }
        }
        catch (Exception ex) { return BadRequest($"Error al crear el registro: {ex.Message}"); }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] BlModel model)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM bl WHERE id = @id", connection);
                checkCommand.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) == 0)
                    return NotFound($"No se encontró el registro con ID: {id}");
                var command = new NpgsqlCommand("UPDATE bl SET estado = @estado WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@nombre", model.Nombre ?? string.Empty);
                command.Parameters.AddWithValue("@estado", model.Estado ?? string.Empty);
                int rowsAffected = await command.ExecuteNonQueryAsync();
                if (rowsAffected > 0)
                    return Ok(new { message = "Registro actualizado exitosamente", id, data = new { id, nombre = model.Nombre, estado = model.Estado } });
                return BadRequest("No se pudo actualizar el registro");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al actualizar el registro: {ex.Message}"); }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM bl WHERE id = @id", connection);
                checkCommand.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) == 0)
                    return NotFound($"No se encontró el registro con ID: {id}");
                var command = new NpgsqlCommand("DELETE FROM bl WHERE id = @id", connection);
                command.Parameters.AddWithValue("@id", id);
                int rowsAffected = await command.ExecuteNonQueryAsync();
                if (rowsAffected > 0) return Ok(new { message = "Registro eliminado exitosamente", id });
                return BadRequest("No se pudo eliminar el registro");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al eliminar el registro: {ex.Message}"); }
    }

    [HttpPost("invoicebl")]
    public async Task<IActionResult> CreateInvoiceBl([FromBody] InvoiceBlModel model)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(
                    "INSERT INTO invoicebl (ordenid, invoicebl, bl, contenedor, liquidacion, estado, idbl) " +
                    "VALUES (@ordenid, @invoicebl_name, @bl_name, @contenedor, @liquidacion, @estado, @idbl) RETURNING id", connection);
                command.Parameters.AddWithValue("@ordenid", model.Ordenid);
                command.Parameters.AddWithValue("@invoicebl_name", model.Invoicebl ?? string.Empty);
                command.Parameters.AddWithValue("@bl_name", model.Bl ?? string.Empty);
                command.Parameters.AddWithValue("@contenedor", model.Contenedor ?? string.Empty);
                command.Parameters.AddWithValue("@liquidacion", model.Liquidacion ?? string.Empty);
                command.Parameters.AddWithValue("@estado", model.Estado ?? string.Empty);
                command.Parameters.AddWithValue("@idbl", model.Idbl);
                var newId = await command.ExecuteScalarAsync();
                return Ok(new { success = true, message = "Registro de InvoiceBL creado exitosamente", id = newId, data = model });
            }
        }
        catch (Exception ex) { return BadRequest($"Error al crear el registro de InvoiceBL: {ex.Message}"); }
    }

    [HttpPut("invoicebl/{id}")]
    public async Task<IActionResult> UpdateInvoiceBl(int id, [FromBody] InvoiceBlModel model)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM invoicebl WHERE id = @id", connection);
                checkCommand.Parameters.AddWithValue("@id", id);
                if (Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) == 0)
                    return NotFound($"No se encontró el registro de InvoiceBL con ID: {id}");
                var command = new NpgsqlCommand(
                    "UPDATE invoicebl SET ordenid=@ordenid, invoicebl=@invoicebl_name, bl=@bl_name, " +
                    "contenedor=@contenedor, liquidacion=@liquidacion, estado=@estado, idbl=@idbl WHERE id=@id", connection);
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@ordenid", model.Ordenid);
                command.Parameters.AddWithValue("@invoicebl_name", model.Invoicebl ?? string.Empty);
                command.Parameters.AddWithValue("@bl_name", model.Bl ?? string.Empty);
                command.Parameters.AddWithValue("@contenedor", model.Contenedor ?? string.Empty);
                command.Parameters.AddWithValue("@liquidacion", model.Liquidacion ?? string.Empty);
                command.Parameters.AddWithValue("@estado", model.Estado ?? string.Empty);
                command.Parameters.AddWithValue("@idbl", model.Idbl);
                int rowsAffected = await command.ExecuteNonQueryAsync();
                if (rowsAffected > 0) return Ok(new { message = "Registro de InvoiceBL actualizado exitosamente", id, data = model });
                return BadRequest("No se pudo actualizar el registro de InvoiceBL");
            }
        }
        catch (Exception ex) { return BadRequest($"Error al actualizar el registro de InvoiceBL: {ex.Message}"); }
    }

    [HttpGet("detail-search11")]
    public async Task<IActionResult> GetDetailInfo11([FromQuery] string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return BadRequest("El parámetro 'query' es requerido.");
        var result = new Dictionary<string, object>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var searchQuery = $"%{codigo}%";
                var queryInvoiceBlDetail = @"
                    SELECT dib.*, ib.invoicebl AS invoicebl_nombre, ib.bl AS ibl_nombre,
                        ib.estado AS ibl_estado, bl.id AS bl_codigo_serial, bl.nombre AS bl_nombre,
                        bl.estado AS bl_estado, fbl.farrivop AS farrivop_fecha
                    FROM detalleinvoicebl dib
                    JOIN invoicebl ib ON dib.invoiceblid = ib.id
                    LEFT JOIN bl bl ON ib.idbl = bl.id
                    LEFT JOIN fechasbl fbl ON ib.idbl = fbl.idbl
                    WHERE (dib.codigo = @query OR dib.descripcion ILIKE @searchQuery) AND bl.estado != 'liquidado'";
                var invoiceBlDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryInvoiceBlDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            invoiceBlDetails.Add(new
                            {
                                id = reader["id"],
                                invoiceblid = reader["invoiceblid"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chino = reader["chino"],
                                cantidad = reader["cantidad"],
                                precio_unitario = reader["precio_unitario"],
                                total = reader["total"],
                                invoicebl_nombre = reader["invoicebl_nombre"],
                                invoicebl_estado = reader["ibl_estado"],
                                bl_nombre = reader["ibl_nombre"],
                                bl_info = new { codigo_serial = reader["bl_codigo_serial"], nombre = reader["bl_nombre"], estado = reader["bl_estado"] },
                                fecha_arribo = reader["farrivop_fecha"]
                            });
                        }
                    }
                }
                if (invoiceBlDetails.Count > 0) { result["foundInInvoiceBl"] = true; result["invoiceBlDetails"] = invoiceBlDetails; result["invoiceBlCount"] = invoiceBlDetails.Count; }

                var queryCotizacionDetail = @"
                    SELECT dc.*, c.cotigeneral AS cotizacion_nombre FROM detallescotizacion dc
                    JOIN cotizaciones c ON dc.cotizacionid = c.cotizacionid
                    WHERE (dc.codigo = @query OR dc.descripcion ILIKE @searchQuery) AND c.proveedorid != 1";
                var cotizacionDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryCotizacionDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            cotizacionDetails.Add(new
                            {
                                id = reader["detallecotizacionid"],
                                cotizacionid = reader["cotizacionid"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chinese = reader["chinese"],
                                cantidad = reader["cantidad"],
                                unidad = reader["unidad"],
                                precio = reader["precio"],
                                cotizacion_nombre = reader["cotizacion_nombre"]
                            });
                        }
                    }
                }
                if (cotizacionDetails.Count > 0) { result["foundInCotizacion"] = true; result["cotizacionDetails"] = cotizacionDetails; result["cotizacionCount"] = cotizacionDetails.Count; }

                var totalRecords = invoiceBlDetails.Count + cotizacionDetails.Count;
                result["totalRecordsFound"] = totalRecords;
                result["searchSummary"] = new { query = codigo, invoiceBlRecords = invoiceBlDetails.Count, cotizacionRecords = cotizacionDetails.Count, totalRecords };
                if (totalRecords == 0) return NotFound($"No se encontraron registros para la búsqueda: '{codigo}'.");
                return Ok(result);
            }
        }
        catch (Exception ex) { return BadRequest($"Error al buscar el detalle: {ex.Message}"); }
    }

    [HttpGet("detail-search22")]
    public async Task<IActionResult> GetDetailInfo22([FromQuery] string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return BadRequest("El parámetro 'codigo' es requerido.");
        var result = new Dictionary<string, object>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var searchQuery = $"%{codigo}%";
                var queryInvoiceBlDetail = @"
                    SELECT dib.*, ib.invoicebl AS invoicebl_nombre, ib.bl AS ibl_nombre,
                        ib.estado AS ibl_estado, bl.id AS bl_codigo_serial, bl.nombre AS bl_nombre,
                        bl.estado AS bl_estado, fbl.farrivop AS farrivop_fecha
                    FROM detalleinvoicebl dib
                    JOIN invoicebl ib ON dib.invoiceblid = ib.id
                    LEFT JOIN bl bl ON ib.idbl = bl.id
                    LEFT JOIN fechasbl fbl ON ib.idbl = fbl.idbl
                    WHERE (dib.codigo = @query OR dib.descripcion ILIKE @searchQuery) AND bl.estado != 'liquidado'";
                var invoiceBlDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryInvoiceBlDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            invoiceBlDetails.Add(new
                            {
                                id = reader["id"],
                                invoiceblid = reader["invoiceblid"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chino = reader["chino"],
                                cantidad = reader["cantidad"],
                                precio_unitario = reader["precio_unitario"],
                                total = reader["total"],
                                invoicebl_nombre = reader["invoicebl_nombre"],
                                invoicebl_estado = reader["ibl_estado"],
                                bl_nombre = reader["ibl_nombre"],
                                bl_info = new { codigo_serial = reader["bl_codigo_serial"], nombre = reader["bl_nombre"], estado = reader["bl_estado"] },
                                fecha_arribo = reader["farrivop_fecha"]
                            });
                        }
                    }
                }
                if (invoiceBlDetails.Count > 0) { result["foundInInvoiceBl"] = true; result["invoiceBlDetails"] = invoiceBlDetails; result["invoiceBlCount"] = invoiceBlDetails.Count; }

                var queryCotizacionDetail = @"
                    SELECT dc.*, c.cotigeneral AS cotizacion_nombre FROM detallescotizacion dc
                    JOIN cotizaciones c ON dc.cotizacionid = c.cotizacionid
                    WHERE (dc.codigo = @query OR dc.descripcion ILIKE @searchQuery)
                    AND c.proveedorid != 1 AND LOWER(c.estadocotizacion) != 'rechazada'";
                var cotizacionDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryCotizacionDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            cotizacionDetails.Add(new
                            {
                                id = reader["detallecotizacionid"],
                                cotizacionid = reader["cotizacionid"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chinese = reader["chinese"],
                                cantidad = reader["cantidad"],
                                unidad = reader["unidad"],
                                precio = reader["precio"],
                                cotizacion_nombre = reader["cotizacion_nombre"]
                            });
                        }
                    }
                }
                if (cotizacionDetails.Count > 0) { result["foundInCotizacion"] = true; result["cotizacionDetails"] = cotizacionDetails; result["cotizacionCount"] = cotizacionDetails.Count; }

                var queryOrdenCompraDetail = @"
                    SELECT doc.*, oc.invoicen AS orden_nombre FROM detalleordencompra doc
                    JOIN ordenescompra oc ON oc.orden_id = doc.orden_id
                    JOIN cotizaciones cot ON cot.cotizacionid = oc.idcotizacion
                    WHERE (doc.codigo = @query OR doc.descripcion ILIKE @searchQuery)
                    AND cot.proveedorid != 1 AND LOWER(cot.estadocotizacion) != 'rechazada'";
                var ordenCompraDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryOrdenCompraDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            ordenCompraDetails.Add(new
                            {
                                id = reader["detalle_id"],
                                orden_id = reader["orden_id"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chino = reader["chino"],
                                cantidad = reader["cantidad"],
                                precio_unitario = reader["precio_unitario"],
                                subtotal = reader["subtotal"],
                                impuesto = reader["impuesto"],
                                total = reader["total"],
                                orden_nombre = reader["orden_nombre"]
                            });
                        }
                    }
                }
                if (ordenCompraDetails.Count > 0) { result["foundInOrdenCompra"] = true; result["ordenCompraDetails"] = ordenCompraDetails; result["ordenCompraCount"] = ordenCompraDetails.Count; }

                var totalRecords = invoiceBlDetails.Count + cotizacionDetails.Count + ordenCompraDetails.Count;
                result["totalRecordsFound"] = totalRecords;
                result["searchSummary"] = new { query = codigo, invoiceBlRecords = invoiceBlDetails.Count, cotizacionRecords = cotizacionDetails.Count, ordenCompraRecords = ordenCompraDetails.Count, totalRecords };
                if (totalRecords == 0) return NotFound($"No se encontraron registros para la búsqueda: '{codigo}'.");
                return Ok(result);
            }
        }
        catch (Exception ex) { return BadRequest($"Error al buscar el detalle: {ex.Message}"); }
    }

    [HttpGet("detail-search")]
    public async Task<IActionResult> GetDetailInfo([FromQuery] string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return BadRequest("El parámetro 'codigo' es requerido.");
        var result = new Dictionary<string, object>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var searchQuery = $"%{codigo}%";
                var queryInvoiceBlDetail = @"
                    SELECT dib.*, ib.invoicebl AS invoicebl_nombre, ib.bl AS ibl_nombre,
                        ib.estado AS ibl_estado, bl.id AS bl_codigo_serial, bl.nombre AS bl_nombre,
                        bl.estado AS bl_estado, fbl.farrivop AS farrivop_fecha
                    FROM detalleinvoicebl dib
                    JOIN invoicebl ib ON dib.invoiceblid = ib.id
                    LEFT JOIN bl bl ON ib.idbl = bl.id
                    LEFT JOIN fechasbl fbl ON ib.idbl = fbl.idbl
                    WHERE (dib.codigo = @query OR dib.descripcion ILIKE @searchQuery)
                    AND bl.estado NOT IN ('preliquidado', 'liquidado', 'Liquidado')";
                var invoiceBlDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryInvoiceBlDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            invoiceBlDetails.Add(new
                            {
                                id = reader["id"],
                                invoiceblid = reader["invoiceblid"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chino = reader["chino"],
                                cantidad = reader["cantidad"],
                                precio_unitario = reader["precio_unitario"],
                                total = reader["total"],
                                invoicebl_nombre = reader["invoicebl_nombre"],
                                invoicebl_estado = reader["ibl_estado"],
                                bl_nombre = reader["ibl_nombre"],
                                bl_info = new { codigo_serial = reader["bl_codigo_serial"], nombre = reader["bl_nombre"], estado = reader["bl_estado"] },
                                fecha_arribo = reader["farrivop_fecha"]
                            });
                        }
                    }
                }
                if (invoiceBlDetails.Count > 0) { result["foundInInvoiceBl"] = true; result["invoiceBlDetails"] = invoiceBlDetails; result["invoiceBlCount"] = invoiceBlDetails.Count; }

                var queryCotizacionDetail = @"
                    SELECT dc.*, c.cotigeneral AS cotizacion_nombre FROM detallescotizacion dc
                    JOIN cotizaciones c ON dc.cotizacionid = c.cotizacionid
                    WHERE (dc.codigo = @query OR dc.descripcion ILIKE @searchQuery)
                    AND c.proveedorid != 1 AND LOWER(c.estadocotizacion) NOT IN ('rechazada', 'aprobada')
                    AND NOT EXISTS (
                        SELECT 1 FROM ordenescompra oc2
                        JOIN invoicebl ib ON ib.ordenid = oc2.orden_id
                        JOIN detalleinvoicebl dib ON dib.invoiceblid = ib.id
                        WHERE oc2.idcotizacion = dc.cotizacionid AND dib.codigo = dc.codigo)";
                var cotizacionDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryCotizacionDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            cotizacionDetails.Add(new
                            {
                                id = reader["detallecotizacionid"],
                                cotizacionid = reader["cotizacionid"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chinese = reader["chinese"],
                                cantidad = reader["cantidad"],
                                unidad = reader["unidad"],
                                precio = reader["precio"],
                                cotizacion_nombre = reader["cotizacion_nombre"]
                            });
                        }
                    }
                }
                if (cotizacionDetails.Count > 0) { result["foundInCotizacion"] = true; result["cotizacionDetails"] = cotizacionDetails; result["cotizacionCount"] = cotizacionDetails.Count; }

                var queryOrdenCompraDetail = @"
                    SELECT doc.*, oc.invoicen AS orden_nombre FROM detalleordencompra doc
                    JOIN ordenescompra oc ON oc.orden_id = doc.orden_id
                    JOIN cotizaciones cot ON cot.cotizacionid = oc.idcotizacion
                    WHERE (doc.codigo = @query OR doc.descripcion ILIKE @searchQuery)
                    AND cot.proveedorid != 1 AND LOWER(cot.estadocotizacion) != 'rechazada'
                    AND NOT EXISTS (
                        SELECT 1 FROM invoicebl ib
                        JOIN detalleinvoicebl dib ON dib.invoiceblid = ib.id
                        WHERE ib.ordenid = doc.orden_id AND dib.codigo = doc.codigo)";
                var ordenCompraDetails = new List<object>();
                using (var command = new NpgsqlCommand(queryOrdenCompraDetail, connection))
                {
                    command.Parameters.AddWithValue("@query", codigo);
                    command.Parameters.AddWithValue("@searchQuery", searchQuery);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            ordenCompraDetails.Add(new
                            {
                                id = reader["detalle_id"],
                                orden_id = reader["orden_id"],
                                codigo = reader["codigo"],
                                descripcion = reader["descripcion"],
                                chino = reader["chino"],
                                cantidad = reader["cantidad"],
                                precio_unitario = reader["precio_unitario"],
                                subtotal = reader["subtotal"],
                                impuesto = reader["impuesto"],
                                total = reader["total"],
                                orden_nombre = reader["orden_nombre"]
                            });
                        }
                    }
                }
                if (ordenCompraDetails.Count > 0) { result["foundInOrdenCompra"] = true; result["ordenCompraDetails"] = ordenCompraDetails; result["ordenCompraCount"] = ordenCompraDetails.Count; }

                var totalRecords = invoiceBlDetails.Count + cotizacionDetails.Count + ordenCompraDetails.Count;
                result["totalRecordsFound"] = totalRecords;
                result["searchSummary"] = new { query = codigo, invoiceBlRecords = invoiceBlDetails.Count, cotizacionRecords = cotizacionDetails.Count, ordenCompraRecords = ordenCompraDetails.Count, totalRecords };
                if (totalRecords == 0) return NotFound($"No se encontraron registros para la búsqueda: '{codigo}'.");
                return Ok(result);
            }
        }
        catch (Exception ex) { return StatusCode(500, $"Error al buscar el detalle: {ex.Message}"); }
    }

    [HttpGet("bl-excel-details/{blId}")]
    public async Task<IActionResult> GetBlExcelDetails(int blId)
    {
        List<BlDetailExcelDto> result = new List<BlDetailExcelDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT dib.codigo, dib.chino, dib.descripcion, dib.cantidad, dib.precio_unitario,
                        ib.bl AS bl_name_from_invoicebl, b.nombre AS bl_name_from_bl, ib.invoicebl, oc.invoicen
                    FROM detalleinvoicebl dib
                    JOIN invoicebl ib ON dib.invoiceblid = ib.id
                    JOIN bl b ON ib.idbl = b.id
                    JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                    WHERE b.id = @blId ORDER BY dib.id", connection);
                command.Parameters.AddWithValue("@blId", blId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new BlDetailExcelDto
                        {
                            Codigo = reader["codigo"].ToString() ?? string.Empty,
                            Chino = reader["chino"].ToString() ?? string.Empty,
                            DescripcionEspanol = reader["descripcion"].ToString() ?? string.Empty,
                            Cantidad = Convert.ToInt64(reader["cantidad"]),
                            Unidad = "Pcs",
                            PrecioUnitario = Convert.ToDecimal(reader["precio_unitario"]),
                            BlNombre = reader["bl_name_from_bl"].ToString() ?? string.Empty,
                            InvoiceBl = reader["invoicebl"].ToString() ?? string.Empty,
                            InvoiceN = reader["invoicen"].ToString() ?? string.Empty
                        });
                    }
                }
            }
            if (result.Count == 0) return NotFound($"No se encontraron detalles para el BL con ID: {blId}.");
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error al obtener los detalles del BL para Excel: {ex.Message}"); }
    }

    [HttpGet("bl-excel-liqui-completo/{blId}")]
    public async Task<IActionResult> GetBlExcelDetailsLiqCompleto(int blId)
    {
        List<BlDetailExcelLiqCompletoDto> result = new List<BlDetailExcelLiqCompletoDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT dib.id, dib.codigo, dib.chino, dib.descripcion, dib.cantidad, dib.precio_unitario,
                        ib.bl AS bl_name_from_invoicebl, b.nombre AS bl_name_from_bl, ib.invoicebl, oc.invoicen,
                        COALESCE(l.cantidad_liquidada, 0) AS cantidad_liquidada,
                        dib.cantidad - COALESCE(l.cantidad_liquidada, 0) AS cantidad_pendiente,
                        ROUND((COALESCE(l.cantidad_liquidada, 0) * 100.0) / dib.cantidad, 2) AS porcentaje_liquidado,
                        CASE WHEN COALESCE(l.cantidad_liquidada, 0) = 0 THEN 'Pendiente'
                             WHEN COALESCE(l.cantidad_liquidada, 0) >= dib.cantidad THEN 'Liquidado'
                             ELSE 'Parcial' END AS estado_liquidacion
                    FROM detalleinvoicebl dib
                    JOIN invoicebl ib ON dib.invoiceblid = ib.id
                    JOIN bl b ON ib.idbl = b.id
                    JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                    LEFT JOIN (SELECT iddetalle, SUM(cantidad) AS cantidad_liquidada FROM liquidacionbl GROUP BY iddetalle) l ON l.iddetalle = dib.id
                    WHERE b.id = @blId ORDER BY dib.id", connection);
                command.Parameters.AddWithValue("@blId", blId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new BlDetailExcelLiqCompletoDto
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Codigo = reader["codigo"].ToString() ?? string.Empty,
                            Chino = reader["chino"].ToString() ?? string.Empty,
                            DescripcionEspanol = reader["descripcion"].ToString() ?? string.Empty,
                            Cantidad = Convert.ToInt64(reader["cantidad"]),
                            Unidad = "Pcs",
                            PrecioUnitario = Convert.ToDecimal(reader["precio_unitario"]),
                            BlNombre = reader["bl_name_from_bl"].ToString() ?? string.Empty,
                            InvoiceBl = reader["invoicebl"].ToString() ?? string.Empty,
                            InvoiceN = reader["invoicen"].ToString() ?? string.Empty,
                            CantidadLiquidada = Convert.ToInt64(reader["cantidad_liquidada"]),
                            CantidadPendiente = Convert.ToInt64(reader["cantidad_pendiente"]),
                            PorcentajeLiquidado = Convert.ToDecimal(reader["porcentaje_liquidado"]),
                            EstadoLiquidacion = reader["estado_liquidacion"].ToString() ?? string.Empty
                        });
                    }
                }
            }
            if (result.Count == 0) return NotFound($"No se encontraron detalles para el BL con ID: {blId}");
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error al obtener los detalles completos del BL: {ex.Message}"); }
    }

    [HttpGet("bl-excel-liqui/{blId}")]
    public async Task<IActionResult> GetBlExcelDetailsLiq(int blId)
    {
        List<BlDetailExcelDto1> result = new List<BlDetailExcelDto1>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT dib.id, dib.codigo, dib.chino, dib.descripcion, dib.cantidad, dib.precio_unitario,
                    dib.code_new, dib.codigovhcr,
                    ib.bl AS bl_name_from_invoicebl, b.nombre AS bl_name_from_bl, ib.invoicebl, oc.invoicen
                FROM detalleinvoicebl dib
                JOIN invoicebl ib ON dib.invoiceblid = ib.id
                JOIN bl b ON ib.idbl = b.id
                JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                LEFT JOIN (SELECT iddetalle, SUM(cantidad) as cantidad_liquidada FROM liquidacionbl GROUP BY iddetalle) l ON l.iddetalle = dib.id
                WHERE b.id = @blId
                AND (COALESCE(l.cantidad_liquidada, 0) < dib.cantidad OR l.cantidad_liquidada IS NULL)
                ORDER BY dib.id", connection);
                command.Parameters.AddWithValue("@blId", blId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new BlDetailExcelDto1
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Codigo = reader["codigo"].ToString() ?? string.Empty,
                            Chino = reader["chino"].ToString() ?? string.Empty,
                            DescripcionEspanol = reader["descripcion"].ToString() ?? string.Empty,
                            Cantidad = Convert.ToInt64(reader["cantidad"]),
                            Unidad = "Pcs",
                            PrecioUnitario = Convert.ToDecimal(reader["precio_unitario"]),
                            BlNombre = reader["bl_name_from_bl"].ToString() ?? string.Empty,
                            InvoiceBl = reader["invoicebl"].ToString() ?? string.Empty,
                            InvoiceN = reader["invoicen"].ToString() ?? string.Empty,
                            CodeNew = reader["code_new"] == DBNull.Value ? string.Empty : reader["code_new"].ToString() ?? string.Empty,
                            CodigoVhcr = reader["codigovhcr"] == DBNull.Value ? string.Empty : reader["codigovhcr"].ToString() ?? string.Empty
                        });
                    }
                }
            }
            if (result.Count == 0) return Ok(new { success = false, message = $"No se encontraron detalles para el BL con ID: {blId}" });
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error al obtener los detalles del BL para Excel: {ex.Message}"); }
    }

    // ════════════════════════════════════════════════════════════════════════
    // CAMBIO 2: endpoint bl-detalle-completo — agrega las 3 columnas de
    // validación al SELECT y al mapeo del DTO.
    // ════════════════════════════════════════════════════════════════════════
    [HttpGet("bl-detalle-completo/{blId}")]
    public async Task<IActionResult> GetBlDetalleCompleto(int blId)
    {
        List<BlDetailExcelDto22> result = new List<BlDetailExcelDto22>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
        WITH recibido_total AS (
            SELECT ib.ordenid, dib2.codigo, SUM(dib2.cantidad) AS cantidad_recibida_total
            FROM detalleinvoicebl dib2
            JOIN invoicebl ib ON dib2.invoiceblid = ib.id
            GROUP BY ib.ordenid, dib2.codigo
        )
        SELECT dib.id, dib.codigo, dib.chino, dib.descripcion, dib.cantidad, dib.precio_unitario,
            dib.code_new, dib.codigovhcr AS codigovhcr_invoice,
            dib.codigo_validado, dib.code_new_validado, dib.codigovhcr_validado,
            dib.no_pertenece_orden, dib.excede_cantidad, dib.alerta_detalle,
            dib.es_consolidado,
            ib.bl AS bl_name_from_invoicebl, b.nombre AS bl_name_from_bl, ib.invoicebl, oc.invoicen,
            doc.equivalent_code, doc.codigovhcr AS codigovhcr_orden,
            doc.precio_unitario AS unit_fob_orden,
            dib.precio_unitario AS unit_fob_invoice,
            COALESCE(l.cantidad_liquidada, 0) AS cantidad_liquidada,
            doc.detalle_id AS doc_detalle_id,
            doc.cantidad AS cantidad_orden,
            COALESCE(rt.cantidad_recibida_total, dib.cantidad) AS cantidad_recibida_total
        FROM detalleinvoicebl dib
        JOIN invoicebl ib ON dib.invoiceblid = ib.id
        JOIN bl b ON ib.idbl = b.id
        JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
        -- ── Cruce 3×3: cualquiera de los 3 códigos del invoice
        --    (codigo, code_new, codigovhcr) contra cualquiera de los
        --    3 códigos de la orden (codigo, equivalent_code, codigovhcr).
        --    LATERAL + LIMIT 1 para no duplicar filas si matchea más
        --    de un renglón de la orden.
        LEFT JOIN LATERAL (
            SELECT d2.detalle_id, d2.equivalent_code, d2.codigovhcr,
                   d2.precio_unitario, d2.cantidad
            FROM detalleordencompra d2
            WHERE d2.orden_id = ib.ordenid
              AND (
                   UPPER(TRIM(d2.codigo)) IN (UPPER(TRIM(dib.codigo)), UPPER(TRIM(dib.code_new)), UPPER(TRIM(dib.codigovhcr)))
                OR UPPER(TRIM(d2.equivalent_code)) IN (UPPER(TRIM(dib.codigo)), UPPER(TRIM(dib.code_new)), UPPER(TRIM(dib.codigovhcr)))
                OR UPPER(TRIM(d2.codigovhcr)) IN (UPPER(TRIM(dib.codigo)), UPPER(TRIM(dib.code_new)), UPPER(TRIM(dib.codigovhcr)))
              )
            ORDER BY d2.detalle_id
            LIMIT 1
        ) doc ON TRUE
        LEFT JOIN (SELECT iddetalle, SUM(cantidad) AS cantidad_liquidada FROM liquidacionbl GROUP BY iddetalle) l ON l.iddetalle = dib.id
        LEFT JOIN recibido_total rt ON rt.ordenid = ib.ordenid AND rt.codigo = dib.codigo
        WHERE b.id = @blId ORDER BY dib.id", connection);
                command.Parameters.AddWithValue("@blId", blId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var cantidadOrden = reader["cantidad_orden"] == DBNull.Value ? (long?)null : Convert.ToInt64(reader["cantidad_orden"]);
                        var cantidadRecibidaTotal = Convert.ToInt64(reader["cantidad_recibida_total"]);

                        // ── FUENTE DE VERDAD: columnas persistidas por el endpoint
                        //    comparar-invoicebl-con-orden. Ya NO se recalcula aquí
                        //    con el JOIN, para que tabla y pantalla nunca diverjan.
                        var noPerteneceOrden = reader["no_pertenece_orden"] != DBNull.Value && Convert.ToBoolean(reader["no_pertenece_orden"]);
                        var excedeSolicitado = reader["excede_cantidad"] != DBNull.Value && Convert.ToBoolean(reader["excede_cantidad"]);

                        result.Add(new BlDetailExcelDto22
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Codigo = reader["codigo"]?.ToString() ?? string.Empty,
                            Chino = reader["chino"]?.ToString() ?? string.Empty,
                            DescripcionEspanol = reader["descripcion"]?.ToString() ?? string.Empty,
                            Cantidad = Convert.ToInt64(reader["cantidad"]),
                            CantidadLiquidada = Convert.ToInt64(reader["cantidad_liquidada"]),
                            Unidad = "Pcs",
                            PrecioUnitario = Convert.ToDecimal(reader["precio_unitario"]),
                            BlNombre = reader["bl_name_from_bl"]?.ToString() ?? string.Empty,
                            InvoiceBl = reader["invoicebl"]?.ToString() ?? string.Empty,
                            InvoiceN = reader["invoicen"]?.ToString() ?? string.Empty,
                            CodeNew = reader["code_new"] == DBNull.Value ? null : reader["code_new"].ToString(),
                            CodigoVhcrInvoice = reader["codigovhcr_invoice"] == DBNull.Value ? null : reader["codigovhcr_invoice"].ToString(),
                            EquivalentCode = reader["equivalent_code"] == DBNull.Value ? null : reader["equivalent_code"].ToString(),
                            CodigoVhcrOrden = reader["codigovhcr_orden"] == DBNull.Value ? null : reader["codigovhcr_orden"].ToString(),
                            UnitFobOrden = reader["unit_fob_orden"] == DBNull.Value ? null : Convert.ToDecimal(reader["unit_fob_orden"]),
                            UnitFobInvoice = Convert.ToDecimal(reader["unit_fob_invoice"]),
                            // ── Validación contra el maestro de partes (Oracle) ───
                            CodigoValidado = reader["codigo_validado"] != DBNull.Value && Convert.ToBoolean(reader["codigo_validado"]),
                            CodeNewValidado = reader["code_new_validado"] != DBNull.Value && Convert.ToBoolean(reader["code_new_validado"]),
                            CodigoVhcrValidado = reader["codigovhcr_validado"] != DBNull.Value && Convert.ToBoolean(reader["codigovhcr_validado"]),
                            // ── Validación contra la orden de compra original ─────
                            //    (leída de detalleinvoicebl, no recalculada)
                            NoPerteneceOrden = noPerteneceOrden,
                            CantidadOrden = cantidadOrden,
                            CantidadRecibidaTotal = cantidadRecibidaTotal,
                            ExcedeLoSolicitado = excedeSolicitado,
                            // ── Consolidación ─────────────────────────────────────
                            EsConsolidado = reader["es_consolidado"] != DBNull.Value && Convert.ToBoolean(reader["es_consolidado"]),
                        });
                    }
                }
            }
            if (result.Count == 0)
                return Ok(new { success = false, message = $"No se encontraron detalles para el BL con ID: {blId}" });
            return Ok(result);
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = $"Error al obtener los detalles del BL: {ex.Message}" });
        }
    }


    [HttpGet("bl-excel-pedi/{blId}")]
    public async Task<IActionResult> GetBlExcelDetailsPed(int blId)
    {
        List<BlDetailExcelDto2> result = new List<BlDetailExcelDto2>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                SELECT dib.id, dib.codigo, dib.chino, dib.descripcion, dib.cantidad, dib.precio_unitario,
                    ib.bl AS bl_name_from_invoicebl, b.nombre AS bl_name_from_bl, ib.invoicebl, ib.id as idibl, oc.invoicen
                FROM detalleinvoicebl dib
                JOIN invoicebl ib ON dib.invoiceblid = ib.id
                JOIN bl b ON ib.idbl = b.id
                JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                LEFT JOIN (SELECT iddetalle, SUM(cantidad) as cantidad_liquidada FROM liquidacionbl GROUP BY iddetalle) l ON l.iddetalle = dib.id
                WHERE b.id = @blId
                AND (COALESCE(l.cantidad_liquidada, 0) < dib.cantidad OR l.cantidad_liquidada IS NULL)
                ORDER BY dib.id", connection);
                command.Parameters.AddWithValue("@blId", blId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new BlDetailExcelDto2
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Codigo = reader["codigo"].ToString() ?? string.Empty,
                            Chino = reader["chino"].ToString() ?? string.Empty,
                            DescripcionEspanol = reader["descripcion"].ToString() ?? string.Empty,
                            Cantidad = Convert.ToInt64(reader["cantidad"]),
                            Unidad = "Pcs",
                            PrecioUnitario = Convert.ToDecimal(reader["precio_unitario"]),
                            BlNombre = reader["bl_name_from_bl"].ToString() ?? string.Empty,
                            InvoiceBl = reader["invoicebl"].ToString() ?? string.Empty,
                            Idibl = Convert.ToInt32(reader["idibl"]),
                            InvoiceN = reader["invoicen"].ToString() ?? string.Empty
                        });
                    }
                }
            }
            if (result.Count == 0) return NotFound($"No se encontraron detalles para el BL con ID: {blId}");
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error al obtener los detalles del BL para Excel: {ex.Message}"); }
    }

    [HttpGet("bl-excel-datos/{blId}")]
    public async Task<IActionResult> GetBlExcelDetails(int blId, [FromQuery] string codigo = null)
    {
        List<BlDetailExcelDto1> result = new List<BlDetailExcelDto1>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var sql = @"
                    SELECT dib.id, dib.codigo, dib.chino, dib.descripcion, dib.cantidad, dib.precio_unitario,
                        ib.bl AS bl_name_from_invoicebl, b.nombre AS bl_name_from_bl, ib.invoicebl, oc.invoicen
                    FROM detalleinvoicebl dib
                    JOIN invoicebl ib ON dib.invoiceblid = ib.id
                    JOIN bl b ON ib.idbl = b.id
                    JOIN ordenescompra oc ON ib.ordenid = oc.orden_id
                    LEFT JOIN (SELECT iddetalle, SUM(cantidad) as cantidad_liquidada FROM liquidacionbl GROUP BY iddetalle) l ON l.iddetalle = dib.id
                    WHERE b.id = @blId" +
                    (string.IsNullOrEmpty(codigo) ? "" : " AND LOWER(dib.codigo) LIKE LOWER(@codigo)") + @"
                    AND (COALESCE(l.cantidad_liquidada, 0) < dib.cantidad OR l.cantidad_liquidada IS NULL)
                    ORDER BY dib.id";
                var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("@blId", blId);
                if (!string.IsNullOrEmpty(codigo)) command.Parameters.AddWithValue("@codigo", $"%{codigo}%");
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new BlDetailExcelDto1
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            Codigo = reader["codigo"].ToString() ?? string.Empty,
                            Chino = reader["chino"].ToString() ?? string.Empty,
                            DescripcionEspanol = reader["descripcion"].ToString() ?? string.Empty,
                            Cantidad = Convert.ToInt64(reader["cantidad"]),
                            Unidad = "Pcs",
                            PrecioUnitario = Convert.ToDecimal(reader["precio_unitario"]),
                            BlNombre = reader["bl_name_from_bl"].ToString() ?? string.Empty,
                            InvoiceBl = reader["invoicebl"].ToString() ?? string.Empty,
                            InvoiceN = reader["invoicen"].ToString() ?? string.Empty
                        });
                    }
                }
            }
            if (result.Count == 0) return NotFound($"No se encontraron detalles para el BL con ID: {blId}" + (string.IsNullOrEmpty(codigo) ? "." : $" y código '{codigo}'."));
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error al obtener los detalles del BL para Excel: {ex.Message}"); }
    }

    [HttpPost("upload-file")]
    public async Task<IActionResult> UploadFile([FromForm] IFormFile file, [FromForm] int blId)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "No se ha seleccionado ningún archivo." });
        var allowedExtensions = new[] { ".pdf", ".xls", ".xlsx", ".xlsm", ".xlsb" };
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
            return BadRequest(new { message = $"Tipo de archivo no permitido. Solo se permiten: {string.Join(", ", allowedExtensions)}" });
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var blExistsCommand = new NpgsqlCommand("SELECT COUNT(*) FROM bl WHERE id = @blId", connection);
                blExistsCommand.Parameters.AddWithValue("blId", blId);
                if ((long)await blExistsCommand.ExecuteScalarAsync() == 0)
                    return NotFound(new { message = "El BL especificado no existe." });
            }
            var uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
            var webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsFolder = Path.Combine(webRootPath, _uploadPath, blId.ToString());
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true))
            {
                await file.CopyToAsync(fileStream);
                await fileStream.FlushAsync();
            }
            if (!System.IO.File.Exists(filePath)) return StatusCode(500, new { message = "Error: El archivo no se pudo guardar." });
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length == 0) { System.IO.File.Delete(filePath); return StatusCode(500, new { message = "Error: El archivo está vacío." }); }
            var rutaRelativa = Path.Combine(_uploadPath, blId.ToString(), uniqueFileName).Replace('\\', '/');
            var contentType = file.ContentType;
            if (string.IsNullOrEmpty(contentType) || contentType == "application/octet-stream")
            {
                contentType = fileExtension switch
                {
                    ".pdf" => "application/pdf",
                    ".xls" => "application/vnd.ms-excel",
                    ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    ".xlsm" => "application/vnd.ms-excel.sheet.macroEnabled.12",
                    ".xlsb" => "application/vnd.ms-excel.sheet.binary.macroEnabled.12",
                    _ => "application/octet-stream"
                };
            }
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var insertCommand = new NpgsqlCommand(
                    "INSERT INTO archivobl (idbl, nombreoriginal, nombreguardado, rutarelativa, tipoarchivo, tamano, fechacarga) VALUES (@idbl, @nombreoriginal, @nombreguardado, @rutarelativa, @tipoarchivo, @tamano, @fechacarga)",
                    connection);
                insertCommand.Parameters.AddWithValue("idbl", blId);
                insertCommand.Parameters.AddWithValue("nombreoriginal", TruncateString(file.FileName ?? "", 100));
                insertCommand.Parameters.AddWithValue("nombreguardado", TruncateString(uniqueFileName, 100));
                insertCommand.Parameters.AddWithValue("rutarelativa", TruncateString(rutaRelativa, 100));
                insertCommand.Parameters.AddWithValue("tipoarchivo", TruncateString(contentType, 100));
                insertCommand.Parameters.AddWithValue("tamano", fileInfo.Length);
                insertCommand.Parameters.AddWithValue("fechacarga", DateTime.Now);
                if (await insertCommand.ExecuteNonQueryAsync() == 0)
                {
                    System.IO.File.Delete(filePath);
                    return StatusCode(500, new { message = "Error al registrar el archivo en la base de datos." });
                }
            }
            return Ok(new { message = "Archivo subido y registrado correctamente.", fileName = uniqueFileName, originalName = file.FileName, size = fileInfo.Length, contentType });
        }
        catch (Exception ex) { return StatusCode(500, new { message = "Error interno al subir el archivo.", error = ex.Message }); }
    }

    private static string TruncateString(string input, int maxLength)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        return input.Length <= maxLength ? input : input.Substring(0, maxLength);
    }

    [HttpGet("archivos/{blId}")]
    public async Task<IActionResult> GetArchivosByBlId(int blId)
    {
        List<ArchivoBl> archivos = new List<ArchivoBl>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT * FROM archivobl WHERE idbl = @blId ORDER BY fechacarga DESC", connection);
                command.Parameters.AddWithValue("blId", blId);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        archivos.Add(new ArchivoBl
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("id")),
                            IdBl = reader.GetInt32(reader.GetOrdinal("idbl")),
                            NombreOriginal = reader.GetString(reader.GetOrdinal("nombreoriginal")),
                            NombreGuardado = reader.GetString(reader.GetOrdinal("nombreguardado")),
                            RutaRelativa = reader.GetString(reader.GetOrdinal("rutarelativa")),
                            TipoArchivo = reader.GetString(reader.GetOrdinal("tipoarchivo")),
                            Tamano = reader.GetInt64(reader.GetOrdinal("tamano")),
                            FechaCarga = reader.GetDateTime(reader.GetOrdinal("fechacarga"))
                        });
                    }
                }
            }
            if (!archivos.Any()) return NotFound(new { message = "No se encontraron archivos para el BL especificado." });
            return Ok(archivos);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpGet("download/{id}")]
    public async Task<IActionResult> DownloadFile(int id)
    {
        string rutaRelativa = null; string nombreOriginal = null; string tipoArchivo = null;
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand("SELECT rutarelativa, nombreoriginal, tipoarchivo FROM archivobl WHERE id = @id", connection);
                command.Parameters.AddWithValue("id", id);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync()) { rutaRelativa = reader.GetString(0); nombreOriginal = reader.GetString(1); tipoArchivo = reader.GetString(2); }
                    else return NotFound(new { message = "Archivo no encontrado." });
                }
            }
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", rutaRelativa);
            if (!System.IO.File.Exists(filePath)) return NotFound(new { message = "Archivo no encontrado en el servidor." });
            return File(new FileStream(filePath, FileMode.Open, FileAccess.Read), tipoArchivo, nombreOriginal);
        }
        catch (Exception ex) { return StatusCode(500, new { message = "Error interno al descargar el archivo: " + ex.Message }); }
    }

    [HttpGet("pedidos")]
    public async Task<IActionResult> GetPedidos()
    {
        List<PedidosBlResponseDto> result = new List<PedidosBlResponseDto>();
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var command = new NpgsqlCommand(@"
                    SELECT p.id, p.id_invoice_bl, p.id_detalle, p.cantidad, p.observacion, p.fecha, p.id_usuario,
                        ib.invoicebl AS invoice_bl_nombre, bl.nombre AS bl_nombre,
                        d.codigo AS codigo_detalle, d.descripcion AS descripcion_detalle,
                        u.nombre_usuario AS nombre_usuario
                    FROM pedidosbl p
                    LEFT JOIN invoicebl ib ON p.id_invoice_bl = ib.id
                    LEFT JOIN bl bl ON ib.idbl = bl.id
                    LEFT JOIN detalleinvoicebl d ON p.id_detalle = d.id
                    LEFT JOIN usuarios u ON p.id_usuario = u.id
                    ORDER BY p.fecha DESC", connection);
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(new PedidosBlResponseDto
                        {
                            Id = Convert.ToInt32(reader["id"]),
                            IdInvoiceBl = Convert.ToInt32(reader["id_invoice_bl"]),
                            IdDetalle = Convert.ToInt32(reader["id_detalle"]),
                            Cantidad = Convert.ToDecimal(reader["cantidad"]),
                            Observacion = reader["observacion"]?.ToString() ?? string.Empty,
                            Fecha = Convert.ToDateTime(reader["fecha"]),
                            IdUsuario = Convert.ToInt32(reader["id_usuario"]),
                            InvoiceBlNombre = reader["invoice_bl_nombre"]?.ToString() ?? string.Empty,
                            BlNombre = reader["bl_nombre"]?.ToString() ?? string.Empty,
                            CodigoDetalle = reader["codigo_detalle"]?.ToString() ?? string.Empty,
                            DescripcionDetalle = reader["descripcion_detalle"]?.ToString() ?? string.Empty,
                            NombreUsuario = reader["nombre_usuario"]?.ToString() ?? string.Empty
                        });
                    }
                }
            }
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest($"Error: {ex.Message}"); }
    }

    [HttpPost("pedidos")]
    public async Task<IActionResult> CreatePedido([FromBody] PedidosBlModel model)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try
        {
            using (var connection = new NpgsqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                var checkCommand = new NpgsqlCommand(@"
                    SELECT (SELECT COUNT(*) FROM invoicebl WHERE id = @idInvoiceBl) as invoice_exists,
                           (SELECT COUNT(*) FROM detalleinvoicebl WHERE id = @idDetalle) as detalle_exists,
                           (SELECT COUNT(*) FROM usuarios WHERE id = @idUsuario) as usuario_exists", connection);
                checkCommand.Parameters.AddWithValue("@idInvoiceBl", model.IdInvoiceBl);
                checkCommand.Parameters.AddWithValue("@idDetalle", model.IdDetalle);
                checkCommand.Parameters.AddWithValue("@idUsuario", model.IdUsuario);
                using (var reader = await checkCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        if (Convert.ToInt32(reader["invoice_exists"]) == 0) return BadRequest($"No existe InvoiceBL con ID: {model.IdInvoiceBl}");
                        if (Convert.ToInt32(reader["detalle_exists"]) == 0) return BadRequest($"No existe Detalle con ID: {model.IdDetalle}");
                        if (Convert.ToInt32(reader["usuario_exists"]) == 0) return BadRequest($"No existe Usuario con ID: {model.IdUsuario}");
                    }
                }
                var command = new NpgsqlCommand(@"
                    INSERT INTO pedidosbl (id_invoice_bl, id_detalle, cantidad, observacion, id_usuario)
                    VALUES (@idInvoiceBl, @idDetalle, @cantidad, @observacion, @idUsuario) RETURNING id", connection);
                command.Parameters.AddWithValue("@idInvoiceBl", model.IdInvoiceBl);
                command.Parameters.AddWithValue("@idDetalle", model.IdDetalle);
                command.Parameters.AddWithValue("@cantidad", model.Cantidad);
                command.Parameters.AddWithValue("@observacion", model.Observacion ?? string.Empty);
                command.Parameters.AddWithValue("@idUsuario", model.IdUsuario);
                var newId = await command.ExecuteScalarAsync();
                return Ok(new { success = true, message = "Pedido creado exitosamente", id = newId, data = new { id = newId, idInvoiceBl = model.IdInvoiceBl, idDetalle = model.IdDetalle, cantidad = model.Cantidad, observacion = model.Observacion, idUsuario = model.IdUsuario } });
            }
        }
        catch (Exception ex) { return BadRequest($"Error al crear el pedido: {ex.Message}"); }
    }

    [HttpPost("upload-equivalentes-excel")]
    public async Task<IActionResult> UploadEquivalentesExcel([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "No se ha seleccionado ningún archivo." });
        var allowedExtensions = new[] { ".xls", ".xlsx", ".xlsm", ".xlsb" };
        var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(fileExtension))
            return BadRequest(new { message = $"Tipo de archivo no permitido. Solo se permiten archivos Excel: {string.Join(", ", allowedExtensions)}" });
        var insertedRecords = new List<EquivalentesDto>();
        var errors = new List<string>();
        var skippedRecords = new List<string>();
        try
        {
            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                stream.Position = 0;
                ExcelPackage.License.SetNonCommercialOrganization("ramsoft");
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                    if (worksheet == null) return BadRequest(new { message = "El archivo Excel no contiene ninguna hoja de trabajo." });
                    var rowCount = worksheet.Dimension?.Rows ?? 0;
                    var colCount = worksheet.Dimension?.Columns ?? 0;
                    if (rowCount <= 1) return BadRequest(new { message = "El archivo Excel no contiene datos válidos." });
                    var headers = new Dictionary<string, int>();
                    for (int col = 1; col <= colCount; col++)
                    {
                        var header = worksheet.Cells[1, col].Text?.Trim().ToUpper();
                        if (!string.IsNullOrEmpty(header)) headers[header] = col;
                    }
                    var codsistemaCol = GetColumnIndex(headers, "CODSISTEMA", "CODIGO SISTEMA", "COD_SISTEMA", "CODIGO_SISTEMA");
                    var codoriginalCol = GetColumnIndex(headers, "CODORIGINAL", "CODIGO ORIGINAL", "COD_ORIGINAL", "CODIGO_ORIGINAL");
                    var chinoCol = GetColumnIndex(headers, "CHINO", "DESCRIPCION CHINA", "DESC_CHINA");
                    var descripcionCol = GetColumnIndex(headers, "DESCRIPCION", "DESCRIPCION ESPANOL", "DESC_ESPANOL", "DESCRIPCION_ESPANOL");
                    var codigo1Col = GetColumnIndex(headers, "CODIGO1", "OTRO CODIGO 1", "COD1", "CODIGO_1");
                    var codigo2Col = GetColumnIndex(headers, "CODIGO2", "OTRO CODIGO 2", "COD2", "CODIGO_2");
                    var codigo3Col = GetColumnIndex(headers, "CODIGO3", "OTRO CODIGO 3", "COD3", "CODIGO_3");
                    var codigo4Col = GetColumnIndex(headers, "CODIGO4", "OTRO CODIGO 4", "COD4", "CODIGO_4");
                    var codigo5Col = GetColumnIndex(headers, "CODIGO5", "OTRO CODIGO 5", "COD5", "CODIGO_5");
                    if (codsistemaCol == -1) return BadRequest(new { message = "No se encontró la columna obligatoria 'codsistema'." });
                    using (var connection = new NpgsqlConnection(_connectionString))
                    {
                        await connection.OpenAsync();
                        for (int row = 2; row <= rowCount; row++)
                        {
                            try
                            {
                                var codsistema = worksheet.Cells[row, codsistemaCol].Text?.Trim();
                                if (string.IsNullOrWhiteSpace(codsistema)) { skippedRecords.Add($"Fila {row}: codsistema es obligatorio"); continue; }
                                var checkCommand = new NpgsqlCommand("SELECT COUNT(*) FROM equivalentes WHERE codsistema = @codsistema", connection);
                                checkCommand.Parameters.AddWithValue("@codsistema", codsistema);
                                if (Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) > 0) { skippedRecords.Add($"Fila {row}: El código de sistema '{codsistema}' ya existe"); continue; }
                                var codoriginal = codoriginalCol != -1 ? worksheet.Cells[row, codoriginalCol].Text?.Trim() : null;
                                var chino = chinoCol != -1 ? worksheet.Cells[row, chinoCol].Text?.Trim() : null;
                                var descripcion = descripcionCol != -1 ? worksheet.Cells[row, descripcionCol].Text?.Trim() : null;
                                var codigo1 = codigo1Col != -1 ? worksheet.Cells[row, codigo1Col].Text?.Trim() : null;
                                var codigo2 = codigo2Col != -1 ? worksheet.Cells[row, codigo2Col].Text?.Trim() : null;
                                var codigo3 = codigo3Col != -1 ? worksheet.Cells[row, codigo3Col].Text?.Trim() : null;
                                var codigo4 = codigo4Col != -1 ? worksheet.Cells[row, codigo4Col].Text?.Trim() : null;
                                var codigo5 = codigo5Col != -1 ? worksheet.Cells[row, codigo5Col].Text?.Trim() : null;
                                var insertCommand = new NpgsqlCommand(@"INSERT INTO equivalentes (codsistema, codoriginal, chino, descripcion, codigo1, codigo2, codigo3, codigo4, codigo5) VALUES (@codsistema, @codoriginal, @chino, @descripcion, @codigo1, @codigo2, @codigo3, @codigo4, @codigo5) RETURNING id", connection);
                                insertCommand.Parameters.AddWithValue("@codsistema", codsistema);
                                insertCommand.Parameters.AddWithValue("@codoriginal", codoriginal ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@chino", chino ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@descripcion", descripcion ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@codigo1", codigo1 ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@codigo2", codigo2 ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@codigo3", codigo3 ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@codigo4", codigo4 ?? (object)DBNull.Value);
                                insertCommand.Parameters.AddWithValue("@codigo5", codigo5 ?? (object)DBNull.Value);
                                var newId = await insertCommand.ExecuteScalarAsync();
                                insertedRecords.Add(new EquivalentesDto { Id = Convert.ToInt32(newId), Codsistema = codsistema, Codoriginal = codoriginal, Chino = chino, Descripcion = descripcion, Codigo1 = codigo1, Codigo2 = codigo2, Codigo3 = codigo3, Codigo4 = codigo4, Codigo5 = codigo5 });
                            }
                            catch (Exception ex) { errors.Add($"Fila {row}: {ex.Message}"); }
                        }
                    }
                }
            }
            return Ok(new { success = true, message = $"Proceso completado. {insertedRecords.Count} registros insertados.", summary = new { totalProcessed = insertedRecords.Count + skippedRecords.Count + errors.Count, inserted = insertedRecords.Count, skipped = skippedRecords.Count, errors = errors.Count }, insertedRecords, skippedRecords, errors });
        }
        catch (Exception ex) { return StatusCode(500, new { message = $"Error al procesar el archivo Excel: {ex.Message}" }); }
    }

    private static int GetColumnIndex(Dictionary<string, int> headers, params string[] possibleNames)
    {
        foreach (var name in possibleNames)
            if (headers.ContainsKey(name.ToUpper())) return headers[name.ToUpper()];
        return -1;
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // PAGOS / ANTICIPOS
    // ══════════════════════════════════════════════════════════════════════════════

    // ─── GET api/bl/pagos/invoicebl/{invoiceblId} ────────────────────────────────
    [HttpGet("pagos/invoicebl/{invoiceblId}")]
    public async Task<IActionResult> GetPagosByInvoiceBl(int invoiceblId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM invoicebl WHERE id = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", invoiceblId);
            if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                return NotFound($"No existe InvoiceBL con ID {invoiceblId}.");

            var pagoCmd = new NpgsqlCommand(@"
                SELECT pa.id, pa.invoicebl_id, pa.orden_id, pa.bl_id,
                    pa.monto, pa.moneda, pa.tipo_pago, pa.fecha_pago,
                    pa.referencia, pa.observaciones, pa.estado,
                    pa.idusuario, pa.created_at,
                    ib.invoicebl AS invoicebl_nombre,
                    b.nombre     AS bl_nombre,
                    oc.invoicen  AS orden_invoice
                FROM pagos_anticipos pa
                LEFT JOIN invoicebl  ib ON ib.id = pa.invoicebl_id
                LEFT JOIN bl          b ON  b.id = pa.bl_id
                LEFT JOIN ordenescompra oc ON oc.orden_id = pa.orden_id
                WHERE pa.invoicebl_id = @invoiceblId
                ORDER BY pa.fecha_pago DESC, pa.id DESC", connection);
            pagoCmd.Parameters.AddWithValue("@invoiceblId", invoiceblId);

            var pagos = new List<PagoAnticipo>();
            using (var reader = await pagoCmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    pagos.Add(new PagoAnticipo
                    {
                        Id = Convert.ToInt32(reader["id"]),
                        InvoiceBlId = Convert.ToInt32(reader["invoicebl_id"]),
                        OrdenId = Convert.ToInt32(reader["orden_id"]),
                        BlId = reader["bl_id"] == DBNull.Value ? null : Convert.ToInt32(reader["bl_id"]),
                        Monto = Convert.ToDecimal(reader["monto"]),
                        Moneda = reader["moneda"]?.ToString() ?? "USD",
                        TipoPago = reader["tipo_pago"]?.ToString() ?? "ANTICIPO",
                        FechaPago = Convert.ToDateTime(reader["fecha_pago"]),
                        Referencia = reader["referencia"] == DBNull.Value ? null : reader["referencia"].ToString(),
                        Observaciones = reader["observaciones"] == DBNull.Value ? null : reader["observaciones"].ToString(),
                        Estado = reader["estado"]?.ToString() ?? "REGISTRADO",
                        IdUsuario = reader["idusuario"] == DBNull.Value ? null : Convert.ToInt32(reader["idusuario"]),
                        CreatedAt = Convert.ToDateTime(reader["created_at"]),
                        InvoiceBlNombre = reader["invoicebl_nombre"]?.ToString(),
                        BlNombre = reader["bl_nombre"]?.ToString(),
                        OrdenInvoice = reader["orden_invoice"]?.ToString(),
                    });
                }
            }

            if (pagos.Count > 0)
            {
                var docCmd = new NpgsqlCommand(@"
                    SELECT id, pago_id, invoicebl_id, nombre_archivo, ruta_archivo,
                           tipo_documento, tamanio_bytes, subido_por, created_at
                    FROM pagos_documentos WHERE pago_id = ANY(@ids) ORDER BY created_at DESC",
                    connection);
                docCmd.Parameters.AddWithValue("@ids", pagos.Select(p => p.Id).ToArray());

                using var docReader = await docCmd.ExecuteReaderAsync();
                var docsPorPago = new Dictionary<int, List<PagoDocumento>>();
                while (await docReader.ReadAsync())
                {
                    var doc = new PagoDocumento
                    {
                        Id = Convert.ToInt32(docReader["id"]),
                        PagoId = Convert.ToInt32(docReader["pago_id"]),
                        InvoiceBlId = Convert.ToInt32(docReader["invoicebl_id"]),
                        NombreArchivo = docReader["nombre_archivo"]?.ToString() ?? string.Empty,
                        RutaArchivo = docReader["ruta_archivo"]?.ToString() ?? string.Empty,
                        TipoDocumento = docReader["tipo_documento"]?.ToString() ?? "COMPROBANTE",
                        TamanioBytes = docReader["tamanio_bytes"] == DBNull.Value ? null : Convert.ToInt64(docReader["tamanio_bytes"]),
                        SubidoPor = docReader["subido_por"] == DBNull.Value ? null : Convert.ToInt32(docReader["subido_por"]),
                        CreatedAt = Convert.ToDateTime(docReader["created_at"])
                    };
                    if (!docsPorPago.ContainsKey(doc.PagoId)) docsPorPago[doc.PagoId] = new List<PagoDocumento>();
                    docsPorPago[doc.PagoId].Add(doc);
                }
                foreach (var pago in pagos)
                    if (docsPorPago.ContainsKey(pago.Id)) pago.Documentos = docsPorPago[pago.Id];
            }

            var totalPagado = pagos.Where(p => p.Estado != "ANULADO").Sum(p => p.Monto);
            var totalAnticipo = pagos.Where(p => p.TipoPago == "ANTICIPO" && p.Estado != "ANULADO").Sum(p => p.Monto);
            var totalPagoFinal = pagos.Where(p => p.TipoPago == "PAGO_FINAL" && p.Estado != "ANULADO").Sum(p => p.Monto);

            return Ok(new { invoiceblId, totalPagos = pagos.Count, totalPagado, totalAnticipo, totalPagoFinal, pagos });
        }
        catch (Exception ex) { return BadRequest($"Error al obtener pagos: {ex.Message}"); }
    }

    // ─── GET api/bl/pagos/orden/{ordenId} ────────────────────────────────────────
    // ─── GET api/bl/pagos/orden/{ordenId} ────────────────────────────────────────
    [HttpGet("pagos/orden/{ordenId}")]
    public async Task<IActionResult> GetPagosByOrden(int ordenId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new NpgsqlCommand(@"
            SELECT pa.id, pa.invoicebl_id, pa.orden_id, pa.bl_id,
                pa.monto, pa.moneda, pa.tipo_pago, pa.fecha_pago,
                pa.referencia, pa.observaciones, pa.estado, pa.idusuario, pa.created_at,
                ib.invoicebl AS invoicebl_nombre, b.nombre AS bl_nombre, oc.invoicen AS orden_invoice
            FROM pagos_anticipos pa
            LEFT JOIN invoicebl  ib ON ib.id = pa.invoicebl_id
            LEFT JOIN bl          b ON  b.id = pa.bl_id
            LEFT JOIN ordenescompra oc ON oc.orden_id = pa.orden_id
            WHERE pa.orden_id = @ordenId ORDER BY pa.fecha_pago DESC, pa.id DESC", connection);
            cmd.Parameters.AddWithValue("@ordenId", ordenId);

            var pagos = new List<PagoAnticipo>();
            var idsPagos = new List<int>();

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var id = Convert.ToInt32(reader["id"]);
                    idsPagos.Add(id);
                    pagos.Add(new PagoAnticipo
                    {
                        Id = id,
                        // ✅ ahora invoicebl_id puede ser null (anticipo por orden)
                        InvoiceBlId = reader["invoicebl_id"] == DBNull.Value ? null : Convert.ToInt32(reader["invoicebl_id"]),
                        OrdenId = Convert.ToInt32(reader["orden_id"]),
                        BlId = reader["bl_id"] == DBNull.Value ? null : Convert.ToInt32(reader["bl_id"]),
                        Monto = Convert.ToDecimal(reader["monto"]),
                        Moneda = reader["moneda"]?.ToString() ?? "USD",
                        TipoPago = reader["tipo_pago"]?.ToString() ?? "ANTICIPO",
                        FechaPago = Convert.ToDateTime(reader["fecha_pago"]),
                        Referencia = reader["referencia"] == DBNull.Value ? null : reader["referencia"].ToString(),
                        Observaciones = reader["observaciones"] == DBNull.Value ? null : reader["observaciones"].ToString(),
                        Estado = reader["estado"]?.ToString() ?? "REGISTRADO",
                        IdUsuario = reader["idusuario"] == DBNull.Value ? null : Convert.ToInt32(reader["idusuario"]),
                        CreatedAt = Convert.ToDateTime(reader["created_at"]),
                        InvoiceBlNombre = reader["invoicebl_nombre"]?.ToString(),
                        BlNombre = reader["bl_nombre"]?.ToString(),
                        OrdenInvoice = reader["orden_invoice"]?.ToString(),
                    });
                }
            }

            // Documentos de esos pagos
            if (idsPagos.Count > 0)
            {
                var docCmd = new NpgsqlCommand(@"
                SELECT id, pago_id, invoicebl_id, nombre_archivo, ruta_archivo,
                       tipo_documento, tamanio_bytes, subido_por, created_at
                FROM pagos_documentos WHERE pago_id = ANY(@ids) ORDER BY created_at DESC",
                    connection);
                docCmd.Parameters.AddWithValue("@ids", idsPagos.ToArray());

                using var docReader = await docCmd.ExecuteReaderAsync();
                var docsPorPago = new Dictionary<int, List<PagoDocumento>>();
                while (await docReader.ReadAsync())
                {
                    var doc = new PagoDocumento
                    {
                        Id = Convert.ToInt32(docReader["id"]),
                        PagoId = Convert.ToInt32(docReader["pago_id"]),
                        InvoiceBlId = docReader["invoicebl_id"] == DBNull.Value ? 0 : Convert.ToInt32(docReader["invoicebl_id"]),
                        NombreArchivo = docReader["nombre_archivo"]?.ToString() ?? string.Empty,
                        RutaArchivo = docReader["ruta_archivo"]?.ToString() ?? string.Empty,
                        TipoDocumento = docReader["tipo_documento"]?.ToString() ?? "COMPROBANTE",
                        TamanioBytes = docReader["tamanio_bytes"] == DBNull.Value ? null : Convert.ToInt64(docReader["tamanio_bytes"]),
                        SubidoPor = docReader["subido_por"] == DBNull.Value ? null : Convert.ToInt32(docReader["subido_por"]),
                        CreatedAt = Convert.ToDateTime(docReader["created_at"])
                    };
                    if (!docsPorPago.ContainsKey(doc.PagoId)) docsPorPago[doc.PagoId] = new List<PagoDocumento>();
                    docsPorPago[doc.PagoId].Add(doc);
                }
                foreach (var pago in pagos)
                    if (docsPorPago.ContainsKey(pago.Id)) pago.Documentos = docsPorPago[pago.Id];
            }

            var totalPagado = pagos.Where(p => p.Estado != "ANULADO").Sum(p => p.Monto);
            var totalAnticipo = pagos.Where(p => p.TipoPago == "ANTICIPO" && p.Estado != "ANULADO").Sum(p => p.Monto);

            return Ok(new { ordenId, totalPagos = pagos.Count, totalPagado, totalAnticipo, pagos });
        }
        catch (Exception ex) { return BadRequest($"Error al obtener pagos por orden: {ex.Message}"); }
    }
    // ─── POST api/bl/pagos ───────────────────────────────────────────────────────
    // ─── POST api/bl/pagos ───────────────────────────────────────────────────────
    [HttpPost("pagos")]
    public async Task<IActionResult> CreatePago([FromBody] PagoAnticipoCreateModel model)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var tiposValidos = new[] { "ANTICIPO", "PAGO_FINAL", "SALDO", "AJUSTE" };
        if (!tiposValidos.Contains(model.TipoPago.ToUpper()))
            return BadRequest($"TipoPago inválido. Valores permitidos: {string.Join(", ", tiposValidos)}");
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // La orden SIEMPRE es obligatoria
            var checkOrden = new NpgsqlCommand("SELECT COUNT(*) FROM ordenescompra WHERE orden_id = @ordenId", connection);
            checkOrden.Parameters.AddWithValue("@ordenId", model.OrdenId);
            if (Convert.ToInt32(await checkOrden.ExecuteScalarAsync()) == 0)
                return BadRequest($"No existe Orden con ID {model.OrdenId}.");

            // El InvoiceBL es OPCIONAL: solo se valida si viene
            if (model.InvoiceBlId.HasValue)
            {
                var checkIbl = new NpgsqlCommand("SELECT COUNT(*) FROM invoicebl WHERE id = @id", connection);
                checkIbl.Parameters.AddWithValue("@id", model.InvoiceBlId.Value);
                if (Convert.ToInt32(await checkIbl.ExecuteScalarAsync()) == 0)
                    return BadRequest($"No existe InvoiceBL con ID {model.InvoiceBlId}.");
            }

            var insertCmd = new NpgsqlCommand(@"
            INSERT INTO public.pagos_anticipos
                (invoicebl_id, orden_id, bl_id, monto, moneda, tipo_pago,
                 fecha_pago, referencia, observaciones, estado, idusuario)
            VALUES (@invoiceblId, @ordenId, @blId, @monto, @moneda, @tipoPago,
                    @fechaPago, @referencia, @observaciones, 'REGISTRADO', @idUsuario)
            RETURNING id, created_at", connection);
            insertCmd.Parameters.AddWithValue("@invoiceblId", model.InvoiceBlId.HasValue ? (object)model.InvoiceBlId.Value : DBNull.Value);
            insertCmd.Parameters.AddWithValue("@ordenId", model.OrdenId);
            insertCmd.Parameters.AddWithValue("@blId", model.BlId.HasValue ? (object)model.BlId.Value : DBNull.Value);
            insertCmd.Parameters.AddWithValue("@monto", model.Monto);
            insertCmd.Parameters.AddWithValue("@moneda", model.Moneda);
            insertCmd.Parameters.AddWithValue("@tipoPago", model.TipoPago.ToUpper());
            insertCmd.Parameters.AddWithValue("@fechaPago", model.FechaPago);
            insertCmd.Parameters.AddWithValue("@referencia", string.IsNullOrEmpty(model.Referencia) ? DBNull.Value : (object)model.Referencia);
            insertCmd.Parameters.AddWithValue("@observaciones", string.IsNullOrEmpty(model.Observaciones) ? DBNull.Value : (object)model.Observaciones);
            insertCmd.Parameters.AddWithValue("@idUsuario", model.IdUsuario.HasValue ? (object)model.IdUsuario.Value : DBNull.Value);

            using var reader = await insertCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return Ok(new { mensaje = "Pago registrado correctamente.", id = Convert.ToInt32(reader["id"]), createdAt = Convert.ToDateTime(reader["created_at"]), estado = "REGISTRADO", data = model });
            return BadRequest("No se pudo registrar el pago.");
        }
        catch (Exception ex) { return BadRequest($"Error al registrar pago: {ex.Message}"); }
    }


    // ─── PATCH api/bl/pagos/{pagoId}/estado ─────────────────────────────────────
    [HttpPatch("pagos/{pagoId}/estado")]
    public async Task<IActionResult> CambiarEstadoPago(int pagoId, [FromBody] CambiarEstadoPagoDto dto)
    {
        var estadosValidos = new[] { "REGISTRADO", "CONFIRMADO", "ANULADO" };
        if (!estadosValidos.Contains(dto.Estado.ToUpper()))
            return BadRequest($"Estado inválido. Valores permitidos: {string.Join(", ", estadosValidos)}");
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new NpgsqlCommand(@"
                UPDATE public.pagos_anticipos SET estado = @estado, updated_at = NOW()
                WHERE id = @id RETURNING id, estado, monto, tipo_pago, fecha_pago", connection);
            cmd.Parameters.AddWithValue("@estado", dto.Estado.ToUpper());
            cmd.Parameters.AddWithValue("@id", pagoId);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return Ok(new { mensaje = $"Pago #{pagoId} actualizado a '{dto.Estado}'.", id = Convert.ToInt32(reader["id"]), estado = reader["estado"]?.ToString(), monto = Convert.ToDecimal(reader["monto"]), tipoPago = reader["tipo_pago"]?.ToString(), fechaPago = Convert.ToDateTime(reader["fecha_pago"]) });
            return NotFound($"No existe pago con ID {pagoId}.");
        }
        catch (Exception ex) { return BadRequest($"Error al cambiar estado del pago: {ex.Message}"); }
    }

    // ─── DELETE api/bl/pagos/{pagoId} ───────────────────────────────────────────
    [HttpDelete("pagos/{pagoId}")]
    public async Task<IActionResult> DeletePago(int pagoId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();
            try
            {
                var checkCmd = new NpgsqlCommand("SELECT estado FROM public.pagos_anticipos WHERE id = @id", connection, transaction);
                checkCmd.Parameters.AddWithValue("@id", pagoId);
                var estado = await checkCmd.ExecuteScalarAsync();
                if (estado == null || estado == DBNull.Value) return NotFound($"No existe pago con ID {pagoId}.");
                if (estado.ToString() != "REGISTRADO") return BadRequest($"Solo se pueden eliminar pagos en estado REGISTRADO. Estado actual: {estado}");
                var delDocsCmd = new NpgsqlCommand("DELETE FROM public.pagos_documentos WHERE pago_id = @id", connection, transaction);
                delDocsCmd.Parameters.AddWithValue("@id", pagoId);
                int docsEliminados = await delDocsCmd.ExecuteNonQueryAsync();
                var delCmd = new NpgsqlCommand("DELETE FROM public.pagos_anticipos WHERE id = @id", connection, transaction);
                delCmd.Parameters.AddWithValue("@id", pagoId);
                await delCmd.ExecuteNonQueryAsync();
                await transaction.CommitAsync();
                return Ok(new { mensaje = $"Pago #{pagoId} eliminado correctamente.", pagoId, docsEliminados });
            }
            catch { await transaction.RollbackAsync(); throw; }
        }
        catch (Exception ex) { return BadRequest($"Error al eliminar pago: {ex.Message}"); }
    }

    // ─── POST api/bl/pagos/{pagoId}/documentos ───────────────────────────────────
    [HttpPost("pagos/{pagoId}/documentos1")]
    public async Task<IActionResult> SubirDocumentoPago(
        int pagoId,
        [FromForm] IFormFile file,
        [FromForm] string tipoDocumento = "COMPROBANTE",
        [FromForm] int? subidoPor = null)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "No se seleccionó ningún archivo." });
        var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".xls", ".xlsx" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
            return BadRequest(new { message = $"Extensión no permitida. Permitidas: {string.Join(", ", allowedExtensions)}" });
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var checkCmd = new NpgsqlCommand("SELECT invoicebl_id FROM public.pagos_anticipos WHERE id = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", pagoId);
            var invoiceblIdObj = await checkCmd.ExecuteScalarAsync();
            if (invoiceblIdObj == null || invoiceblIdObj == DBNull.Value)
                return NotFound($"No existe pago con ID {pagoId}.");
            int invoiceblId = Convert.ToInt32(invoiceblIdObj);
            var uniqueFileName = $"{Guid.NewGuid()}{ext}";
            var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "pagos", pagoId.ToString());
            Directory.CreateDirectory(uploadFolder);
            var filePath = Path.Combine(uploadFolder, uniqueFileName);
            var rutaRelativa = $"uploads/pagos/{pagoId}/{uniqueFileName}";
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true))
            {
                await file.CopyToAsync(fs);
                await fs.FlushAsync();
            }
            var fileInfo = new FileInfo(filePath);
            var insertCmd = new NpgsqlCommand(@"
                INSERT INTO public.pagos_documentos
                    (pago_id, invoicebl_id, nombre_archivo, ruta_archivo, tipo_documento, tamanio_bytes, subido_por)
                VALUES (@pagoId, @invoiceblId, @nombreArchivo, @rutaArchivo, @tipoDocumento, @tamanio, @subidoPor)
                RETURNING id, created_at", connection);
            insertCmd.Parameters.AddWithValue("@pagoId", pagoId);
            insertCmd.Parameters.AddWithValue("@invoiceblId", invoiceblId);
            insertCmd.Parameters.AddWithValue("@nombreArchivo", TruncateString(file.FileName, 255));
            insertCmd.Parameters.AddWithValue("@rutaArchivo", rutaRelativa);
            insertCmd.Parameters.AddWithValue("@tipoDocumento", tipoDocumento.ToUpper());
            insertCmd.Parameters.AddWithValue("@tamanio", fileInfo.Length);
            insertCmd.Parameters.AddWithValue("@subidoPor", subidoPor.HasValue ? (object)subidoPor.Value : DBNull.Value);
            using var reader = await insertCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                return Ok(new { mensaje = "Documento subido correctamente.", id = Convert.ToInt32(reader["id"]), pagoId, invoiceblId, nombreArchivo = file.FileName, rutaArchivo = rutaRelativa, tamanioBytes = fileInfo.Length, createdAt = Convert.ToDateTime(reader["created_at"]) });
            return BadRequest("No se pudo registrar el documento.");
        }
        catch (Exception ex) { return BadRequest($"Error al subir documento: {ex.Message}"); }
    }

    [HttpGet("pagos/{pagoId}/documentos/{docId}/download")]
    public async Task<IActionResult> DownloadDocumentoPago(int pagoId, int docId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // Traer la ruta y el nombre original del documento
            var cmd = new NpgsqlCommand(@"
            SELECT ruta_archivo, nombre_archivo
            FROM public.pagos_documentos
            WHERE id = @docId AND pago_id = @pagoId", connection);
            cmd.Parameters.AddWithValue("@docId", docId);
            cmd.Parameters.AddWithValue("@pagoId", pagoId);

            string? rutaParaBd = null;
            string? nombreOriginal = null;
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    rutaParaBd = reader.GetString(0);
                    nombreOriginal = reader.GetString(1);
                }
            }

            if (rutaParaBd == null)
                return NotFound($"No existe documento {docId} para el pago {pagoId}.");

            // Reconstruir la ruta física desde wwwroot
            var rutaFisica = Path.Combine(
                Directory.GetCurrentDirectory(), "wwwroot",
                rutaParaBd.Replace('/', Path.DirectorySeparatorChar));

            if (!System.IO.File.Exists(rutaFisica))
                return NotFound($"El archivo no se encuentra en el servidor: {rutaParaBd}");

            // Determinar el content-type según la extensión
            var ext = Path.GetExtension(rutaFisica).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".xls" => "application/vnd.ms-excel",
                _ => "application/octet-stream"
            };

            var bytes = await System.IO.File.ReadAllBytesAsync(rutaFisica);
            // El tercer parámetro (nombreOriginal) hace que se descargue con el nombre original
            return File(bytes, contentType, nombreOriginal);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error al descargar documento: {ex.Message}");
        }
    }


    // ─── GET api/bl/pagos/{pagoId}/documentos/{docId}/download ──────────────────
    [HttpPost("pagos/{pagoId}/documentos")]
    public async Task<IActionResult> UploadDocumentoPago(
int pagoId,
[FromForm] IFormFile archivo,
[FromForm] string tipoDocumento = "COMPROBANTE")
    {
        if (archivo == null || archivo.Length == 0)
            return BadRequest("Debe adjuntar un archivo.");
        if (archivo.Length > 15 * 1024 * 1024)
            return BadRequest("El archivo supera el tamaño máximo de 15 MB.");
        var extensionesValidas = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".xlsx", ".xls" };
        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!extensionesValidas.Contains(ext))
            return BadRequest($"Extensión no permitida. Válidas: {string.Join(", ", extensionesValidas)}");
        var tiposValidos = new[] { "COMPROBANTE", "FACTURA", "TRANSFERENCIA", "OTRO" };
        tipoDocumento = (tipoDocumento ?? "COMPROBANTE").ToUpper();
        if (!tiposValidos.Contains(tipoDocumento))
            return BadRequest($"TipoDocumento inválido. Valores permitidos: {string.Join(", ", tiposValidos)}");
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            // ✅ Verificar el pago y traer su invoicebl_id (puede venir null)
            var checkPago = new NpgsqlCommand(
                "SELECT invoicebl_id FROM public.pagos_anticipos WHERE id = @pagoId", connection);
            checkPago.Parameters.AddWithValue("@pagoId", pagoId);
            var result = await checkPago.ExecuteScalarAsync();
            if (result == null)
                return BadRequest($"No existe pago con ID {pagoId}.");
            // Si el pago no tiene BL asociado, insertamos NULL en lugar de rechazar
            int? invoiceblId = result == DBNull.Value ? null : Convert.ToInt32(result);
            // Guardar físicamente bajo wwwroot/uploads/pagos/{pagoId}/
            var rutaRelativa = Path.Combine("uploads", "pagos", pagoId.ToString());
            var carpetaFisica = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", rutaRelativa);
            Directory.CreateDirectory(carpetaFisica);
            // Nombre único en disco, conservando el original para la descarga
            var nombreOriginal = Path.GetFileName(archivo.FileName);
            var nombreDisco = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
            var rutaFisica = Path.Combine(carpetaFisica, nombreDisco);
            using (var stream = new FileStream(rutaFisica, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }
            // Ruta relativa que el endpoint de descarga sabe reconstruir
            var rutaParaBd = Path.Combine(rutaRelativa, nombreDisco).Replace('\\', '/');
            var insertCmd = new NpgsqlCommand(@"
    INSERT INTO public.pagos_documentos
        (pago_id, invoicebl_id, tipo_documento, nombre_archivo, ruta_archivo, created_at)
    VALUES (@pagoId, @invoiceblId, @tipoDocumento, @nombreArchivo, @rutaArchivo, NOW())
    RETURNING id", connection);
            insertCmd.Parameters.AddWithValue("@pagoId", pagoId);
            insertCmd.Parameters.AddWithValue("@invoiceblId", (object?)invoiceblId ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("@tipoDocumento", tipoDocumento);
            insertCmd.Parameters.AddWithValue("@nombreArchivo", nombreOriginal);
            insertCmd.Parameters.AddWithValue("@rutaArchivo", rutaParaBd);
            var nuevoId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());
            return Ok(new
            {
                mensaje = "Documento registrado correctamente.",
                id = nuevoId,
                pagoId,
                invoiceblId,
                tipoDocumento,
                nombreArchivo = nombreOriginal,
                rutaArchivo = rutaParaBd
            });
        }
        catch (Exception ex) { return BadRequest($"Error al subir documento: {ex.Message}"); }
    }


    // ─── DELETE api/bl/pagos/{pagoId}/documentos/{docId} ────────────────────────
    [HttpDelete("pagos/{pagoId}/documentos/{docId}")]
    public async Task<IActionResult> DeleteDocumentoPago(int pagoId, int docId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            var cmd = new NpgsqlCommand("DELETE FROM public.pagos_documentos WHERE id = @id AND pago_id = @pagoId RETURNING ruta_archivo", connection);
            cmd.Parameters.AddWithValue("@id", docId);
            cmd.Parameters.AddWithValue("@pagoId", pagoId);
            using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return NotFound($"No existe documento con ID {docId} para el pago {pagoId}.");
            var ruta = reader["ruta_archivo"]?.ToString();
            reader.Close();
            if (!string.IsNullOrEmpty(ruta))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", ruta);
                if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
            }
            return Ok(new { mensaje = $"Documento #{docId} eliminado correctamente.", docId, pagoId });
        }
        catch (Exception ex) { return BadRequest($"Error al eliminar documento: {ex.Message}"); }
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // DTOs Y MODELOS
    // ══════════════════════════════════════════════════════════════════════════════

    public class PagoAnticipo
    {
        public int Id { get; set; }
        public int? InvoiceBlId { get; set; }
        public int OrdenId { get; set; }
        public int? BlId { get; set; }
        public decimal Monto { get; set; }
        public string Moneda { get; set; } = "USD";
        public string TipoPago { get; set; } = "ANTICIPO";
        public DateTime FechaPago { get; set; }
        public string? Referencia { get; set; }
        public string? Observaciones { get; set; }
        public string Estado { get; set; } = "REGISTRADO";
        public int? IdUsuario { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? InvoiceBlNombre { get; set; }
        public string? BlNombre { get; set; }
        public string? OrdenInvoice { get; set; }
        public List<PagoDocumento> Documentos { get; set; } = new();
    }

    public class PagoAnticipoCreateModel
    {
        // OPCIONAL — nullable y SIN [Required], el controller ya lo valida solo si viene
        public int? InvoiceBlId { get; set; }

        [Required]
        public int OrdenId { get; set; }

        // OPCIONAL
        public int? BlId { get; set; }

        [Required]
        public decimal Monto { get; set; }

        [Required]
        public string Moneda { get; set; } = "USD";

        [Required]
        public string TipoPago { get; set; } = string.Empty;

        [Required]
        public DateTime FechaPago { get; set; }

        public string? Referencia { get; set; }
        public string? Observaciones { get; set; }

        // OPCIONAL
        public int? IdUsuario { get; set; }
    }

    public class PagoDocumento
    {
        public int Id { get; set; }
        public int PagoId { get; set; }
        public int InvoiceBlId { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public string RutaArchivo { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = "COMPROBANTE";
        public long? TamanioBytes { get; set; }
        public int? SubidoPor { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CambiarEstadoPagoDto
    {
        [Required] public string Estado { get; set; } = string.Empty;
    }

    public class ArchivoBl
    {
        public int Id { get; set; }
        public int IdBl { get; set; }
        public string NombreOriginal { get; set; }
        public string NombreGuardado { get; set; }
        public string RutaRelativa { get; set; }
        public string TipoArchivo { get; set; }
        public long Tamano { get; set; }
        public DateTime FechaCarga { get; set; }
    }

    public class PedidosBlResponseDto
    {
        public int Id { get; set; }
        public int IdInvoiceBl { get; set; }
        public int IdDetalle { get; set; }
        public decimal Cantidad { get; set; }
        public string Observacion { get; set; }
        public DateTime Fecha { get; set; }
        public int IdUsuario { get; set; }
        public string InvoiceBlNombre { get; set; }
        public string BlNombre { get; set; }
        public string CodigoDetalle { get; set; }
        public string DescripcionDetalle { get; set; }
        public string NombreUsuario { get; set; }
    }

    public class PedidosBlModel
    {
        [Required] public int IdInvoiceBl { get; set; }
        [Required] public int IdDetalle { get; set; }
        [Required][Range(0.01, double.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0")] public decimal Cantidad { get; set; }
        public string Observacion { get; set; } = string.Empty;
        [Required] public int IdUsuario { get; set; }
    }

    public class EquivalentesDto
    {
        public int Id { get; set; }
        public string Codsistema { get; set; }
        public string? Codoriginal { get; set; }
        public string? Chino { get; set; }
        public string? Descripcion { get; set; }
        public string? Codigo1 { get; set; }
        public string? Codigo2 { get; set; }
        public string? Codigo3 { get; set; }
        public string? Codigo4 { get; set; }
        public string? Codigo5 { get; set; }
    }

    public class BlDetailExcelDto
    {
        public string Codigo { get; set; }
        public string Chino { get; set; }
        public string DescripcionEspanol { get; set; }
        public long Cantidad { get; set; }
        public string Unidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string BlNombre { get; set; }
        public string InvoiceBl { get; set; }
        public string InvoiceN { get; set; }
    }

    public class BlDetailExcelDto1
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Chino { get; set; }
        public string DescripcionEspanol { get; set; }
        public long Cantidad { get; set; }
        public string Unidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string BlNombre { get; set; }
        public string InvoiceBl { get; set; }
        public string InvoiceN { get; set; }
        public string CodeNew { get; set; } = string.Empty;
        public string CodigoVhcr { get; set; } = string.Empty;
    }

    public class BlDetailExcelDto2
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Chino { get; set; }
        public string DescripcionEspanol { get; set; }
        public long Cantidad { get; set; }
        public string Unidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public string BlNombre { get; set; }
        public string InvoiceBl { get; set; }
        public int Idibl { get; set; }
        public string InvoiceN { get; set; }
    }

    public class BlDetailExcelDto22
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Chino { get; set; } = string.Empty;
        public string DescripcionEspanol { get; set; } = string.Empty;
        public long Cantidad { get; set; }
        public long CantidadLiquidada { get; set; }
        public long CantidadPendiente => Cantidad - CantidadLiquidada;
        public bool EstaLiquidado => CantidadLiquidada >= Cantidad;
        public string Unidad { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public string BlNombre { get; set; } = string.Empty;
        public string InvoiceBl { get; set; } = string.Empty;
        public string InvoiceN { get; set; } = string.Empty;
        public string? CodeNew { get; set; }
        public string? CodigoVhcrInvoice { get; set; }
        public string? EquivalentCode { get; set; }
        public string? CodigoVhcrOrden { get; set; }
        public decimal? UnitFobOrden { get; set; }  // null si no hay match en detalleordencompra
        public decimal UnitFobInvoice { get; set; }  // siempre presente

        // ── Validación contra el maestro de partes de Oracle (VW_MAESTRO_PARTES) ──
        // Solo aplican a los códigos que provienen de detalleinvoicebl (CODIGO,
        // CODE_NEW, CODIGOVHCR del invoice). Los valores de fallback que vienen de
        // detalleordencompra (EquivalentCode, CodigoVhcrOrden) no tienen booleano
        // de validación propio porque ese flujo no pasa por el mismo proceso.
        public bool CodigoValidado { get; set; }
        public bool CodeNewValidado { get; set; }
        public bool CodigoVhcrValidado { get; set; }

        public bool NoPerteneceOrden { get; set; }
        public long? CantidadOrden { get; set; }
        public long CantidadRecibidaTotal { get; set; }
        public bool ExcedeLoSolicitado { get; set; }

        public bool EsConsolidado { get; set; }
    }

    public class BlDetailExcelLiqCompletoDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Chino { get; set; } = string.Empty;
        public string DescripcionEspanol { get; set; } = string.Empty;
        public long Cantidad { get; set; }
        public string Unidad { get; set; } = string.Empty;
        public decimal PrecioUnitario { get; set; }
        public string BlNombre { get; set; } = string.Empty;
        public string InvoiceBl { get; set; } = string.Empty;
        public string InvoiceN { get; set; } = string.Empty;
        public long CantidadLiquidada { get; set; }
        public long CantidadPendiente { get; set; }
        public decimal PorcentajeLiquidado { get; set; }
        public string EstadoLiquidacion { get; set; } = string.Empty;
    }
}