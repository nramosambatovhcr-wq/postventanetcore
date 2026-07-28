using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DotnetApiPostgres.Api.Models.DTO;

namespace DotnetApiPostgres.Api.Models;

[Table("users")]
public class Person
{
    public int id { get; set; }

    [Column(TypeName = "varchar(30)")]
    [Required]
    public required string nombre { get; set; }

    public static GetPersonDto ToGetPersonDto(Person person)
    {
        return new GetPersonDto
        {
            id = person.id,
            nombre = person.nombre
        };
    }
}