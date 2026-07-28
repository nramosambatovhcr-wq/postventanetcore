using DotnetApiPostgres.Api.Models.Cat;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace DotnetApiPostgres.Api.Models;


[Route("api/categoria")]
    [ApiController]
    public class CategoriaController : ControllerBase
    {
        private readonly ICategoriaService _categoriaService;
        private readonly ILogger<CategoriaController> _logger;

        public CategoriaController(ICategoriaService categoriaService, ILogger<CategoriaController> logger)
        {
            _categoriaService = categoriaService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetCategoriaAsync()
        {
            try
            {
                IEnumerable<GetCategoria> categorias = await _categoriaService.GetCategoriaAsync();
                return Ok(categorias);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

   // [HttpPost]
  /*  public async Task<IActionResult> AddProductAsync(createCategoria categoriaToCreate)
    {
        try
        {
            var catego = await _categoriaService.AddCategoriaAsync(categoriaToCreate);
            return Ok(catego);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }*/

    [HttpPost]
    public async Task<IActionResult> UpsertCategoria(createCategoria nuevaCategoria)
    {
        if (nuevaCategoria == null)
        {
            return BadRequest("La categoría no puede ser nula.");
        }

        // Llamamos al servicio para realizar el Upsert
        try
        {
            await _categoriaService.CrearOActualizarCategoriaAsync(nuevaCategoria);
            return Ok("Categoría insertada o actualizada con éxito.");
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error interno del servidor: {ex.Message}");
        }
    }


}

