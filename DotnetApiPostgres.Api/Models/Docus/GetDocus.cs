namespace DotnetApiPostgres.Api.Models.Docus;


public class GetDocus
{
    public int id { get; set; }
    public required string documento { get; set; }
    public required DateTime fecha { get; set; }
    public required string estado { get; set; }
    public required string ruta_archivo { get; set; }
    public required DateTime fecha_creacion { get; set; }
    public required DateTime fecha_actualizacion { get; set; }

    public int idorden { get; set; }



    public static Documento ToPerson(GetDocus getdocus)
    {
        return new Documento
        {
            id = getdocus.id,
            Documentos  = getdocus.documento,
            Fecha = getdocus.fecha,
            Estado = getdocus.estado,
            RutaArchivo =getdocus.ruta_archivo,
            FechaCreacion = getdocus.fecha_creacion,
            FechaActualizacion = getdocus.fecha_actualizacion,
            IdOrden = getdocus.idorden,

        };
    }
}
