using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    /// <summary>
    /// Catálogo de giros comerciales y su relación N:M con dominios
    /// (tabla puente giros_dominios).
    ///
    /// El borrado de un giro es lógico (activo = false) para no perder el histórico;
    /// un giro inactivo se puede reactivar con PUT { activo = true }.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Giros comerciales")]
    [Authorize]
    [RequiereModulo("giros-comerciales")]
    public class GirosComercialesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<GirosComercialesController> _logger;

        public GirosComercialesController(ApplicationDbContext context, ILogger<GirosComercialesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/GirosComerciales
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista los giros comerciales. Filtros opcionales: activo (true/false) y q
        /// (texto libre sobre nombre o código). Sin filtro se devuelven todos.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<GiroComercialRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<GiroComercialRespuestaDto>>> Get(
            [FromQuery] bool? activo,
            [FromQuery] string? q)
        {
            try
            {
                var query = _context.GirosComerciales.AsNoTracking();

                if (activo.HasValue)
                    query = query.Where(g => g.Activo == activo.Value);

                if (!string.IsNullOrWhiteSpace(q))
                {
                    string texto = q.Trim().ToLower();
                    query = query.Where(g => g.NombreGiro.ToLower().Contains(texto) || g.Codigo.ToLower().Contains(texto));
                }

                var giros = await query
                    .OrderBy(g => g.NombreGiro)
                    .Select(g => new GiroComercialRespuestaDto
                    {
                        IdGiroComercial = g.Id_GiroComercial,
                        NombreGiro = g.NombreGiro,
                        Codigo = g.Codigo,
                        Descripcion = g.Descripcion,
                        Activo = g.Activo,
                        FechaCreacion = g.FechaCreacion,
                        FechaModificacion = g.FechaModificacion,
                        TotalDominios = g.GirosDominios.Count,
                        TotalDominiosActivos = g.GirosDominios.Count(gd => gd.Dominio != null && gd.Dominio.Activo)
                    })
                    .ToListAsync();

                return Ok(giros);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los giros comerciales.");
                return StatusCode(500, new { message = "Error interno al obtener los giros comerciales.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/GirosComerciales/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Devuelve un giro comercial por su identificador.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(GiroComercialRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPorId(int id)
        {
            try
            {
                var giro = await _context.GirosComerciales
                    .AsNoTracking()
                    .Where(g => g.Id_GiroComercial == id)
                    .Select(g => new GiroComercialRespuestaDto
                    {
                        IdGiroComercial = g.Id_GiroComercial,
                        NombreGiro = g.NombreGiro,
                        Codigo = g.Codigo,
                        Descripcion = g.Descripcion,
                        Activo = g.Activo,
                        FechaCreacion = g.FechaCreacion,
                        FechaModificacion = g.FechaModificacion,
                        TotalDominios = g.GirosDominios.Count,
                        TotalDominiosActivos = g.GirosDominios.Count(gd => gd.Dominio != null && gd.Dominio.Activo)
                    })
                    .FirstOrDefaultAsync();

                if (giro is null)
                    return NotFound(new MensajeDto("Giro comercial no encontrado."));

                return Ok(giro);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar el giro comercial {Id}", id);
                return StatusCode(500, new { message = "Error al consultar el giro comercial.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/GirosComerciales
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Crea un giro comercial. El código es único sin distinguir mayúsculas y el
        /// nombre tampoco puede repetirse (incluidos los giros inactivos).
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Post([FromBody] GiroComercialCrearDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                string nombre = dto.NombreGiro.Trim();
                string codigo = dto.Codigo.Trim();

                if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(codigo))
                    return BadRequest(new MensajeDto("El nombre y el código del giro son obligatorios."));

                if (await _context.GirosComerciales.AnyAsync(g => g.Codigo.ToLower() == codigo.ToLower()))
                    return Conflict(new MensajeDto($"Ya existe un giro comercial con el código '{codigo}'."));

                if (await _context.GirosComerciales.AnyAsync(g => g.NombreGiro.ToLower() == nombre.ToLower()))
                    return Conflict(new MensajeDto($"Ya existe un giro comercial con el nombre '{nombre}'."));

                var giro = new GiroComercial
                {
                    NombreGiro = nombre,
                    Codigo = codigo,
                    Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim(),
                    Activo = dto.Activo,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.GirosComerciales.Add(giro);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetPorId), new { id = giro.Id_GiroComercial }, new
                {
                    message = "Giro comercial creado con éxito.",
                    id = giro.Id_GiroComercial
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el giro comercial.");
                return StatusCode(500, new { message = "Error al crear el giro comercial.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/GirosComerciales/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Actualiza un giro comercial. Es una actualización parcial: solo se modifican
        /// los campos enviados. Valida duplicados de nombre y código (409).
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Put(int id, [FromBody] GiroComercialActualizarDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                var giro = await _context.GirosComerciales.FindAsync(id);
                if (giro is null)
                    return NotFound(new MensajeDto("Giro comercial no encontrado."));

                if (dto.NombreGiro is not null)
                {
                    string nombre = dto.NombreGiro.Trim();
                    if (string.IsNullOrWhiteSpace(nombre))
                        return BadRequest(new MensajeDto("El nombre del giro no puede quedar vacío."));

                    if (!string.Equals(nombre, giro.NombreGiro, StringComparison.OrdinalIgnoreCase) &&
                        await _context.GirosComerciales.AnyAsync(g => g.Id_GiroComercial != id && g.NombreGiro.ToLower() == nombre.ToLower()))
                    {
                        return Conflict(new MensajeDto($"Ya existe un giro comercial con el nombre '{nombre}'."));
                    }

                    giro.NombreGiro = nombre;
                }

                if (dto.Codigo is not null)
                {
                    string codigo = dto.Codigo.Trim();
                    if (string.IsNullOrWhiteSpace(codigo))
                        return BadRequest(new MensajeDto("El código del giro no puede quedar vacío."));

                    if (!string.Equals(codigo, giro.Codigo, StringComparison.OrdinalIgnoreCase) &&
                        await _context.GirosComerciales.AnyAsync(g => g.Id_GiroComercial != id && g.Codigo.ToLower() == codigo.ToLower()))
                    {
                        return Conflict(new MensajeDto($"Ya existe un giro comercial con el código '{codigo}'."));
                    }

                    giro.Codigo = codigo;
                }

                if (dto.Descripcion is not null)
                    giro.Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim();

                if (dto.Activo.HasValue)
                    giro.Activo = dto.Activo.Value;

                giro.FechaModificacion = DateTime.Now;
                await _context.SaveChangesAsync();

                return Ok(new MensajeDto("Giro comercial actualizado correctamente."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el giro comercial {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el giro comercial.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/GirosComerciales/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Desactiva un giro comercial (baja lógica). Es idempotente: si ya estaba
        /// inactivo responde 200 sin cambios.
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var giro = await _context.GirosComerciales.FindAsync(id);
                if (giro is null)
                    return NotFound(new MensajeDto("Giro comercial no encontrado."));

                if (!giro.Activo)
                    return Ok(new MensajeDto("El giro comercial ya estaba inactivo."));

                giro.Activo = false;
                giro.FechaModificacion = DateTime.Now;
                await _context.SaveChangesAsync();

                return Ok(new MensajeDto("Giro comercial desactivado (baja lógica) correctamente."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al desactivar el giro comercial {Id}", id);
                return StatusCode(500, new { message = "Error al procesar la baja.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // Dominios asociados (tabla puente giros_dominios)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Lista los dominios asociados a un giro comercial.</summary>
        [HttpGet("{id:int}/dominios")]
        [ProducesResponseType(typeof(IEnumerable<DominioAsociadoDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<DominioAsociadoDto>>> GetDominios(int id)
        {
            try
            {
                bool existe = await _context.GirosComerciales.AnyAsync(g => g.Id_GiroComercial == id);
                if (!existe)
                    return NotFound(new MensajeDto("Giro comercial no encontrado."));

                var dominios = await _context.GirosDominios
                    .AsNoTracking()
                    .Where(gd => gd.GiroComercialId == id && gd.Dominio != null)
                    .OrderBy(gd => gd.Dominio!.NombreDominio)
                    .Select(gd => new DominioAsociadoDto
                    {
                        IdGiroDominio = gd.IdGirosDominios,
                        DominioId = gd.DominioId,
                        NombreDominio = gd.Dominio!.NombreDominio,
                        Categoria = gd.Dominio.Categoria,
                        Trafico = gd.Dominio.Trafico,
                        Activo = gd.Dominio.Activo,
                        FechaAsignacion = gd.FechaAsignacion
                    })
                    .ToListAsync();

                return Ok(dominios);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los dominios del giro {Id}", id);
                return StatusCode(500, new { message = "Error al obtener los dominios del giro.", error = ex.Message });
            }
        }

        /// <summary>
        /// Asocia un dominio existente al giro comercial. No se permite duplicar la
        /// pareja giro/dominio (409).
        /// </summary>
        [HttpPost("{id:int}/dominios")]
        [ProducesResponseType(typeof(DominioAsociadoDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> AsociarDominio(int id, [FromBody] AsignarDominioGiroDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                var giro = await _context.GirosComerciales.FindAsync(id);
                if (giro is null)
                    return NotFound(new MensajeDto("Giro comercial no encontrado."));

                var dominio = await _context.Dominios.FindAsync(dto.DominioId);
                if (dominio is null)
                    return NotFound(new MensajeDto($"El dominio {dto.DominioId} no existe."));

                if (!dominio.Activo)
                    return BadRequest(new MensajeDto("No se puede asociar un dominio inactivo."));

                bool yaAsociado = await _context.GirosDominios
                    .AnyAsync(gd => gd.GiroComercialId == id && gd.DominioId == dto.DominioId);

                if (yaAsociado)
                    return Conflict(new MensajeDto("El dominio ya está asociado a este giro comercial."));

                var relacion = new GiroDominio
                {
                    GiroComercialId = id,
                    DominioId = dto.DominioId,
                    FechaAsignacion = DateTime.Now
                };

                _context.GirosDominios.Add(relacion);
                await _context.SaveChangesAsync();

                return Created($"/api/GirosComerciales/{id}/dominios", new DominioAsociadoDto
                {
                    IdGiroDominio = relacion.IdGirosDominios,
                    DominioId = dominio.IdDominios,
                    NombreDominio = dominio.NombreDominio,
                    Categoria = dominio.Categoria,
                    Trafico = dominio.Trafico,
                    Activo = dominio.Activo,
                    FechaAsignacion = relacion.FechaAsignacion
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al asociar el dominio {DominioId} al giro {Id}", dto.DominioId, id);
                return StatusCode(500, new { message = "Error al asociar el dominio.", error = ex.Message });
            }
        }

        /// <summary>Desasocia un dominio del giro comercial.</summary>
        [HttpDelete("{id:int}/dominios/{dominioId:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DesasociarDominio(int id, int dominioId)
        {
            try
            {
                bool existeGiro = await _context.GirosComerciales.AnyAsync(g => g.Id_GiroComercial == id);
                if (!existeGiro)
                    return NotFound(new MensajeDto("Giro comercial no encontrado."));

                var relacion = await _context.GirosDominios
                    .FirstOrDefaultAsync(gd => gd.GiroComercialId == id && gd.DominioId == dominioId);

                if (relacion is null)
                    return NotFound(new MensajeDto("El dominio no está asociado a este giro comercial."));

                _context.GirosDominios.Remove(relacion);
                await _context.SaveChangesAsync();

                return Ok(new MensajeDto("Dominio desasociado del giro comercial."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al desasociar el dominio {DominioId} del giro {Id}", dominioId, id);
                return StatusCode(500, new { message = "Error al desasociar el dominio.", error = ex.Message });
            }
        }
    }
}
