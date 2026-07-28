using DotnetApiPostgres.Api.Models.Lineam;

using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotnetApiPostgres.Api.Models;

[Route("api/lineas")]
[ApiController]
public class LineaController : ControllerBase
{
    private readonly ILineaService _lineaService;
    private readonly ILogger<LineaController> _logger;

    public LineaController(ILineaService lineaService, ILogger<LineaController> logger)
    {
        _lineaService = lineaService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetLineaAsync()
    {
        try
        {
            IEnumerable<GetLineasm> categorias = await _lineaService.GetLineasAsync();
            return Ok(categorias);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }

}

