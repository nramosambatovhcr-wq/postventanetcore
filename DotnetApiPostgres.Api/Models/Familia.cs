using DotnetApiPostgres.Api.Models.Fam;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models
{

    [Table("familia")]
    public class Familia
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }

        
        public required string nombre { get; set; }
        public required string codigo { get; set; }
        public required string descripcion { get; set; }

        public required string fecha { get; set; }

        public static GetFamilia ToGetFamilia(Familia cate)
        {
            return new GetFamilia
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