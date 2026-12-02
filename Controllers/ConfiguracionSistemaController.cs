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
    /// Configuraciones del sistema (los interruptores del panel de control).
    ///
    /// Cada cambio de valor queda registrado en AuditoriaConfiguraciones con el usuario,
    /// el valor anterior y el nuevo: los interruptores afectan el comportamiento del
    /// sistema, así que debe poder reconstruirse quién los cambió y cuándo.
    /// </summary>
    [Authorize]
    [RequiereModulo("configuraciones", "panel-control")]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Panel de control")]
    public class ConfiguracionSistemaController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private static readonly string[] TiposValidos = { "boolean", "string", "number" };

        public ConfiguracionSistemaController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Lista todas las configuraciones.</summary>
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var lista = await _context.ConfiguracionesSistema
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

            return Ok(lista);
        }

        /// <summary>Obtiene una configuración por su clave.</summary>
        [HttpGet("{clave}")]
        public async Task<IActionResult> Get(string clave)
        {
            var config = await _context.ConfiguracionesSistema.FirstOrDefaultAsync(c => c.Clave == clave);
            if (config is null)
                return NotFound(new MensajeDto($"No existe la configuración '{clave}'."));

            return Ok(new ConfiguracionSistemaDto
            {
                IdConfiguracionesSistema = config.IdConfiguracionesSistema,
                Clave = config.Clave,
                Valor = config.Valor,
                Tipo = config.Tipo,
                Descripcion = config.Descripcion,
                FechaModificacion = config.FechaModificacion
            });
        }

        /// <summary>Cambia el valor de una configuración y lo audita.</summary>
        [HttpPut("{clave}")]
        public async Task<IActionResult> Put(string clave, [FromBody] ConfiguracionSistemaUpdateDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var config = await _context.ConfiguracionesSistema.FirstOrDefaultAsync(c => c.Clave == clave);
            if (config is null)
                return NotFound(new MensajeDto($"No existe la configuración '{clave}'."));

            if (config.Tipo == "boolean" &&
                !bool.TryParse(dto.Valor, out _) &&
                dto.Valor != "0" && dto.Valor != "1")
                return BadRequest(new MensajeDto("La configuración es booleana: use true/false o 1/0."));

            if (config.Tipo == "number" && !decimal.TryParse(dto.Valor, out _))
                return BadRequest(new MensajeDto("La configuración es numérica: envíe un número válido."));

            string? anterior = config.Valor;
            config.Valor = dto.Valor.Trim();
            config.FechaModificacion = DateTime.Now;

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId.HasValue)
            {
                _context.AuditoriaConfiguraciones.Add(new AuditoriaConfiguracion
                {
                    UsuarioId = usuarioId.Value,
                    ConfiguracionClave = config.Clave,
                    ValorAnterior = anterior,
                    ValorNuevo = config.Valor,
                    Accion = "actualizar",
                    FechaCambio = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Registra una configuración nueva.</summary>
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] ConfiguracionSistemaCreateDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            string tipo = dto.Tipo.Trim().ToLowerInvariant();
            if (!TiposValidos.Contains(tipo))
                return BadRequest(new MensajeDto($"Tipo inválido. Valores permitidos: {string.Join(", ", TiposValidos)}."));

            string clave = dto.Clave.Trim();
            if (await _context.ConfiguracionesSistema.AnyAsync(c => c.Clave == clave))
                return Conflict(new MensajeDto($"Ya existe la configuración '{clave}'."));

            var config = new ConfiguracionSistema
            {
                Clave = clave,
                Valor = dto.Valor?.Trim(),
                Tipo = tipo,
                Descripcion = dto.Descripcion?.Trim(),
                FechaModificacion = DateTime.Now
            };

            _context.ConfiguracionesSistema.Add(config);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { clave = config.Clave }, config.Clave);
        }

        /// <summary>Elimina una configuración.</summary>
        [HttpDelete("{clave}")]
        public async Task<IActionResult> Delete(string clave)
        {
            var config = await _context.ConfiguracionesSistema.FirstOrDefaultAsync(c => c.Clave == clave);
            if (config is null)
                return NotFound(new MensajeDto($"No existe la configuración '{clave}'."));

            _context.ConfiguracionesSistema.Remove(config);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Historial de cambios de una configuración.</summary>
        [HttpGet("{clave}/auditoria")]
        public async Task<IActionResult> Auditoria(string clave)
        {
            var historial = await _context.AuditoriaConfiguraciones
                .Where(a => a.ConfiguracionClave == clave)
                .OrderByDescending(a => a.FechaCambio)
                .Take(100)
                .Select(a => new
                {
                    a.IdAuditoriaConfiguraciones,
                    a.UsuarioId,
                    Usuario = a.Usuario != null ? a.Usuario.NombreUsuario : null,
                    a.ValorAnterior,
                    a.ValorNuevo,
                    a.Accion,
                    a.FechaCambio
                })
                .ToListAsync();

            return Ok(historial);
        }
    }
}
