namespace DotnetApiPostgres.Api.Models.Vehiculo;

public class GetVehiculo
{
    public int id { get; set; }
    public required string modelo { get; set; }

    public static Vehiculos ToPerson(GetVehiculo getvehiculo)
    {
        return new Vehiculos
        {
            id = getvehiculo.id,
            modelo = getvehiculo.modelo
        };
    }
}
