using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.DTO
{
    public class RegistroDto
    {
        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string NombreUsuario { get; set; }

        [Required]
        [EmailAddress]
        public string Correo { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string Contrasena { get; set; }

        [Compare("Contrasena", ErrorMessage = "Las contraseñas no coinciden")]
        public string ConfirmarContrasena { get; set; }
    }
}
