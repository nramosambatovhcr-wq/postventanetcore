using DotnetApiPostgres.Api.Models.DTO;
using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace DotnetApiPostgres.Api.Models;
using Npgsql;
using OfficeOpenXml.Style;


[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly string _connectionString = "Host=localhost;Username=postgres;Password=Vehi2025;Database=importaciones";

    private readonly ApplicationDbContext _context;
    private readonly TokenService _tokenService;

    public AuthController(ApplicationDbContext context, TokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    [HttpPost("registro")]
    public async Task<ActionResult<UsuarioDto>> Registro(RegistroDto registroDto)
    {
        if (await UsuarioExiste(registroDto.NombreUsuario))
            return BadRequest("El nombre de usuario ya está en uso");

        if (await EmailExiste(registroDto.Correo))
            return BadRequest("El correo ya está registrado");

        var salt = _tokenService.GenerateSalt();
        var passwordHash = _tokenService.HashPassword(registroDto.Contrasena, salt);

        var usuario = new User
        {
            nombre_usuario = registroDto.NombreUsuario,
            correo = registroDto.Correo,
            contrasena_hash = passwordHash,
            salt = salt
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();

        var token = _tokenService.CreateToken(usuario);

        // Crear sesión
        var sesion = new Sesion
        {
            usuario_id = usuario.id,
            token = token,
            fecha_expiracion = DateTime.UtcNow.AddDays(7),
            ip_direccion = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
            dispositivo = Request.Headers["User-Agent"]
        };

        _context.Sesiones.Add(sesion);
        //await _context.SaveChangesAsync();

        var query = @"INSERT INTO sesiones(usuario_id, token, fecha_expiracion, fecha_creacion, ip_direccion, dispositivo) 
        Values( @usuario_id, @token, @fecha_expiracion, @fecha_creacion, @ip_direccion, @dispositivo)
               
        ";

        var parameters = new[]
        {
          // new NpgsqlParameter("@Id", newId),
           new NpgsqlParameter("@usuario_id", usuario.id),
           new NpgsqlParameter("@token", token.ToString()),
           new NpgsqlParameter("@fecha_expiracion", DateTime.UtcNow.AddDays(7)),
           new NpgsqlParameter("@fecha_creacion", DateTime.UtcNow),
           new NpgsqlParameter("@ip_direccion", Request.HttpContext.Connection.RemoteIpAddress?.ToString()),
           new NpgsqlParameter("@dispositivo", Request.Headers["User-Agent"]),

        };

        try
        {
            // Ejecutamos la consulta SQL para realizar el Upsert
            await _context.Database.ExecuteSqlRawAsync(query, parameters);
        }
        catch (Exception ex)
        {
            // Manejo de errores
            Console.WriteLine($"Error al realizar el Upsert: {ex.Message}");
            throw;
        }

        return new UsuarioDto
        {
            Id = usuario.id, 
            NombreUsuario = usuario.nombre_usuario,
            Correo = usuario.correo,
            Rol = usuario.rol,
            Token = token,
           
        };
    }

    [HttpGet("username/{cedula}")]
    public async Task<ActionResult<object>> GetUsernameByCedula(string cedula)
    {
        var usuario = await _context.Usuarios
            .Where(x => x.cedula == cedula)
            .Select(x => new { nombreUsuario = x.nombre_usuario })
            .FirstOrDefaultAsync();

        if (usuario == null)
            return NotFound(new { success = false, message = "Usuario no encontrado" });

        return Ok(new { success = true, nombreUsuario = usuario.nombreUsuario });
    }


    [HttpPost("login")]
    public async Task<ActionResult<UsuarioDto>> Login(LoginDto loginDto)
    {
        var usuario = await _context.Usuarios
            .SingleOrDefaultAsync(x => x.nombre_usuario == loginDto.NombreUsuario);

        if (usuario == null)
            return BadRequest(new ApiResponse { Success = false, Message = "Credenciales inválidas", ErrorCode = "AUTH_001" });

        if (!usuario.activo)
            return BadRequest(new ApiResponse { Success = false, Message = "Este usuario está desactivado", ErrorCode = "AUTH_002" });

        if (!_tokenService.VerifyPassword(loginDto.Contrasena, usuario.contrasena_hash, usuario.salt))
        {
            usuario.intentos_fallidos++;
            // Si hay demasiados intentos fallidos, bloquear la cuenta
            if (usuario.intentos_fallidos >= 5)
            {
                usuario.activo = false;
                await _context.SaveChangesAsync();
                return BadRequest(new ApiResponse { Success = false, Message = "Cuenta bloqueada por múltiples intentos fallidos", ErrorCode = "AUTH_004" });
            }

            await _context.SaveChangesAsync();
            return BadRequest(new ApiResponse { Success = false, Message = "Credenciales inválidas", ErrorCode = "AUTH_003", Data = new { intentosRestantes = 5 - usuario.intentos_fallidos } });
        }

        // Reiniciar intentos fallidos y actualizar último acceso
        usuario.intentos_fallidos = 0;
        usuario.ultimo_acceso = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var token = _tokenService.CreateToken(usuario);

        // DateTime utcDateTime = DateTime.Now.AddDays(7).ToUniversalTime();

        // Crear nueva sesión
        var sesion = new Sesion
        {
            usuario_id = usuario.id,
            token = token,
            fecha_expiracion = DateTime.UtcNow.AddDays(7),
            ip_direccion = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
            dispositivo = Request.Headers["User-Agent"]
        };

        _context.Sesiones.Add(sesion);
        // await _context.SaveChangesAsync();

        var query = @"INSERT INTO sesiones(usuario_id, token, fecha_expiracion, fecha_creacion, ip_direccion, dispositivo) 
        Values( @usuario_id, @token, @fecha_expiracion, @fecha_creacion, @ip_direccion, @dispositivo)
               
        ";

        var parameters = new[]
        {
          // new NpgsqlParameter("@Id", newId),
           new NpgsqlParameter("@usuario_id", usuario.id),
           new NpgsqlParameter("@token", token.ToString()),
           new NpgsqlParameter("@fecha_expiracion", DateTime.UtcNow.AddDays(7)),
           new NpgsqlParameter("@fecha_creacion", DateTime.UtcNow),
           new NpgsqlParameter("@ip_direccion", Request.HttpContext.Connection.RemoteIpAddress?.ToString()),
           new NpgsqlParameter("@dispositivo", Request.Headers["User-Agent"]),

        };

        try
        {
            // Ejecutamos la consulta SQL para realizar el Upsert
            await _context.Database.ExecuteSqlRawAsync(query, parameters);
        }
        catch (Exception ex)
        {
            // Manejo de errores
            Console.WriteLine($"Error al realizar el Upsert: {ex.Message}");
            throw;
        }


        return new UsuarioDto
        {
            Id = usuario.id,
            NombreUsuario = usuario.nombre_usuario,
            Correo = usuario.correo,
            Rol = usuario.rol,
            Agencia = usuario.agencia,
            IdAgencia=usuario.idagencia,
            Cliente = usuario.cliente,
            Token = token
        };
    }

    [HttpPost("login-simple")]
    public async Task<ActionResult<UsuarioDto>> LoginSimple(LoginSimpleDto loginSimpleDto)
    {
        var usuario = await _context.Usuarios
            .SingleOrDefaultAsync(x => x.nombre_usuario == loginSimpleDto.NombreUsuario);

        if (usuario == null)
            return BadRequest(new ApiResponse
            {
                Success = false,
                Message = "Usuario no encontrado",
                ErrorCode = "AUTH_005"
            });

        if (!usuario.activo)
            return BadRequest(new ApiResponse
            {
                Success = false,
                Message = "Este usuario está desactivado",
                ErrorCode = "AUTH_002"
            });

        // Actualizar último acceso
        usuario.ultimo_acceso = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var token = _tokenService.CreateToken(usuario);

        // Crear nueva sesión
        var query = @"INSERT INTO sesiones(usuario_id, token, fecha_expiracion, fecha_creacion, ip_direccion, dispositivo) 
        VALUES(@usuario_id, @token, @fecha_expiracion, @fecha_creacion, @ip_direccion, @dispositivo)";

        var parameters = new[]
        {
           new NpgsqlParameter("@usuario_id", usuario.id),
           new NpgsqlParameter("@token", token.ToString()),
           new NpgsqlParameter("@fecha_expiracion", DateTime.UtcNow.AddDays(7)),
           new NpgsqlParameter("@fecha_creacion", DateTime.UtcNow),
           new NpgsqlParameter("@ip_direccion", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? ""),
           new NpgsqlParameter("@dispositivo", Request.Headers["User-Agent"].ToString() ?? ""),
        };

        try
        {
            await _context.Database.ExecuteSqlRawAsync(query, parameters);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al crear sesión: {ex.Message}");
            throw;
        }

        return new UsuarioDto
        {
            Id = usuario.id,
            NombreUsuario = usuario.nombre_usuario,
            Correo = usuario.correo,
            Rol = usuario.rol,
            Agencia = usuario.agencia,
            Cliente = usuario.cliente,
            Token = token
        };
    }

    [HttpPost("verificar-token")]
    public async Task<ActionResult<bool>> VerificarToken([FromBody] string token)
    {
        var sesion = await _context.Sesiones
            .Include(s => s.usuario)
            .FirstOrDefaultAsync(s => s.token == token && s.fecha_expiracion > DateTime.UtcNow);

        if (sesion == null)
            return false;

        return true;
    }

    private async Task<bool> UsuarioExiste(string nombreUsuario)
    {
        return await _context.Usuarios.AnyAsync(x => x.nombre_usuario == nombreUsuario);
    }

    private async Task<bool> EmailExiste(string email)
    {
        return await _context.Usuarios.AnyAsync(x => x.correo == email);
    }

    // DTO para el login simple
    public class LoginSimpleDto
    {
        public string NombreUsuario { get; set; }
    }
}
public class ApiResponse
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public string ErrorCode { get; set; }
    public object Data { get; set; }
}