using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models.Cat;

public class createCategoria
    {

        [Required]
    //public required int id { get; set; }
    public required string codigo { get; set; }
        public required string nombre { get; set; }
        public required string descripcion { get; set; }
        public required DateTime fecha { get; set; }

        public static Categoria ToCategoria(createCategoria createProduct)
        {
            return new Categoria
            {
                //id = createProduct.id,
                codigo = createProduct.codigo,
               
                descripcion = createProduct.descripcion, 
                fecha = createProduct.fecha,
                nombre = createProduct.nombre,
            };
        }

    }

