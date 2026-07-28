using DotnetApiPostgres.Api.Models.Famcat;
 
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotnetApiPostgres.Api.Models;


[Route("api/familiacat")]
[ApiController]
public class FamiliaCatController : ControllerBase
{
    private readonly IFamiliaCatService _familiacatService;
    private readonly ILogger<FamiliaCatController> _logger;

    public FamiliaCatController(IFamiliaCatService familiacatService, ILogger<FamiliaCatController> logger)
    {
        _familiacatService = familiacatService;
        _logger = logger;
    }


    [HttpPost("codigo={cod}")]
    public async Task<IActionResult> GetFamiliaCodigo(int cod)
    {
        try
        {
            // GetProducto? producto = await _productoService.FindProductoCodigo(cod);
            IEnumerable<object> productos = await _familiacatService.FindFamilia(cod);
            return Ok(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }


}

