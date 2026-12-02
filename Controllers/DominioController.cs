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
    [RequiereModulo("dominios")]
    [ApiController]
    public partial class DominioController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RolController> _logger;
        public DominioController(ApplicationDbContext context, ILogger<RolController> logger)
        {
            _context = context;
            _logger = logger;
        }
        /// <summary>
        ///  Obtener todos los datos de los dominios activos
        /// </summary>
        /// 
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DominioResponseDto>>> Get([FromQuery] bool incluirInactivos = false)
        {
            try
            {
                var dominios = await _context.Dominios
                    .Where(d => incluirInactivos || d.Activo)
                    .Select(d => new DominioResponseDto
                    {
                        IdDominios = d.IdDominios,
                        NombreDominio = d.NombreDominio,
                        Descripcion = d.Descripcion,
                        Categoria = d.Categoria,
                        GiroComercialId = d.GiroComercialId,
                        Trafico = d.Trafico,
                        Registrador = d.Registrador,
                        Hosting = d.Hosting,
                        ServidorDns = d.ServidorDns,
                        IpAddress = d.IpAddress,
                        SslHabilitado = d.SslHabilitado,
                        CertificadoSsl = d.CertificadoSsl,
                        Administrador = d.Administrador,
                        Email = d.Email,
                        Telefono = d.Telefono,
                        FechaVencimiento = d.FechaVencimiento,
                        FechaRenovacion = d.FechaRenovacion,
                        RequiereRenovacion = d.RequiereRenovacion,
                        Activo = d.Activo,
                        FechaCreacion = d.FechaCreacion,
                        FechaModificacion = d.FechaModificacion
                    })
                    .ToListAsync();

                return Ok(dominios);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener dominios.");
                return StatusCode(500, new { message = "Error al obtener los datos.", error = ex.Message });
            }
        }


        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Dominio/5 (GetById)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var d = await _context.Dominios
                    .Where(d => d.IdDominios == id && d.Activo)
                    .Select(d => new DominioResponseDto
                    {
                        IdDominios = d.IdDominios,
                        NombreDominio = d.NombreDominio,
                        Descripcion = d.Descripcion,
                        Categoria = d.Categoria,
                        GiroComercialId = d.GiroComercialId,
                        Trafico = d.Trafico,
                        Registrador = d.Registrador,
                        Hosting = d.Hosting,
                        ServidorDns = d.ServidorDns,
                        IpAddress = d.IpAddress,
                        SslHabilitado = d.SslHabilitado,
                        CertificadoSsl = d.CertificadoSsl,
                        Administrador = d.Administrador,
                        Email = d.Email,
                        Telefono = d.Telefono,
                        FechaVencimiento = d.FechaVencimiento,
                        FechaRenovacion = d.FechaRenovacion,
                        RequiereRenovacion = d.RequiereRenovacion,
                        Activo = d.Activo,
                        FechaCreacion = d.FechaCreacion,
                        FechaModificacion = d.FechaModificacion
                    })
                    .FirstOrDefaultAsync();

                if (d == null) return NotFound(new { message = "Dominio no encontrado." });
                return Ok(d);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al buscar el dominio {Id}", id);
                return StatusCode(500, new { message = "Error al buscar el dominio.", error = ex.Message });
            }
        }
        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Dominio
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] DominioCreateDto dto)
        {
            try
            {
                if (!ModelState.IsValid) return BadRequest(ModelState);

                // ═══════════════════════════════════════════════════════════════════════════════
                // VALIDACIÓN DE EXISTENCIA: Verificar si el nombre ya está registrado y activo
                // ═══════════════════════════════════════════════════════════════════════════════
                var existe = await _context.Dominios
                    .AnyAsync(d => d.NombreDominio.ToLower() == dto.NombreDominio.ToLower() && d.Activo);

                if (existe)
                {
                    return BadRequest(new { message = $"El dominio '{dto.NombreDominio}' ya se encuentra registrado y activo." });
                }

                var dominio = new Dominio
                {
                    NombreDominio = dto.NombreDominio,
                    Descripcion = dto.Descripcion,
                    Categoria = dto.Categoria,
                    GiroComercialId = dto.GiroComercialId,
                    Trafico = dto.Trafico,
                    Registrador = dto.Registrador,
                    Hosting = dto.Hosting,
                    ServidorDns = dto.ServidorDns,
                    IpAddress = dto.IpAddress,
                    SslHabilitado = dto.SslHabilitado,
                    CertificadoSsl = dto.CertificadoSsl,
                    Administrador = dto.Administrador,
                    Email = dto.Email,
                    Telefono = dto.Telefono,
                    FechaVencimiento = dto.FechaVencimiento,
                    FechaRenovacion = dto.FechaRenovacion,
                    RequiereRenovacion = dto.RequiereRenovacion,
                    Activo = true,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.Dominios.Add(dominio);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(Get), new { id = dominio.IdDominios }, new { message = "Dominio creado con éxito.", id = dominio.IdDominios });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear dominio.");
                return StatusCode(500, new { message = "Error al guardar el dominio.", error = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] DominioUpdateDto dto)
        {
            try
            {
                var d = await _context.Dominios.FindAsync(id);
                if (d == null) return NotFound(new { message = "Dominio no encontrado." });

                // VALIDACIÓN: Si cambia el nombre, verificar que el nuevo nombre no esté en uso por OTRO ID
                if (dto.NombreDominio != null && dto.NombreDominio.ToLower() != d.NombreDominio.ToLower())
                {
                    var nombreEnUso = await _context.Dominios
                        .AnyAsync(x => x.NombreDominio.ToLower() == dto.NombreDominio.ToLower() && x.IdDominios != id && x.Activo);

                    if (nombreEnUso)
                    {
                        return BadRequest(new { message = "El nuevo nombre de dominio ya está siendo utilizado por otro registro activo." });
                    }
                    d.NombreDominio = dto.NombreDominio;
                }

                // Resto de campos: solo se pisan los enviados (PUT parcial).
                if (dto.Descripcion != null) d.Descripcion = dto.Descripcion;
                if (dto.Categoria != null) d.Categoria = dto.Categoria;
                if (dto.GiroComercialId.HasValue) d.GiroComercialId = dto.GiroComercialId;
                if (dto.Trafico != null) d.Trafico = dto.Trafico;
                if (dto.Registrador != null) d.Registrador = dto.Registrador;
                if (dto.Hosting != null) d.Hosting = dto.Hosting;
                if (dto.ServidorDns != null) d.ServidorDns = dto.ServidorDns;
                if (dto.IpAddress != null) d.IpAddress = dto.IpAddress;
                if (dto.SslHabilitado.HasValue) d.SslHabilitado = dto.SslHabilitado.Value;
                if (dto.CertificadoSsl != null) d.CertificadoSsl = dto.CertificadoSsl;
                if (dto.Administrador != null) d.Administrador = dto.Administrador;
                if (dto.Email != null) d.Email = dto.Email;
                if (dto.Telefono != null) d.Telefono = dto.Telefono;
                if (dto.FechaVencimiento.HasValue) d.FechaVencimiento = dto.FechaVencimiento.Value;
                if (dto.FechaRenovacion.HasValue) d.FechaRenovacion = dto.FechaRenovacion.Value;
                if (dto.RequiereRenovacion.HasValue) d.RequiereRenovacion = dto.RequiereRenovacion.Value;
                if (dto.Activo.HasValue) d.Activo = dto.Activo.Value;

                d.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Dominio actualizado correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar dominio {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el dominio.", error = ex.Message });
            }
        }
        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Dominio/5 (Baja Lógica)
        // ═══════════════════════════════════════════════════════════════════════════════
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var dominio = await _context.Dominios.FindAsync(id);
                if (dominio == null) return NotFound(new { message = "Dominio no encontrado." });
                if (!dominio.Activo) return BadRequest(new { message = "El dominio ya está inactivo." });

                dominio.Activo = false;
                dominio.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Dominio desactivado (baja lógica) correctamente." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en baja lógica de dominio {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la baja.", error = ex.Message });
            }

        }
    }
}