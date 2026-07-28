using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DotnetApiPostgres.Api.Models.Cat;
using DotnetApiPostgres.Api.Models.Vehiculo;

namespace DotnetApiPostgres.Api.Models
{
    [Table("vehiculo")]
    public class Vehiculos
    {
        public int id { get; set; }

        [Column(TypeName = "varchar(30)")]
        [Required]
        public required string modelo { get; set; }

        public static GetVehiculo ToGetVehiculos(Vehiculos cate)
        {
            return new GetVehiculo
            {
                id = cate.id,
                modelo = cate.modelo
            };
        }
    }

}