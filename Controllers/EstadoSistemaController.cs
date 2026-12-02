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
    /// Estado de los servicios del sistema y datos agregados del panel de control.
    ///
    /// Nota de diseño: la tabla no tiene columna de baja lógica, por eso el borrado es
    /// físico. Si en el futuro se necesita conservar el histórico de caídas, conviene
    /// agregar una columna "activo" y cambiar el DELETE por una desactivación.
    /// </summary>
    [Authorize]
    [RequiereModulo("configuraciones", "panel-control")]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Panel de control")]
    public class EstadoSistemaController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        // Estados válidos según la regla del sistema. Se validan en el servidor para no
        // depender de lo que envíe el frontend.
        private static readonly string[] EstadosValidos = { "operativo", "pendiente", "error", "mantenimiento" };

        public EstadoSistemaController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Lista todos los servicios monitoreados.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<EstadoSistemaResponseDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<EstadoSistemaResponseDto>>> Get()
        {
            var estados = await _context.EstadosSistema
                .OrderBy(e => e.NombreServicio)
                .Select(e => Mapear(e))
                .ToListAsync();

            return Ok(estados);
        }

        /// <summary>Obtiene un servicio por identificador.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(EstadoSistemaResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(int id)
        {
            var estado = await _context.EstadosSistema.FindAsync(id);
            if (estado is null)
                return NotFound(new MensajeDto($"No existe el estado con id {id}."));

            return Ok(Mapear(estado));
        }

        /// <summary>Registra un nuevo servicio a monitorear.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(EstadoSistemaResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Post([FromBody] EstadoSistemaDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            string estado = dto.Estado.Trim().ToLowerInvariant();
            if (!EstadosValidos.Contains(estado))
                return BadRequest(new MensajeDto($"Estado inválido. Valores permitidos: {string.Join(", ", EstadosValidos)}."));

            string nombre = dto.NombreServicio.Trim();
            bool existe = await _context.EstadosSistema.AnyAsync(e => e.NombreServicio == nombre);
            if (existe)
                return Conflict(new MensajeDto($"Ya existe un servicio registrado con el nombre '{nombre}'."));

            var entidad = new EstadoSistema
            {
                NombreServicio = nombre,
                Estado = estado,
                Descripcion = dto.Descripcion?.Trim(),
                FechaVerificacion = DateTime.Now
            };

            _context.EstadosSistema.Add(entidad);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = entidad.IdEstadoSistema }, Mapear(entidad));
        }

        /// <summary>Actualiza un servicio existente.</summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Put(int id, [FromBody] EstadoSistemaUpdateDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var entidad = await _context.EstadosSistema.FindAsync(id);
            if (entidad is null)
                return NotFound(new MensajeDto($"No existe el estado con id {id}."));

            string estado = dto.Estado.Trim().ToLowerInvariant();
            if (!EstadosValidos.Contains(estado))
                return BadRequest(new MensajeDto($"Estado inválido. Valores permitidos: {string.Join(", ", EstadosValidos)}."));

            string nombre = dto.NombreServicio.Trim();
            bool duplicado = await _context.EstadosSistema.AnyAsync(e => e.NombreServicio == nombre && e.IdEstadoSistema != id);
            if (duplicado)
                return Conflict(new MensajeDto($"Ya existe otro servicio con el nombre '{nombre}'."));

            entidad.NombreServicio = nombre;
            entidad.Estado = estado;
            entidad.Descripcion = dto.Descripcion?.Trim();
            entidad.FechaVerificacion = DateTime.Now;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Elimina un servicio del monitoreo.</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            var entidad = await _context.EstadosSistema.FindAsync(id);
            if (entidad is null)
                return NotFound(new MensajeDto($"No existe el estado con id {id}."));

            _context.EstadosSistema.Remove(entidad);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>
        /// Datos completos del panel: estados, recursos y configuraciones en una sola
        /// llamada, para que la pantalla no haga tres peticiones.
        /// </summary>
        [HttpGet("panel")]
        [ProducesResponseType(typeof(PanelControlDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Panel()
        {
            var estados = await _context.EstadosSistema
                .OrderBy(e => e.NombreServicio)
                .Select(e => Mapear(e))
                .ToListAsync();

            var recursos = await _context.RecursosSistema
                .OrderByDescending(r => r.FechaRegistro)
                .Select(r => new RecursosSistemaDto
                {
                    IdRecursosSistema = r.IdRecursosSistema,
                    PorcentajeCpu = r.PorcentajeCpu,
                    PorcentajeMemoria = r.PorcentajeMemoria,
                    PorcentajeAlmacenamiento = r.PorcentajeAlmacenamiento,
                    AlmacenamientoTotalGb = r.AlmacenamientoTotalGb,
                    AlmacenamientoUsadoGb = r.AlmacenamientoUsadoGb,
                    AlmacenamientoDisponibleGb = r.AlmacenamientoDisponibleGb,
                    FechaRegistro = r.FechaRegistro
                })
                .FirstOrDefaultAsync();

            var configuraciones = await _context.ConfiguracionesSistema
                .OrderBy(c => c.IdConfiguracionesSistema)
                .Select(c => new ConfiguracionSistemaDto
                {
                    IdConfiguracionesSistema = c.IdConfiguracionesSistema,
                    Clave = c.Clave,
                    Valor = c.Valor,
                    Tipo = c.Tipo,
                    Descripcion = c.Descripcion,
                    FechaModificacion = c.FechaModificacion
                })
                .ToListAsync();

            return Ok(new PanelControlDto
            {
                Estados = estados,
                Recursos = recursos,
                Configuraciones = configuraciones,
                GeneradoEn = DateTime.Now
            });
        }

        private static EstadoSistemaResponseDto Mapear(EstadoSistema e) => new()
        {
            IdEstadoSistema = e.IdEstadoSistema,
            NombreServicio = e.NombreServicio,
            Estado = e.Estado,
            Descripcion = e.Descripcion,
            FechaVerificacion = e.FechaVerificacion
        };
    }
}
