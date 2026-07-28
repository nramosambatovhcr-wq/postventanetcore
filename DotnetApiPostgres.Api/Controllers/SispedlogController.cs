using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Npgsql;

using DotnetApiPostgres.Api.Models.DTO1;
using DotnetApiPostgres.Api.Services;
using DotnetApiPostgres.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace DotnetApiPostgres.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SispedlogController : ControllerBase
{
    // Paso 3: Definir las variables privadas necesarias
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=pedidosvhcr";
    private readonly IConfiguration _configuration;

    // Paso 4: Crear el constructor e inyectar dependencias
    public SispedlogController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    // Paso 5: Crear el endpoint de login
    [HttpPost("login")]
    public IActionResult Login(LoginModel model)
    {
        // Paso 5.1: Abrir conexión a la base de datos
        using (var connection = new NpgsqlConnection(_connectionString))
        {
            connection.Open();

            // Paso 5.2: Crear comando para buscar al usuario por username
            string sql = "SELECT id_usuario, username, email, nombre, apellido, idagencia , password, activo FROM usuarios WHERE username = @username";
            using (var command = new NpgsqlCommand(sql, connection))
            {
                // Paso 5.3: Agregar parámetros al comando
                command.Parameters.AddWithValue("@username", model.Username);

                // Paso 5.4: Ejecutar la consulta y leer los resultados
                using (var reader = command.ExecuteReader())
                {
                    // Paso 5.5: Verificar si se encontró el usuario
                    if (reader.Read())
                    {
                        // Paso 5.6: Obtener datos del usuario
                        int userId = reader.GetInt32(0);
                        string username = reader.GetString(1);
                        string email = reader.GetString(2);
                        string nombre = reader.GetString(3);
                        string apellido = reader.GetString(4);
                        string idagencia = reader.GetString(5);
                        string passwordHash = reader.GetString(6);
                        bool activo = reader.GetBoolean(7);

                        // Paso 5.7: Verificar si la contraseña es correcta
                       /* if (!BCrypt.Net.BCrypt.Verify(model.Password, passwordHash))
                        {
                            return Unauthorized("Contraseña incorrecta");
                        }*/

                        // Paso 5.8: Verificar si la cuenta está activa
                        if (!activo)
                        {
                            return Unauthorized("La cuenta está desactivada");
                        }

                        // Paso 5.9: Generar token JWT
                        string token = GenerateJwtToken(userId, username, email);

                        // Paso 5.10: Devolver datos del usuario y el token
                        return Ok(new
                        {
                            
                            id = userId,
                            username,
                            email,
                            nombre,
                            apellido,
                            idagencia,
                            token
                        });
                    }
                    else
                    {
                        // Paso 5.11: Si no se encontró el usuario, devolver error
                        return Unauthorized("Usuario no encontrado");
                    }
                }
            }
        }
    }

    // Paso 6: Crear el endpoint de registro
    [HttpPost("register")]
    public IActionResult Register(RegisterModel model)
    {
        // Paso 6.1: Abrir conexión a la base de datos
        using (var connection = new NpgsqlConnection(_connectionString))
        {
            connection.Open();

            // Paso 6.2: Verificar si el username ya existe
            using (var command = new NpgsqlCommand("SELECT COUNT(*) FROM usuarios WHERE username = @username", connection))
            {
                command.Parameters.AddWithValue("@username", model.Username);
                int count = Convert.ToInt32(command.ExecuteScalar());
                if (count > 0)
                {
                    return BadRequest("El nombre de usuario ya existe");
                }
            }

            // Paso 6.3: Verificar si el email ya existe
            using (var command = new NpgsqlCommand("SELECT COUNT(*) FROM usuarios WHERE email = @email", connection))
            {
                command.Parameters.AddWithValue("@email", model.Email);
                int count = Convert.ToInt32(command.ExecuteScalar());
                if (count > 0)
                {
                    return BadRequest("El email ya está registrado");
                }
            }

            // Paso 6.4: Crear hash de la contraseña
            string passwordHash = model.Password;

            // Paso 6.5: Insertar nuevo usuario
            string insertSql = @"
                    INSERT INTO usuarios (nombre, apellido, email, username, password, activo, fecha_creacion, fecha_modificacion, tipo) 
                    VALUES (@nombre, @apellido, @email, @username, @password, @activo, @fechaCreacion, @fechaModificacion, @tipo) 
                    RETURNING id_usuario";

            using (var command = new NpgsqlCommand(insertSql, connection))
            {
                // Paso 6.6: Agregar parámetros para la inserción
                command.Parameters.AddWithValue("@nombre", model.Nombre);
                command.Parameters.AddWithValue("@apellido", model.Apellido);
                command.Parameters.AddWithValue("@email", model.Email);
                command.Parameters.AddWithValue("@username", model.Username);
                command.Parameters.AddWithValue("@password", passwordHash);
                command.Parameters.AddWithValue("@activo", true);
                command.Parameters.AddWithValue("@fechaCreacion", DateTime.UtcNow);
                command.Parameters.AddWithValue("@fechaModificacion", DateTime.UtcNow);
                command.Parameters.AddWithValue("@tipo", "bodega");

                // Paso 6.7: Ejecutar la consulta y obtener el ID generado
                int userId = Convert.ToInt32(command.ExecuteScalar());

                // Paso 6.8: Devolver respuesta exitosa
                return Ok(new
                {
                    id = userId,
                    message = "Usuario registrado correctamente"
                });
            }
        }
    }

    // Paso 7: Método para generar tokens JWT
    private string GenerateJwtToken(int userId, string username, string email)
    {
        // Paso 7.1: Obtener la clave secreta desde la configuración
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _configuration["Jwt:Key"] ?? "claveSecretaPorDefectoMuySegura1234"));

        // Paso 7.2: Crear credenciales de firma
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Paso 7.3: Crear claims para el token
        var claims = new[]
        {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Email, email)
            };

        // Paso 7.4: Crear el token JWT
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddDays(7),
            signingCredentials: creds
        );

        // Paso 7.5: Generar la cadena del token
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
