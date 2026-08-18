using BackendSharedfolder.Data;
using BackendSharedfolder.ModelsDto;
using Microsoft.AspNetCore.Mvc;
using BackendSharedfolder.ModelsDto;
// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace BackendSharedfolder.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BancoPrimerPisoController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BancoPrimerPisoController> _logger;
        public BancoPrimerPisoController(ApplicationDbContext context, ILogger<BancoPrimerPisoController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>    /// Obtener todos los bancos del primer piso activos 
        /// </summary>    /// <remarks>    /// Este método retorna una lista de todos los bancos del primer piso que se encuentran activos en el sistema.    /// </remarks>
        /// 
        [HttpGet]
        public async Task<ActionResult<IEnumerable<BancoPrimerPisoRespondeDto>>> Get()
        {
            try
            {


            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener bancos de primer piso");
                return StatusCode(500, new { message = "Error interno del servidor", error = ex.Message });
            }
        }
    }
}