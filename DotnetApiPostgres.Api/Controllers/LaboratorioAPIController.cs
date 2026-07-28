
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
 
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using DotnetApiPostgres.Api.Models;
namespace DotnetApiPostgres.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BitacoraController : ControllerBase
    {
        private readonly BitacoraDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly string _imagenesPath;
        private readonly string _archivosPath;

        public BitacoraController(BitacoraDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
            _imagenesPath = Path.Combine(_env.WebRootPath, "uploads", "bitacora", "imagenes");
            _archivosPath = Path.Combine(_env.WebRootPath, "uploads", "bitacora", "archivos");

            // Crear directorios si no existen
            Directory.CreateDirectory(_imagenesPath);
            Directory.CreateDirectory(_archivosPath);
        }

        // GET: api/bitacora
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ActividadBitacora>>> GetAllActividades()
        {
            try
            {
                var actividades = await _context.ActividadesBitacora
                    .OrderByDescending(a => a.Fecha)
                    .ToListAsync();

                return Ok(actividades);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener actividades", error = ex.Message });
            }
        }

        // GET: api/bitacora/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ActividadBitacora>> GetActividadById(int id)
        {
            try
            {
                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                return Ok(actividad);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener la actividad", error = ex.Message });
            }
        }

        // GET: api/bitacora/usuario/1
        [HttpGet("usuario/{usuarioId}")]
        public async Task<ActionResult<IEnumerable<ActividadBitacora>>> GetActividadesByUsuario(int usuarioId)
        {
            try
            {
                var actividades = await _context.ActividadesBitacora
                    .Where(a => a.UsuarioId == usuarioId)
                    .OrderByDescending(a => a.Fecha)
                    .ToListAsync();

                return Ok(actividades);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener actividades", error = ex.Message });
            }
        }

        // GET: api/bitacora/fecha/2025-01-15
        [HttpGet("fecha/{fecha}")]
        public async Task<ActionResult<IEnumerable<ActividadBitacora>>> GetActividadesByFecha(DateTime fecha)
        {
            try
            {
                var actividades = await _context.ActividadesBitacora
                    .Where(a => a.Fecha.Date == fecha.Date)
                    .OrderByDescending(a => a.Fecha)
                    .ToListAsync();

                return Ok(actividades);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener actividades", error = ex.Message });
            }
        }

        // GET: api/bitacora/rango?inicio=2025-01-01&fin=2025-01-31
        [HttpGet("rango")]
        public async Task<ActionResult<IEnumerable<ActividadBitacora>>> GetActividadesByRangoFechas(
            [FromQuery] DateTime inicio,
            [FromQuery] DateTime fin)
        {
            try
            {
                var actividades = await _context.ActividadesBitacora
                    .Where(a => a.Fecha.Date >= inicio.Date && a.Fecha.Date <= fin.Date)
                    .OrderByDescending(a => a.Fecha)
                    .ToListAsync();

                return Ok(actividades);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener actividades", error = ex.Message });
            }
        }

        // GET: api/bitacora/soporte/1
        [HttpGet("soporte/{soporteId}")]
        public async Task<ActionResult<IEnumerable<ActividadBitacora>>> GetActividadesBySoporte(int soporteId)
        {
            try
            {
                var actividades = await _context.ActividadesBitacora
                    .Where(a => a.SoporteId == soporteId)
                    .OrderByDescending(a => a.Fecha)
                    .ToListAsync();

                return Ok(actividades);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener actividades", error = ex.Message });
            }
        }

        // POST: api/bitacora
        [HttpPost]
        public async Task<ActionResult<ActividadBitacora>> CreateActividad([FromBody] ActividadBitacoraDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var actividad = new ActividadBitacora
                {
                    Fecha = dto.Fecha.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(dto.Fecha, DateTimeKind.Utc) // Opción 1: Asumir que es UTC si viene del DTO sin info.
                : dto.Fecha.ToUniversalTime(), // Opción 2: Convertir a UTC si es Local o Utc.
                    Titulo = dto.Titulo,
                    Descripcion = dto.Descripcion,
                    Categoria = dto.Categoria,
                    Prioridad = dto.Prioridad,
                    Estado = dto.Estado,
                    Duracion = dto.Duracion,
                    UsuarioId = dto.UsuarioId,
                    UsuarioNombre = dto.UsuarioNombre,
                    SoporteId = dto.SoporteId,
                    Etiquetas = dto.Etiquetas,
                    Ubicacion = dto.Ubicacion,
                    Observaciones = dto.Observaciones,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.ActividadesBitacora.Add(actividad);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetActividadById), new { id = actividad.Id }, actividad);
            }
            catch (Exception ex)
            {
               // return StatusCode(500, new { message = "Error al crear la actividad", error = ex.Message });
                var innerExceptionMessage = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;

                return StatusCode(500, new
                {
                    message = "Error al crear la actividad",
                    error = innerExceptionMessage
                });
            }
        }

        // PUT: api/bitacora/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateActividad(int id, [FromBody] ActividadBitacoraDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                // Actualizar campos
                actividad.Fecha = dto.Fecha;
                actividad.Titulo = dto.Titulo;
                actividad.Descripcion = dto.Descripcion;
                actividad.Categoria = dto.Categoria;
                actividad.Prioridad = dto.Prioridad;
                actividad.Estado = dto.Estado;
                actividad.Duracion = dto.Duracion;
                actividad.UsuarioId = dto.UsuarioId;
                actividad.UsuarioNombre = dto.UsuarioNombre;
                actividad.SoporteId = dto.SoporteId;
                actividad.Etiquetas = dto.Etiquetas;
                actividad.Ubicacion = dto.Ubicacion;
                actividad.Observaciones = dto.Observaciones;
                actividad.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(actividad);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al actualizar la actividad", error = ex.Message });
            }
        }

        // DELETE: api/bitacora/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteActividad(int id)
        {
            try
            {
                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                // Eliminar imágenes físicas
                if (actividad.Imagenes != null && actividad.Imagenes.Any())
                {
                    foreach (var imagen in actividad.Imagenes)
                    {
                        var imagenPath = Path.Combine(_imagenesPath, imagen);
                        if (System.IO.File.Exists(imagenPath))
                        {
                            System.IO.File.Delete(imagenPath);
                        }
                    }
                }

                // Eliminar archivos físicos
                if (actividad.Archivos != null && actividad.Archivos.Any())
                {
                    foreach (var archivo in actividad.Archivos)
                    {
                        var archivoPath = Path.Combine(_archivosPath, archivo);
                        if (System.IO.File.Exists(archivoPath))
                        {
                            System.IO.File.Delete(archivoPath);
                        }
                    }
                }

                _context.ActividadesBitacora.Remove(actividad);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Actividad eliminada exitosamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al eliminar la actividad", error = ex.Message });
            }
        }

        // POST: api/bitacora/5/imagenes
        [HttpPost("{id}/imagenes")]
        public async Task<IActionResult> UploadImagenes(int id, [FromForm] List<IFormFile> imagenes)
        {
            try
            {
                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                if (imagenes == null || !imagenes.Any())
                {
                    return BadRequest(new { message = "No se recibieron imágenes" });
                }

                var nombresArchivos = new List<string>();

                foreach (var imagen in imagenes)
                {
                    if (imagen.Length > 0)
                    {
                        var extension = Path.GetExtension(imagen.FileName);
                        var nombreArchivo = $"{Guid.NewGuid()}{extension}";
                        var rutaCompleta = Path.Combine(_imagenesPath, nombreArchivo);

                        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            await imagen.CopyToAsync(stream);
                        }

                        nombresArchivos.Add(nombreArchivo);
                    }
                }

                // Actualizar array de imágenes
                if (actividad.Imagenes == null)
                {
                    actividad.Imagenes = new List<string>();
                }
                actividad.Imagenes.AddRange(nombresArchivos);
                actividad.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Imágenes subidas exitosamente", archivos = nombresArchivos });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al subir imágenes", error = ex.Message });
            }
        }

        // POST: api/bitacora/5/archivos
        [HttpPost("{id}/archivos")]
        public async Task<IActionResult> UploadArchivos(int id, [FromForm] List<IFormFile> archivos)
        {
            try
            {
                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                if (archivos == null || !archivos.Any())
                {
                    return BadRequest(new { message = "No se recibieron archivos" });
                }

                var nombresArchivos = new List<string>();

                foreach (var archivo in archivos)
                {
                    if (archivo.Length > 0)
                    {
                        var extension = Path.GetExtension(archivo.FileName);
                        var nombreArchivo = $"{Guid.NewGuid()}{extension}";
                        var rutaCompleta = Path.Combine(_archivosPath, nombreArchivo);

                        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            await archivo.CopyToAsync(stream);
                        }

                        nombresArchivos.Add(nombreArchivo);
                    }
                }

                // Actualizar array de archivos
                if (actividad.Archivos == null)
                {
                    actividad.Archivos = new List<string>();
                }
                actividad.Archivos.AddRange(nombresArchivos);
                actividad.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Archivos subidos exitosamente", archivos = nombresArchivos });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al subir archivos", error = ex.Message });
            }
        }

        // DELETE: api/bitacora/5/imagenes/filename.jpg
        [HttpDelete("{id}/imagenes/{filename}")]
        public async Task<IActionResult> DeleteImagen(int id, string filename)
        {
            try
            {
                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                if (actividad.Imagenes == null || !actividad.Imagenes.Contains(filename))
                {
                    return NotFound(new { message = "Imagen no encontrada" });
                }

                // Eliminar archivo físico
                var rutaCompleta = Path.Combine(_imagenesPath, filename);
                if (System.IO.File.Exists(rutaCompleta))
                {
                    System.IO.File.Delete(rutaCompleta);
                }

                // Remover del array
                actividad.Imagenes.Remove(filename);
                actividad.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Imagen eliminada exitosamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al eliminar imagen", error = ex.Message });
            }
        }

        // DELETE: api/bitacora/5/archivos/filename.pdf
        [HttpDelete("{id}/archivos/{filename}")]
        public async Task<IActionResult> DeleteArchivo(int id, string filename)
        {
            try
            {
                var actividad = await _context.ActividadesBitacora.FindAsync(id);

                if (actividad == null)
                {
                    return NotFound(new { message = $"Actividad con ID {id} no encontrada" });
                }

                if (actividad.Archivos == null || !actividad.Archivos.Contains(filename))
                {
                    return NotFound(new { message = "Archivo no encontrado" });
                }

                // Eliminar archivo físico
                var rutaCompleta = Path.Combine(_archivosPath, filename);
                if (System.IO.File.Exists(rutaCompleta))
                {
                    System.IO.File.Delete(rutaCompleta);
                }

                // Remover del array
                actividad.Archivos.Remove(filename);
                actividad.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "Archivo eliminado exitosamente" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al eliminar archivo", error = ex.Message });
            }
        }

        // GET: api/bitacora/imagenes/filename.jpg
        [HttpGet("imagenes/{filename}")]
        public IActionResult GetImagen(string filename)
        {
            try
            {
                var rutaCompleta = Path.Combine(_imagenesPath, filename);

                if (!System.IO.File.Exists(rutaCompleta))
                {
                    return NotFound(new { message = "Imagen no encontrada" });
                }

                var extension = Path.GetExtension(filename).ToLower();
                var contentType = extension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".webp" => "image/webp",
                    _ => "application/octet-stream"
                };

                var imagen = System.IO.File.OpenRead(rutaCompleta);
                return File(imagen, contentType);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener imagen", error = ex.Message });
            }
        }

        // GET: api/bitacora/archivos/filename.pdf
        [HttpGet("archivos/{filename}")]
        public IActionResult GetArchivo(string filename)
        {
            try
            {
                var rutaCompleta = Path.Combine(_archivosPath, filename);

                if (!System.IO.File.Exists(rutaCompleta))
                {
                    return NotFound(new { message = "Archivo no encontrado" });
                }

                var extension = Path.GetExtension(filename).ToLower();
                var contentType = extension switch
                {
                    ".pdf" => "application/pdf",
                    ".doc" => "application/msword",
                    ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    ".xls" => "application/vnd.ms-excel",
                    ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    ".txt" => "text/plain",
                    _ => "application/octet-stream"
                };

                var archivo = System.IO.File.OpenRead(rutaCompleta);
                return File(archivo, contentType, filename);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener archivo", error = ex.Message });
            }
        }

        // GET: api/bitacora/estadisticas
        [HttpGet("estadisticas")]
        public async Task<ActionResult<EstadisticasBitacoraDto>> GetEstadisticas(
            [FromQuery] int? usuarioId,
            [FromQuery] DateTime? fechaInicio,
            [FromQuery] DateTime? fechaFin)
        {
            try
            {
                var query = _context.ActividadesBitacora.AsQueryable();

                if (usuarioId.HasValue)
                {
                    query = query.Where(a => a.UsuarioId == usuarioId.Value);
                }

                if (fechaInicio.HasValue)
                {
                    query = query.Where(a => a.Fecha.Date >= fechaInicio.Value.Date);
                }

                if (fechaFin.HasValue)
                {
                    query = query.Where(a => a.Fecha.Date <= fechaFin.Value.Date);
                }

                var actividades = await query.ToListAsync();

                var estadisticas = new EstadisticasBitacoraDto
                {
                    TotalActividades = actividades.Count,
                    Completadas = actividades.Count(a => a.Estado == Estados.Completada),
                    Pendientes = actividades.Count(a => a.Estado == Estados.Pendiente),
                    EnProceso = actividades.Count(a => a.Estado == Estados.EnProceso),
                    Canceladas = actividades.Count(a => a.Estado == Estados.Cancelada),
                    TiempoTotal = actividades.Sum(a => a.Duracion ?? 0),
                    DuracionPromedio = actividades.Any() ? actividades.Average(a => a.Duracion ?? 0) : 0,
                    ActividadesPorCategoria = actividades.GroupBy(a => a.Categoria)
                        .ToDictionary(g => g.Key, g => g.Count()),
                    ActividadesPorPrioridad = actividades.GroupBy(a => a.Prioridad)
                        .ToDictionary(g => g.Key, g => g.Count()),
                    ActividadesPorEstado = actividades.GroupBy(a => a.Estado)
                        .ToDictionary(g => g.Key, g => g.Count())
                };

                return Ok(estadisticas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener estadísticas", error = ex.Message });
            }
        }
    }
}
