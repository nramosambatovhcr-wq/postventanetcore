using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.Users;
 public class GetUser {

    public int id { get; set; }
    public string nombre_usuario { get; set; }
    public string correo { get; set; }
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



    public static User ToUser(GetUser getUser)
        {
            return new User
            {
                id = getUser.id,
                nombre_usuario = getUser.nombre_usuario,
                correo = getUser.correo,
                contrasena_hash = getUser.contrasena_hash,
                salt = getUser.salt,
                fecha_creacion = getUser.fecha_creacion,
                ultimo_acceso = getUser.ultimo_acceso,
                activo = getUser.activo,
                intentos_fallidos = getUser.intentos_fallidos,
                rol = getUser.rol,
                agencia = getUser.agencia,
                idagencia = getUser.idagencia,
                cliente = getUser.cliente,
                cedula = getUser.cedula,

            };
        }


    }
