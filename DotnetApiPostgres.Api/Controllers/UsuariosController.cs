using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuariosController : ControllerBase
    {
        private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";
        private readonly string _connectionString2 = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM usuarios ORDER BY id_usuario", connection);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var row = new Dictionary<string, object>
                            {
                                { "id_usuario", reader["id_usuario"] },
                                { "nombre", reader["nombre"] },
                                { "apellido", reader["apellido"] },
                                { "email", reader["email"] },
                                { "username", reader["username"] },
                                { "activo", reader["activo"] },
                                { "fecha_creacion", reader["fecha_creacion"] },
                                { "fecha_modificacion", reader["fecha_modificacion"] }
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

        [HttpGet("import/{id}")]
        public async Task<IActionResult> GetUserById2(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString2))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM usuarios WHERE id = @id", connection);
                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var user = new Dictionary<string, object>
                            {
                                { "id_usuario", reader["id"] },
                                { "email", reader["correo"] },
                                { "username", reader["nombre_usuario"] },
                                { "activo", reader["activo"] },
                                { "idagencia", reader["idagencia"] },
                                { "rol", reader["rol"] }
                            };
                            return Ok(user);
                        }
                        else
                        {
                            return NotFound($"Usuario con ID {id} no encontrado");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("SELECT * FROM usuarios WHERE id_usuario = @id", connection);
                    command.Parameters.AddWithValue("@id", id);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var user = new Dictionary<string, object>
                            {
                                { "id_usuario", reader["id_usuario"] },
                                { "nombre", reader["nombre"] },
                                { "apellido", reader["apellido"] },
                                { "email", reader["email"] },
                                { "username", reader["username"] },
                                { "activo", reader["activo"] },
                                { "fecha_creacion", reader["fecha_creacion"] },
                                { "fecha_modificacion", reader["fecha_modificacion"] }
                            };
                            return Ok(user);
                        }
                        else
                        {
                            return NotFound($"Usuario con ID {id} no encontrado");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] Usuario usuario)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var sql = @"INSERT INTO usuarios (nombre, apellido, email, username, password, activo, fecha_creacion, fecha_modificacion) 
                               VALUES (@nombre, @apellido, @email, @username, @password, @activo, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP) 
                               RETURNING id_usuario";

                    var command = new NpgsqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@nombre", usuario.Nombre);
                    command.Parameters.AddWithValue("@apellido", usuario.Apellido);
                    command.Parameters.AddWithValue("@email", usuario.Email);
                    command.Parameters.AddWithValue("@username", usuario.Username);
                    command.Parameters.AddWithValue("@password", usuario.Password);
                    command.Parameters.AddWithValue("@activo", usuario.Activo);

                    var userId = await command.ExecuteScalarAsync();

                    return CreatedAtAction(nameof(GetUserById), new { id = userId }, usuario);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al crear usuario: {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] Usuario usuario)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var sql = @"UPDATE usuarios 
                               SET nombre = @nombre, 
                                   apellido = @apellido, 
                                   email = @email, 
                                   username = @username, 
                                   password = @password, 
                                   activo = @activo, 
                                   fecha_modificacion = CURRENT_TIMESTAMP 
                               WHERE id_usuario = @id";

                    var command = new NpgsqlCommand(sql, connection);
                    command.Parameters.AddWithValue("@nombre", usuario.Nombre);
                    command.Parameters.AddWithValue("@apellido", usuario.Apellido);
                    command.Parameters.AddWithValue("@email", usuario.Email);
                    command.Parameters.AddWithValue("@username", usuario.Username);
                    command.Parameters.AddWithValue("@password", usuario.Password);
                    command.Parameters.AddWithValue("@activo", usuario.Activo);
                    command.Parameters.AddWithValue("@id", id);

                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        return await GetUserById(id);
                    }
                    else
                    {
                        return NotFound($"Usuario con ID {id} no encontrado");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al actualizar usuario: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                using (var connection = new NpgsqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    var command = new NpgsqlCommand("DELETE FROM usuarios WHERE id_usuario = @id", connection);
                    command.Parameters.AddWithValue("@id", id);

                    int rowsAffected = await command.ExecuteNonQueryAsync();

                    if (rowsAffected > 0)
                    {
                        return Ok(new { message = $"Usuario con ID {id} eliminado exitosamente" });
                    }
                    else
                    {
                        return NotFound($"Usuario con ID {id} no encontrado");
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al eliminar usuario: {ex.Message}");
            }
        }
    }

    public class Usuario
    {
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public bool Activo { get; set; }
    }
}