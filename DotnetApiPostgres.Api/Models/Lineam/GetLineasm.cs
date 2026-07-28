namespace DotnetApiPostgres.Api.Models.Lineam;

public class GetLineasm
{
    public int id { get; set; }
    public required string nombre { get; set; }

    public static Linea ToLineas(GetLineasm getlinea)
    {
        return new Linea
        {
            id = getlinea.id,
            nombre = getlinea.nombre
        };
    }
}

