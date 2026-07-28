using DotnetApiPostgres.Api.Models;
using Microsoft.EntityFrameworkCore; 
using DotnetApiPostgres.Api.Models.Famcat;
namespace DotnetApiPostgres.Api.Services;


public interface IFamiliaCatService
{
    Task<IEnumerable<GetFamCat>> GetFamiliaCategoriaAsync();
    Task<IEnumerable<object>> FindFamilia(int cod);
}
public sealed class FamiliaCatService : IFamiliaCatService
{
    private readonly ApplicationDbContext _context;

    public FamiliaCatService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetFamCat>> GetFamiliaCategoriaAsync()
    {

        IEnumerable<FamCat> productos = await _context.FamCategos.AsNoTracking().ToListAsync();

        return productos.Select(FamCat.ToGetFamcat);
    }
    public async Task<IEnumerable<object>> FindFamilia(int cod)
    {
        // IEnumerable<Categoria> productos = await _context.Categos.Where( x => x.codigo.StartsWith(cod)).ToListAsync();

        var productos = await (from famcat in _context.FamCategos
                               join categoria in _context.Categos
                               on famcat.idcategoria equals categoria.id
                               join fami in _context.Famis
                               on famcat.idfamilia equals fami.id
                               where categoria.id == cod // Filtramos por el Id de lineaCategos
                               select new
                               {
                                   FamiliaId = fami.id,  // Nombre del producto desde lineaCategos
                                   FamiliaNombre = fami.nombre ,
                                   Familia = famcat.id // Nombre de la categoría desde Categos
                               }).ToListAsync();
        // var a = productos.Where(x => x.codigo.StartsWith(cod);
        return productos;
        //  IEnumerable<Producto> producto = await _context.Producto1.AsNoTracking().Where(x => x.codigo.StartsWith(cod));
        // return producto.Select(Producto.ToGetProducto);
    }

}

