using BackendSharedfolder.Data;
using BackendSharedfolder.ModelsDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Tags("Gestión de Bancos")]

    public class CuentaBancariaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CuentaBancariaController> _logger;


        public CuentaBancariaController(ApplicationDbContext context, ILogger<CuentaBancariaController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Obtener todas las cuentas bancarias activas 
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CuentaBancariaResponseDto>>> Get()
        {
            try
            {
                var cuentas = await _context.CuentasBancarias
                    .Include(c => c.Banco)
                    .Where(c => c.Estado == "activa")
                    .Select(c => new CuentaBancariaResponseDto
                    {
                        IdCuentasBancarias = c.IdCuentasBancarias,
                        BancoId = c.BancoId,
                        NumeroCuenta = c.NumeroCuenta,
                        Clabe = c.Clabe,
                        Sucursal = c.Sucursal,
                        Cliente = c.Cliente,
                        Telefono = c.Telefono,
                        Correo = c.Correo,
                        Direccion = c.Direccion,
                        Accionistas = c.Accionistas,
                        Firmante = c.Firmante,
                        Estado = c.Estado,
                        FechaCreacion = c.FechaCreacion
                    })
                    .ToListAsync();

                return Ok(cuentas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener cuentas bancarias");
                return StatusCode(500, new { message = "Error interno al listar cuentas", error = ex.Message });
            }
        }
    }
}

