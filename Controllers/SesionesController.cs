using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using BackendSharedfolder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    /// <summary>
    /// Monitoreo de sesiones para super administradores (nivel de acceso 1).
    ///
    /// Muestra quién está conectado, desde qué dispositivo y ubicación, la hora de
    /// conexión, la última actividad y la hora/motivo de cierre. Un administrador
    /// también puede cerrar una sesión abierta; el usuario afectado recibirá 401 en
    /// su siguiente petición y tendrá que iniciar sesión de nuevo.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Sesiones")]
    public class SesionesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public SesionesController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private bool EsSuperAdmin
        {
            get
            {
                var nivel = User.FindFirst("nivel_acceso")?.Value;
                return nivel == "1";
            }
        }

        /// <summary>
        /// Lista paginada de sesiones con sus datos de conexión y cierre.
        /// </summary>
        /// <param name="buscar">Filtra por usuario, nombre, ubicación, dispositivo o IP.</param>
        /// <param name="estado">activa, cerrada o todas (por omisión: todas).</param>
        /// <param name="pagina">Página solicitada (1 por omisión).</param>
        /// <param name="tamano">Filas por página (25 por omisión, máximo 100).</param>
        [HttpGet]
        [ProducesResponseType(typeof(SesionesPaginaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Get(
            [FromQuery] string? buscar,
            [FromQuery] string? estado,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 25)
        {
            if (!EsSuperAdmin)
                return Forbid();

            pagina = Math.Max(1, pagina);
            tamano = Math.Clamp(tamano, 5, 100);

            var consulta = _context.SesionesActivas
                .AsNoTracking()
                .Include(s => s.Usuario).ThenInclude(u => u!.Rol)
                .Include(s => s.Usuario).ThenInclude(u => u!.NivelAcceso)
                .AsQueryable();

            if (string.Equals(estado, "activa", StringComparison.OrdinalIgnoreCase))
                consulta = consulta.Where(s => s.Activa);
            else if (string.Equals(estado, "cerrada", StringComparison.OrdinalIgnoreCase))
                consulta = consulta.Where(s => !s.Activa);

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                string q = buscar.Trim().ToLower();
                consulta = consulta.Where(s =>
                    (s.Usuario != null && s.Usuario.NombreUsuario.ToLower().Contains(q)) ||
                    (s.Usuario != null && s.Usuario.NombreCompleto.ToLower().Contains(q)) ||
                    (s.Ubicacion != null && s.Ubicacion.ToLower().Contains(q)) ||
                    (s.Dispositivo != null && s.Dispositivo.ToLower().Contains(q)) ||
                    (s.Navegador != null && s.Navegador.ToLower().Contains(q)) ||
                    (s.IpAddress != null && s.IpAddress.Contains(q)));
            }

            int total = await consulta.CountAsync();
            var ahora = DateTime.Now;

            var datos = await consulta
                .OrderByDescending(s => s.FechaInicio)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(s => new SesionMonitoreoDto
                {
                    Id = s.Id,
                    UsuarioId = s.UsuarioId,
                    Usuario = s.Usuario != null ? s.Usuario.NombreUsuario : "—",
                    NombreCompleto = s.Usuario != null ? s.Usuario.NombreCompleto : "—",
                    Rol = s.Usuario != null && s.Usuario.Rol != null ? s.Usuario.Rol.Nombre : null,
                    NivelAcceso = s.Usuario != null && s.Usuario.NivelAcceso != null ? s.Usuario.NivelAcceso.Nombre : null,
                    FechaInicio = s.FechaInicio,
                    UltimaActividad = s.UltimaActividad,
                    FechaCierre = s.FechaCierre,
                    Activa = s.Activa,
                    Bloqueado = s.Usuario != null && s.Usuario.Bloqueado,
                    MotivoCierre = s.MotivoCierre,
                    Ip = s.IpAddress,
                    Ubicacion = s.Ubicacion,
                    Dispositivo = s.Dispositivo,
                    Navegador = s.Navegador,
                    SistemaOperativo = s.SistemaOperativo,
                    UserAgent = s.UserAgent,
                    DuracionMinutos = (double)(((s.FechaCierre ?? ahora) - s.FechaInicio).TotalMinutes)
                })
                .ToListAsync();

            var inicioHoy = ahora.Date;
            var resumen = new SesionesResumenDto
            {
                Conectados = await _context.SesionesActivas.CountAsync(s => s.Activa),
                SesionesHoy = await _context.SesionesActivas.CountAsync(s => s.FechaInicio >= inicioHoy),
                UsuariosHoy = await _context.SesionesActivas
                    .Where(s => s.FechaInicio >= inicioHoy)
                    .Select(s => s.UsuarioId)
                    .Distinct()
                    .CountAsync(),
                CerradasPorInactividad = await _context.SesionesActivas
                    .CountAsync(s => s.MotivoCierre == "inactividad" && s.FechaInicio >= inicioHoy),
                MinutosInactividad = (int)Math.Round(SesionInactividadMiddleware.MinutosDesde(_configuration))
            };

            return Ok(new SesionesPaginaDto
            {
                Datos = datos,
                Total = total,
                Pagina = pagina,
                Tamano = tamano,
                Resumen = resumen
            });
        }

        /// <summary>
        /// Cierra una sesión abierta (por ejemplo, si el equipo quedó encendido).
        /// El usuario tendrá que volver a iniciar sesión.
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Cerrar(int id)
        {
            if (!EsSuperAdmin)
                return Forbid();

            var sesion = await _context.SesionesActivas.FirstOrDefaultAsync(s => s.Id == id);
            if (sesion is null)
                return NotFound(new MensajeDto("La sesión no existe."));

            if (!sesion.Activa)
                return Ok(new MensajeDto("La sesión ya estaba cerrada."));

            sesion.Activa = false;
            sesion.FechaCierre = DateTime.Now;
            sesion.MotivoCierre = "administrador";

            var token = await _context.Tokens.FirstOrDefaultAsync(t => t.Id_Token == sesion.TokenId);
            if (token is not null)
                token.Activo = false;

            await _context.SaveChangesAsync();
            return Ok(new MensajeDto("Sesión cerrada por el administrador."));
        }
    }
}
