namespace DotnetApiPostgres.Api.Models.Fam;

public class GetFamilia
{
    public int id { get; set; }
    public required string nombre { get; set; }
    public required string descripcion { get; set; }
    public required string codigo { get; set; }
    public required string fecha { get; set; }

    public static Familia ToPerson(GetFamilia getfamilia)
    {
        return new Familia
        {
            id = getfamilia.id,
            nombre = getfamilia.nombre,
            descripcion = getfamilia.descripcion,
            codigo = getfamilia.nombre,
            fecha = getfamilia.fecha

        };
    }
}
