using DotnetApiPostgres.Api.Models.Lineacat;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models
{
   
        [Table("lineacatego")]
        public class LineaCat
        {
        [Key]
        public int id { get; set; }

            
            [Required]
            public required int idlinea { get; set; }
            public required int idcategoriap { get; set; }

        public static GetLineaCat ToGetLineacat(LineaCat cate)
            {
                return new GetLineaCat
                {
                    id = cate.id,
                    idcategoriap = cate.idcategoriap,
                    idlinea=cate.idlinea
                };
            }

      

    }
    
}
