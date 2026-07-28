namespace DotnetApiPostgres.Api.Models.DTO;

public class GetPersonDto
{
    public int id { get; set; }
    public required string nombre { get; set; }

    public static Person ToPerson(GetPersonDto getPersonDto)
    {
        return new Person
        {
            id = getPersonDto.id,
            nombre = getPersonDto.nombre
        };
    }
}