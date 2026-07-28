namespace DotnetApiPostgres.Api.Models.Cat;

public class GetCategoria
    {
        public int id { get; set; }
        public required string nombre { get; set; }
        public required string descripcion { get; set; }
        public required string codigo { get; set; }
        public required DateTime fecha { get; set; }

    public static Categoria ToPerson(GetCategoria getcategoria)
        {
            return new Categoria
            {
                id = getcategoria.id,
                nombre = getcategoria.nombre,
                descripcion = getcategoria.descripcion,
                codigo = getcategoria.nombre,
                fecha = getcategoria.fecha

            };
        }
    }

