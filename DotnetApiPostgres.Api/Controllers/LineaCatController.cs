using DotnetApiPostgres.Api.Models.Lineacat;
using DotnetApiPostgres.Api.Models.Prod;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotnetApiPostgres.Api.Models;


[Route("api/lineacat")]
[ApiController]
public class LineaCatController : ControllerBase
{
    private readonly ILineaCatService _lineacatService;
    private readonly ILogger<LineaCatController> _logger;

    public LineaCatController(ILineaCatService lineacatService, ILogger<LineaCatController> logger)
    {
        _lineacatService = lineacatService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetLineaCategoriaAsync()
    {
        try
        {
            IEnumerable<GetLineaCat> categorias = await _lineacatService.GetLineaCategoriaAsync();
            return Ok(categorias);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }

    [HttpPost("codigo={cod}")]
    public async Task<IActionResult> GetProductoCodigo(int cod)
    {
        try
        {
            // GetProducto? producto = await _productoService.FindProductoCodigo(cod);
            IEnumerable<object> productos = await _lineacatService.FindCategoria(cod);
            return Ok(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }


}

