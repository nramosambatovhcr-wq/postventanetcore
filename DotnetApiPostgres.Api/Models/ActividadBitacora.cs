
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DotnetApiPostgres.Api.Models
{
    [Table("actividades_bitacora")]
    public class ActividadBitacora
    {
        [Key]
        [Column("id")]
        public int? Id { get; set; }

        [Required]
        [Column("fecha")]
        public DateTime Fecha { get; set; }

        [Required]
        [StringLength(200)]
        [Column("titulo")]
        public string Titulo { get; set; }

        [Required]
        [Column("descripcion")]
        public string Descripcion { get; set; }

        [Required]
        [StringLength(50)]
        [Column("categoria")]
        public string Categoria { get; set; }

        [Required]
        [StringLength(20)]
        [Column("prioridad")]
        public string Prioridad { get; set; }

        [Required]
        [StringLength(20)]
        [Column("estado")]
        public string Estado { get; set; }

        [Column("duracion")]
        public int? Duracion { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [StringLength(100)]
        [Column("usuario_nombre")]
        public string? UsuarioNombre { get; set; }

        [Column("soporte_id")]
        public int? SoporteId { get; set; }

        [StringLength(50)]
        [Column("soporte_codigo")]
        public string? SoporteCodigo { get; set; }

        [Column("imagenes")]
        public List<string>? Imagenes { get; set; }

        [Column("archivos")]
        public List<string>? Archivos { get; set; }

        [Column("etiquetas")]
        public List<string>? Etiquetas { get; set; }

        [StringLength(200)]
        [Column("ubicacion")]
        public string? Ubicacion { get; set; }

        [Column("observaciones")]
        public string? Observaciones { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    // DTOs
    public class ActividadBitacoraDto
    {
        [Required(ErrorMessage = "La fecha es obligatoria")]
        public DateTime Fecha { get; set; }

        [Required(ErrorMessage = "El título es obligatorio")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "El título debe tener entre 3 y 200 caracteres")]
        public string Titulo { get; set; }

        [Required(ErrorMessage = "La descripción es obligatoria")]
        [MinLength(10, ErrorMessage = "La descripción debe tener al menos 10 caracteres")]
        public string Descripcion { get; set; }

        [Required(ErrorMessage = "La categoría es obligatoria")]
        public string Categoria { get; set; }

        [Required(ErrorMessage = "La prioridad es obligatoria")]
        public string Prioridad { get; set; }

        [Required(ErrorMessage = "El estado es obligatorio")]
        public string Estado { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "La duración debe ser un valor positivo")]
        public int? Duracion { get; set; }

        [Required(ErrorMessage = "El ID de usuario es obligatorio")]
        public int UsuarioId { get; set; }

        public int? SoporteId { get; set; }
        public string? UsuarioNombre { get; set; }

        public List<string>? Etiquetas { get; set; }

        [StringLength(200)]
        public string? Ubicacion { get; set; }

        public string? Observaciones { get; set; }
    }

    public class EstadisticasBitacoraDto
    {
        public int TotalActividades { get; set; }
        public int Completadas { get; set; }
        public int Pendientes { get; set; }
        public int EnProceso { get; set; }
        public int Canceladas { get; set; }
        public int TiempoTotal { get; set; }
        public double DuracionPromedio { get; set; }
        public Dictionary<string, int> ActividadesPorCategoria { get; set; }
        public Dictionary<string, int> ActividadesPorPrioridad { get; set; }
        public Dictionary<string, int> ActividadesPorEstado { get; set; }
    }

    // Enums
    public static class Categorias
    {
        public const string Reparacion = "REPARACION";
        public const string Calibracion = "CALIBRACION";
        public const string Mantenimiento = "MANTENIMIENTO";
        public const string Diagnostico = "DIAGNOSTICO";
        public const string Pruebas = "PRUEBAS";
        public const string Documentacion = "DOCUMENTACION";
        public const string Reunion = "REUNION";
        public const string Capacitacion = "CAPACITACION";
        public const string Otro = "OTRO";
    }

    public static class Prioridades
    {
        public const string Baja = "BAJA";
        public const string Media = "MEDIA";
        public const string Alta = "ALTA";
        public const string Urgente = "URGENTE";
    }

    public static class Estados
    {
        public const string Pendiente = "PENDIENTE";
        public const string EnProceso = "EN_PROCESO";
        public const string Completada = "COMPLETADA";
        public const string Cancelada = "CANCELADA";
    }
}