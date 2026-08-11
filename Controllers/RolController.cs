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

    public class RolController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RolController> _logger;

        public RolController(ApplicationDbContext context, ILogger<RolController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                var roles = await _context.Roles
                    .Where(r => r.Activo)
                    .Include(r => r.NivelAcceso)
                    .OrderBy(r => r.Id)
                    .Select(r => new RolResponseDto
                    {
                        Id = r.Id,
                        Nombre = r.Nombre,
                        NivelAccesoId = r.NivelAccesoId,
                        NivelAccesoNombre = r.NivelAcceso != null ? r.NivelAcceso.Nombre : null,
                        Descripcion = r.Descripcion,
                        Activo = r.Activo,
                        FechaCreacion = r.FechaCreacion,
                        FechaModificacion = r.FechaModificacion
                    })
                    .ToListAsync();

                return Ok(roles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de roles.");
                return StatusCode(500, new { message = "Error interno al obtener los roles.", error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var rol = await _context.Roles
                    .Include(r => r.NivelAcceso)
                    .Where(r => r.Id == id)
                    .Select(r => new RolResponseDto
                    {
                        Id = r.Id,
                        Nombre = r.Nombre,
                        NivelAccesoId = r.NivelAccesoId,
                        NivelAccesoNombre = r.NivelAcceso != null ? r.NivelAcceso.Nombre : null,
                        Descripcion = r.Descripcion,
                        Activo = r.Activo,
                        FechaCreacion = r.FechaCreacion,
                        FechaModificacion = r.FechaModificacion
                    })
                    .FirstOrDefaultAsync();

                if (rol == null)
                    return NotFound(new { message = $"No se encontró el rol con ID {id}." });

                return Ok(rol);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el rol con ID {Id}", id);
                return StatusCode(500, new { message = "Error al buscar el rol.", error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] RolCreateDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                // Validaciones de negocio
                var nivelExiste = await _context.NivelesAcceso.AnyAsync(n => n.Id_Nivel == dto.NivelAccesoId && n.Activo);
                if (!nivelExiste)
                    return BadRequest(new { message = "El nivel de acceso especificado no existe o está inactivo." });

                var nombreDuplicado = await _context.Roles.AnyAsync(r => r.Nombre.ToLower() == dto.Nombre.ToLower() && r.Activo);
                if (nombreDuplicado)
                    return BadRequest(new { message = "Ya existe un rol activo con este nombre." });

                var rol = new Rol
                {
                    Nombre = dto.Nombre,
                    NivelAccesoId = dto.NivelAccesoId,
                    Descripcion = dto.Descripcion,
                    Activo = true,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.Roles.Add(rol);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(Get), new { id = rol.Id }, new { message = "Rol creado exitosamente.", id = rol.Id });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al crear el rol.");
                return StatusCode(500, new { message = "Error al guardar en la base de datos.", error = ex.InnerException?.Message ?? ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear el rol.");
                return StatusCode(500, new { message = "Ocurrió un error inesperado.", error = ex.Message });
            }
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] RolUpdateDto dto)
        {
            try
            {
                var existente = await _context.Roles.FindAsync(id);

                if (existente == null)
                    return NotFound(new { message = "El rol no existe." });

                if (!existente.Activo)
                    return BadRequest(new { message = "No se puede editar un rol eliminado lógicamente." });

                // Validar Nivel si cambia
                if (dto.NivelAccesoId.HasValue)
                {
                    var nivelExiste = await _context.NivelesAcceso.AnyAsync(n => n.Id_Nivel == dto.NivelAccesoId.Value && n.Activo);
                    if (!nivelExiste)
                        return BadRequest(new { message = "El nuevo nivel de acceso no es válido." });

                    existente.NivelAccesoId = dto.NivelAccesoId.Value;
                }

                // Validar Nombre si cambia
                if (!string.IsNullOrEmpty(dto.Nombre))
                {
                    var nombreDuplicado = await _context.Roles.AnyAsync(r => r.Nombre.ToLower() == dto.Nombre.ToLower() && r.Id != id && r.Activo);
                    if (nombreDuplicado)
                        return BadRequest(new { message = "El nombre ya está siendo usado por otro rol activo." });

                    existente.Nombre = dto.Nombre;
                }

                if (dto.Descripcion != null) existente.Descripcion = dto.Descripcion;
                existente.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Rol actualizado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el rol {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el rol.", error = ex.Message });
            }
        }
        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE api/Roles/5 (Lógico)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var rol = await _context.Roles.FindAsync(id);

                if (rol == null)
                    return NotFound(new { message = "El rol no existe." });

                if (!rol.Activo)
                    return BadRequest(new { message = "El rol ya se encuentra inactivo." });

                // Validar dependencias (Usuarios)
                var tieneUsuarios = await _context.Usuarios.AnyAsync(u => u.RolId == id && u.Activo);
                if (tieneUsuarios)
                    return BadRequest(new { message = "No se puede desactivar el rol porque tiene usuarios activos asignados." });

                rol.Activo = false;
                rol.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Rol desactivado exitosamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el rol {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la eliminación lógica.", error = ex.Message });
            }
        }
    }
}
