using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace BackendSharedfolder.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("banca-primer-piso")]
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
        /// <summary>
        ///  Obtener todos los datos del banco primer piso activos
        /// </summary>
        ///  
        [HttpGet]
        public async Task<ActionResult<IEnumerable<BancoPrimerPisoRespondeDto>>> Get([FromQuery] bool incluirInactivos = false)
        {
            try
            {
                var bancos = await _context.BancosPrimerPiso.Where(b => incluirInactivos || b.Activo)
                    .Select(b => new BancoPrimerPisoRespondeDto
                    {
                        IdBancaPrimerPiso = b.IdBancaPrimerPiso,
                        NombreBanco = b.NombreBanco,
                        CodigoBanco = b.CodigoBanco,
                        Descripcion = b.Descripcion,
                        Direccion = b.Direccion,
                        Telefono = b.Telefono,
                        Email = b.Email,
                        SitioWeb = b.SitioWeb,
                        RFC = b.Rfc,
                        IconoUrl = b.IconoUrl,
                        RepresentanteLegal = b.RepresentanteLegal,
                        activo = b.Activo,
                        FechaCreacion = b.FechaCreacion
                    })
                    .ToListAsync();
                return Ok(bancos); 

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener bancos de primer piso");
                return StatusCode(500, new { message = "Error interno del servidor", error = ex.Message });
            }
          
        }
        /// <summary>
        ///  Obtener un banco por su ID
        /// </summary>
        ///  
        [HttpGet("{id}")]
        public async Task<ActionResult<BancoPrimerPisoRespondeDto>> Get(int id)
        {
            try
            {
                var b = await _context.BancosPrimerPiso.FindAsync(id);

                if (b == null || !b.Activo)
                    return NotFound(new { message = "Banco no encontrado o inactivo" });

                return Ok(new BancoPrimerPisoRespondeDto
                {
                    IdBancaPrimerPiso = b.IdBancaPrimerPiso,
                    NombreBanco = b.NombreBanco,
                    CodigoBanco = b.CodigoBanco,
                    Descripcion = b.Descripcion,
                    Direccion = b.Direccion,
                    Telefono = b.Telefono,
                    Email = b.Email,
                    SitioWeb = b.SitioWeb,
                    RFC = b.Rfc, // Asegúrate que coincida el nombre
                    IconoUrl = b.IconoUrl,
                    activo = b.Activo,
                    RepresentanteLegal = b.RepresentanteLegal, 
                    FechaCreacion = b.FechaCreacion

                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener banco con ID {Id}", id);
                return StatusCode(500, new { message = "Error al consultar el banco", error = ex.Message });
            }
        }
        /// <summary>
        /// Registrar un nuevo banco de primer piso
        /// </summary>
        /// 
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] BancoPrimerPisoCreateDto dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                // Validar si el nombre o código ya existen (en registros activos)
                var existe = await _context.BancosPrimerPiso
                    .AnyAsync(b => (b.NombreBanco.ToLower() == dto.NombreBanco.ToLower() || b.CodigoBanco == dto.CodigoBanco) && b.Activo);

                if (existe)
                    return BadRequest(new { message = "Ya existe un banco activo con ese nombre o código." });

                var banco = new BancoPrimerPiso
                {
                    NombreBanco = dto.NombreBanco,
                    CodigoBanco = dto.CodigoBanco,
                    Descripcion = dto.Descripcion,
                    Direccion = dto.Direccion,
                    Telefono = dto.Telefono,
                    Email = dto.Email,
                    SitioWeb = dto.SitioWeb,
                    Rfc = dto.RFC,
                    RepresentanteLegal = dto.RepresentanteLegal,
                    IconoUrl = dto.IconoUrl,
                    Activo = dto.Activo,
                    FechaCreacion = DateTime.Now
                    
                };

                _context.BancosPrimerPiso.Add(banco);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(Get), new { id = banco.IdBancaPrimerPiso }, banco);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear banco de primer piso");
                return StatusCode(500, new { message = "Error al guardar el registro", error = ex.Message });
            }

        }

        /// <summary>
        /// Actualizacion de  datos de un banco de primer piso existentes en la base de datos   
        /// </summary>
        /// 

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] BancoPrimerPisoUpdateDto dto)
        {
            try
            {
                var b = await _context.BancosPrimerPiso.FindAsync(id);
                if (b == null || !b.Activo) return NotFound(new { message = "Banco no encontrado" });

                // Validar duplicados si se está cambiando el nombre o código
                if (!string.IsNullOrEmpty(dto.NombreBanco) && dto.NombreBanco.ToLower() != b.NombreBanco.ToLower())
                {
                    var nombreEnUso = await _context.BancosPrimerPiso.AnyAsync(x => x.NombreBanco.ToLower() == dto.NombreBanco.ToLower() && x.IdBancaPrimerPiso != id && x.Activo);
                    if (nombreEnUso) return BadRequest(new { message = "El nuevo nombre ya está en uso por otro banco activo." });
                    b.NombreBanco = dto.NombreBanco;
                }

                if (!string.IsNullOrEmpty(dto.CodigoBanco) && dto.CodigoBanco != b.CodigoBanco)
                {
                    var codigoEnUso = await _context.BancosPrimerPiso.AnyAsync(x => x.CodigoBanco == dto.CodigoBanco && x.IdBancaPrimerPiso != id && x.Activo);
                    if (codigoEnUso) return BadRequest(new { message = "El nuevo código ya está en uso." });
                    b.CodigoBanco = dto.CodigoBanco;
                }

                // Actualizar campos opcionales
                if (dto.Descripcion != null) b.Descripcion = dto.Descripcion;
                if (dto.Direccion != null) b.Direccion = dto.Direccion;
                if (dto.Telefono != null) b.Telefono = dto.Telefono;
                if (dto.Email != null) b.Email = dto.Email;
                if (dto.SitioWeb != null) b.SitioWeb = dto.SitioWeb;
                if (dto.RFC != null) b.Rfc = dto.RFC;
                if (dto.RepresentanteLegal != null) b.RepresentanteLegal = dto.RepresentanteLegal;
                if (dto.IconoUrl != null) b.IconoUrl = dto.IconoUrl;
                if (dto.Activo.HasValue) b.Activo = dto.Activo.Value;

                b.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Banco actualizado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar banco {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el registro", error = ex.Message });
            }
        }

        /// <summary>
        /// Baja lógica de un banco
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var b = await _context.BancosPrimerPiso.FindAsync(id);
                if (b == null) return NotFound(new { message = "Registro no encontrado." });
                if (!b.Activo) return BadRequest(new { message = "El banco ya se encuentra inactivo." });

                // Aquí podrías validar si hay dependencias antes de desactivar

                b.Activo = false;
                b.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Baja lógica realizada con éxito." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en baja lógica de banco {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la baja", error = ex.Message });
            }
        }
    }
}