using DotnetApiPostgres.Api.Models.Fam;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace DotnetApiPostgres.Api.Models;


[Route("api/familia")]
[ApiController]
public class FamiliaController : ControllerBase
{
    private readonly IFamiliaService _familiaService;
    private readonly ILogger<CategoriaController> _logger;

    public FamiliaController(IFamiliaService familiaService, ILogger<CategoriaController> logger)
    {
        _familiaService = familiaService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetFamiliaAsync()
    {
        try
        {
            IEnumerable<GetFamilia> familias = await _familiaService.GetFamiliaAsync();
            return Ok(familias);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }
}
