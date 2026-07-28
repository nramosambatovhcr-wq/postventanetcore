using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DotnetApiPostgres.Api.Models.Users;

namespace DotnetApiPostgres.Api.Models;

[Table("usuarios")]
public class User
{

    public int id { get; set; }

    [Required]
    [StringLength(50)]
    public string nombre_usuario { get; set; }

    [Required]
    [StringLength(100)]
    [EmailAddress]
    public string correo { get; set; }

    [Required]
    public string contrasena_hash { get; set; }

    public string salt { get; set; }

    public DateTime fecha_creacion { get; set; } = DateTime.UtcNow;

    public DateTime? ultimo_acceso { get; set; }

    public bool activo { get; set; } = true;

    public int intentos_fallidos { get; set; } = 0;

    public string rol { get; set; } = "usuario";

    public string agencia { get; set; }
    public string? idagencia { get; set; }
    public int? cliente { get; set; }

    public string? cedula { get; set; }



    public static GetUser ToGetUser(User person)
    {
        return new GetUser
        {
            id = person.id,
            nombre_usuario = person.nombre_usuario,
            correo = person.correo,
            contrasena_hash = person.contrasena_hash,
            salt = person.salt,
            fecha_creacion = person.fecha_creacion,
            ultimo_acceso = person.ultimo_acceso,
            activo = person.activo, 
            intentos_fallidos = person.intentos_fallidos,
            rol = person.rol,
            agencia = person.agencia,
            idagencia = person.idagencia,
            cliente = person.cliente,
            cedula = person.cedula,

        };
    }
}
