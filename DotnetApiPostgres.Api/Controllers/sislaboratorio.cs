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



[Route("api/[controller]")]
[ApiController]
public class Sislaboratorio : ControllerBase
{
    // Variables privadas
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=laboratorio";
    private readonly IConfiguration _configuration;

    // Constructor
    public Sislaboratorio(IConfiguration configuration)
    {
        _configuration = configuration;
    }


    // Endpoint de login con [FromBody] para indicar que espera JSON
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginModel model)
    {
        if (model == null)
        {
            return BadRequest("Datos de login inválidos");
        }

        using (var connection = new NpgsqlConnection(_connectionString))
        {
            connection.Open();

            string sql = "SELECT * FROM users WHERE username = @username AND password = @password";
            using (var command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@username", model.Username);
                command.Parameters.AddWithValue("@password", model.Password);

                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string success = "true";
                        int userId = reader.GetInt32(0);
                        string username = reader.GetString(1);
                        string email = reader.GetString(2);
                        string passwordHash = reader.GetString(3);
                        string status = reader.GetString(4);
                        int idimportaciones = reader.GetInt32(6);
                        string rol = reader.GetString(7);

                        if (status == "inactivo")
                        {
                            return Unauthorized("La cuenta está desactivada");
                        }

                        return Ok(new
                        {
                            success,
                            id = userId,
                            username,
                            email,
                            idimportaciones,
                            rol
                        });
                    }
                    else
                    {
                        return Unauthorized("Usuario no encontrado");
                    }
                }
            }
        }
    }

    // Endpoint de registro con [FromBody] para indicar que espera JSON
    [HttpPost("register")]
    public IActionResult Register([FromBody] RegisterModel model)
    {
        if (model == null)
        {
            return BadRequest("Datos de registro inválidos");
        }

        using (var connection = new NpgsqlConnection(_connectionString))
        {
            connection.Open();

            // IMPORTANTE: Corregido para usar "users" en lugar de "usuarios" para mantener consistencia
            using (var command = new NpgsqlCommand("SELECT COUNT(*) FROM users WHERE username = @username", connection))
            {
                command.Parameters.AddWithValue("@username", model.Username);
                int count = Convert.ToInt32(command.ExecuteScalar());
                if (count > 0)
                {
                    return BadRequest("El nombre de usuario ya existe");
                }
            }

            using (var command = new NpgsqlCommand("SELECT COUNT(*) FROM users WHERE email = @email", connection))
            {
                command.Parameters.AddWithValue("@email", model.Email);
                int count = Convert.ToInt32(command.ExecuteScalar());
                if (count > 0)
                {
                    return BadRequest("El email ya está registrado");
                }
            }

            string passwordHash = model.Password;

            // IMPORTANTE: Corregido para usar "users" y adaptar los campos según la estructura de la tabla users
            string insertSql = @"
                    INSERT INTO users (nombre, apellido, email, username, password, status, created_at, updated_at) 
                    VALUES (@nombre, @apellido, @email, @username, @password, @status, @createdAt, @updatedAt) 
                    RETURNING id";

            using (var command = new NpgsqlCommand(insertSql, connection))
            {
                command.Parameters.AddWithValue("@nombre", model.Nombre);
                command.Parameters.AddWithValue("@apellido", model.Apellido);
                command.Parameters.AddWithValue("@email", model.Email);
                command.Parameters.AddWithValue("@username", model.Username);
                command.Parameters.AddWithValue("@password", passwordHash);
                command.Parameters.AddWithValue("@status", "activo");
                command.Parameters.AddWithValue("@createdAt", DateTime.UtcNow);
                command.Parameters.AddWithValue("@updatedAt", DateTime.UtcNow);

                int userId = Convert.ToInt32(command.ExecuteScalar());

                return Ok(new
                {
                    id = userId,
                    message = "Usuario registrado correctamente"
                });
            }
        }
    }

    // Método para generar tokens JWT
    private string GenerateJwtToken(int userId, string username, string email)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _configuration["Jwt:Key"] ?? "claveSecretaPorDefectoMuySegura1234"));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Email, email)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}