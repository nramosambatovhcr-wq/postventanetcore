using System.ComponentModel.DataAnnotations.Schema;
using DotnetApiPostgres.Api.Models.Sesions;

namespace DotnetApiPostgres.Api.Models;

[Table("sesiones")]
public class Sesion
    {
        public int id { get; set; }
        public int usuario_id { get; set; }
        public string token { get; set; }
        public DateTime fecha_expiracion { get; set; }
        public DateTime fecha_creacion { get; set; } = DateTime.UtcNow;
        public string ip_direccion { get; set; }
        public string dispositivo { get; set; }

        public User usuario { get; set; }

        public static GetSesion ToGetSesion(Sesion person)
        {
            return new GetSesion
            {
                id = person.id,
                usuario_id = person.usuario_id,
                token = person.token,
                fecha_expiracion = person.fecha_expiracion,
                fecha_creacion = person.fecha_creacion,
                ip_direccion = person.ip_direccion,
                dispositivo = person.dispositivo,
                usuario = person.usuario,
                 
            };
        }
    }

