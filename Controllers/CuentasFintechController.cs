using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CuentasFintechController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CuentasFintechController> _logger;

        public CuentasFintechController(ApplicationDbContext context, ILogger<CuentasFintechController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>   
        ///   obtener todas las cuentas fintech Activas 
        ///   </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CuentaFintechResponseDto>>> GetAll()
        {
            try
            {
                var cuentas = await _context.CuentasFintech
                    .Include(c => c.Plataforma)
                    .Select(c => new CuentaFintechResponseDto
                    {
                        IdCuentasFintech = c.IdCuentasFintech,
                        PlataformaId = c.PlataformaId,
                        NombrePlataforma = c.Plataforma != null ? c.Plataforma.NombrePlataforma : "N/A",
                        NumeroCuenta = c.NumeroCuenta,
                        Clabe = c.Clabe,
                        Sucursal = c.Sucursal,
                        Cliente = c.Cliente,
                        Telefono = c.Telefono,
                        Correo = c.Correo,
                        Domicilio = c.Domicilio,
                        Firmante = c.Firmante,
                        Estado = c.Estado,
                        FechaCreacion = c.FechaCreacion
                    })
                    .ToListAsync();

                return Ok(cuentas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de cuentas fintech.");
                return StatusCode(500, "Ocurrió un error interno al procesar la solicitud.");
            }
        }

        /// <summary>   
        ///   obtener una cuenta por su ID      
        ///   </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<CuentaFintechResponseDto>> GetById(int id)
        {
            try
            {
                var c = await _context.CuentasFintech
                    .Include(c => c.Plataforma)
                    .FirstOrDefaultAsync(x => x.IdCuentasFintech == id);

                if (c == null) return NotFound("No se encontró la cuenta con ID {id}");

                var response = new CuentaFintechResponseDto
                {
                    IdCuentasFintech = c.IdCuentasFintech,
                    PlataformaId = c.PlataformaId,
                    NombrePlataforma = c.Plataforma?.NombrePlataforma,
                    NumeroCuenta = c.NumeroCuenta,
                    Clabe = c.Clabe,
                    Sucursal = c.Sucursal,
                    Cliente = c.Cliente,
                    Telefono = c.Telefono,
                    Correo = c.Correo,
                    Domicilio = c.Domicilio,
                    Firmante = c.Firmante,
                    Estado = c.Estado,
                    FechaCreacion = c.FechaCreacion
                   
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la cuenta {Id}", id);
                return StatusCode(500, "Error al recuperar la cuenta.");
            }
        }

        /// <summary>
        /// crear una nueva cuenta fintech
        /// </summary>
        /// 
        [HttpPost]
        public async Task<ActionResult<CuentaFintechResponseDto>> Create(CuentaFintechCreateDto createDto)
        {
            try
            {
                var nuevaCuenta = new CuentaFintech
                {
                    PlataformaId = createDto.PlataformaId,
                    NumeroCuenta = createDto.NumeroCuenta,
                    Clabe = createDto.Clabe,
                    Sucursal = createDto.Sucursal,
                    Cliente = createDto.Cliente,
                    Telefono = createDto.Telefono,
                    Correo = createDto.Correo,
                    Domicilio = createDto.Domicilio,
                    Firmante = createDto.Firmante,
                    Estado = createDto.Estado ?? "activa",
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.CuentasFintech.Add(nuevaCuenta);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetById), new { id = nuevaCuenta.IdCuentasFintech }, "Cuenta creada con éxito.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al crear cuenta.");
                return BadRequest("No se pudo guardar la cuenta. Verifique los datos (ej. ID de plataforma válido).");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear cuenta.");
                return StatusCode(500, "Error interno al procesar la creación.");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CuentaFintechUpdateDto updateDto)
        {
            try
            {
                if (id != updateDto.PlataformaId) return BadRequest("El ID de la URL no coincide con el del cuerpo.");

                var cuenta = await _context.CuentasFintech.FindAsync(id);
                if (cuenta == null) return NotFound($"La cuenta con ID {id} no existe.");

                // Actualización de campos
                cuenta.PlataformaId = (int)updateDto.PlataformaId;
                cuenta.NumeroCuenta = updateDto.NumeroCuenta;
                cuenta.Clabe = updateDto.Clabe;
                cuenta.Sucursal = updateDto.Sucursal;
                cuenta.Cliente = updateDto.Cliente;
                cuenta.Telefono = updateDto.Telefono;
                cuenta.Correo = updateDto.Correo;
                cuenta.Domicilio = updateDto.Domicilio;
                cuenta.Firmante = updateDto.Firmante;
                cuenta.Estado = updateDto.Estado;
                cuenta.FechaModificacion = DateTime.Now;

                _context.Entry(cuenta).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogError(ex, "Error de concurrencia en actualización de cuenta {Id}", id);
                return Conflict("El registro fue modificado por otro proceso. Intente de nuevo.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar la cuenta {Id}", id);
                return StatusCode(500, "Error interno al actualizar.");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var cuenta = await _context.CuentasFintech.FindAsync(id);

                if (cuenta == null || cuenta.Estado == "inactiva")
                    return NotFound("La cuenta ya no existe o ya fue dada de baja.");

                // Aplicamos la baja lógica
                cuenta.Estado = "inactiva";
                cuenta.FechaModificacion = DateTime.Now;

                _context.Entry(cuenta).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                return Ok("La cuenta ha sido desactivada correctamente (baja lógica).");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al realizar la baja lógica de la cuenta {Id}", id);
                return StatusCode(500, "Error interno al procesar la baja.");
            }
        }
    }
}
