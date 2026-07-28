using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.DTO1

{

    public class LoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    // Paso 8.2: Modelo para el registro
    public class RegisterModel
    {
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
    }
}