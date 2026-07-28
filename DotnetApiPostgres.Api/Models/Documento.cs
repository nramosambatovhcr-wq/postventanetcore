using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DotnetApiPostgres.Api.Models
{

    [Table("documentos_relacionados")]
    public class Documento
    {

        public int id { get; set; }
        public string Documentos { get; set; }
        public DateTime Fecha { get; set; }
        public string Estado { get; set; }
        public string RutaArchivo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaActualizacion { get; set; }
        public int IdOrden { get; set; }
       // public string NombreOriginal { get; set; }
      //  public string TipoDocumento { get; set; }

    }
}
