using DotnetApiPostgres.Api.Models.Cat;
using DotnetApiPostgres.Api.Models.Subca;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace DotnetApiPostgres.Api.Models;


[Route("api/subcate")]
[ApiController]
public class SubcategoriaController : ControllerBase
{
    private readonly ISubcateService _subcateService;
    private readonly ILogger<SubcategoriaController> _logger;

    public SubcategoriaController(ISubcateService subcateService, ILogger<SubcategoriaController> logger)
    {
        _subcateService = subcateService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategoriaAsync()
    {
        try
        {
            IEnumerable<GetSubCate> subcategorias = await _subcateService.GetSubcateAsync();
            return Ok(subcategorias);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }
} 