namespace DotnetApiPostgres.Api.Models.Famcat;

public class GetFamCat
{
    public int id { get; set; }
    public required int idcategoria { get; set; }
    public required int idfamilia { get; set; }

    public static FamCat ToLineacat(GetFamCat getcatfam)
    {
        return new FamCat
        {
            id = getcatfam.id,
            idcategoria= getcatfam.idcategoria,
            idfamilia = getcatfam.idfamilia
        };
    }
}
