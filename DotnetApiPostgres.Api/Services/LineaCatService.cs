using DotnetApiPostgres.Api.Models.Lineacat;
using DotnetApiPostgres.Api.Models;
using Microsoft.EntityFrameworkCore;
using DotnetApiPostgres.Api.Models.Cat;
using DotnetApiPostgres.Api.Models.Prod;



namespace DotnetApiPostgres.Api.Services;


public interface ILineaCatService
{
    Task<IEnumerable<GetLineaCat>> GetLineaCategoriaAsync();
    Task<IEnumerable<object>> FindCategoria(int cod);
}
public sealed class LineaCatService : ILineaCatService
{
    private readonly ApplicationDbContext _context;

    public LineaCatService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetLineaCat>> GetLineaCategoriaAsync()
        {

        IEnumerable<LineaCat> productos = await _context.lineaCategos.AsNoTracking().ToListAsync();
        
        return productos.Select(LineaCat.ToGetLineacat);
    }
    public async Task<IEnumerable<object>> FindCategoria(int cod)
    {
       // IEnumerable<Categoria> productos = await _context.Categos.Where( x => x.codigo.StartsWith(cod)).ToListAsync();

        var productos = await (from lineacat in _context.lineaCategos
                                                  join categoria in _context.Categos
                                                  on lineacat.idcategoriap equals categoria.id
                                                  join linea in _context.Lineas1
                                                  on lineacat.idlinea equals linea.id
                                                  where linea.id == cod // Filtramos por el Id de lineaCategos
                                                  select new
                                                  {
                                                      CategoriaId = categoria.id,  // Nombre del producto desde lineaCategos
                                                      CategoriaNombre = categoria.nombre  // Nombre de la categoría desde Categos
                                                  }).ToListAsync();
        // var a = productos.Where(x => x.codigo.StartsWith(cod);
        return productos;
        //  IEnumerable<Producto> producto = await _context.Producto1.AsNoTracking().Where(x => x.codigo.StartsWith(cod));
        // return producto.Select(Producto.ToGetProducto);
    }

}

