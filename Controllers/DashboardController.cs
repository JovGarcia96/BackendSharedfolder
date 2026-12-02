using BackendSharedfolder.Data;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using BackendSharedfolder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    /// <summary>
    /// Contadores del panel principal.
    ///
    /// Todos los números se calculan con COUNT/SUM sobre las tablas reales en cada petición:
    /// no hay cifras fijas ni cachés intermedias, de modo que lo que ve el usuario es el
    /// estado de la base en ese momento. La actividad sale de la bitácora global
    /// (actividad_log), que los controladores alimentan al subir, modificar, compartir o
    /// revocar recursos.
    /// </summary>
    [Authorize]
    [RequiereModulo("inicio")]
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Dashboard")]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Resumen de contadores para la pantalla de inicio.</summary>
        [HttpGet("resumen")]
        [ProducesResponseType(typeof(DashboardResumenDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Resumen()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            var inicioDia = DateTime.Today;

            var tamanoTotal = await _context.Archivos
                .Where(a => !a.Eliminada)
                .SumAsync(a => (long?)a.Tamano) ?? 0;

            var resumen = new DashboardResumenDto
            {
                UsuariosActivos = await _context.Usuarios.CountAsync(u => u.Activo),
                TotalUsuarios = await _context.Usuarios.CountAsync(),
                RolesConfigurados = await _context.Roles.CountAsync(r => r.Activo),
                PermisosAsignados = await _context.UsuariosPermisos.CountAsync(),
                SesionesActivas = await _context.SesionesActivas.CountAsync(s => s.Activa &&
                    (s.FechaExpiracion == null || s.FechaExpiracion > DateTime.Now)),
                IntentosFallidos = await _context.IntentosLogin.CountAsync(i => !i.Exitoso),
                ArchivosTotales = await _context.Archivos.CountAsync(a => !a.Eliminada),
                CarpetasTotales = await _context.Carpetas.CountAsync(c => !c.Eliminada && c.Activo),
                TramitesRegistrados = await _context.DocumentosTramites.CountAsync(),
                BancosCatalogo = await _context.BancosCatalogo.CountAsync(),
                BancosPrimerPiso = await _context.BancosPrimerPiso.CountAsync(),
                PlataformasFintech = await _context.PlataformasFintech.CountAsync(),
                DominiosRegistrados = await _context.Dominios.CountAsync(),
                GirosComerciales = await _context.GirosComerciales.CountAsync(),
                NotificacionesEnviadas = await _context.Notificaciones.CountAsync(),
                CuentasBancarias = await _context.CuentasBancarias.CountAsync(),
                CuentasFintech = await _context.CuentasFintech.CountAsync(),
                TramitesPendientes = await _context.DocumentosTramites.CountAsync(d => !d.Eliminada && d.Status != "present"),
                TramitesCompletados = await _context.DocumentosTramites.CountAsync(d => !d.Eliminada && d.Status == "present"),
                ActividadHoy = await _context.ActividadLog.CountAsync(a => a.FechaCreacion >= inicioDia),
                AlmacenamientoBytes = tamanoTotal,
                AlmacenamientoLegible = FileStorageService.FormatearTamano(tamanoTotal),
                EstadosSistema = await _context.EstadosSistema
                    .OrderBy(e => e.NombreServicio)
                    .Select(e => new EstadoSistemaResponseDto
                    {
                        IdEstadoSistema = e.IdEstadoSistema,
                        NombreServicio = e.NombreServicio,
                        Estado = e.Estado,
                        Descripcion = e.Descripcion,
                        FechaVerificacion = e.FechaVerificacion
                    })
                    .ToListAsync(),
                GeneradoEn = DateTime.Now
            };

            return Ok(resumen);
        }

        /// <summary>
        /// Actividad reciente visible para el usuario: sus propias acciones y las comparticiones
        /// en las que participa (como origen o destino). Si la bitácora aún está vacía se
        /// complementa con sus archivos más recientes para que el panel nunca salga en blanco.
        /// </summary>
        [HttpGet("actividad")]
        [ProducesResponseType(typeof(IEnumerable<DashboardActividadDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Actividad([FromQuery] int limite = 10)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            limite = Math.Clamp(limite, 1, 50);

            var filas = await _context.ActividadLog
                .AsNoTracking()
                .Include(a => a.Usuario)
                .Where(a => a.UsuarioId == usuarioId.Value || a.UsuarioCompartidoConId == usuarioId.Value)
                .OrderByDescending(a => a.FechaCreacion)
                .Take(limite)
                .ToListAsync();

            var actividad = filas.Select(a => new DashboardActividadDto
            {
                Id = a.IdLog,
                Tipo = TipoUi(a.Accion, a.TipoRecurso),
                Titulo = Titulo(a.Accion, a.TipoRecurso),
                Descripcion = Descripcion(a),
                Usuario = a.Usuario?.NombreCompleto,
                Fecha = a.FechaCreacion
            }).ToList();

            if (actividad.Count < limite)
            {
                var recientes = await _context.Archivos
                    .AsNoTracking()
                    .Where(a => !a.Eliminada && a.UsuarioPropietarioId == usuarioId.Value)
                    .OrderByDescending(a => a.FechaModificacion)
                    .Take(limite - actividad.Count)
                    .Select(a => new DashboardActividadDto
                    {
                        Id = 100000 + a.Id,
                        Tipo = "archivo",
                        Titulo = "Documento disponible",
                        Descripcion = a.Nombre + " · " + (a.TamanoLegible ?? FileStorageService.FormatearTamano(a.Tamano)),
                        Fecha = a.FechaModificacion
                    })
                    .ToListAsync();

                actividad.AddRange(recientes);
                actividad = actividad.OrderByDescending(a => a.Fecha).Take(limite).ToList();
            }

            return Ok(actividad);
        }

        /// <summary>Consumo de almacenamiento por módulo y por tipo de archivo.</summary>
        [HttpGet("almacenamiento")]
        [ProducesResponseType(typeof(DashboardAlmacenamientoDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Almacenamiento()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            var archivos = await _context.Archivos
                .AsNoTracking()
                .Where(a => !a.Eliminada)
                .Select(a => new { a.ModuloOrigen, a.TipoArchivo, a.Tamano })
                .ToListAsync();

            var porModulo = archivos
                .GroupBy(a => string.IsNullOrWhiteSpace(a.ModuloOrigen) ? "otros" : a.ModuloOrigen)
                .Select(g => new AlmacenamientoGrupoDto
                {
                    Clave = g.Key,
                    Archivos = g.Count(),
                    Tamano = g.Sum(a => a.Tamano),
                    TamanoLegible = FileStorageService.FormatearTamano(g.Sum(a => a.Tamano))
                })
                .OrderByDescending(g => g.Tamano)
                .ToList();

            var porTipo = archivos
                .GroupBy(a => string.IsNullOrWhiteSpace(a.TipoArchivo) ? "otro" : a.TipoArchivo)
                .Select(g => new AlmacenamientoGrupoDto
                {
                    Clave = g.Key,
                    Archivos = g.Count(),
                    Tamano = g.Sum(a => a.Tamano),
                    TamanoLegible = FileStorageService.FormatearTamano(g.Sum(a => a.Tamano))
                })
                .OrderByDescending(g => g.Tamano)
                .ToList();

            var total = archivos.Sum(a => a.Tamano);

            return Ok(new DashboardAlmacenamientoDto
            {
                ArchivosTotales = archivos.Count,
                CarpetasTotales = await _context.Carpetas.CountAsync(c => !c.Eliminada && c.Activo),
                TamanoTotal = total,
                TamanoLegible = FileStorageService.FormatearTamano(total),
                PorModulo = porModulo,
                PorTipo = porTipo,
                GeneradoEn = DateTime.Now
            });
        }

        /// <summary>
        /// Conteo agrupado por estado de los servicios del sistema, para el semáforo
        /// del panel de control.
        /// </summary>
        [HttpGet("estado-servicios")]
        public async Task<IActionResult> EstadoServicios()
        {
            var agrupado = await _context.EstadosSistema
                .GroupBy(e => e.Estado)
                .Select(g => new { Estado = g.Key, Total = g.Count() })
                .ToListAsync();

            return Ok(agrupado);
        }

        // ────────────────────────────────────────────────────────────────────────────────
        // Traducción de la bitácora a textos de la interfaz
        // ────────────────────────────────────────────────────────────────────────────────

        private static string TipoUi(string accion, string tipoRecurso) => accion switch
        {
            "compartio" or "revoco" => "compartido",
            "subio" or "descargo" or "modifico" or "elimino" => tipoRecurso == "carpeta" ? "carpeta" : "archivo",
            "creo" => tipoRecurso == "carpeta" ? "carpeta" : "archivo",
            _ => tipoRecurso == "usuario" ? "usuario" : "sistema"
        };

        private static string Titulo(string accion, string tipoRecurso)
        {
            var recurso = tipoRecurso == "carpeta" ? "Carpeta" : tipoRecurso == "archivo" ? "Archivo" : "Recurso";
            return accion switch
            {
                "subio" => "Archivo subido",
                "descargo" => "Archivo descargado",
                "modifico" => $"{recurso} modificado",
                "elimino" => $"{recurso} eliminado",
                "creo" => $"{recurso} creado",
                "compartio" => "Recurso compartido",
                "revoco" => "Acceso revocado",
                _ => "Actividad registrada"
            };
        }

        private static string Descripcion(Models.ActividadLog a)
        {
            var nombre = a.RecursoNombre ?? "recurso";
            var extra = string.IsNullOrWhiteSpace(a.Detalles) ? string.Empty : " · " + a.Detalles;
            return $"{nombre}{extra}";
        }
    }
}
