using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.DTO;

public class CreatePersonDTO
{
    [Required]
    public required string nombre { get; set; }

    public static Person ToPerson(CreatePersonDTO createPersonDto)
    {
        return new Person
        {
            nombre = createPersonDto.nombre
        };
    }


}