using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.DTO;

public class UpdatePersonDTO
{
    public int id { get; set; }
    [Required]
    public required string nombre { get; set; }

    public static Person ToPerson(UpdatePersonDTO updatePersonDto)
    {
        return new Person
        {
            id = updatePersonDto.id,
            nombre = updatePersonDto.nombre
        };
    }
}