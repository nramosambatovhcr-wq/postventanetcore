using DotnetApiPostgres.Api.Models.Famcat;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace DotnetApiPostgres.Api.Models
{

    [Table("catefamilia")]
    public class FamCat
    {
        [Key]
        public int id { get; set; }


        [Required]
        public required int idcategoria { get; set; }
        public required int idfamilia { get; set; }

        public static GetFamCat ToGetFamcat(FamCat cate)
        {
            return new GetFamCat
            {
                id = cate.id,
                idcategoria = cate.idcategoria,
                idfamilia = cate.idfamilia
            };
        }



    }

}
