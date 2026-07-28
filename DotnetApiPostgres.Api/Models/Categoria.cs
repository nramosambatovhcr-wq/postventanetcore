using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DotnetApiPostgres.Api.Models.Cat;

namespace DotnetApiPostgres.Api.Models
{

    [Table("categoria")]
    public class Categoria
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }

        [Column(TypeName = "varchar(30)")]
        [Required]
        public required string nombre { get; set; }
        public required string codigo { get; set; }
        public required string descripcion { get; set; }

        public required DateTime fecha { get; set; }

        public static GetCategoria ToGetCategoria(Categoria cate)
        {
            return new GetCategoria
            {
                id = cate.id,
                codigo = cate.nombre,
                nombre = cate.nombre,
                descripcion = cate.descripcion,                
                fecha = cate.fecha
            };
        }
    }

}