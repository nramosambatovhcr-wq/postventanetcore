using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Lineam;
using Microsoft.EntityFrameworkCore;

namespace DotnetApiPostgres.Api.Services;

public interface ILineaService
{
    Task<IEnumerable<GetLineasm>> GetLineasAsync();
}
public sealed class LineaService : ILineaService
{
    private readonly ApplicationDbContext _context;

    public LineaService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetLineasm>> GetLineasAsync()
    {
        IEnumerable<Linea> lineas = await _context.Lineas1.AsNoTracking().ToListAsync();
        return lineas.Select(Linea.ToGetLineas);
    }

}

