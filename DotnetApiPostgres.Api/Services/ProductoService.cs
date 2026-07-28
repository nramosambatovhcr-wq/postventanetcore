using DotnetApiPostgres.Api.Models.Prod;
using DotnetApiPostgres.Api.Models;
using Microsoft.EntityFrameworkCore;
 


namespace DotnetApiPostgres.Api.Services;

public interface IProductoService
{

    Task<IEnumerable<GetProducto>> GetProductoAsync();
    Task<GetProducto?> FindProductoByIdAsync(int id);
    Task<IEnumerable<GetProducto>> FindProductoCodigo(string cod);
    Task<IEnumerable<GetProducto>> FindProductos(int cod);
    Task<GetProducto> AddProductAsync(CreateProduct productToCreate);
}
public sealed class ProductoService : IProductoService
{
    private readonly ApplicationDbContext _context;

    public ProductoService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetProducto>> GetProductoAsync()
    {
        IEnumerable<Producto> productos = await _context.Producto1.AsNoTracking().ToListAsync();
        return productos.Select(Producto.ToGetProducto);
    }

    public async Task<GetProducto> AddProductAsync(CreateProduct productToCreate)
    {
        Producto person = CreateProduct.ToProduct(productToCreate);
        _context.Producto1.Add(person);
        await _context.SaveChangesAsync();
        return Producto.ToGetProducto(person);
    }


    public async Task<GetProducto?> FindProductoByIdAsync(int id)
    {
        Producto? producto = await _context.Producto1.Where(x => x.producto_id == id).AsNoTracking().FirstOrDefaultAsync();
        if (producto == null)
        {
            return null;
        }
        return Producto.ToGetProducto(producto);
    }

    public async Task<IEnumerable<GetProducto>> FindProductoCodigo(string cod)
    {
        IEnumerable<Producto> productos = await _context.Producto1.Where(x => x.codigo.StartsWith(cod)).ToListAsync();
        // var a = productos.Where(x => x.codigo.StartsWith(cod);
        return productos.Select(Producto.ToGetProducto);
        //  IEnumerable<Producto> producto = await _context.Producto1.AsNoTracking().Where(x => x.codigo.StartsWith(cod));
        // return producto.Select(Producto.ToGetProducto);
    }

    public async Task<IEnumerable<GetProducto>> FindProductos(int id)
    {
        IEnumerable<Producto> productos = await _context.Producto1.Where(x => x.idsubcategoria == id).ToListAsync();
        if (productos == null)
        {
            return null;
        }
        return productos.Select(Producto.ToGetProducto);
    }

}

