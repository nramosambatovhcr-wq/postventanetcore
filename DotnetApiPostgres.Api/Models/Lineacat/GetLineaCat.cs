namespace DotnetApiPostgres.Api.Models.Lineacat;

    public class GetLineaCat
    {
        public int id { get; set; }
        public required int idlinea { get; set; }
        public required int idcategoriap { get; set; }

    public static LineaCat ToLineacat(GetLineaCat getcategoria)
        {
            return new LineaCat
            {
                id = getcategoria.id,
                idlinea = getcategoria.idlinea,
                idcategoriap = getcategoria.idcategoriap
            };
        }
    }

