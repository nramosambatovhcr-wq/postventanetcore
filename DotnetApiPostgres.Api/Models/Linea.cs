using DotnetApiPostgres.Api.Models.Lineam;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models
{

    [Table("lineaventa")]
    public class Linea
    {
        public int id { get; set; }

        [Column(TypeName = "varchar(30)")]
        [Required]
        public required string nombre { get; set; }

        public static GetLineasm ToGetLineas(Linea cate)
        {
            return new GetLineasm
            {
                id = cate.id,
                nombre = cate.nombre
            };
        }
    }

}