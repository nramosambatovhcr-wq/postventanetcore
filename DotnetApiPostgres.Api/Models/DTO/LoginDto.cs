using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.DTO
{
    public class LoginDto
    {
        [Required]
        public string NombreUsuario { get; set; }

        [Required]
        public string Contrasena { get; set; }
    }
}
