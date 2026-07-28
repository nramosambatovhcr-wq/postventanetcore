using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Fam;
using DotnetApiPostgres.Api.Models.Prod;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DotnetApiPostgres.Api.Services;

public interface IFamiliaService
{

    Task<IEnumerable<GetFamilia>> GetFamiliaAsync();
    
}
public sealed class FamiliaService : IFamiliaService
{
    private readonly ApplicationDbContext _context;

    public FamiliaService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetFamilia>> GetFamiliaAsync()
    {
        IEnumerable<Familia> familis = await _context.Famis.AsNoTracking().ToListAsync();
        return familis.Select(Familia.ToGetFamilia);
    }
}