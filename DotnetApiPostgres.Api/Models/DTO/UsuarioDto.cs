namespace DotnetApiPostgres.Api.Models.DTO
{
    public class UsuarioDto
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; }
        public string Correo { get; set; }
        public string Rol { get; set; }
        public string Agencia { get; set; }
        public string? IdAgencia { get; set; }
        public string Token { get; set; }
        public int? Cliente { get; set; }

    }
}
