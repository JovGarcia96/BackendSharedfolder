using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using Microsoft.AspNetCore.Http;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{

    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("panel-control")]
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
                        FechaModificacion = r.FechaModificacion,
                        CanVer = r.CanVer,
                        CanLeer = r.CanLeer,
                        CanDescargar = r.CanDescargar,
                        CanImprimir = r.CanImprimir,
                        CanModificar = r.CanModificar,
                        CanMover = r.CanMover,
                        CanCopiar = r.CanCopiar,
                        CanEliminar = r.CanEliminar,
                        CanCompartir = r.CanCompartir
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
                        FechaModificacion = r.FechaModificacion,
                        CanVer = r.CanVer,
                        CanLeer = r.CanLeer,
                        CanDescargar = r.CanDescargar,
                        CanImprimir = r.CanImprimir,
                        CanModificar = r.CanModificar,
                        CanMover = r.CanMover,
                        CanCopiar = r.CanCopiar,
                        CanEliminar = r.CanEliminar,
                        CanCompartir = r.CanCompartir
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
                    FechaModificacion = DateTime.Now,
                    CanVer = dto.CanVer ?? true,
                    CanLeer = dto.CanLeer ?? true,
                    CanDescargar = dto.CanDescargar ?? true,
                    CanImprimir = dto.CanImprimir ?? true,
                    CanModificar = dto.CanModificar ?? true,
                    CanMover = dto.CanMover ?? true,
                    CanCopiar = dto.CanCopiar ?? true,
                    CanEliminar = dto.CanEliminar ?? true,
                    CanCompartir = dto.CanCompartir ?? false
                };

                _context.Roles.Add(rol);
                await _context.SaveChangesAsync();

                // Módulos del rol (los heredan los usuarios que no tengan módulos propios).
                var (modulos, errorModulos) = await ResolverModulosAsync(dto.Modulos);
                if (errorModulos is not null)
                    return BadRequest(new { message = errorModulos });
                if (dto.Modulos is not null)
                {
                    foreach (var modulo in modulos)
                        _context.RolesPermisosModulos.Add(new RolPermisoModulo
                        {
                            RolId = rol.Id,
                            PermisoModuloId = modulo.Id_PermisoModulo
                        });
                    await _context.SaveChangesAsync();
                }

                return CreatedAtAction(nameof(Get), new { id = rol.Id }, new
                {
                    message = "Rol creado exitosamente.",
                    id = rol.Id,
                    modulos = modulos.Select(m => m.Clave).ToList()
                });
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

                if (dto.CanVer.HasValue) existente.CanVer = dto.CanVer.Value;
                if (dto.CanLeer.HasValue) existente.CanLeer = dto.CanLeer.Value;
                if (dto.CanDescargar.HasValue) existente.CanDescargar = dto.CanDescargar.Value;
                if (dto.CanImprimir.HasValue) existente.CanImprimir = dto.CanImprimir.Value;
                if (dto.CanModificar.HasValue) existente.CanModificar = dto.CanModificar.Value;
                if (dto.CanMover.HasValue) existente.CanMover = dto.CanMover.Value;
                if (dto.CanCopiar.HasValue) existente.CanCopiar = dto.CanCopiar.Value;
                if (dto.CanEliminar.HasValue) existente.CanEliminar = dto.CanEliminar.Value;
                if (dto.CanCompartir.HasValue) existente.CanCompartir = dto.CanCompartir.Value;

                existente.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();

                if (dto.Modulos is not null)
                {
                    var (modulos, errorModulos) = await ResolverModulosAsync(dto.Modulos);
                    if (errorModulos is not null)
                        return BadRequest(new { message = errorModulos });
                    await ReemplazarModulosAsync(id, modulos.Select(m => m.Id_PermisoModulo));
                    await _context.SaveChangesAsync();
                }

                return Ok(new { message = "Rol actualizado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el rol {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el rol.", error = ex.Message });
            }
        }
        // ═══════════════════════════════════════════════════════════════════════════════
        // GET / PUT: api/Rol/{id}/modulos
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Módulos del rol (los que heredan sus usuarios) y catálogo disponible.</summary>
        [HttpGet("{id:int}/modulos")]
        public async Task<IActionResult> GetModulos(int id)
        {
            var rol = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (rol is null)
                return NotFound(new { message = $"No se encontró el rol con ID {id}." });

            var propios = await _context.RolesPermisosModulos.AsNoTracking()
                .Where(rp => rp.RolId == id && rp.PermisoModulo != null && rp.PermisoModulo.Activo)
                .Select(rp => new
                {
                    rp.PermisoModulo!.Id_PermisoModulo,
                    rp.PermisoModulo.Clave,
                    rp.PermisoModulo.Nombre
                })
                .ToListAsync();

            var catalogo = await _context.PermisosModulos.AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Orden)
                .Select(p => new { p.Id_PermisoModulo, p.Clave, p.Nombre })
                .ToListAsync();

            return Ok(new { rolId = id, propios, catalogo });
        }

        /// <summary>Reemplaza la lista exacta de módulos del rol.</summary>
        [HttpPut("{id:int}/modulos")]
        public async Task<IActionResult> PutModulos(int id, [FromBody] ModulosUsuarioDto dto)
        {
            var rol = await _context.Roles.FirstOrDefaultAsync(r => r.Id == id);
            if (rol is null)
                return NotFound(new { message = $"No se encontró el rol con ID {id}." });

            var (modulos, error) = await ResolverModulosAsync(dto.Modulos);
            if (error is not null)
                return BadRequest(new { message = error });

            await ReemplazarModulosAsync(id, modulos.Select(m => m.Id_PermisoModulo));
            rol.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Módulos del rol actualizados.",
                modulos = modulos.Select(m => m.Clave).ToList()
            });
        }

        private async Task<(List<PermisoModulo> modulos, string? error)> ResolverModulosAsync(List<string>? claves)
        {
            if (claves is null)
                return ([], null);

            var limpias = claves
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToLowerInvariant())
                .Distinct()
                .ToList();

            var modulos = await _context.PermisosModulos
                .Where(p => limpias.Contains(p.Clave.ToLower()) && p.Activo)
                .ToListAsync();

            var faltantes = limpias.Except(modulos.Select(m => m.Clave.ToLower())).ToList();
            if (faltantes.Count > 0)
                return (modulos, $"Módulos desconocidos o inactivos: {string.Join(", ", faltantes)}.");

            return (modulos, null);
        }

        private async Task ReemplazarModulosAsync(int rolId, IEnumerable<int> idsModulo)
        {
            var actuales = await _context.RolesPermisosModulos.Where(rp => rp.RolId == rolId).ToListAsync();
            _context.RolesPermisosModulos.RemoveRange(actuales);
            foreach (var idModulo in idsModulo.Distinct())
                _context.RolesPermisosModulos.Add(new RolPermisoModulo { RolId = rolId, PermisoModuloId = idModulo });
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
