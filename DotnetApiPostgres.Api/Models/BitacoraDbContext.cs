// BitacoraDbContext.cs

using Microsoft.EntityFrameworkCore;
using DotnetApiPostgres.Api.Models; // Ajusta este namespace si 'ActividadBitacora' está en otro lugar

namespace DotnetApiPostgres.Api
{
    // Asegúrate de que este namespace (DotnetApiPostgres.Api) sea el que estás usando
    // en la directiva 'using' de tu Program.cs.

    public class BitacoraDbContext : DbContext // 👈 Hereda de DbContext
    {
        // ⭐ CONSTRUCTOR OBLIGATORIO: Necesario para la Inyección de Dependencias
        public BitacoraDbContext(DbContextOptions<BitacoraDbContext> options)
            : base(options)
        {
        }

        // ⭐ ENTIDADES: SOLO las entidades que viven en esta base de datos
        public DbSet<ActividadBitacora> ActividadesBitacora { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de ActividadBitacora
            modelBuilder.Entity<ActividadBitacora>(entity =>
            {
                entity.ToTable("actividades_bitacora");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .UseIdentityAlwaysColumn();

                entity.Property(e => e.Fecha)
                    .HasColumnName("fecha")
                    .IsRequired();

                entity.Property(e => e.Titulo)
                    .HasColumnName("titulo")
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(e => e.Descripcion)
                    .HasColumnName("descripcion")
                    .IsRequired();

                entity.Property(e => e.Categoria)
                    .HasColumnName("categoria")
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(e => e.Prioridad)
                    .HasColumnName("prioridad")
                    .HasMaxLength(20)
                    .HasDefaultValue("MEDIA")
                    .IsRequired();

                entity.Property(e => e.Estado)
                    .HasColumnName("estado")
                    .HasMaxLength(20)
                    .HasDefaultValue("PENDIENTE")
                    .IsRequired();

                entity.Property(e => e.Duracion)
                    .HasColumnName("duracion");

                entity.Property(e => e.UsuarioId)
                    .HasColumnName("usuario_id")
                    .IsRequired();

                entity.Property(e => e.UsuarioNombre)
                    .HasColumnName("usuario_nombre")
                    .HasMaxLength(100);

                entity.Property(e => e.SoporteId)
                    .HasColumnName("soporte_id");

                entity.Property(e => e.SoporteCodigo)
                    .HasColumnName("soporte_codigo")
                    .HasMaxLength(50);

                // Arrays de PostgreSQL
                entity.Property(e => e.Imagenes)
                    .HasColumnName("imagenes")
                    .HasColumnType("text[]");

                entity.Property(e => e.Archivos)
                    .HasColumnName("archivos")
                    .HasColumnType("text[]");

                entity.Property(e => e.Etiquetas)
                    .HasColumnName("etiquetas")
                    .HasColumnType("text[]");

                entity.Property(e => e.Ubicacion)
                    .HasColumnName("ubicacion")
                    .HasMaxLength(200);

                entity.Property(e => e.Observaciones)
                    .HasColumnName("observaciones");

                entity.Property(e => e.CreatedAt)
                    .HasColumnName("created_at")
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.Property(e => e.UpdatedAt)
                    .HasColumnName("updated_at")
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                // Ãndices
                entity.HasIndex(e => e.Fecha, "idx_bitacora_fecha");
                entity.HasIndex(e => e.UsuarioId, "idx_bitacora_usuario");
                entity.HasIndex(e => e.Estado, "idx_bitacora_estado");
                entity.HasIndex(e => e.Categoria, "idx_bitacora_categoria");
                entity.HasIndex(e => e.Prioridad, "idx_bitacora_prioridad");
                entity.HasIndex(e => e.SoporteId, "idx_bitacora_soporte");
                entity.HasIndex(e => e.CreatedAt, "idx_bitacora_created_at");
            });
        }
    }
}