namespace DotnetApiPostgres.Api.Models.Prod;
public class GetProducto
    {
        public int producto_id { get; set; }
        //public required string nombre { get; set; }
        public required string descripcion { get; set; }
        public required int precio { get; set; }
        public required string codigo { get; set; }
        public required int idsubcategoria { get; set; }

    public static Producto ToPerson(GetProducto getproducto)
        {
            return new Producto
            {
                producto_id = getproducto.producto_id,
               // nombre = getproducto.nombre,
                descripcion = getproducto.descripcion,
                precio = getproducto.precio,
                codigo = getproducto.codigo,
                idsubcategoria = getproducto.idsubcategoria,
            };
        }
    }

