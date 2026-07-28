using Microsoft.EntityFrameworkCore;
using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Models.Docus;

using Npgsql;
 
namespace DotnetApiPostgres.Api.Services;

public interface IDocumentService
{
    
    Task<Documento> UploadDocumentAsync(IFormFile file, string tipoDocumento, int orden);
}

public sealed class DocumentService : IDocumentService
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public DocumentService(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<Documento> UploadDocumentAsync(IFormFile file, string tipoDocumento, int orden)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("No se ha proporcionado ningún archivo.");
        }

        // Create uploads directory if it doesn't exist
        string uploadsFolder = Path.Combine(_environment.ContentRootPath, "Uploads");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        // Generate unique filename
        string uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

        // Save file to disk
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(fileStream);
        }

        // Create document record
        var documento1 = new Documento
        {
            Documentos = Path.GetFileNameWithoutExtension(file.FileName),
            Fecha = DateTime.Now,
            Estado = "Activo",
            RutaArchivo = filePath,
            FechaCreacion = DateTime.Now,
            FechaActualizacion = DateTime.Now,
            IdOrden = orden,
          //  NombreOriginal = file.FileName,
          //  TipoDocumento = tipoDocumento
        };

        // Save to database
        // _context.Documentos.Add(documento1);
        //await _context.SaveChangesAsync();

        /*var queryMaxId = "SELECT MAX(id) FROM documentos_relacionados";
        var maxId = await _context.Documentos1
                               .FromSqlRaw(queryMaxId)  // Ejecutamos la consulta raw
                               .Select(c => c.id)       // Seleccionamos el campo id
                               .FirstOrDefaultAsync(); 

        // Verificar que maxId no sea null
        int newId = (maxId == null || maxId == 0) ? 1 : maxId + 1;*/

        //var maxId = await _context.Database.SqlQuery<int>($"SELECT COALESCE(MAX(id), 0) FROM documentos_relacionados").FirstOrDefaultAsync();
        // newId = (maxId == null || maxId == 0) ? 1 : maxId + 1; 

        var query = @"INSERT INTO documentos_relacionados(
	    documento, fecha, estado, ruta_archivo, fecha_creacion, fecha_actualizacion, idorden, nombre , tipodoc)
        VALUES ( @Documentos, @Fecha, @Estado, @RutaArchivo, @FechaCreacion, @FechaActualizacion, @IdOrden, @NombreOriginal, @TipoDocumento )
               
        ";

        var parameters = new[]
        {
          // new NpgsqlParameter("@Id", newId),
           new NpgsqlParameter("@Documentos", Path.GetFileNameWithoutExtension(file.FileName)),
           new NpgsqlParameter("@Fecha", DateTime.Now),
           new NpgsqlParameter("@Estado", "Activo"),
           new NpgsqlParameter("@RutaArchivo", filePath),
           new NpgsqlParameter("@FechaCreacion", DateTime.Now),
           new NpgsqlParameter("@FechaActualizacion", DateTime.Now),
           new NpgsqlParameter("@IdOrden", orden),
           new NpgsqlParameter("@NombreOriginal", file.FileName),
           new NpgsqlParameter("@TipoDocumento", tipoDocumento),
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

        return documento1;
    }

    // Implementación del método faltante que devuelve subcategorías
   
}