using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DotnetApiPostgres.Api.Models.Subca;

namespace DotnetApiPostgres.Api.Models
{

    [Table("subgrupo")]
    public class Subacate
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }

        [Column(TypeName = "varchar(30)")]
        [Required]
        public required string nombre { get; set; }
      
        public required string descripcion { get; set; }

        //public required DateTime fecha { get; set; }

        public static GetSubCate ToGetSubcate(Subacate cate)
        {
            return new GetSubCate
            {
                id = cate.id,
             
                nombre = cate.nombre,
                descripcion = cate.descripcion,
                //fecha = cate.fecha
            };
        }
    }

}