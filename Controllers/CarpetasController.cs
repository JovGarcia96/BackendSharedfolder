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
    /// Gestión de carpetas del gestor documental.
    ///
    /// Reglas de seguridad:
    /// - Todo se resuelve contra el usuario del token: no se acepta un id de usuario por
    ///   parámetro, así un cliente no puede pedir el árbol de otra persona.
    /// - Cada operación por id pasa por la ACL (<see cref="AccesoRecurso"/>), no solo los listados,
    ///   porque conocer un id numérico no debe otorgar acceso.
    /// - La baja es lógica (activo = 0 y eliminada = 1) y exige que la carpeta esté vacía;
    ///   además revoca las comparticiones vigentes para cortar el acceso al instante.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("mis-archivos", "banca-primer-piso", "banca-segundo-piso", "tramites-notariales", "compartidos", "recientes")]
    [Tags("Archivos y carpetas")]
    public class CarpetasController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AccesoRecurso _acceso;
        private readonly NotificacionEventoService _eventos;
        private readonly ILogger<CarpetasController> _logger;

        public CarpetasController(ApplicationDbContext context, NotificacionEventoService eventos, ILogger<CarpetasController> logger)
        {
            _context = context;
            _eventos = eventos;
            _logger = logger;

            // Se instancia aquí para no tocar Program.cs (registro de DI fuera de este módulo).
            _acceso = new AccesoRecurso(context);
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Carpetas (listado plano, filtrable por carpeta padre y por nombre)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Lista las carpetas visibles para el usuario autenticado: las propias y, opcionalmente,
        /// las que le compartieron (incluidas las que cuelgan de una carpeta compartida).
        /// </summary>
        /// <param name="carpetaPadreId">Si se indica, solo devuelve las hijas directas de esa carpeta.</param>
        /// <param name="buscar">Filtro por coincidencia parcial en el nombre.</param>
        /// <param name="incluirCompartidas">False devuelve únicamente carpetas propias.</param>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CarpetaRespuestaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get(
            [FromQuery] int? carpetaPadreId,
            [FromQuery] string? buscar,
            [FromQuery] string? moduloOrigen,
            [FromQuery] bool incluirCompartidas = true)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var visibles = contexto.CarpetasVisibles;

                var consulta = _context.Carpetas
                    .AsNoTracking()
                    .Where(c => !c.Eliminada && c.Activo && visibles.Contains(c.Id));

                if (!incluirCompartidas)
                    consulta = consulta.Where(c => c.UsuarioPropietarioId == usuarioId.Value);

                if (carpetaPadreId.HasValue)
                    consulta = consulta.Where(c => c.CarpetaPadreId == carpetaPadreId.Value);

                if (!string.IsNullOrWhiteSpace(buscar))
                {
                    var termino = buscar.Trim();
                    consulta = consulta.Where(c => c.Nombre.Contains(termino));
                }

                if (!string.IsNullOrWhiteSpace(moduloOrigen))
                {
                    var modulo = moduloOrigen.Trim();
                    // Las carpetas compartidas desde otro módulo (por ejemplo Trámites Notariales)
                    // también se listan para que el usuario las vea en su banca asignada.
                    consulta = incluirCompartidas
                        ? consulta.Where(c => c.ModuloOrigen == modulo || c.UsuarioPropietarioId != usuarioId.Value)
                        : consulta.Where(c => c.ModuloOrigen == modulo);
                }

                var carpetas = await consulta.OrderBy(c => c.Nombre).ToListAsync();
                var dto = await MapearListaAsync(carpetas, contexto);

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar carpetas del usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al obtener las carpetas."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Carpetas/arbol
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Devuelve el árbol de carpetas visibles (cada nodo incluye sus subcarpetas anidadas).
        /// Una carpeta visible cuyo padre no lo es se devuelve como raíz para no ocultarla.
        /// </summary>
        [HttpGet("arbol")]
        [ProducesResponseType(typeof(IEnumerable<CarpetaRespuestaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Arbol()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var visibles = contexto.CarpetasVisibles;

                var carpetas = await _context.Carpetas
                    .AsNoTracking()
                    .Where(c => !c.Eliminada && c.Activo && visibles.Contains(c.Id))
                    .OrderBy(c => c.Nombre)
                    .ToListAsync();

                var planos = await MapearListaAsync(carpetas, contexto);
                var porId = planos.ToDictionary(c => c.Id);
                var raices = new List<CarpetaRespuestaDto>();

                foreach (var nodo in planos)
                {
                    if (nodo.CarpetaPadreId is int padreId && porId.TryGetValue(padreId, out var padre))
                        padre.Subcarpetas.Add(nodo);
                    else
                        raices.Add(nodo);
                }

                return Ok(raices);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al construir el árbol de carpetas del usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al obtener el árbol de carpetas."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Carpetas/5
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>Obtiene una carpeta por id. 404 si no existe y 403 si existe pero no hay acceso.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(CarpetaRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(int id)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerCarpetaAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Carpeta no encontrada."));
                if (!acceso.PuedeVer) return Forbidden("No tiene permiso para ver esta carpeta.");

                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var dto = (await MapearListaAsync(new List<Carpeta> { acceso.Carpeta }, contexto)).Single();

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la carpeta {CarpetaId}", id);
                return StatusCode(500, new MensajeDto("Error interno al obtener la carpeta."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Carpetas
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Crea una carpeta. Si se indica padre, se valida que exista, que sea accesible y que
        /// el usuario tenga permiso de edición: así un tercero con solo lectura no puede sembrar
        /// contenido en una carpeta ajena.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(CarpetaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Post([FromBody] CarpetaCrearDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var nombre = dto.Nombre.Trim();
                if (nombre.Length == 0)
                    return BadRequest(new MensajeDto("El nombre de la carpeta no puede estar vacío."));

                if (!string.IsNullOrWhiteSpace(dto.TipoPersona) &&
                    dto.TipoPersona.Trim().ToLowerInvariant() is not ("moral" or "fisica"))
                    return BadRequest(new MensajeDto("El tipo de persona debe ser 'moral' o 'fisica'."));

                if (dto.CarpetaPadreId.HasValue)
                {
                    var padre = await _acceso.ObtenerCarpetaAsync(dto.CarpetaPadreId.Value, usuarioId.Value);
                    if (padre is null) return NotFound(new MensajeDto("La carpeta padre no existe."));
                    if (!padre.PuedeEditar) return Forbidden("No tiene permiso para crear carpetas dentro de esa carpeta.");
                }

                // Nombres duplicados entre hermanos: se comparan en minúsculas porque el gestor
                // documental debe poder distinguir carpetas a simple vista.
                var duplicada = await _context.Carpetas.AnyAsync(c =>
                    !c.Eliminada && c.Activo &&
                    c.CarpetaPadreId == dto.CarpetaPadreId &&
                    c.Nombre.ToLower() == nombre.ToLower());

                if (duplicada)
                    return Conflict(new MensajeDto("Ya existe una carpeta con ese nombre en la misma ubicación."));

                var carpeta = new Carpeta
                {
                    Nombre = nombre,
                    UsuarioPropietarioId = usuarioId.Value,
                    CarpetaPadreId = dto.CarpetaPadreId,
                    ModuloOrigen = string.IsNullOrWhiteSpace(dto.ModuloOrigen) ? "mis_archivos" : dto.ModuloOrigen.Trim(),
                    TipoPersona = string.IsNullOrWhiteSpace(dto.TipoPersona) ? null : dto.TipoPersona.Trim().ToLowerInvariant(),
                    TamanoTotal = 0,
                    Eliminada = false,
                    Activo = true,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.Carpetas.Add(carpeta);
                await _context.SaveChangesAsync();

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "creo", "carpeta", carpeta.Id, carpeta.Nombre,
                    carpeta.ModuloOrigen, $"Carpeta padre: {carpeta.CarpetaPadreId?.ToString() ?? "raíz"}",
                    ip: HttpContext.Connection.RemoteIpAddress?.ToString());

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "creo",
                    TipoRecurso = "carpeta",
                    RecursoId = carpeta.Id,
                    RecursoNombre = carpeta.Nombre,
                    Modulo = carpeta.ModuloOrigen,
                    CarpetaId = carpeta.CarpetaPadreId ?? carpeta.Id,
                    Detalles = $"Carpeta padre: {carpeta.CarpetaPadreId?.ToString() ?? "raíz"}",
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var respuesta = (await MapearListaAsync(new List<Carpeta> { carpeta }, contexto)).Single();

                return CreatedAtAction(nameof(Get), new { id = carpeta.Id }, respuesta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear carpeta para el usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al crear la carpeta."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Carpetas/5 (renombrar y/o mover)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Renombra la carpeta y, si MoverCarpeta = true, la mueve al padre indicado (null = raíz).
        /// Se exige permiso de edición y se impide mover una carpeta dentro de sí misma o de un
        /// descendiente, lo que crearía un ciclo en la jerarquía.
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(CarpetaRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Put(int id, [FromBody] CarpetaActualizarDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerCarpetaAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Carpeta no encontrada."));
                if (!acceso.PuedeEditar) return Forbidden("No tiene permiso para modificar esta carpeta.");

                var nombre = dto.Nombre.Trim();
                if (nombre.Length == 0)
                    return BadRequest(new MensajeDto("El nombre de la carpeta no puede estar vacío."));

                if (!string.IsNullOrWhiteSpace(dto.TipoPersona) &&
                    dto.TipoPersona.Trim().ToLowerInvariant() is not ("moral" or "fisica"))
                    return BadRequest(new MensajeDto("El tipo de persona debe ser 'moral' o 'fisica'."));

                var carpeta = await _context.Carpetas.FirstAsync(c => c.Id == id);

                if (!string.Equals(carpeta.Nombre, nombre, StringComparison.Ordinal))
                {
                    var duplicada = await _context.Carpetas.AnyAsync(c =>
                        !c.Eliminada && c.Activo && c.Id != id &&
                        c.CarpetaPadreId == carpeta.CarpetaPadreId &&
                        c.Nombre.ToLower() == nombre.ToLower());

                    if (duplicada)
                        return Conflict(new MensajeDto("Ya existe una carpeta con ese nombre en la misma ubicación."));
                }

                if (dto.MoverCarpeta && dto.CarpetaPadreId != carpeta.CarpetaPadreId)
                {
                    if (dto.CarpetaPadreId == id)
                        return BadRequest(new MensajeDto("Una carpeta no puede ser su propio padre."));

                    if (dto.CarpetaPadreId.HasValue)
                    {
                        var nuevoPadre = await _acceso.ObtenerCarpetaAsync(dto.CarpetaPadreId.Value, usuarioId.Value);
                        if (nuevoPadre is null) return NotFound(new MensajeDto("La carpeta destino no existe."));
                        if (!acceso.PuedeMover) return Forbidden("No tiene permiso para mover esta carpeta.");
                        if (!nuevoPadre.PuedeEditar) return Forbidden("No tiene permiso para mover contenido a esa carpeta.");

                        if (await EsDescendienteAsync(dto.CarpetaPadreId.Value, id))
                            return Conflict(new MensajeDto("No se puede mover una carpeta dentro de sí misma o de una subcarpeta."));
                    }

                    carpeta.CarpetaPadreId = dto.CarpetaPadreId;
                }

                carpeta.Nombre = nombre;
                if (!string.IsNullOrWhiteSpace(dto.TipoPersona))
                    carpeta.TipoPersona = dto.TipoPersona.Trim().ToLowerInvariant();
                carpeta.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = dto.MoverCarpeta ? "movio" : "renombro",
                    TipoRecurso = "carpeta",
                    RecursoId = carpeta.Id,
                    RecursoNombre = carpeta.Nombre,
                    Modulo = carpeta.ModuloOrigen,
                    CarpetaId = carpeta.Id,
                    Detalles = $"Carpeta padre: {carpeta.CarpetaPadreId?.ToString() ?? "raíz"}",
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var respuesta = (await MapearListaAsync(new List<Carpeta> { carpeta }, contexto)).Single();

                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar la carpeta {CarpetaId}", id);
                return StatusCode(500, new MensajeDto("Error interno al actualizar la carpeta."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Carpetas/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Da de baja la carpeta de forma lógica (activo = 0, eliminada = 1). Solo se permite si
        /// está vacía y se exige el nivel "compartir" (propietario o delegación total), de modo
        /// que un editor no pueda destruir la estructura del dueño. Las comparticiones vigentes
        /// se revocan en la misma transacción para que el acceso se corte de inmediato.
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
                var acceso = await _acceso.ObtenerCarpetaAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Carpeta no encontrada."));
                if (!acceso.PuedeEliminar) return Forbidden("No tiene permiso para eliminar esta carpeta.");

                var tieneSubcarpetas = await _context.Carpetas.AnyAsync(c => c.CarpetaPadreId == id && !c.Eliminada && c.Activo);
                if (tieneSubcarpetas)
                    return Conflict(new MensajeDto("La carpeta contiene subcarpetas. Elimínelas o muévalas primero."));

                var tieneArchivos = await _context.Archivos.AnyAsync(a => a.CarpetaId == id && !a.Eliminada);
                if (tieneArchivos)
                    return Conflict(new MensajeDto("La carpeta contiene archivos. Elimínelos o muévalos primero."));

                var carpeta = await _context.Carpetas.FirstAsync(c => c.Id == id);
                carpeta.Activo = false;
                carpeta.Eliminada = true;
                carpeta.FechaModificacion = DateTime.Now;

                await RevocarComparticionesAsync("carpeta", id);

                await _context.SaveChangesAsync();

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "elimino", "carpeta", carpeta.Id, carpeta.Nombre,
                    carpeta.ModuloOrigen, "Baja lógica",
                    ip: HttpContext.Connection.RemoteIpAddress?.ToString());

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "elimino",
                    TipoRecurso = "carpeta",
                    RecursoId = carpeta.Id,
                    RecursoNombre = carpeta.Nombre,
                    Modulo = carpeta.ModuloOrigen,
                    CarpetaId = carpeta.CarpetaPadreId,
                    Detalles = "Baja lógica de la carpeta.",
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                return Ok(new MensajeDto("Carpeta eliminada correctamente."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar la carpeta {CarpetaId}", id);
                return StatusCode(500, new MensajeDto("Error interno al eliminar la carpeta."));
            }
        }

        // ────────────────────────────────────────────────────────────────────────────────
        // Auxiliares
        // ────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Convierte entidades en DTO calculando nivel de acceso y conteos de contenido con dos
        /// consultas agrupadas (evita una consulta por carpeta).
        /// </summary>
        private async Task<List<CarpetaRespuestaDto>> MapearListaAsync(List<Carpeta> carpetas, ContextoAcceso contexto)
        {
            var ids = carpetas.Select(c => c.Id).ToList();

            var subcarpetas = ids.Count == 0
                ? new Dictionary<int, int>()
                : await _context.Carpetas
                    .AsNoTracking()
                    .Where(c => !c.Eliminada && c.Activo && c.CarpetaPadreId != null && ids.Contains(c.CarpetaPadreId.Value))
                    .GroupBy(c => c.CarpetaPadreId!.Value)
                    .Select(g => new { Id = g.Key, Total = g.Count() })
                    .ToDictionaryAsync(x => x.Id, x => x.Total);

            var archivos = ids.Count == 0
                ? new Dictionary<int, int>()
                : await _context.Archivos
                    .AsNoTracking()
                    .Where(a => !a.Eliminada && a.CarpetaId != null && ids.Contains(a.CarpetaId.Value))
                    .GroupBy(a => a.CarpetaId!.Value)
                    .Select(g => new { Id = g.Key, Total = g.Count() })
                    .ToDictionaryAsync(x => x.Id, x => x.Total);

            return carpetas.Select(c =>
            {
                var nivel = contexto.NivelCarpeta(c.Id);

                return new CarpetaRespuestaDto
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    CarpetaPadreId = c.CarpetaPadreId,
                    UsuarioPropietarioId = c.UsuarioPropietarioId,
                    EsPropietario = nivel == NivelPermiso.Propietario,
                    NivelAcceso = PermisosRecurso.Nombre(nivel),
                    Permisos = contexto.PermisosCarpeta(c.Id).Claves(),
                    ModuloOrigen = c.ModuloOrigen,
                    TipoPersona = c.TipoPersona,
                    TamanoTotal = c.TamanoTotal,
                    TamanoTotalLegible = FileStorageService.FormatearTamano(c.TamanoTotal),
                    TotalSubcarpetas = subcarpetas.GetValueOrDefault(c.Id),
                    TotalArchivos = archivos.GetValueOrDefault(c.Id),
                    Activo = c.Activo,
                    FechaCreacion = c.FechaCreacion,
                    FechaModificacion = c.FechaModificacion
                };
            }).ToList();
        }

        /// <summary>
        /// Indica si <paramref name="candidatoId"/> está dentro del subárbol de
        /// <paramref name="ancestroId"/> (se sube desde el candidato, con tope de profundidad
        /// para no entrar en un bucle si los datos estuvieran corruptos).
        /// </summary>
        private async Task<bool> EsDescendienteAsync(int candidatoId, int ancestroId)
        {
            int? actual = candidatoId;
            int guarda = 0;

            while (actual is int id && guarda++ < 50)
            {
                if (id == ancestroId) return true;

                actual = await _context.Carpetas
                    .AsNoTracking()
                    .Where(c => c.Id == id)
                    .Select(c => c.CarpetaPadreId)
                    .FirstOrDefaultAsync();

                if (actual is null) return false;
            }

            return false;
        }

        /// <summary>Marca como inactivas todas las comparticiones vigentes de un recurso.</summary>
        private async Task RevocarComparticionesAsync(string tipoRecurso, int recursoId)
        {
            var compartidas = await _context.Comparticiones
                .Where(c => c.Activo && c.TipoRecurso == tipoRecurso &&
                            ((tipoRecurso == "carpeta" && c.RecursoCarpetaId == recursoId) ||
                             (tipoRecurso == "archivo" && c.RecursoArchivoId == recursoId)))
                .ToListAsync();

            foreach (var comparticion in compartidas)
            {
                comparticion.Activo = false;
                comparticion.FechaModificacion = DateTime.Now;
            }
        }

        private ObjectResult Forbidden(string mensaje) => StatusCode(StatusCodes.Status403Forbidden, new MensajeDto(mensaje));
    }
}
