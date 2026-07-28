using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Cat;
using DotnetApiPostgres.Api.Models.Prod;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DotnetApiPostgres.Api.Services;

    public interface ICategoriaService
    {
       
        Task<IEnumerable<GetCategoria>> GetCategoriaAsync();
        Task<GetCategoria> AddCategoriaAsync(createCategoria categoriaToCreate);
        Task CrearOActualizarCategoriaAsync(createCategoria nuevaCategoria);
}
    public sealed class CategoriaService : ICategoriaService
    {
        private readonly ApplicationDbContext _context;

        public CategoriaService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<GetCategoria>> GetCategoriaAsync()
        {
            IEnumerable<Categoria> categos = await _context.Categos.AsNoTracking().ToListAsync();
            return categos.Select(Categoria.ToGetCategoria);
        }

    public async Task<GetCategoria> AddCategoriaAsync(createCategoria categoriaToCreate)
    {
        Categoria catego = createCategoria.ToCategoria(categoriaToCreate);
        _context.Categos.Add(catego);
        await _context.SaveChangesAsync();
        return Categoria.ToGetCategoria(catego);
    }

    public async Task CrearOActualizarCategoriaAsync(createCategoria nuevaCategoria)
    {
        await UpsertCategoriaAsync1(nuevaCategoria);
    }

    public async Task UpsertCategoriaAsync(createCategoria nuevaCategoria)
    {
        var queryMaxId = "SELECT MAX(id) FROM categoria";
        var maxId = await _context.Categos
                               .FromSqlRaw(queryMaxId)  // Ejecutamos la consulta raw
                               .Select(c => c.id)       // Seleccionamos el campo id
                               .FirstOrDefaultAsync(); ;

        // Verificar que maxId no sea null
        int newId = (maxId == null || maxId == 0) ? 1 : maxId + 1;

        var query = @"
        INSERT INTO categoria (id, nombre, codigo)
        VALUES (@Id, @Nombre, @Codigo)
        ON CONFLICT (id) 
        DO UPDATE SET nombre = EXCLUDED.nombre;
        ";

        var parameters = new[]
        {
            new NpgsqlParameter("@Id", newId),
            new NpgsqlParameter("@Nombre", nuevaCategoria.nombre),
             new NpgsqlParameter("@Codigo", nuevaCategoria.codigo)
        };

        try
        {
            // Ejecutamos la consulta SQL para realizar el Upsert
            await _context.Database.ExecuteSqlRawAsync(query, parameters);
        }
        catch (Exception ex)
        {
            // Manejo de errores
            Console.WriteLine($"Error al realizar el Upsert: {ex.Message}");
            throw;
        }
    }

    private async Task UpsertCategoriaAsync1(createCategoria nuevaCategoria)
    {
        using (var transaction = await _context.Database.BeginTransactionAsync())
        {
            try
            {
                var maxId = await _context.Categos.MaxAsync(c => (int?)c.id);

                int newId = (maxId ?? 0) + 1;
                // Si la tabla está vacía, asignamos un id de 1
                //   int newId = (maxId == null || maxId == 0) ? 1 : maxId + 1;

                // Crear la consulta de Upsert
                var query = @"
            INSERT INTO categoria (id, nombre)
            VALUES (@Id, @Nombre)
            ON CONFLICT (id) 
            DO UPDATE SET nombre = EXCLUDED.nombre;
            ";

                var parameters = new[]
                {
                new NpgsqlParameter("@Id", newId),  // Usamos el id calculado
                new NpgsqlParameter("@Nombre", nuevaCategoria.nombre)
            };

                // Ejecutamos la consulta SQL para realizar el Upsert
                await _context.Database.ExecuteSqlRawAsync(query, parameters);

                // Confirmamos la transacción
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                // Si ocurre un error, hacemos rollback de la transacción
                await transaction.RollbackAsync();
                Console.WriteLine($"Error al realizar el Upsert: {ex.Message}");
                throw;
            }
        }
    }

}

