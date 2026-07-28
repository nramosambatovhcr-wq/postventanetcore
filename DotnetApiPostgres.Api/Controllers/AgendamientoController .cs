
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace DotnetApiPostgres.Api.Controllers;

public class AgendamientoModel
{
    public int? IdAgenda { get; set; }
    public int IdCliente { get; set; }
    public int IdPlanMantenimiento { get; set; }
    public int IdVehiculo { get; set; }
    public DateTime FechaMantenimiento { get; set; }
    public int? KilometrajeActual { get; set; }
    public string? Observaciones { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTime? FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public string? UsuarioCrea { get; set; }
    public string? UsuarioModificacion { get; set; }

    // 🆕 Nuevos campos de Turno solicitados
    public DateTime? FechaAtencion { get; set; } // Fecha y hora combinadas, o solo fecha
    public string? HoraTurno { get; set; }    // Usamos string si el frontend envía solo la hora (HH:mm)
    public string? ObservacionTurno { get; set; }

    // Si usas el concepto de fecha_atencion para registrar cuando se atendió:
    
}

public class AgendamientoModel1
{
    public int? IdAgenda { get; set; }
    public int IdCliente { get; set; }
    public int IdPlanMantenimiento { get; set; }
    public int IdVehiculo { get; set; }
    public DateTime FechaMantenimiento { get; set; }
    public int? KilometrajeActual { get; set; }
    public string? Observaciones { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTime? FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public string? UsuarioCrea { get; set; }
    public string? UsuarioModificacion { get; set; }
    public string NombreCliente { get; set; }
    public string NombrePlan { get; set; }
    public string? Vehiculo { get; set; }
    public string? Placa { get; set; }
    public DateTime? FechaAtencion { get; set; }
}

public class AgenciaModel
{
    // Primary Key (as it is the integer key for the agency/office)
    public int Oficina { get; set; }

    // Core identification fields
    public string? Nombre { get; set; }
    public string? NomCorto { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    public string? Fax { get; set; }
    public string? Formato { get; set; }

    // Status field (assuming it is always set)
    public bool Estado { get; set; }

    // Audit fields (usually nullable, used to track creation/modification)
    public DateTime? FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }
}



[Route("api/agendamientos")]
[ApiController]
public class AgendamientoController : ControllerBase
{
    // ⚠️ IMPORTANT: Update this connection string with your actual database details.
    private readonly string _connectionString = "Host=localhost;Port=5432;Database=procesosvhcr;Username=postgres;Password=Vehi2025;";

    [HttpGet]
    public async Task<IActionResult> GetAllAgendamientos()
    {
        var agendamientos = new List<AgendamientoModel1>();
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            // Updated SQL query with JOINs
            var sql = @"
            SELECT 
                a.id_agenda,
                a.id_cliente,
                a.id_plan_mantenimiento,
                c.nombre_del_cliente,
                p.descripcion_plan AS nombre_plan,
                a.idvehiculo,
                a.fecha_mantenimiento,
                a.kilometraje_actual,
                a.observaciones,
                a.estado,
                a.fecha_creacion,
                a.fecha_modificacion,
                a.usuario_crea,
                a.usuario_modificacion,
                a.fecha_atencion,
                vh.modelo,
                vh.placa
            FROM public.""agenda_mantenimiento"" AS a
            JOIN public.""cliente"" AS c ON a.id_cliente = c.id
            JOIN public.""plan_mantenimiento"" AS p ON a.id_plan_mantenimiento = p.id_plan
            LEFT JOIN vehiculo vh ON  vh.id_vehiculo = a.idvehiculo;";

            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                agendamientos.Add(new AgendamientoModel1
                {
                    IdAgenda = reader.GetInt32(reader.GetOrdinal("id_agenda")),
                    IdCliente = reader.GetInt32(reader.GetOrdinal("id_cliente")), // Get the new client and plan names
                    NombreCliente = reader.GetString(reader.GetOrdinal("nombre_del_cliente")),
                    IdPlanMantenimiento = reader.GetInt32(reader.GetOrdinal("id_plan_mantenimiento")),
                    NombrePlan = reader.GetString(reader.GetOrdinal("nombre_plan")),
                    IdVehiculo = reader.GetInt32(reader.GetOrdinal("idvehiculo")),
                    FechaMantenimiento = reader.GetDateTime(reader.GetOrdinal("fecha_mantenimiento")),
                    KilometrajeActual = reader.IsDBNull(reader.GetOrdinal("kilometraje_actual")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("kilometraje_actual")),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                    FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fecha_modificacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                    UsuarioCrea = reader.IsDBNull(reader.GetOrdinal("usuario_crea")) ? null : reader.GetString(reader.GetOrdinal("usuario_crea")),
                    UsuarioModificacion = reader.IsDBNull(reader.GetOrdinal("usuario_modificacion")) ? null : reader.GetString(reader.GetOrdinal("usuario_modificacion")),
                    Vehiculo = reader.GetString(reader.GetOrdinal("modelo")),
                    Placa = reader.GetString(reader.GetOrdinal("placa")),
                    FechaAtencion = reader.IsDBNull(reader.GetOrdinal("fecha_atencion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_atencion")),
                    // Removed IdCliente and IdPlanMantenimiento since you're now getting the names
                    // You can keep them if you need the IDs for other logic
                });
            }
            return Ok(agendamientos);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }
    /// GET: api/agendamientos/5
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAgendamientoById(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"SELECT ""id_agenda"", ""id_cliente"", ""id_plan_mantenimiento"", ""idvehiculo"", 
                         ""fecha_mantenimiento"", ""kilometraje_actual"", ""observaciones"", ""estado"", 
                         ""fecha_creacion"", ""fecha_modificacion"", ""usuario_crea"", ""usuario_modificacion""
                         FROM public.""agenda_mantenimiento"" WHERE ""id_agenda"" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var agendamiento = new AgendamientoModel
                {
                    IdAgenda = reader.GetInt32(reader.GetOrdinal("id_agenda")),
                    IdCliente = reader.GetInt32(reader.GetOrdinal("id_cliente")),
                    IdPlanMantenimiento = reader.GetInt32(reader.GetOrdinal("id_plan_mantenimiento")),
                    IdVehiculo = reader.GetInt32(reader.GetOrdinal("idvehiculo")),
                    FechaMantenimiento = reader.GetDateTime(reader.GetOrdinal("fecha_mantenimiento")),
                    KilometrajeActual = reader.IsDBNull(reader.GetOrdinal("kilometraje_actual")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("kilometraje_actual")),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                    FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fecha_modificacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                    UsuarioCrea = reader.IsDBNull(reader.GetOrdinal("usuario_crea")) ? null : reader.GetString(reader.GetOrdinal("usuario_crea")),
                    UsuarioModificacion = reader.IsDBNull(reader.GetOrdinal("usuario_modificacion")) ? null : reader.GetString(reader.GetOrdinal("usuario_modificacion"))
                };
                return Ok(agendamiento);
            }
            return NotFound($"Agendamiento with ID {id} not found.");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    [HttpGet("GetAllAgencias")]
    public async Task<IActionResult> GetAllAgencias()
    {
        var agencias = new List<AgenciaModel>();

        await using var connection = new NpgsqlConnection(_connectionString);

        try
        {
            await connection.OpenAsync();

            // SQL query to select all fields from the public."agencia" table
            var sql = @"
                SELECT 
                    oficina,
                    nombre,
                    nomcorto,
                    ciudad,
                    direccion,
                    fax,
                    formato,
                    estado,
                    fechacreacion,
                    usuariocreacion,
                    fechamodificacion,
                    usuariomodificacion
                FROM public.""agencia"";";

            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                agencias.Add(new AgenciaModel
                {
                    // Primary Key (assumed non-nullable)
                    Oficina = reader.GetInt32(reader.GetOrdinal("oficina")),

                    // Core fields (handling DBNull for strings)
                    Nombre = reader.IsDBNull(reader.GetOrdinal("nombre")) ? null : reader.GetString(reader.GetOrdinal("nombre")),
                    NomCorto = reader.IsDBNull(reader.GetOrdinal("nomcorto")) ? null : reader.GetString(reader.GetOrdinal("nomcorto")),
                    Ciudad = reader.IsDBNull(reader.GetOrdinal("ciudad")) ? null : reader.GetString(reader.GetOrdinal("ciudad")),
                    Direccion = reader.IsDBNull(reader.GetOrdinal("direccion")) ? null : reader.GetString(reader.GetOrdinal("direccion")),
                    Fax = reader.IsDBNull(reader.GetOrdinal("fax")) ? null : reader.GetString(reader.GetOrdinal("fax")),
                    Formato = reader.IsDBNull(reader.GetOrdinal("formato")) ? null : reader.GetString(reader.GetOrdinal("formato")),

                    // Boolean status (assumed non-nullable)
                    Estado = reader.GetBoolean(reader.GetOrdinal("estado")),

                    // Audit fields (handling DBNull for nullable dates and strings)
                    FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fechacreacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fechacreacion")),
                    UsuarioCreacion = reader.IsDBNull(reader.GetOrdinal("usuariocreacion")) ? null : reader.GetString(reader.GetOrdinal("usuariocreacion")),
                    FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fechamodificacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fechamodificacion")),
                    UsuarioModificacion = reader.IsDBNull(reader.GetOrdinal("usuariomodificacion")) ? null : reader.GetString(reader.GetOrdinal("usuariomodificacion"))
                });
            }
            return Ok(agencias);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error retrieving agencies: {ex.Message}");
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    [HttpGet("cliente/{id}")]
    public async Task<IActionResult> GetAgendamientoByIdCli(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"
        SELECT 
            a.id_agenda,
            a.id_cliente,
            c.nombre_del_cliente,
            a.id_plan_mantenimiento,
            p.descripcion_plan AS nombre_plan,
            a.idvehiculo,
            a.fecha_mantenimiento,
            a.kilometraje_actual,
            a.observaciones,
            a.estado,
            a.fecha_creacion,
            a.fecha_modificacion,
            a.usuario_crea,
            a.usuario_modificacion,
            vh.modelo,
            vh.placa
        FROM public.""agenda_mantenimiento"" AS a
        JOIN public.""cliente"" AS c ON a.id_cliente = c.id
        JOIN public.""plan_mantenimiento"" AS p ON a.id_plan_mantenimiento = p.id_plan
        LEFT JOIN vehiculo vh ON  vh.id_vehiculo = a.idvehiculo
        WHERE a.id_cliente = @id;";

            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();

            var agendamientos = new List<AgendamientoModel1>();

            while (await reader.ReadAsync())
            {
                var agendamiento = new AgendamientoModel1
                {
                    IdAgenda = reader.GetInt32(reader.GetOrdinal("id_agenda")),
                    IdCliente = reader.GetInt32(reader.GetOrdinal("id_cliente")),
                    IdPlanMantenimiento = reader.GetInt32(reader.GetOrdinal("id_plan_mantenimiento")),
                    NombreCliente = reader.GetString(reader.GetOrdinal("nombre_del_cliente")),
                    NombrePlan = reader.GetString(reader.GetOrdinal("nombre_plan")),
                    IdVehiculo = reader.GetInt32(reader.GetOrdinal("idvehiculo")),
                    FechaMantenimiento = reader.GetDateTime(reader.GetOrdinal("fecha_mantenimiento")),
                    KilometrajeActual = reader.IsDBNull(reader.GetOrdinal("kilometraje_actual")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("kilometraje_actual")),
                    Observaciones = reader.IsDBNull(reader.GetOrdinal("observaciones")) ? null : reader.GetString(reader.GetOrdinal("observaciones")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                    FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fecha_modificacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                    UsuarioCrea = reader.IsDBNull(reader.GetOrdinal("usuario_crea")) ? null : reader.GetString(reader.GetOrdinal("usuario_crea")),
                    UsuarioModificacion = reader.IsDBNull(reader.GetOrdinal("usuario_modificacion")) ? null : reader.GetString(reader.GetOrdinal("usuario_modificacion")),
                    Vehiculo = reader.GetString(reader.GetOrdinal("modelo")),
                    Placa = reader.GetString(reader.GetOrdinal("placa")),
                };
                agendamientos.Add(agendamiento);
            }

            if (agendamientos.Count == 0)
            {
                return NotFound($"No se encontraron agendamientos para el cliente con ID {id}.");
            }

            return Ok(agendamientos);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }
   
    [HttpGet("infocliente/{id}")]
    public async Task<IActionResult> GetClienteById(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"
        SELECT 
            id,
            nombre_del_cliente,
            direccion,
            correo_electronico,
            ci_ruc,
            telefono,
            fecha_creacion,
            fecha_modificacion,
            estado,
            usuario_crea,
            usuario_modificacion
        FROM cliente
        WHERE id = @id;";

            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();

            var clientes = new List<ClienteModel>();

            while (await reader.ReadAsync())
            {
                var cliente = new ClienteModel
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    NombreDelCliente = reader.GetString(reader.GetOrdinal("nombre_del_cliente")),
                    Direccion = reader.GetString(reader.GetOrdinal("direccion")),
                    CorreoElectronico = reader.GetString(reader.GetOrdinal("correo_electronico")),
                    CiRuc = reader.GetString(reader.GetOrdinal("ci_ruc")),
                    Telefono = reader.GetString(reader.GetOrdinal("telefono")),
                    FechaCreacion = reader.IsDBNull(reader.GetOrdinal("fecha_creacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_creacion")),
                    FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fecha_modificacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("fecha_modificacion")),
                    Estado = reader.GetString(reader.GetOrdinal("estado")),
                    UsuarioCrea = reader.IsDBNull(reader.GetOrdinal("usuario_crea")) ? null : reader.GetString(reader.GetOrdinal("usuario_crea")),
                    UsuarioModificacion = reader.IsDBNull(reader.GetOrdinal("usuario_modificacion")) ? null : reader.GetString(reader.GetOrdinal("usuario_modificacion"))
                };
                clientes.Add(cliente);
            }

            if (clientes.Count == 0)
            {
                return NotFound($"Cliente con ID {id} no encontrado.");
            }

            return Ok(clientes);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }
    /// POST: api/agendamientos


    [HttpPost]
    public async Task<IActionResult> CreateAgendamiento([FromBody] AgendamientoModel agendamiento)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();

            // 1. Validate if the client exists
            var clientCheckSql = "SELECT COUNT(1) FROM public.\"cliente\" WHERE \"id\" = @id_cliente;";
            await using var clientCheckCommand = new NpgsqlCommand(clientCheckSql, connection);
            clientCheckCommand.Parameters.AddWithValue("id_cliente", agendamiento.IdCliente);

            var clientExists = (long)await clientCheckCommand.ExecuteScalarAsync() > 0;

            if (!clientExists)
            {
                return NotFound("Error: El cliente con el ID proporcionado no existe.");
            }

            // 2. If the client exists, proceed with the original INSERT statement
            var sql = @"INSERT INTO public.""agenda_mantenimiento"" (""id_cliente"", ""id_plan_mantenimiento"", ""idvehiculo"", 
                     ""fecha_mantenimiento"", ""kilometraje_actual"", ""observaciones"", ""estado"", 
                     ""fecha_creacion"", ""usuario_crea"") 
                     VALUES (@id_cliente, @id_plan, @id_vehiculo, @fecha_mantenimiento, 
                     @kilometraje, @observaciones, @estado, NOW(), @usuario_crea) 
                     RETURNING ""id_agenda"";";

            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id_cliente", agendamiento.IdCliente);
            command.Parameters.AddWithValue("id_plan", agendamiento.IdPlanMantenimiento);
            command.Parameters.AddWithValue("id_vehiculo", agendamiento.IdVehiculo);
            command.Parameters.AddWithValue("fecha_mantenimiento", agendamiento.FechaMantenimiento);
            command.Parameters.AddWithValue("kilometraje", agendamiento.KilometrajeActual.HasValue ? (object)agendamiento.KilometrajeActual.Value : DBNull.Value);
            command.Parameters.AddWithValue("observaciones", string.IsNullOrEmpty(agendamiento.Observaciones) ? (object)DBNull.Value : agendamiento.Observaciones);
            command.Parameters.AddWithValue("estado", agendamiento.Estado);
            command.Parameters.AddWithValue("usuario_crea", string.IsNullOrEmpty(agendamiento.UsuarioCrea) ? (object)DBNull.Value : agendamiento.UsuarioCrea);

            var newId = (int)await command.ExecuteScalarAsync();
            agendamiento.IdAgenda = newId;

            return CreatedAtAction(nameof(GetAgendamientoById), new { id = newId }, agendamiento);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// PUT: api/agendamientos/5
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAgendamiento(int id, [FromBody] AgendamientoModel agendamiento)
    {
        if (id != agendamiento.IdAgenda)
        {
            return BadRequest("ID in URL and body do not match.");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();

            // 🚀 SQL mejorado para incluir los campos de Turno y Fecha de Atención
            var sql = @"
            UPDATE public.""agenda_mantenimiento"" 
            SET 
                ""id_cliente"" = @id_cliente, 
                ""id_plan_mantenimiento"" = @id_plan, 
                ""idvehiculo"" = @id_vehiculo, 
                ""fecha_mantenimiento"" = @fecha_mantenimiento, 
                ""kilometraje_actual"" = @kilometraje, 
                ""observaciones"" = @observaciones, 
                ""estado"" = @estado,
                
                -- 🆕 Nuevos Campos de Turno:
                 ""fecha_atencion"" = @fecha_atencion,
                ""hora_atencion"" = @hora_atencion,
                ""observacion_turno"" = @observacion_turno,
                ""fecha_modificacion"" = NOW(),
                ""usuario_modificacion"" = @usuario_modificacion
            WHERE ""id_agenda"" = @id;";

            await using var command = new NpgsqlCommand(sql, connection);

            // Parámetros de Agendamiento Original (mantienen sus valores)
            command.Parameters.AddWithValue("id_cliente", agendamiento.IdCliente);
            command.Parameters.AddWithValue("id_plan", agendamiento.IdPlanMantenimiento);
            command.Parameters.AddWithValue("id_vehiculo", agendamiento.IdVehiculo);
            command.Parameters.AddWithValue("fecha_mantenimiento", agendamiento.FechaMantenimiento);
            command.Parameters.AddWithValue("kilometraje", agendamiento.KilometrajeActual.HasValue ? (object)agendamiento.KilometrajeActual.Value : DBNull.Value);
            command.Parameters.AddWithValue("observaciones", string.IsNullOrEmpty(agendamiento.Observaciones) ? (object)DBNull.Value : agendamiento.Observaciones);
            command.Parameters.AddWithValue("estado", agendamiento.Estado);

            // Parámetros de Auditoría
            command.Parameters.AddWithValue("usuario_modificacion", string.IsNullOrEmpty(agendamiento.UsuarioModificacion) ? (object)DBNull.Value : agendamiento.UsuarioModificacion);
            command.Parameters.AddWithValue("id", id);

            // 🆕 Parámetros para los Nuevos Campos de Turno
            // Usamos DBNull.Value para campos opcionales que podrían ser nulos
            command.Parameters.AddWithValue("fecha_atencion", agendamiento.FechaAtencion.HasValue ? (object)agendamiento.FechaAtencion.Value : DBNull.Value);
            command.Parameters.AddWithValue("hora_atencion", string.IsNullOrEmpty(agendamiento.HoraTurno) ? (object)DBNull.Value : agendamiento.HoraTurno);
            command.Parameters.AddWithValue("observacion_turno", string.IsNullOrEmpty(agendamiento.ObservacionTurno) ? (object)DBNull.Value : agendamiento.ObservacionTurno);

           


            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound($"Agendamiento with ID {id} not found.");
            }
            return NoContent();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            // Deberías usar un logger aquí en lugar de Console.WriteLine
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    /// DELETE: api/agendamientos/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAgendamiento(int id)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync();
            var sql = @"DELETE FROM public.""agenda_mantenimiento"" WHERE ""id_agenda"" = @id;";
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                return NotFound($"Agendamiento with ID {id} not found.");
            }
            return NoContent();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return StatusCode(500, "Internal server error: " + ex.Message);
        }
    }

    public class ClienteModel
    {
        // Primary Key
        public int Id { get; set; }

        // Core Client Information
        public string NombreDelCliente { get; set; } // nombre_del_cliente character varying
        public string Direccion { get; set; }        // direccion character varying(255)
        public string CorreoElectronico { get; set; } // correo_electronico character varying(255)
        public string CiRuc { get; set; }             // ci_ruc character varying(20)
        public string Telefono { get; set; }          // telefono character varying(20)
        public string Estado { get; set; }            // estado character varying(50)

        // Audit/Metadata Fields (nullable DateTime and string)
        public DateTime? FechaCreacion { get; set; }       // fecha_creacion timestamp without time zone
        public DateTime? FechaModificacion { get; set; }   // fecha_modificacion timestamp without time zone
        public string UsuarioCrea { get; set; }           // usuario_crea character varying(100)
        public string UsuarioModificacion { get; set; }   // usuario_modificacion character varying(100)
    }
}

