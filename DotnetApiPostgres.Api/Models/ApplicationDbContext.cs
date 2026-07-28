using System.Reflection.Metadata;
using DotnetApiPostgres.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DotnetApiPostgres.Api;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {

    }

    public DbSet<Person> People { get; set; }

    public DbSet<Categoria> Categos { get; set; }
    public DbSet<Familia> Famis { get; set; }
    public DbSet<LineaCat> lineaCategos { get; set; }
    public DbSet<FamCat> FamCategos { get; set; }

    public DbSet<Vehiculos> Vehis { get; set; }

    public DbSet<Linea> Lineas1 { get; set; }
    public DbSet<Producto> Producto1 { get; set; }
    public DbSet<Subacate> Subcates { get; set; }

    public DbSet<Documento> Documentos1 { get; set; }

    public DbSet<User> Usuarios { get; set; }
    public DbSet<Sesion> Sesiones { get; set; }


  
}

