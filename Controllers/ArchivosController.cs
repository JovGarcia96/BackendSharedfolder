using System.Security.Claims;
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
    /// Gestión de archivos: carga, consulta, descarga, renombrado/movimiento y baja lógica.
    ///
    /// Reglas de seguridad:
    /// - La carga delega en <see cref="FileStorageService"/>: lista blanca de extensiones,
    ///   límite de tamaño configurable, validación del tipo real por firma de bytes, nombre en
    ///   disco con GUID (nunca el nombre del cliente) y hash SHA-256.
    /// - La descarga pasa por este controlador, no por archivos estáticos: así la ACL se aplica
    ///   también al binario y no se puede saltar con una URL directa a /uploads.
    /// - Todas las operaciones por id consultan la ACL en cada petición (sin caché), de modo que
    ///   revocar una compartición corta el acceso de inmediato.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("mis-archivos", "banca-primer-piso", "banca-segundo-piso", "tramites-notariales", "compartidos", "recientes")]
    [Tags("Archivos y carpetas")]
    public class ArchivosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AccesoRecurso _acceso;
        private readonly FileStorageService _almacenamiento;
        private readonly NotificacionEventoService _eventos;
        private readonly ILogger<ArchivosController> _logger;

        public ArchivosController(
            ApplicationDbContext context,
            IConfiguration configuration,
            IWebHostEnvironment environment,
            NotificacionEventoService eventos,
            ILogger<ArchivosController> logger)
        {
            _context = context;
            _logger = logger;
            _eventos = eventos;

            // Servicios instanciados aquí para no tocar Program.cs (registro de DI fuera del módulo).
            _acceso = new AccesoRecurso(context);
            _almacenamiento = new FileStorageService(configuration, environment);
        }

        private string? IpCliente => HttpContext.Connection.RemoteIpAddress?.ToString();

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Archivos/upload (multipart/form-data)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Sube un archivo. El archivo viaja en el campo "Archivo" y la carpeta destino es
        /// opcional; si se indica, el usuario debe tener permiso de edición sobre ella.
        /// </summary>
        /// <remarks>
        /// Límite de tamaño y extensiones se configuran en appsettings (Archivos:TamanoMaximoMB
        /// y Archivos:ExtensionesPermitidas). Si la base falla después de escribir el binario,
        /// el archivo físico se borra para no dejar huérfanos.
        /// </remarks>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ArchivoSubidaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Upload([FromForm] ArchivoSubirDto dto, CancellationToken ct)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            if (dto.Archivo is null || dto.Archivo.Length == 0)
                return BadRequest(new MensajeDto("Debe adjuntar un archivo."));

            try
            {
                if (dto.IdCarpeta.HasValue)
                {
                    var carpeta = await _acceso.ObtenerCarpetaAsync(dto.IdCarpeta.Value, usuarioId.Value);
                    if (carpeta is null) return NotFound(new MensajeDto("La carpeta destino no existe."));
                    if (!carpeta.PuedeEditar) return Forbidden("No tiene permiso para subir archivos a esa carpeta.");
                }

                var resultado = await _almacenamiento.GuardarAsync(dto.Archivo, ct);
                if (!resultado.Exitoso || resultado.Datos is null)
                    return StatusCode(resultado.CodigoHttp, new MensajeDto(resultado.Error ?? "No fue posible guardar el archivo."));

                var datos = resultado.Datos;

                try
                {
                    var archivo = new Archivo
                    {
                        Nombre = datos.NombreOriginal,
                        CarpetaId = dto.IdCarpeta,
                        UsuarioPropietarioId = usuarioId.Value,
                        CreadoPorUsuarioId = usuarioId.Value,
                        TipoArchivo = datos.TipoArchivo,
                        Extension = datos.Extension,
                        Tamano = datos.Tamano,
                        TamanoLegible = datos.TamanoLegible,
                        RutaArchivo = datos.NombreEnDisco,
                        NombreBlobAzure = datos.ContenedorAzure is null ? null : datos.NombreEnDisco,
                        ContenedorAzure = datos.ContenedorAzure,
                        RutaAzure = datos.RutaAzure,
                        Status = "disponible",
                        Requerido = false,
                        ModuloOrigen = string.IsNullOrWhiteSpace(dto.ModuloOrigen) ? "mis_archivos" : dto.ModuloOrigen.Trim(),
                        Eliminada = false,
                        FechaCreacion = DateTime.Now,
                        FechaModificacion = DateTime.Now
                    };

                    _context.Archivos.Add(archivo);

                    // Se acumula el tamaño en la carpeta contenedora para no recalcularlo en cada listado.
                    if (dto.IdCarpeta.HasValue)
                    {
                        var carpeta = await _context.Carpetas.FirstOrDefaultAsync(c => c.Id == dto.IdCarpeta.Value);
                        if (carpeta is not null)
                        {
                            carpeta.TamanoTotal += datos.Tamano;
                            carpeta.FechaModificacion = DateTime.Now;
                        }
                    }

                    await _context.SaveChangesAsync();

                    // El modelo Archivo no tiene columna de hash: se conserva en el historial
                    // (detalles) para poder verificar la integridad del binario más adelante.
                    _context.HistorialArchivos.Add(new HistorialArchivo
                    {
                        ArchivoId = archivo.Id,
                        UsuarioId = usuarioId.Value,
                        Accion = "creado",
                        NombreNuevo = archivo.Nombre,
                        CarpetaNuevaId = archivo.CarpetaId,
                        TamanoNuevo = archivo.Tamano,
                        Detalles = $"SHA-256: {datos.HashSha256}; tipo MIME: {datos.TipoMime}; IP: {IpCliente}",
                        FechaAccion = DateTime.Now
                    });

                    await _context.SaveChangesAsync();

                    await RegistroActividad.RegistrarAsync(
                        _context, usuarioId.Value, "subio", "archivo", archivo.Id, archivo.Nombre,
                        archivo.ModuloOrigen, $"Tamaño: {archivo.TamanoLegible}; MIME: {datos.TipoMime}", ip: IpCliente);

                    await _eventos.RegistrarAsync(new EventoDocumento
                    {
                        ActorId = usuarioId.Value,
                        Accion = "subio",
                        TipoRecurso = "archivo",
                        RecursoId = archivo.Id,
                        RecursoNombre = archivo.Nombre,
                        Modulo = archivo.ModuloOrigen,
                        CarpetaId = archivo.CarpetaId,
                        Detalles = $"Tamaño: {archivo.TamanoLegible}; MIME: {datos.TipoMime}",
                        Ip = IpCliente,
                        DifusionGeneral = true
                    });

                    var subido = Mapear(archivo, NivelPermiso.Propietario);
                    subido.Permisos = PermisosArchivo.Todos.Claves();

                    var respuesta = new ArchivoSubidaRespuestaDto
                    {
                        Archivo = subido,
                        HashSha256 = datos.HashSha256,
                        TipoMime = datos.TipoMime
                    };

                    return CreatedAtAction(nameof(Get), new { id = archivo.Id }, respuesta);
                }
                catch
                {
                    // Falló la persistencia: el binario ya no tiene metadatos, se elimina.
                    _almacenamiento.EliminarSiExiste(datos.NombreEnDisco);
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al subir archivo para el usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al guardar el archivo."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Archivos (listado con filtros)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Lista los archivos visibles para el usuario: propios, los que cuelgan de carpetas
        /// accesibles (propias o compartidas) y los compartidos directamente.
        /// </summary>
        /// <param name="carpetaId">Filtra por carpeta; si no es accesible responde 403.</param>
        /// <param name="buscar">Filtro por coincidencia parcial en el nombre.</param>
        /// <param name="incluirCompartidos">False devuelve únicamente archivos propios.</param>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ArchivoRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(
            [FromQuery] int? carpetaId,
            [FromQuery] string? buscar,
            [FromQuery] bool incluirCompartidos = true)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                if (carpetaId.HasValue)
                {
                    var carpeta = await _acceso.ObtenerCarpetaAsync(carpetaId.Value, usuarioId.Value);
                    if (carpeta is null) return NotFound(new MensajeDto("Carpeta no encontrada."));
                    if (!carpeta.PuedeVer) return Forbidden("No tiene permiso para ver esa carpeta.");
                }

                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var carpetasVisibles = contexto.CarpetasVisibles;
                var compartidosDirectos = contexto.ArchivosConComparticionDirecta.ToList();

                var consulta = _context.Archivos
                    .AsNoTracking()
                    .Include(a => a.UsuarioPropietario)
                    .Include(a => a.Carpeta)
                    .Where(a => !a.Eliminada);

                if (incluirCompartidos)
                {
                    consulta = consulta.Where(a =>
                        a.UsuarioPropietarioId == usuarioId.Value ||
                        (a.CarpetaId != null && carpetasVisibles.Contains(a.CarpetaId.Value)) ||
                        compartidosDirectos.Contains(a.Id));
                }
                else
                {
                    consulta = consulta.Where(a => a.UsuarioPropietarioId == usuarioId.Value);
                }

                if (carpetaId.HasValue)
                    consulta = consulta.Where(a => a.CarpetaId == carpetaId.Value);

                if (!string.IsNullOrWhiteSpace(buscar))
                {
                    var termino = buscar.Trim();
                    consulta = consulta.Where(a => a.Nombre.Contains(termino));
                }

                var archivos = await consulta
                    .OrderByDescending(a => a.FechaModificacion)
                    .ToListAsync();

                var dto = archivos.Select(a =>
                {
                    var item = Mapear(a, contexto.NivelArchivo(a.Id, a.CarpetaId, a.UsuarioPropietarioId));
                    item.Permisos = contexto.PermisosArchivoEfectivos(a.Id, a.CarpetaId, a.UsuarioPropietarioId).Claves();
                    return item;
                }).ToList();

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar archivos del usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al obtener los archivos."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Archivos/5
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>Obtiene los metadatos de un archivo. 404 si no existe, 403 si no hay acceso.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ArchivoRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(int id)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeVer) return Forbidden("No tiene permiso para ver este archivo.");

                return Ok(Mapear(acceso.Archivo, acceso.Nivel));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al obtener el archivo."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Archivos/5/descargar
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Descarga el contenido binario. Exige nivel "leer" o superior y deja rastro en
        /// ArchivoDescarga (IP incluida) y en el historial del archivo.
        /// </summary>
        [HttpGet("{id:int}/descargar")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Descargar(int id, CancellationToken ct)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeDescargar) return Forbidden("No tiene permiso para descargar este archivo.");

                var archivo = acceso.Archivo;

                // El binario puede estar en Azure Blob Storage o, en desarrollo, en disco local.
                var contenido = await _almacenamiento.AbrirLecturaAsync(archivo, ct);
                if (contenido is null)
                {
                    _logger.LogWarning("Binario no disponible para el archivo {ArchivoId}", archivo.Id);
                    return NotFound(new MensajeDto("El archivo no está disponible en el almacenamiento."));
                }

                // La entidad ArchivoDescarga no declara [Table] y EF la mapearía a "ArchivosDescargas",
                // mientras que la base real usa "archivos_descargas". Como no se pueden tocar modelos
                // ni el DbContext, el alta se hace con SQL parametrizado (FormattableString: nunca se
                // concatenan valores) directamente sobre la tabla real.
                if (_context.Database.IsRelational())
                {
                    await _context.Database.ExecuteSqlAsync(
                        $"INSERT INTO archivos_descargas (archivo_id, usuario_id, ip_address, fecha_descarga) VALUES ({archivo.Id}, {usuarioId.Value}, {IpCliente}, {DateTime.Now})",
                        ct);
                }
                else
                {
                    // Proveedor InMemory (pruebas): la entidad se guarda por EF sin SQL manual.
                    _context.ArchivosDescargas.Add(new ArchivoDescarga
                    {
                        ArchivoId = archivo.Id,
                        UsuarioId = usuarioId.Value,
                        IpAddress = IpCliente,
                        FechaDescarga = DateTime.Now
                    });
                }

                _context.HistorialArchivos.Add(new HistorialArchivo
                {
                    ArchivoId = archivo.Id,
                    UsuarioId = usuarioId.Value,
                    Accion = "descargado",
                    Detalles = $"IP: {IpCliente}",
                    FechaAccion = DateTime.Now
                });

                await _context.SaveChangesAsync();

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "descargo", "archivo", archivo.Id, archivo.Nombre,
                    archivo.ModuloOrigen, $"Tamaño: {archivo.TamanoLegible}", ip: IpCliente);

                // Impide que el navegador "adivine" otro tipo y ejecute contenido.
                Response.Headers["X-Content-Type-Options"] = "nosniff";

                return File(
                    contenido,
                    FileStorageService.TipoMimePorExtension(archivo.Extension),
                    archivo.Nombre,
                    enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al descargar el archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al descargar el archivo."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Archivos/5/ver
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Visualización del contenido (vista previa en el visor de documentos). Exige el
        /// permiso "ver" (o "leer"), no el de descargar, y responde con Content-Disposition
        /// inline para que el navegador lo muestre dentro del visor en lugar de guardarlo.
        /// Deja rastro en el historial del archivo como "visualizado".
        /// </summary>
        [HttpGet("{id:int}/ver")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Ver(int id, CancellationToken ct)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeVer) return Forbidden("No tiene permiso para ver este archivo.");

                var archivo = acceso.Archivo;
                var contenido = await _almacenamiento.AbrirLecturaAsync(archivo, ct);
                if (contenido is null)
                    return NotFound(new MensajeDto("El archivo no está disponible en el almacenamiento."));

                _context.HistorialArchivos.Add(new HistorialArchivo
                {
                    ArchivoId = archivo.Id,
                    UsuarioId = usuarioId.Value,
                    Accion = "visualizado",
                    Detalles = $"IP: {IpCliente}",
                    FechaAccion = DateTime.Now
                });
                await _context.SaveChangesAsync();

                Response.Headers["X-Content-Type-Options"] = "nosniff";
                Response.Headers["Content-Disposition"] =
                    $"inline; filename*=UTF-8''{Uri.EscapeDataString(archivo.Nombre ?? "archivo")}";

                return File(contenido, FileStorageService.TipoMimePorExtension(archivo.Extension), enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al visualizar el archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al abrir el archivo."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Archivos/5/historial
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>Devuelve el historial de acciones sobre el archivo, más reciente primero.</summary>
        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Archivos/mis-subidas  y  api/Archivos/subidas-usuarios
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>Historial de lo que subió el usuario autenticado, más reciente primero.</summary>
        [HttpGet("mis-subidas")]
        public async Task<IActionResult> MisSubidas([FromQuery] int limite = 50)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            if (limite < 1) limite = 1;
            if (limite > 200) limite = 200;

            var filas = await _context.HistorialArchivos.AsNoTracking()
                .Where(h => h.UsuarioId == usuarioId.Value && h.Accion == "creado")
                .OrderByDescending(h => h.FechaAccion)
                .Take(limite)
                .Select(h => new
                {
                    historialId = h.Id,
                    archivoId = h.ArchivoId,
                    nombre = h.NombreNuevo,
                    tamano = h.TamanoNuevo,
                    carpetaId = h.CarpetaNuevaId,
                    carpeta = h.Archivo != null && h.Archivo.Carpeta != null ? h.Archivo.Carpeta.Nombre : null,
                    fecha = h.FechaAccion,
                    detalles = h.Detalles
                })
                .ToListAsync();

            return Ok(filas);
        }

        /// <summary>
        /// Historial de subidas por usuario (solo administradores): totales y últimas subidas,
        /// para auditar quién subió qué y cuándo.
        /// </summary>
        [HttpGet("subidas-usuarios")]
        public async Task<IActionResult> SubidasPorUsuario([FromQuery] int limite = 20)
        {
            bool esAdministrador = User.FindAll(ClaimTypes.Role)
                .Any(r => r.Value.Contains("admin", StringComparison.OrdinalIgnoreCase));
            if (!esAdministrador)
                return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("Solo un administrador puede consultar el historial de todos los usuarios."));

            if (limite < 1) limite = 1;
            if (limite > 100) limite = 100;

            var totales = await (from h in _context.HistorialArchivos.AsNoTracking()
                                 where h.Accion == "creado"
                                 join u in _context.Usuarios.AsNoTracking() on h.UsuarioId equals u.IdUsuario
                                 group h by new { h.UsuarioId, u.NombreCompleto, u.NombreUsuario } into g
                                 select new
                                 {
                                     usuarioId = g.Key.UsuarioId,
                                     nombre = g.Key.NombreCompleto,
                                     usuario = g.Key.NombreUsuario,
                                     total = g.Count(),
                                     bytes = g.Sum(x => (long?)x.TamanoNuevo) ?? 0,
                                     ultimaSubida = g.Max(x => x.FechaAccion)
                                 })
                .OrderByDescending(x => x.total)
                .ToListAsync();

            var recientes = await (from h in _context.HistorialArchivos.AsNoTracking()
                                   where h.Accion == "creado"
                                   join u in _context.Usuarios.AsNoTracking() on h.UsuarioId equals u.IdUsuario
                                   orderby h.FechaAccion descending
                                   select new
                                   {
                                       historialId = h.Id,
                                       archivoId = h.ArchivoId,
                                       nombre = h.NombreNuevo,
                                       tamano = h.TamanoNuevo,
                                       usuarioId = h.UsuarioId,
                                       usuario = u.NombreCompleto,
                                       carpetaId = h.CarpetaNuevaId,
                                       carpeta = h.Archivo != null && h.Archivo.Carpeta != null ? h.Archivo.Carpeta.Nombre : null,
                                       fecha = h.FechaAccion
                                   })
                .Take(limite)
                .ToListAsync();

            return Ok(new { totales, recientes });
        }

        [HttpGet("{id:int}/historial")]
        [ProducesResponseType(typeof(IEnumerable<ArchivoHistorialDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Historial(int id)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeVer) return Forbidden("No tiene permiso para ver el historial de este archivo.");

                var historial = await _context.HistorialArchivos
                    .AsNoTracking()
                    .Where(h => h.ArchivoId == id)
                    .OrderByDescending(h => h.FechaAccion)
                    .Select(h => new ArchivoHistorialDto
                    {
                        Id = h.Id,
                        UsuarioId = h.UsuarioId,
                        NombreUsuario = h.Usuario != null ? h.Usuario.NombreCompleto : null,
                        Accion = h.Accion,
                        NombreAnterior = h.NombreAnterior,
                        NombreNuevo = h.NombreNuevo,
                        CarpetaAnteriorId = h.CarpetaAnteriorId,
                        CarpetaNuevaId = h.CarpetaNuevaId,
                        TamanoAnterior = h.TamanoAnterior,
                        TamanoNuevo = h.TamanoNuevo,
                        Detalles = h.Detalles,
                        FechaAccion = h.FechaAccion
                    })
                    .ToListAsync();

                return Ok(historial);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el historial del archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al obtener el historial."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Archivos/5 (renombrar y/o mover)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Renombra el archivo y, si MoverArchivo = true, lo mueve a la carpeta indicada
        /// (null = raíz). Exige nivel "editar" y valida el acceso a la carpeta destino.
        /// Cada cambio queda registrado en el historial.
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ArchivoRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Put(int id, [FromBody] ArchivoActualizarDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeEditar) return Forbidden("No tiene permiso para modificar este archivo.");

                // El nombre se sanea también aquí: se reutiliza en la cabecera Content-Disposition
                // de la descarga y no debe contener rutas ni caracteres de control.
                var nombre = FileStorageService.SanearNombre(dto.Nombre);
                if (string.IsNullOrWhiteSpace(nombre))
                    return BadRequest(new MensajeDto("El nombre del archivo no puede estar vacío."));

                var archivo = await _context.Archivos
                    .Include(a => a.UsuarioPropietario)
                    .Include(a => a.Carpeta)
                    .FirstAsync(a => a.Id == id);

                var nombreAnterior = archivo.Nombre;
                var carpetaAnterior = archivo.CarpetaId;
                var huboCambios = false;

                if (!string.Equals(nombreAnterior, nombre, StringComparison.Ordinal))
                {
                    archivo.Nombre = nombre;
                    _context.HistorialArchivos.Add(new HistorialArchivo
                    {
                        ArchivoId = archivo.Id,
                        UsuarioId = usuarioId.Value,
                        Accion = "renombrado",
                        NombreAnterior = nombreAnterior,
                        NombreNuevo = nombre,
                        CarpetaAnteriorId = carpetaAnterior,
                        CarpetaNuevaId = carpetaAnterior,
                        FechaAccion = DateTime.Now
                    });
                    huboCambios = true;
                }

                if (dto.MoverArchivo && dto.IdCarpeta != carpetaAnterior)
                {
                    if (dto.IdCarpeta.HasValue)
                    {
                        var destino = await _acceso.ObtenerCarpetaAsync(dto.IdCarpeta.Value, usuarioId.Value);
                        if (destino is null) return NotFound(new MensajeDto("La carpeta destino no existe."));
                        if (!acceso.PuedeMover) return Forbidden("No tiene permiso para mover este archivo.");
                        if (!destino.PuedeEditar) return Forbidden("No tiene permiso para mover archivos a esa carpeta.");
                    }

                    archivo.CarpetaId = dto.IdCarpeta;

                    _context.HistorialArchivos.Add(new HistorialArchivo
                    {
                        ArchivoId = archivo.Id,
                        UsuarioId = usuarioId.Value,
                        Accion = "movido",
                        NombreAnterior = archivo.Nombre,
                        NombreNuevo = archivo.Nombre,
                        CarpetaAnteriorId = carpetaAnterior,
                        CarpetaNuevaId = dto.IdCarpeta,
                        FechaAccion = DateTime.Now
                    });
                    huboCambios = true;
                }

                if (!huboCambios)
                    return Conflict(new MensajeDto("No se enviaron cambios que aplicar."));

                archivo.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "modifico", "archivo", archivo.Id, archivo.Nombre,
                    archivo.ModuloOrigen, $"Nuevo nombre: {archivo.Nombre}", ip: IpCliente);

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = carpetaAnterior != archivo.CarpetaId ? "movio" : "renombro",
                    TipoRecurso = "archivo",
                    RecursoId = archivo.Id,
                    RecursoNombre = archivo.Nombre,
                    Modulo = archivo.ModuloOrigen,
                    CarpetaId = archivo.CarpetaId,
                    Detalles = $"Nombre anterior: {nombreAnterior}",
                    Ip = IpCliente,
                    DifusionGeneral = true
                });

                return Ok(Mapear(archivo, acceso.Nivel));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al actualizar el archivo."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Archivos/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Da de baja el archivo de forma lógica (eliminada = 1, status = "eliminado") y revoca
        /// sus comparticiones. El binario se conserva en disco como evidencia documental; por eso
        /// el registro se mantiene y la descarga se bloquea porque la ACL lo considera inexistente.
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
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeEliminar) return Forbidden("No tiene permiso para eliminar este archivo.");

                var archivo = await _context.Archivos
                    .Include(a => a.UsuarioPropietario)
                    .Include(a => a.Carpeta)
                    .FirstAsync(a => a.Id == id);

                if (archivo.Eliminada)
                    return Conflict(new MensajeDto("El archivo ya fue eliminado."));

                archivo.Eliminada = true;
                archivo.Status = "eliminado";
                archivo.FechaModificacion = DateTime.Now;

                // Al revocar en la misma transacción el acceso de terceros se corta al guardar.
                var compartidas = await _context.Comparticiones
                    .Where(c => c.Activo && c.TipoRecurso == "archivo" && c.RecursoArchivoId == id)
                    .ToListAsync();

                foreach (var comparticion in compartidas)
                {
                    comparticion.Activo = false;
                    comparticion.FechaModificacion = DateTime.Now;
                }

                if (archivo.CarpetaId.HasValue)
                {
                    var carpeta = await _context.Carpetas.FirstOrDefaultAsync(c => c.Id == archivo.CarpetaId.Value);
                    if (carpeta is not null)
                    {
                        carpeta.TamanoTotal = Math.Max(0, carpeta.TamanoTotal - archivo.Tamano);
                        carpeta.FechaModificacion = DateTime.Now;
                    }
                }

                _context.HistorialArchivos.Add(new HistorialArchivo
                {
                    ArchivoId = archivo.Id,
                    UsuarioId = usuarioId.Value,
                    Accion = "eliminado",
                    NombreAnterior = archivo.Nombre,
                    NombreNuevo = archivo.Nombre,
                    CarpetaAnteriorId = archivo.CarpetaId,
                    CarpetaNuevaId = archivo.CarpetaId,
                    TamanoAnterior = archivo.Tamano,
                    Detalles = $"Baja lógica solicitada por el usuario {usuarioId}; IP: {IpCliente}",
                    FechaAccion = DateTime.Now
                });

                await _context.SaveChangesAsync();

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "elimino", "archivo", archivo.Id, archivo.Nombre,
                    archivo.ModuloOrigen, "Baja lógica", ip: IpCliente);

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "elimino",
                    TipoRecurso = "archivo",
                    RecursoId = archivo.Id,
                    RecursoNombre = archivo.Nombre,
                    Modulo = archivo.ModuloOrigen,
                    CarpetaId = archivo.CarpetaId,
                    Detalles = "Baja lógica del archivo.",
                    Ip = IpCliente,
                    DifusionGeneral = true
                });

                return Ok(new MensajeDto("Archivo eliminado correctamente."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al eliminar el archivo."));
            }
        }

        // ────────────────────────────────────────────────────────────────────────────────
        // Auxiliares
        // ────────────────────────────────────────────────────────────────────────────────

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Archivos/5/copiar?carpetaDestinoId=3
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Crea una copia del archivo en la carpeta indicada (o en Mis Archivos si se omite).
        /// Exige el permiso "copiar" sobre el original y "modificar" sobre la carpeta destino.
        /// La copia reutiliza el mismo blob (no duplica el binario en Azure) y queda con su
        /// propio registro, propietario e historial.
        /// </summary>
        [HttpPost("{id:int}/copiar")]
        [ProducesResponseType(typeof(ArchivoRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Copiar(int id, [FromQuery] int? carpetaDestinoId = null, CancellationToken ct = default)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeCopiar) return Forbidden("No tiene permiso para copiar este archivo.");
                if (!acceso.PuedeVer) return Forbidden("No tiene permiso para ver este archivo.");

                if (carpetaDestinoId.HasValue)
                {
                    var destino = await _acceso.ObtenerCarpetaAsync(carpetaDestinoId.Value, usuarioId.Value);
                    if (destino is null) return NotFound(new MensajeDto("La carpeta destino no existe."));
                    if (!destino.PuedeEditar) return Forbidden("No tiene permiso para copiar archivos a esa carpeta.");
                }

                var original = acceso.Archivo;
                var ahora = DateTime.Now;
                var copia = new Archivo
                {
                    Nombre = $"Copia de {original.Nombre}",
                    CarpetaId = carpetaDestinoId,
                    UsuarioPropietarioId = usuarioId.Value,
                    CreadoPorUsuarioId = usuarioId.Value,
                    TipoArchivo = original.TipoArchivo,
                    Extension = original.Extension,
                    Tamano = original.Tamano,
                    TamanoLegible = original.TamanoLegible,
                    RutaArchivo = original.RutaArchivo,
                    NombreBlobAzure = original.NombreBlobAzure,
                    ContenedorAzure = original.ContenedorAzure,
                    RutaAzure = original.RutaAzure,
                    Status = "disponible",
                    Requerido = false,
                    ModuloOrigen = original.ModuloOrigen,
                    Eliminada = false,
                    FechaCreacion = ahora,
                    FechaModificacion = ahora
                };

                _context.Archivos.Add(copia);

                if (carpetaDestinoId.HasValue)
                {
                    var carpeta = await _context.Carpetas.FirstOrDefaultAsync(c => c.Id == carpetaDestinoId.Value, ct);
                    if (carpeta is not null)
                    {
                        carpeta.TamanoTotal += copia.Tamano;
                        carpeta.FechaModificacion = ahora;
                    }
                }

                await _context.SaveChangesAsync(ct);

                _context.HistorialArchivos.Add(new HistorialArchivo
                {
                    ArchivoId = copia.Id,
                    UsuarioId = usuarioId.Value,
                    Accion = "creado",
                    NombreNuevo = copia.Nombre,
                    CarpetaNuevaId = copia.CarpetaId,
                    TamanoNuevo = copia.Tamano,
                    Detalles = $"Copia del archivo {original.Id} («{original.Nombre}»); IP: {IpCliente}",
                    FechaAccion = ahora
                });
                await _context.SaveChangesAsync(ct);

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "copio", "archivo", copia.Id, copia.Nombre,
                    copia.ModuloOrigen, $"Origen: archivo {original.Id}", ip: IpCliente);

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "copio",
                    TipoRecurso = "archivo",
                    RecursoId = copia.Id,
                    RecursoNombre = copia.Nombre,
                    Modulo = copia.ModuloOrigen,
                    CarpetaId = copia.CarpetaId,
                    Detalles = $"Copia de «{original.Nombre}»",
                    Ip = IpCliente,
                    DifusionGeneral = true
                }, ct);

                var creado = await _context.Archivos
                    .Include(a => a.UsuarioPropietario)
                    .Include(a => a.Carpeta)
                    .FirstAsync(a => a.Id == copia.Id, ct);

                return CreatedAtAction(nameof(Get), new { id = copia.Id }, Mapear(creado, NivelPermiso.Propietario));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al copiar el archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al copiar el archivo."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Archivos/5/imprimir
        // ═══════════════════════════════════════════════════════════════════════════════
        /// <summary>
        /// Deja constancia de que el usuario mandó el archivo a impresión. La impresión ocurre
        /// en el navegador; este endpoint valida el permiso "imprimir" y registra el evento
        /// para que quede en el historial y en la campana de notificaciones.
        /// </summary>
        [HttpPost("{id:int}/imprimir")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Imprimir(int id, CancellationToken ct = default)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var acceso = await _acceso.ObtenerArchivoAsync(id, usuarioId.Value);
                if (acceso is null) return NotFound(new MensajeDto("Archivo no encontrado."));
                if (!acceso.PuedeImprimir) return Forbidden("No tiene permiso para imprimir este archivo.");

                var archivo = acceso.Archivo;

                _context.HistorialArchivos.Add(new HistorialArchivo
                {
                    ArchivoId = archivo.Id,
                    UsuarioId = usuarioId.Value,
                    Accion = "imprimio",
                    NombreAnterior = archivo.Nombre,
                    NombreNuevo = archivo.Nombre,
                    Detalles = $"Impresión solicitada; IP: {IpCliente}",
                    FechaAccion = DateTime.Now
                });
                await _context.SaveChangesAsync(ct);

                await RegistroActividad.RegistrarAsync(
                    _context, usuarioId.Value, "imprimio", "archivo", archivo.Id, archivo.Nombre,
                    archivo.ModuloOrigen, "Envío a impresión", ip: IpCliente);

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "imprimio",
                    TipoRecurso = "archivo",
                    RecursoId = archivo.Id,
                    RecursoNombre = archivo.Nombre,
                    Modulo = archivo.ModuloOrigen,
                    CarpetaId = archivo.CarpetaId,
                    Detalles = "Impresión del archivo.",
                    Ip = IpCliente,
                    DifusionGeneral = true
                }, ct);

                return Ok(new MensajeDto("Impresión registrada."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al registrar la impresión del archivo {ArchivoId}", id);
                return StatusCode(500, new MensajeDto("Error interno al registrar la impresión."));
            }
        }

        /// <summary>
        /// Convierte la entidad en DTO. No expone ruta_archivo ni nombre_blob_azure: esos datos
        /// solo los usa el servidor para resolver la descarga.
        /// </summary>
        private static ArchivoRespuestaDto Mapear(Archivo archivo, NivelPermiso nivel) => new()
        {
            Id = archivo.Id,
            Nombre = archivo.Nombre,
            Extension = archivo.Extension,
            TipoArchivo = archivo.TipoArchivo,
            Tamano = archivo.Tamano,
            TamanoLegible = archivo.TamanoLegible ?? FileStorageService.FormatearTamano(archivo.Tamano),
            CarpetaId = archivo.CarpetaId,
            UsuarioPropietarioId = archivo.UsuarioPropietarioId,
            CreadoPorUsuarioId = archivo.CreadoPorUsuarioId,
            NombrePropietario = archivo.UsuarioPropietario != null ? archivo.UsuarioPropietario.NombreCompleto : null,
            CarpetaNombre = archivo.Carpeta != null ? archivo.Carpeta.Nombre : null,
            EsPropietario = nivel == NivelPermiso.Propietario,
            NivelAcceso = PermisosRecurso.Nombre(nivel),
            Permisos = nivel == NivelPermiso.Propietario ? PermisosArchivo.Todos.Claves() : new List<string>(),
            Status = archivo.Status,
            Requerido = archivo.Requerido,
            ModuloOrigen = archivo.ModuloOrigen,
            FechaCreacion = archivo.FechaCreacion,
            FechaModificacion = archivo.FechaModificacion
        };

        private ObjectResult Forbidden(string mensaje) => StatusCode(StatusCodes.Status403Forbidden, new MensajeDto(mensaje));
    }
}
