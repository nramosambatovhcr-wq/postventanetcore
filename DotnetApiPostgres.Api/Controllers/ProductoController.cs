using DotnetApiPostgres.Api.Models.DTO;
using DotnetApiPostgres.Api.Models.Prod;
using DotnetApiPostgres.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace DotnetApiPostgres.Api.Models;



[Route("api/productos")]
    [ApiController]
    public class ProductoController : ControllerBase
    {
        private readonly IProductoService _productoService;
        private readonly ILogger<ProductoController> _logger;

        public ProductoController(IProductoService productoService, ILogger<ProductoController> logger)
        {
            _productoService = productoService;
            _logger = logger;
        }

         

    [HttpGet]
        public async Task<IActionResult> GetProductoAsync()
        {
            try
            {
                IEnumerable<GetProducto> productos = await _productoService.GetProductoAsync();
                return Ok(productos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddProductAsync(CreateProduct productToCreate)
        {
            try
            {
                var person = await _productoService.AddProductAsync(productToCreate);
                return Ok(person);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }


    [HttpGet("{id}")]
        public async Task<IActionResult> GetProductoByIdAsync(int id)
        {
            try
            {
                GetProducto? producto = await _productoService.FindProductoByIdAsync(id);
                if (producto == null)
                {
                    return NotFound();
                }
                return Ok(producto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

   [HttpPost("codigo={cod}")]
    public async Task<IActionResult> GetProductoCodigo(string cod)
    {
        try
        {
           // GetProducto? producto = await _productoService.FindProductoCodigo(cod);
            IEnumerable<GetProducto> productos = await _productoService.FindProductoCodigo(cod);
            return Ok(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }

    /*  [HttpPost]
      [Route("valor:{valor}")]
      public async Task<IEnumerable<GetProducto>> GetBySubject(string valor)
      {
          cmd.CommandText = $"SELECT * FROM repuestoslab WHERE codigo='{valor}'";
          NpgsqlDataReader reader = await cmd.ExecuteReaderAsync().ConfigureAwait(false);
          var result = new List<GetProducto>();

          await reader.CloseAsync().ConfigureAwait(false);
          return result;
      }*/

    [HttpPost("cate={codi}")]
    public async Task<IActionResult> FindProductos(int codi)
    {
        try
        {
            // GetProducto? producto = await _productoService.FindProductoCodigo(cod);
            IEnumerable<GetProducto> productos = await _productoService.FindProductos(codi);
            return Ok(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }

}


