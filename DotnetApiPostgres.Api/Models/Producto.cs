using DotnetApiPostgres.Api.Models.Prod;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models
{

    [Table("productos")]
    public class Producto
    {
        [Key] 
        public int producto_id { get; set; }
         
        [Required]
        //public required string nombre { get; set; }
        public required string descripcion { get; set; }
        public required int precio { get; set; }
        public required string codigo { get; set; }
        public required int idsubcategoria { get; set; }
       // idsubcategoria

        public static GetProducto ToGetProducto(Producto prod)
        {
            return new GetProducto
            {
                producto_id = prod.producto_id,
                //nombre = prod.nombre,
                descripcion = prod.descripcion,
                precio = prod.precio  ,
                codigo = prod.codigo,
                idsubcategoria = prod.idsubcategoria,
            };
        }
    }
}
