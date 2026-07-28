using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.Prod;

public class CreateProduct
{
    [Required]
    public required string codigo { get; set; }
    public required int precio { get; set; }
    public required string descripcion { get; set; }
    public required int cantidad { get; set; }
    public required int idsubcategoria { get; set; }

    public static Producto ToProduct(CreateProduct createProduct)
    {
        return new Producto
        {
            //nombre = createProduct.codigo,
            descripcion = createProduct.descripcion,
            precio = createProduct.precio,
            codigo = createProduct.codigo,
            idsubcategoria = createProduct.idsubcategoria,
        };
    }


}