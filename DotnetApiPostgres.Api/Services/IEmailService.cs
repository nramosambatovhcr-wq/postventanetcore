
using System.Threading.Tasks;
namespace DotnetApiPostgres.Api.Services
{
    public interface IEmailService
    {
        Task EnviarCorreoRecuperacion(string email, string nombreUsuario, string enlaceRecuperacion);
    }
}
