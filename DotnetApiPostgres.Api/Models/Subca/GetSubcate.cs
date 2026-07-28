namespace DotnetApiPostgres.Api.Models.Subca;

public class GetSubCate
{
    public int id { get; set; }
    public required string nombre { get; set; }
    public required string descripcion { get; set; }
    

    public static Subacate ToPerson(GetSubCate getcategoria)
    {
        return new Subacate
        {
            id = getcategoria.id,
            nombre = getcategoria.nombre,
            descripcion = getcategoria.descripcion,
            

        };
    }
}
