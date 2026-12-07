using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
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
    [RequiereModulo("panel-control")]
    [ApiController]
   
    public partial class NivelesAcessoController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RolController> _logger;

        public NivelesAcessoController(ApplicationDbContext context,ILogger<RolController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/NivelesAcceso

        /// <summary>
        /// Obtener todos los niveles de acceso
        /// </summary>
        /// <remarks>
        /// Este método retorna una lista de todos los niveles que se encuentran activos en el sistema.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                var niveles = await _context.NivelesAcceso
                    .Where(n => n.Activo)
                    .OrderBy(n => n.NumeroNivel)
                    .Select(n => new NivelAccesoResponseDto
                    {
                        Id_Nivel = n.Id_Nivel,
                        Nombre = n.Nombre,
                        NumeroNivel = n.NumeroNivel,
                        Descripcion = n.Descripcion,
                        Activo = n.Activo,
                        FechaCreacion = n.FechaCreacion,
                        FechaModificacion = n.FechaModificacion,
                        CanVer = n.CanVer,
                        CanLeer = n.CanLeer,
                        CanDescargar = n.CanDescargar,
                        CanImprimir = n.CanImprimir,
                        CanModificar = n.CanModificar,
                        CanMover = n.CanMover,
                        CanCopiar = n.CanCopiar,
                        CanEliminar = n.CanEliminar,
                        CanCompartir = n.CanCompartir
                    })
                    .ToListAsync();

                return Ok(niveles);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener niveles de acceso");
                return StatusCode(500, new { message = "Error interno al obtener los datos.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/NivelAcesso/5 (Obtener por ID)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var nivel = await _context.NivelesAcceso
                    .Where(n => n.Id_Nivel == id)
                    .Select(n => new NivelAccesoResponseDto
                    {
                        Id_Nivel = n.Id_Nivel,
                        Nombre = n.Nombre,
                        NumeroNivel = n.NumeroNivel,
                        Descripcion = n.Descripcion,
                        Activo = n.Activo,
                        FechaCreacion = n.FechaCreacion,
                        FechaModificacion = n.FechaModificacion,
                        CanVer = n.CanVer,
                        CanLeer = n.CanLeer,
                        CanDescargar = n.CanDescargar,
                        CanImprimir = n.CanImprimir,
                        CanModificar = n.CanModificar,
                        CanMover = n.CanMover,
                        CanCopiar = n.CanCopiar,
                        CanEliminar = n.CanEliminar,
                        CanCompartir = n.CanCompartir
                    })
                    .FirstOrDefaultAsync();

                if (nivel == null)
                    return NotFound(new { message = "Nivel de acceso no encontrado." });

                return Ok(nivel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener nivel {Id}", id);
                return StatusCode(500, new { message = "Error al buscar el registro.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/NivelAcesso (Crear nuevo)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] NivelAccesoDto dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                // Validar duplicado
                var existe = await _context.NivelesAcceso.AnyAsync(n => n.NumeroNivel == dto.NumeroNivel && n.Activo);
                if (existe) return BadRequest(new { message = "El número de nivel ya existe." });

                var nivel = new NivelAcceso
                {
                    Nombre = dto.Nombre,
                    NumeroNivel = dto.NumeroNivel,
                    Descripcion = dto.Descripcion,
                    Activo = dto.Activo,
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

                _context.NivelesAcceso.Add(nivel);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(Get), new { id = nivel.Id_Nivel }, new { message = "Creado con éxito", id = nivel.Id_Nivel });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear nivel de acceso");
                return StatusCode(500, new { message = "Error al guardar el registro.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/NivelAcesso/5 (Actualizar)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] NivelAccesoUpdateDto dto)
        {
            try
            {
                var nivel = await _context.NivelesAcceso.FindAsync(id);

                if (nivel == null) return NotFound(new { message = "Registro no encontrado." });
                if (!nivel.Activo) return BadRequest(new { message = "No se puede editar un registro inactivo." });

                if (dto.Nombre != null) nivel.Nombre = dto.Nombre;
                if (dto.NumeroNivel.HasValue) nivel.NumeroNivel = dto.NumeroNivel.Value;
                if (dto.Descripcion != null) nivel.Descripcion = dto.Descripcion;

                if (dto.CanVer.HasValue) nivel.CanVer = dto.CanVer.Value;
                if (dto.CanLeer.HasValue) nivel.CanLeer = dto.CanLeer.Value;
                if (dto.CanDescargar.HasValue) nivel.CanDescargar = dto.CanDescargar.Value;
                if (dto.CanImprimir.HasValue) nivel.CanImprimir = dto.CanImprimir.Value;
                if (dto.CanModificar.HasValue) nivel.CanModificar = dto.CanModificar.Value;
                if (dto.CanMover.HasValue) nivel.CanMover = dto.CanMover.Value;
                if (dto.CanCopiar.HasValue) nivel.CanCopiar = dto.CanCopiar.Value;
                if (dto.CanEliminar.HasValue) nivel.CanEliminar = dto.CanEliminar.Value;
                if (dto.CanCompartir.HasValue) nivel.CanCompartir = dto.CanCompartir.Value;

                nivel.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Actualizado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar nivel {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/NivelAcesso/5 (Baja Lógica)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var nivel = await _context.NivelesAcceso.FindAsync(id);

                if (nivel == null) return NotFound(new { message = "Registro no encontrado." });
                if (!nivel.Activo) return BadRequest(new { message = "El registro ya está inactivo." });

                // Validar si tiene roles asociados antes de dar de baja
                var tieneRoles = await _context.Roles.AnyAsync(r => r.NivelAccesoId == id && r.Activo);
                if (tieneRoles) return BadRequest(new { message = "No se puede eliminar porque tiene roles activos vinculados." });

                nivel.Activo = false;
                nivel.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Baja lógica realizada con éxito." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en baja lógica de nivel {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la baja.", error = ex.Message });
            }
        }
    }
}
        
    