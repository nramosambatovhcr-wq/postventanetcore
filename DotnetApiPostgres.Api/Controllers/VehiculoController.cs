using DotnetApiPostgres.Api.Models.Vehiculo;
using DotnetApiPostgres.Api.Models;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotnetApiPostgres.Api.Controllers;

[Route("api/vehiculos")]
[ApiController]
public class VehiculoController : ControllerBase
    {
        private readonly IVehiculoService _vehiculoService;
        private readonly ILogger<VehiculoController> _logger;

        public VehiculoController(IVehiculoService vehiculoService, ILogger<VehiculoController> logger)
        {
            _vehiculoService = vehiculoService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetVehiculoAsync()
        {
            try
            {
                IEnumerable<GetVehiculo> categorias = await _vehiculoService.GetVehiculoAsync();
                return Ok(categorias);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

    }