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
    /// Compartición de archivos y carpetas entre usuarios.
    ///
    /// Reglas de seguridad:
    /// - Solo el propietario o quien tenga el nivel "compartir" sobre el recurso puede crear,
    ///   cambiar o revocar accesos; tener el id de una compartición no basta.
    /// - No se puede compartir con uno mismo ni con usuarios inexistentes o inactivos, para no
    ///   crear filas que nadie pueda usar ni cuentas "fantasma" con acceso.
    /// - El destino siempre se valida contra la base; no se acepta un correo o nombre suelto.
    /// - La revocación es lógica (activo = 0) y la ACL la consulta en cada petición, por lo que
    ///   el acceso del destinatario se corta de inmediato.
    /// - El permiso puede tener fecha de expiración (fecha_expiracion). La ACL ignora las filas
    ///   vencidas y "recibidas" no las lista; sin fecha, el permiso dura hasta revocarse.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Archivos y carpetas")]
    public class ComparticionesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AccesoRecurso _acceso;
        private readonly ILogger<ComparticionesController> _logger;

        public ComparticionesController(ApplicationDbContext context, ILogger<ComparticionesController> logger)
        {
            _context = context;
            _logger = logger;

            // Se instancia aquí para no tocar Program.cs (registro de DI fuera de este módulo).
            _acceso = new AccesoRecurso(context);
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Comparticiones
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Comparte un archivo o una carpeta con otro usuario. El permiso se traduce a los flags
        /// granulares de la tabla (can_ver, can_leer, can_escribir, can_modificar, can_eliminar,
        /// can_imprimir) y se hereda hacia el contenido de las carpetas compartidas.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ComparticionRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Post([FromBody] ComparticionCrearDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var tipo = dto.TipoRecurso.Trim().ToLowerInvariant();
                if (tipo is not ("archivo" or "carpeta"))
                    return BadRequest(new MensajeDto("El tipo de recurso debe ser 'archivo' o 'carpeta'."));

                var permiso = PermisosRecurso.Normalizar(dto.Permiso);
                if (permiso is null)
                    return BadRequest(new MensajeDto("Permiso inválido. Use 'ver', 'leer', 'editar' o 'compartir'."));

                var solicitados = ConstruirPermisos(dto.Ver, dto.Leer, dto.Descargar, dto.Imprimir,
                    dto.Modificar, dto.Mover, dto.Copiar, dto.Eliminar, dto.Compartir, permiso);

                if (!solicitados.Ver)
                    return BadRequest(new MensajeDto("Todo permiso debe incluir al menos 'ver'."));

                if (dto.UsuarioDestinoId == usuarioId.Value)
                    return BadRequest(new MensajeDto("No puede compartir un recurso consigo mismo."));

                var destino = await _context.Usuarios
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.IdUsuario == dto.UsuarioDestinoId && u.Activo && !u.Bloqueado);

                if (destino is null)
                    return NotFound(new MensajeDto("El usuario destino no existe o está inactivo."));

                var (error, moduloOrigen) = await ValidarAccesoRecursoAsync(tipo, dto.RecursoId, usuarioId.Value);
                if (error is not null) return error;

                var propios = await PermisosDelRecursoAsync(tipo, dto.RecursoId, usuarioId.Value);
                if (propios is null || !propios.Contiene(solicitados))
                    return Forbidden("No puede otorgar permisos que usted mismo no tiene sobre este recurso.");

                var errorFecha = ValidarFechaExpiracion(dto.FechaExpiracion);
                if (errorFecha is not null) return errorFecha;

                var yaCompartido = await _context.Comparticiones.AnyAsync(c =>
                    c.Activo && c.UsuarioDestinoId == dto.UsuarioDestinoId && c.TipoRecurso == tipo &&
                    ((tipo == "archivo" && c.RecursoArchivoId == dto.RecursoId) ||
                     (tipo == "carpeta" && c.RecursoCarpetaId == dto.RecursoId)));

                if (yaCompartido)
                    return Conflict(new MensajeDto("El recurso ya está compartido con ese usuario. Use PUT para cambiar el permiso."));

                var comparticion = new Comparticion
                {
                    TipoRecurso = tipo,
                    RecursoArchivoId = tipo == "archivo" ? dto.RecursoId : null,
                    RecursoCarpetaId = tipo == "carpeta" ? dto.RecursoId : null,
                    UsuarioOrigenId = usuarioId.Value,
                    UsuarioDestinoId = dto.UsuarioDestinoId,
                    ModuloOrigen = moduloOrigen,
                    Activo = true,
                    FechaExpiracion = dto.FechaExpiracion,
                    FechaComparticion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                PermisosRecurso.AplicarFlags(comparticion, solicitados);

                _context.Comparticiones.Add(comparticion);
                await _context.SaveChangesAsync();

                var creada = await _context.Comparticiones
                    .AsNoTracking()
                    .Include(c => c.UsuarioOrigen)
                    .Include(c => c.UsuarioDestino)
                    .Include(c => c.RecursoArchivo)
                    .Include(c => c.RecursoCarpeta)
                    .FirstAsync(c => c.Id == comparticion.Id);

                var nombreRecurso = creada.RecursoArchivo?.Nombre ?? creada.RecursoCarpeta?.Nombre ?? "recurso";

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "compartio", tipo, dto.RecursoId, nombreRecurso,
                    moduloOrigen, $"Permiso '{permiso}' con {destino.NombreCompleto}", dto.UsuarioDestinoId, IpCliente);

                return StatusCode(StatusCodes.Status201Created, Mapear(creada));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear compartición del usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al compartir el recurso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Comparticiones/recibidas
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Comparticiones activas que otros usuarios dieron al usuario autenticado. Solo se listan
        /// recursos que siguen existiendo (no eliminados).
        /// </summary>
        [HttpGet("recibidas")]
        [ProducesResponseType(typeof(IEnumerable<ComparticionRespuestaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ObtenerRecibidas()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var compartidas = await _context.Comparticiones
                    .AsNoTracking()
                    .Include(c => c.UsuarioOrigen)
                    .Include(c => c.UsuarioDestino)
                    .Include(c => c.RecursoArchivo)
                    .Include(c => c.RecursoCarpeta)
                    .Where(c => c.Activo && c.UsuarioDestinoId == usuarioId.Value &&
                                (c.FechaExpiracion == null || c.FechaExpiracion > DateTime.Now))
                    .OrderByDescending(c => c.FechaComparticion)
                    .ToListAsync();

                var dto = compartidas.Where(RecursoVigente).Select(Mapear).ToList();

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar comparticiones recibidas del usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al obtener las comparticiones recibidas."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Comparticiones/enviadas
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Comparticiones creadas por el usuario autenticado. Por defecto solo activas;
        /// con incluirRevocadas = true también se muestran las revocadas (para auditoría visual).
        /// </summary>
        [HttpGet("enviadas")]
        [ProducesResponseType(typeof(IEnumerable<ComparticionRespuestaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ObtenerEnviadas([FromQuery] bool incluirRevocadas = false)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var consulta = _context.Comparticiones
                    .AsNoTracking()
                    .Include(c => c.UsuarioOrigen)
                    .Include(c => c.UsuarioDestino)
                    .Include(c => c.RecursoArchivo)
                    .Include(c => c.RecursoCarpeta)
                    .Where(c => c.UsuarioOrigenId == usuarioId.Value);

                if (!incluirRevocadas)
                    consulta = consulta.Where(c => c.Activo);

                var compartidas = await consulta
                    .OrderByDescending(c => c.FechaComparticion)
                    .ToListAsync();

                var dto = compartidas.Where(RecursoVigente).Select(Mapear).ToList();

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar comparticiones enviadas del usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al obtener las comparticiones enviadas."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Comparticiones/5 (cambiar permiso)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Cambia el nivel de una compartición vigente. Se recalcula el juego completo de flags,
        /// de modo que subir o bajar de nivel nunca deja permisos residuales del nivel anterior.
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ComparticionRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Put(int id, [FromBody] ComparticionActualizarDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var permiso = PermisosRecurso.Normalizar(dto.Permiso);
                if (permiso is null)
                    return BadRequest(new MensajeDto("Permiso inválido. Use 'ver', 'leer', 'editar' o 'compartir'."));

                var errorFecha = ValidarFechaExpiracion(dto.FechaExpiracion);
                if (errorFecha is not null) return errorFecha;

                var comparticion = await _context.Comparticiones
                    .Include(c => c.UsuarioOrigen)
                    .Include(c => c.UsuarioDestino)
                    .Include(c => c.RecursoArchivo)
                    .Include(c => c.RecursoCarpeta)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (comparticion is null) return NotFound(new MensajeDto("Compartición no encontrada."));
                if (!comparticion.Activo) return Conflict(new MensajeDto("La compartición ya fue revocada."));

                var recursoId = comparticion.TipoRecurso == "archivo"
                    ? comparticion.RecursoArchivoId
                    : comparticion.RecursoCarpetaId;

                if (recursoId is null) return NotFound(new MensajeDto("El recurso compartido no existe."));

                var (error, _) = await ValidarAccesoRecursoAsync(comparticion.TipoRecurso, recursoId.Value, usuarioId.Value);
                if (error is not null) return error;

                var solicitados = ConstruirPermisos(dto.Ver, dto.Leer, dto.Descargar, dto.Imprimir,
                    dto.Modificar, dto.Mover, dto.Copiar, dto.Eliminar, dto.Compartir, permiso);

                if (!solicitados.Ver)
                    return BadRequest(new MensajeDto("Todo permiso debe incluir al menos 'ver'."));

                var propios = await PermisosDelRecursoAsync(comparticion.TipoRecurso, recursoId.Value, usuarioId.Value);
                if (propios is null || !propios.Contiene(solicitados))
                    return Forbidden("No puede otorgar permisos que usted mismo no tiene sobre este recurso.");

                PermisosRecurso.AplicarFlags(comparticion, solicitados);
                comparticion.FechaExpiracion = dto.FechaExpiracion;
                comparticion.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();

                var nombreRecurso = comparticion.RecursoArchivo?.Nombre ?? comparticion.RecursoCarpeta?.Nombre ?? "recurso";

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "modifico", comparticion.TipoRecurso, recursoId.Value, nombreRecurso,
                    comparticion.ModuloOrigen,
                    $"Permiso '{permiso}' para {comparticion.UsuarioDestino?.NombreCompleto}; expiración: {dto.FechaExpiracion?.ToString("yyyy-MM-dd HH:mm") ?? "sin vencimiento"}",
                    comparticion.UsuarioDestinoId, IpCliente);

                return Ok(Mapear(comparticion));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar la compartición {ComparticionId}", id);
                return StatusCode(500, new MensajeDto("Error interno al actualizar la compartición."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Comparticiones/5 (revocar)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Revoca la compartición (activo = 0). El destinatario pierde el acceso en su siguiente
        /// petición porque la ACL se evalúa contra la base en cada operación.
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var comparticion = await _context.Comparticiones.FirstOrDefaultAsync(c => c.Id == id);
                if (comparticion is null) return NotFound(new MensajeDto("Compartición no encontrada."));
                if (!comparticion.Activo) return Conflict(new MensajeDto("La compartición ya fue revocada."));

                var recursoId = comparticion.TipoRecurso == "archivo"
                    ? comparticion.RecursoArchivoId
                    : comparticion.RecursoCarpetaId;

                if (recursoId is null) return NotFound(new MensajeDto("El recurso compartido no existe."));

                var (error, _) = await ValidarAccesoRecursoAsync(comparticion.TipoRecurso, recursoId.Value, usuarioId.Value);
                if (error is not null) return error;

                comparticion.Activo = false;
                comparticion.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();

                var nombreRecurso = await NombreRecursoAsync(comparticion);

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "revoco", comparticion.TipoRecurso, recursoId.Value, nombreRecurso,
                    comparticion.ModuloOrigen, "Acceso revocado", comparticion.UsuarioDestinoId, IpCliente);

                return Ok(new MensajeDto("Compartición revocada correctamente."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al revocar la compartición {ComparticionId}", id);
                return StatusCode(500, new MensajeDto("Error interno al revocar la compartición."));
            }
        }

        // ────────────────────────────────────────────────────────────────────────────────
        // Auxiliares
        // ────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Verifica que el usuario pueda administrar la compartición del recurso: debe existir y
        /// tener nivel "compartir" (propietario o delegación total). Devuelve el módulo de origen
        /// para copiarlo a la fila de compartición y así mantener la coherencia entre tablas.
        /// </summary>
        private async Task<(IActionResult? Error, string ModuloOrigen)> ValidarAccesoRecursoAsync(
            string tipoRecurso, int recursoId, int usuarioId)
        {
            if (tipoRecurso == "archivo")
            {
                var acceso = await _acceso.ObtenerArchivoAsync(recursoId, usuarioId);
                if (acceso is null) return (NotFound(new MensajeDto("El archivo no existe.")), string.Empty);
                if (!acceso.PuedeCompartir) return (Forbidden("No tiene permiso para compartir este archivo."), string.Empty);
                return (null, acceso.Archivo.ModuloOrigen);
            }

            if (tipoRecurso == "carpeta")
            {
                var acceso = await _acceso.ObtenerCarpetaAsync(recursoId, usuarioId);
                if (acceso is null) return (NotFound(new MensajeDto("La carpeta no existe.")), string.Empty);
                if (!acceso.PuedeCompartir) return (Forbidden("No tiene permiso para compartir esta carpeta."), string.Empty);
                return (null, acceso.Carpeta.ModuloOrigen);
            }

            return (BadRequest(new MensajeDto("Tipo de recurso no soportado.")), string.Empty);
        }

        /// <summary>Indica si el recurso referenciado por la compartición sigue vigente.</summary>
        private static bool RecursoVigente(Comparticion comparticion) => comparticion.TipoRecurso == "archivo"
            ? comparticion.RecursoArchivo is { Eliminada: false }
            : comparticion.RecursoCarpeta is { Eliminada: false, Activo: true };

        /// <summary>
        /// Rechaza fechas de vencimiento nulas o pasadas. Se exige al menos un minuto de margen
        /// para evitar fallos por desfase de reloj entre el navegador y el servidor.
        /// </summary>
        private static IActionResult? ValidarFechaExpiracion(DateTime? fecha)
        {
            if (fecha is null) return null;
            if (fecha.Value <= DateTime.Now.AddMinutes(-1))
                return new BadRequestObjectResult(new MensajeDto("La fecha de expiración debe ser posterior a la fecha actual."));
            return null;
        }

        private string? IpCliente => HttpContext.Connection.RemoteIpAddress?.ToString();

        /// <summary>Nombre visible del recurso compartido (archivo o carpeta).</summary>
        private async Task<string> NombreRecursoAsync(Comparticion comparticion)
        {
            if (comparticion.TipoRecurso == "archivo" && comparticion.RecursoArchivoId is int archivoId)
                return await _context.Archivos.Where(a => a.Id == archivoId).Select(a => a.Nombre).FirstOrDefaultAsync() ?? "archivo";

            if (comparticion.RecursoCarpetaId is int carpetaId)
                return await _context.Carpetas.Where(c => c.Id == carpetaId).Select(c => c.Nombre).FirstOrDefaultAsync() ?? "carpeta";

            return "recurso";
        }

        private static ComparticionRespuestaDto Mapear(Comparticion comparticion)
        {
            var recursoId = comparticion.TipoRecurso == "archivo"
                ? comparticion.RecursoArchivoId ?? 0
                : comparticion.RecursoCarpetaId ?? 0;

            var nombre = comparticion.TipoRecurso == "archivo"
                ? comparticion.RecursoArchivo?.Nombre
                : comparticion.RecursoCarpeta?.Nombre;

            return new ComparticionRespuestaDto
            {
                Id = comparticion.Id,
                TipoRecurso = comparticion.TipoRecurso,
                RecursoId = recursoId,
                NombreRecurso = nombre ?? string.Empty,
                UsuarioOrigenId = comparticion.UsuarioOrigenId,
                NombreUsuarioOrigen = comparticion.UsuarioOrigen?.NombreCompleto,
                UsuarioDestinoId = comparticion.UsuarioDestinoId,
                NombreUsuarioDestino = comparticion.UsuarioDestino?.NombreCompleto,
                CorreoUsuarioDestino = comparticion.UsuarioDestino?.CorreoElectronico,
                Permiso = PermisosRecurso.Nombre(PermisosRecurso.Nivel(comparticion)),
                CanVer = comparticion.CanVer,
                CanLeer = comparticion.CanLeer,
                CanEscribir = comparticion.CanEscribir,
                CanModificar = comparticion.CanModificar,
                CanEliminar = comparticion.CanEliminar,
                CanImprimir = comparticion.CanImprimir,
                CanDescargar = comparticion.CanDescargar,
                CanMover = comparticion.CanMover,
                CanCopiar = comparticion.CanCopiar,
                CanCompartir = comparticion.CanCompartir,
                Permisos = PermisosArchivo.DesdeComparticion(comparticion).Claves(),
                Activo = comparticion.Activo,
                FechaComparticion = comparticion.FechaComparticion,
                FechaModificacion = comparticion.FechaModificacion,
                FechaExpiracion = comparticion.FechaExpiracion,
                Expirada = comparticion.FechaExpiracion is not null && comparticion.FechaExpiracion <= DateTime.Now
            };
        }

        private ObjectResult Forbidden(string mensaje) => StatusCode(StatusCodes.Status403Forbidden, new MensajeDto(mensaje));

        /// <summary>
        /// Convierte lo que llega del formulario en permisos concretos: si el cliente envía
        /// flags granulares se respetan tal cual; si solo envía el nivel resumido se usan los
        /// presets de siempre (ver, leer, editar, compartir).
        /// </summary>
        private static PermisosArchivo ConstruirPermisos(
            bool? ver, bool? leer, bool? descargar, bool? imprimir,
            bool? modificar, bool? mover, bool? copiar, bool? eliminar, bool? compartir,
            string permiso)
        {
            bool tieneFlags = ver.HasValue || leer.HasValue || descargar.HasValue || imprimir.HasValue ||
                              modificar.HasValue || mover.HasValue || copiar.HasValue ||
                              eliminar.HasValue || compartir.HasValue;

            if (!tieneFlags)
            {
                var preset = new Comparticion { TipoRecurso = "archivo", ModuloOrigen = "mis_archivos" };
                PermisosRecurso.Aplicar(preset, permiso);
                return PermisosArchivo.DesdeComparticion(preset);
            }

            bool v = ver ?? true;
            bool l = leer ?? v;
            return new PermisosArchivo
            {
                Ver = v,
                Leer = l,
                Descargar = descargar ?? l,
                Imprimir = imprimir ?? l,
                Modificar = modificar ?? false,
                Mover = mover ?? false,
                Copiar = copiar ?? l,
                Eliminar = eliminar ?? false,
                Compartir = compartir ?? false
            };
        }

        /// <summary>Permisos efectivos del usuario sobre el recurso (null si no existe).</summary>
        private async Task<PermisosArchivo?> PermisosDelRecursoAsync(string tipo, int recursoId, int usuarioId)
        {
            if (tipo == "archivo")
            {
                var acceso = await _acceso.ObtenerArchivoAsync(recursoId, usuarioId);
                return acceso?.Permisos;
            }

            var accesoCarpeta = await _acceso.ObtenerCarpetaAsync(recursoId, usuarioId);
            return accesoCarpeta?.Permisos;
        }
    }
}
