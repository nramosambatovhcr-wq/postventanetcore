using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Vehiculo;
using Microsoft.EntityFrameworkCore;

namespace DotnetApiPostgres.Api.Services;

public interface IVehiculoService
{

    Task<IEnumerable<GetVehiculo>> GetVehiculoAsync();
}
public sealed class VehiculoService : IVehiculoService
{
    private readonly ApplicationDbContext _context;

    public VehiculoService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GetVehiculo>> GetVehiculoAsync()
    {
        IEnumerable<Vehiculos> vehis = await _context.Vehis.AsNoTracking().ToListAsync();
        return vehis.Select(Vehiculos.ToGetVehiculos);
    }

}
