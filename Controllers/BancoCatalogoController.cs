using Microsoft.AspNetCore.Http;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("banco", "banca-primer-piso", "giros-comerciales")]
    [ApiController]
    
    public class BancoCatalogoController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BancoCatalogoController> _logger;
        public BancoCatalogoController(ApplicationDbContext context, ILogger<BancoCatalogoController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Obtiene el catálogo de bancos (solo activos)
        /// </summary>
        /// <returns></returns>

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BancoCatalogoresponseDto>>> Get([FromQuery] bool incluirInactivos = false)
        {
            try
            {
                var bancos = await _context.BancosCatalogo
                    .Where(b => incluirInactivos || b.Activo)
                    .OrderBy(b => b.NombreBanco)
                    .Select(b => new BancoCatalogoresponseDto
                    {
                        IdBancoCatalogo = b.Id_BancoCatalogo,
                        NombreBanco = b.NombreBanco,
                        CodigoBanco = b.CodigoBanco,
                        Descripcion = b.Descripcion,
                        Direccion = b.Direccion,
                        Telefono = b.Telefono,
                        Email = b.Email,
                        SitioWeb = b.SitioWeb,
                        Rfc = b.Rfc,
                        RepresentanteLegal = b.RepresentanteLegal,
                        IconoUrl = b.IconoUrl,
                        Activo = b.Activo,
                        FechaCreacion = b.FechaCreacion,
                        FechaModificacion = b.FechaModificacion
                    })
                    .ToListAsync();

                return Ok(bancos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener catálogo de bancos.");
                return StatusCode(500, new { message = "Error interno al obtener los datos.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/BancoCatalogo/5 (GetById)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var b = await _context.BancosCatalogo
                    .Where(b => b.Id_BancoCatalogo == id && b.Activo)
                    .Select(b => new BancoCatalogoresponseDto
                    {
                        IdBancoCatalogo = b.Id_BancoCatalogo,
                        NombreBanco = b.NombreBanco,
                        CodigoBanco = b.CodigoBanco,
                        Descripcion = b.Descripcion,
                        Direccion = b.Direccion,
                        Telefono = b.Telefono,
                        Email = b.Email,
                        SitioWeb = b.SitioWeb,
                        Rfc = b.Rfc,
                        RepresentanteLegal = b.RepresentanteLegal,
                        IconoUrl = b.IconoUrl,
                        Activo = b.Activo,
                        FechaCreacion = b.FechaCreacion,
                        FechaModificacion = b.FechaModificacion
                    })
                    .FirstOrDefaultAsync();

                if (b == null) return NotFound(new { message = "Banco no encontrado o inactivo." });
                return Ok(b);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al buscar banco {Id}", id);
                return StatusCode(500, new { message = "Error al buscar el registro.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/BancoCatalogo (Crear)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] BancoCatalogoDto dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                // Validar si el nombre o código ya existen y están activos
                var existe = await _context.BancosCatalogo
                    .AnyAsync(b => (b.NombreBanco.ToLower() == dto.NombreBanco.ToLower() || b.CodigoBanco.ToLower() == dto.CodigoBanco.ToLower()) && b.Activo);

                if (existe)
                    return BadRequest(new { message = "Ya existe un banco activo con ese nombre o código." });

                var banco = new BancoCatalogo
                {
                    NombreBanco = dto.NombreBanco,
                    CodigoBanco = dto.CodigoBanco,
                    Descripcion = dto.Descripcion,
                    Direccion = dto.Direccion,
                    Telefono = dto.Telefono,
                    Email = dto.Email,
                    SitioWeb = dto.SitioWeb,
                    Rfc = dto.Rfc,
                    RepresentanteLegal = dto.RepresentanteLegal,
                    IconoUrl = dto.IconoUrl,
                    Activo = true,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.BancosCatalogo.Add(banco);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(Get), new { id = banco.Id_BancoCatalogo }, new { message = "Banco registrado con éxito.", id = banco.Id_BancoCatalogo });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al registrar banco.");
                return StatusCode(500, new { message = "Error al guardar el registro.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/BancoCatalogo/5 (Actualizar)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] BancoCatalogoUpdateDto dto)
        {
            try
            {
                var b = await _context.BancosCatalogo.FindAsync(id);
                if (b == null) return NotFound(new { message = "Registro no encontrado." });
                if (!b.Activo) return BadRequest(new { message = "No se puede editar un registro inactivo." });

                // Validar duplicados si se intenta cambiar nombre o código
                if (dto.NombreBanco != null && dto.NombreBanco.ToLower() != b.NombreBanco.ToLower())
                {
                    if (await _context.BancosCatalogo.AnyAsync(x => x.NombreBanco.ToLower() == dto.NombreBanco.ToLower() && x.Id_BancoCatalogo != id && x.Activo))
                        return BadRequest(new { message = "El nuevo nombre de banco ya está en uso." });
                    b.NombreBanco = dto.NombreBanco;
                }

                if (dto.CodigoBanco != null && dto.CodigoBanco.ToLower() != b.CodigoBanco.ToLower())
                {
                    if (await _context.BancosCatalogo.AnyAsync(x => x.CodigoBanco.ToLower() == dto.CodigoBanco.ToLower() && x.Id_BancoCatalogo != id && x.Activo))
                        return BadRequest(new { message = "El nuevo código de banco ya está en uso." });
                    b.CodigoBanco = dto.CodigoBanco;
                }

                // Actualización de campos opcionales
                if (dto.Descripcion != null) b.Descripcion = dto.Descripcion;
                if (dto.Direccion != null) b.Direccion = dto.Direccion;
                if (dto.Telefono != null) b.Telefono = dto.Telefono;
                if (dto.Email != null) b.Email = dto.Email;
                if (dto.SitioWeb != null) b.SitioWeb = dto.SitioWeb;
                if (dto.Rfc != null) b.Rfc = dto.Rfc;
                if (dto.RepresentanteLegal != null) b.RepresentanteLegal = dto.RepresentanteLegal;
                if (dto.IconoUrl != null) b.IconoUrl = dto.IconoUrl;

                b.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Banco actualizado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar banco {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/BancoCatalogo/5 (Baja Lógica)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var b = await _context.BancosCatalogo.FindAsync(id);
                if (b == null) return NotFound(new { message = "Registro no encontrado." });
                if (!b.Activo) return BadRequest(new { message = "El banco ya se encuentra inactivo." });

                // Aquí podrías agregar validaciones para ver si hay cuentas bancarias vinculadas
                // antes de permitir la baja lógica.

                b.Activo = false;
                b.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Baja lógica realizada con éxito." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en baja lógica de banco {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la baja.", error = ex.Message });
            }
        }
    }
}
  