using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Subca;

namespace DotnetApiPostgres.Api.Services;

public interface ITokenService
{

    string CreateToken(User usuario);
    string GenerateSalt();
    string HashPassword(string password, string salt);
    bool VerifyPassword(string password, string storedHash, string storedSalt);

}
public sealed class TokenService : ITokenService
{

    private readonly IConfiguration _config;

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public string CreateToken(User usuario)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.id.ToString()),
            new Claim(ClaimTypes.Name, usuario.nombre_usuario),
            new Claim(ClaimTypes.Email, usuario.correo),
            new Claim(ClaimTypes.Role, usuario.rol)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["TokenKey"]));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.Now.AddDays(7),
            SigningCredentials = creds
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }

    

    public string GenerateSalt()
    {
        var hmac = new HMACSHA512();
        return Convert.ToBase64String(hmac.Key);
    }

    public string HashPassword(string password, string salt)
    {
        using (var hmac = new HMACSHA512(Convert.FromBase64String(salt)))
        {
            var passwordBytes = Encoding.UTF8.GetBytes(password);
            var hash = hmac.ComputeHash(passwordBytes);
            return Convert.ToBase64String(hash);
        }
    }

    public bool VerifyPassword(string password, string storedHash, string storedSalt)
    {
        var computedHash = HashPassword(password, storedSalt);
        return computedHash == storedHash;
    }
}