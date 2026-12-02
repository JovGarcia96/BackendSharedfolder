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
    [RequiereModulo("banca-segundo-piso")]
    [ApiController]
    public class PlataformaFintechController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PlataformaFintechController> _logger;



        public PlataformaFintechController(ApplicationDbContext context, ILogger<PlataformaFintechController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>   
        /// Obtener todas las plataformas fintech Activas
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PlataformaFintecthResponseDto>>> GetAll([FromQuery] bool incluirInactivas = false)
        {
            try
            {
                var plataformas = await _context.PlataformasFintech
                    .Where(p => incluirInactivas || p.Activo)
                    .OrderBy(p => p.NombrePlataforma)
                    .Select(p => new PlataformaFintecthResponseDto {
                        Id_PlataformaFintech = p.Id_PlataformaFintech,
                        NombrePlataforma = p.NombrePlataforma,
                        Codigo = p.Codigo,
                        Descripcion = p.Descripcion,
                        Direccion = p.Direccion,
                        Telefono = p.Telefono,
                        Email = p.Email,
                        SitioWeb = p.SitioWeb,
                        Rfc = p.Rfc,
                        RepresentanteLegal = p.RepresentanteLegal,
                        IconoUrl = p.IconoUrl,
                        Disponibilidad = p.Disponibilidad,
                        Activo = p.Activo,
                        FechaCreacion = p.FechaCreacion

                    })
                    .ToListAsync();

                return Ok(plataformas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener plataformas fintech");
                return StatusCode(500, new { message = "Error interno del servidor", error = ex.Message });
            }
        }

        /// <summary>   
        /// Obtener una plataforma fintech por su ID 
        /// </summary>

        [HttpGet("{id}")]
        public async Task<ActionResult<PlataformaFintecthResponseDto>> GetById(int id)
        {
            try
            {
                var plataforma = await _context.PlataformasFintech
                    .Where(p => p.Id_PlataformaFintech == id && p.Activo)
                    .Select(p => new PlataformaFintecthResponseDto
                    {
                        Id_PlataformaFintech = p.Id_PlataformaFintech,
                        NombrePlataforma = p.NombrePlataforma,
                        Codigo = p.Codigo,
                        Descripcion = p.Descripcion,
                        Direccion = p.Direccion,
                        Telefono = p.Telefono,
                        Email = p.Email,
                        SitioWeb = p.SitioWeb,
                        Rfc = p.Rfc,
                        RepresentanteLegal = p.RepresentanteLegal,
                        IconoUrl = p.IconoUrl,
                        Disponibilidad = p.Disponibilidad,
                        Activo = p.Activo,
                        FechaCreacion = p.FechaCreacion

                    })
                    .FirstOrDefaultAsync();
                if (plataforma == null)
                {
                    return NotFound(new { message = "Plataforma fintech no encontrada" });
                }
                return Ok(plataforma);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error al obtener la plataforma fintech con ID {id}");
                return StatusCode(500, new { message = "Error interno del servidor", error = ex.Message });
            }
        }

        /// <summary>
        /// Crear y registrar una nueva plataforma fintech
        /// </summary>
        /// <returns></returns>
        /// 
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] PlataformaFitechCreateDto dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                // Validar si el nombre o código ya existen en registros activos
                var existe = await _context.PlataformasFintech
                    .AnyAsync(p => (p.NombrePlataforma.ToLower() == dto.NombrePlataforma.ToLower() || p.Codigo == dto.Codigo) && p.Activo);

                if (existe)
                    return BadRequest(new { message = "Ya existe una plataforma activa con ese nombre o código." });

                var plataforma = new PlataformaFintech
                {
                    NombrePlataforma = dto.NombrePlataforma,
                    Codigo = dto.Codigo,
                    Descripcion = dto.Descripcion,
                    Direccion = dto.Direccion,
                    Telefono = dto.Telefono,
                    Email = dto.Email,
                    SitioWeb = dto.SitioWeb,
                    Rfc = dto.Rfc,
                    RepresentanteLegal = dto.RepresentanteLegal,
                    IconoUrl = dto.IconoUrl,
                    Disponibilidad = dto.Disponibilidad,
                    Activo = dto.Activo,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.PlataformasFintech.Add(plataforma);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetAll), new { id = plataforma.Id_PlataformaFintech }, plataforma);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear plataforma fintech");
                return StatusCode(500, new { message = "Error al guardar el registro", error = ex.Message });
            }
        }

        /// <summary>
        /// Actualizar datos de una plataforma existente
        /// </summary>
        /// 
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] PlataformaFintechUpdateDto dto)
        {
            try
            {
                var p = await _context.PlataformasFintech.FindAsync(id);
                if (p == null) return NotFound(new { message = "Plataforma no encontrada" });

                // Validar duplicados si se cambia nombre o código
                if (!string.IsNullOrEmpty(dto.NombrePlataforma) && dto.NombrePlataforma.ToLower() != p.NombrePlataforma.ToLower())
                {
                    var nombreEnUso = await _context.PlataformasFintech.AnyAsync(x => x.NombrePlataforma.ToLower() == dto.NombrePlataforma.ToLower() && x.Id_PlataformaFintech != id && x.Activo);
                    if (nombreEnUso) return BadRequest(new { message = "El nombre de la plataforma ya existe en la base de datos." });
                    p.NombrePlataforma = dto.NombrePlataforma;
                }

                if (!string.IsNullOrEmpty(dto.Codigo) && dto.Codigo != p.Codigo)
                {
                    var codigoEnUso = await _context.PlataformasFintech.AnyAsync(x => x.Codigo == dto.Codigo && x.Id_PlataformaFintech != id && x.Activo);
                    if (codigoEnUso) return BadRequest(new { message = "El código de la plataforma ya existe en la base de datos." });
                    p.Codigo = dto.Codigo;
                }

                // Actualizar campos
                if (dto.Descripcion != null) p.Descripcion = dto.Descripcion;
                if (dto.Direccion != null) p.Direccion = dto.Direccion;
                if (dto.Telefono != null) p.Telefono = dto.Telefono;
                if (dto.Email != null) p.Email = dto.Email;
                if (dto.SitioWeb != null) p.SitioWeb = dto.SitioWeb;
                if (dto.Rfc != null) p.Rfc = dto.Rfc;
                if (dto.RepresentanteLegal != null) p.RepresentanteLegal = dto.RepresentanteLegal;
                if (dto.IconoUrl != null) p.IconoUrl = dto.IconoUrl;
                if (dto.Disponibilidad.HasValue) p.Disponibilidad = dto.Disponibilidad.Value;
                if (dto.Activo.HasValue) p.Activo = dto.Activo.Value;

                p.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Plataforma actualizada correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar plataforma {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el registro", error = ex.Message });
            }
        }

        /// <summary>
        /// Baja lógica de una plataforma
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var p = await _context.PlataformasFintech.FindAsync(id);
                if (p == null) return NotFound(new { message = "Registro no encontrado." });
                if (!p.Activo) return BadRequest(new { message = "La plataforma ya se encuentra inactiva." });

                // Validar si hay cuentas vinculadas antes de desactivar
                var tieneCuentas = await _context.CuentasFintech.AnyAsync(c => c.PlataformaId == id && c.Estado == "activa");
                if (tieneCuentas)
                    return BadRequest(new { message = "No se puede desactivar la plataforma porque tiene cuentas activas vinculadas." });

                p.Activo = false;
                p.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Baja lógica realizada con éxito." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en baja lógica de plataforma {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la baja", error = ex.Message });
            }
        }
    }
}
