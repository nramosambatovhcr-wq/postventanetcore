using System;
using DotnetApiPostgres.Api.Models.Users;

namespace DotnetApiPostgres.Api.Models.Sesions;

    public class GetSesion
    {
        public int id { get; set; }
        public int usuario_id { get; set; }
        public string token { get; set; }
        public DateTime fecha_expiracion { get; set; }
        public DateTime fecha_creacion { get; set; } = DateTime.UtcNow;
        public string ip_direccion { get; set; }
        public string dispositivo { get; set; }

        public User usuario { get; set; }
    public static Sesion ToSesion(GetSesion getUser)
    {
        return new Sesion
        {
            id = getUser.id,
            usuario_id = getUser.usuario_id,
            token = getUser.token,
            fecha_expiracion = getUser.fecha_expiracion,
            fecha_creacion = getUser.fecha_creacion,
            ip_direccion = getUser.ip_direccion,
            dispositivo = getUser.dispositivo,
            usuario = getUser.usuario,



        };
    }

}

