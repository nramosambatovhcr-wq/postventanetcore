using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Subca;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DotnetApiPostgres.Api.Services;

public interface ISubcateService
{

    Task<IEnumerable<GetSubCate>> GetSubcateAsync();
     
}
public sealed class SubcateService : ISubcateService
{
    private readonly ApplicationDbContext _context;

    public SubcateService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetSubCate>> GetSubcateAsync()
    {
        IEnumerable<Subacate> subcategos = await _context.Subcates.AsNoTracking().ToListAsync();
        return subcategos.Select(Subacate.ToGetSubcate);
    }
}
