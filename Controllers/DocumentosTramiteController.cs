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
    /// Documentos de trámites notariales. Cada fila (documentos_tramites) representa
    /// un requisito del catálogo dentro de una carpeta de trámite, ya sea capturado
    /// como texto (correo, teléfono) o como archivo (INE, constancia, comprobante).
    ///
    /// El tipo de trámite no tiene columna propia: se deriva de la carpeta
    /// (carpetas.tipo_persona = 'fisica' | 'moral').
    /// El modelo no tiene columna de observaciones: las notas se guardan en valor_texto
    /// cuando el documento es de tipo texto; para documentos de archivo no se inventa
    /// un campo adicional.
    ///
    /// Un usuario modifica documentos de sus propias carpetas, salvo que tenga un rol de
    /// administrador o que la carpeta le haya sido compartida con permiso de modificar
    /// (registrar/actualizar) o eliminar (baja lógica).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Documentos de trámite")]
    [Authorize]
    [RequiereModulo("tramites-notariales")]
    public class DocumentosTramiteController : ControllerBase
    {
        private const string EstadoPresente = "present";
        private const string EstadoPendiente = "missing";
        private const string TipoCampoTexto = "texto";
        private const string TipoCampoArchivo = "archivo";

        private readonly ApplicationDbContext _context;
        private readonly ILogger<DocumentosTramiteController> _logger;
        private readonly AnalisisDocumentoService _analisis;
        private readonly TramiteAnalisisService _analisisTramite;
        private readonly NotificacionEventoService _eventos;

        public DocumentosTramiteController(
            ApplicationDbContext context,
            AnalisisDocumentoService analisis,
            TramiteAnalisisService analisisTramite,
            NotificacionEventoService eventos,
            ILogger<DocumentosTramiteController> logger)
        {
            _context = context;
            _analisis = analisis;
            _analisisTramite = analisisTramite;
            _eventos = eventos;
            _logger = logger;
        }

        /// <summary>Id del usuario autenticado (claim NameIdentifier).</summary>
        private int? UsuarioActualId => JwtServices.ObtenerUsuarioId(User);

        /// <summary>Un rol cuyo nombre contenga "admin" otorga visibilidad global.</summary>
        private bool EsAdministrador =>
            User.FindAll(ClaimTypes.Role).Any(r => r.Value.Contains("admin", StringComparison.OrdinalIgnoreCase));

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/DocumentosTramite/requeridos (catálogo)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Catálogo de documentos requeridos por tipo de persona y tipo de campo.
        /// Por defecto solo se devuelven los activos, ordenados por su campo orden.
        /// </summary>
        [HttpGet("requeridos")]
        [ProducesResponseType(typeof(IEnumerable<DocumentoRequeridoRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<DocumentoRequeridoRespuestaDto>>> GetRequeridos(
            [FromQuery] string? tipoPersona,
            [FromQuery] string? tipoCampo,
            [FromQuery] bool activo = true)
        {
            try
            {
                var query = _context.DocumentosRequeridosCatalogo
                    .AsNoTracking()
                    .Where(d => d.Activo == activo);

                if (!string.IsNullOrWhiteSpace(tipoPersona))
                {
                    string persona = tipoPersona.Trim().ToLower();
                    query = query.Where(d => d.TipoPersona.ToLower() == persona);
                }

                if (!string.IsNullOrWhiteSpace(tipoCampo))
                {
                    string campo = tipoCampo.Trim().ToLower();
                    query = query.Where(d => d.TipoCampo.ToLower() == campo);
                }

                var catalogo = await query
                    .OrderBy(d => d.TipoPersona)
                    .ThenBy(d => d.Orden)
                    .ThenBy(d => d.Nombre)
                    .Select(d => new DocumentoRequeridoRespuestaDto
                    {
                        IdDocumentosRequeridos = d.IdDocumentosRequeridos,
                        Nombre = d.Nombre,
                        TipoPersona = d.TipoPersona,
                        TipoCampo = d.TipoCampo,
                        Placeholder = d.Placeholder,
                        Orden = d.Orden,
                        Activo = d.Activo,
                        VigenciaDias = d.VigenciaDias,
                        Obligatorio = d.Obligatorio
                    })
                    .ToListAsync();

                return Ok(catalogo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el catálogo de documentos requeridos.");
                return StatusCode(500, new { message = "Error al obtener el catálogo de documentos requeridos.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/DocumentosTramite
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista los documentos de trámite del usuario autenticado (los administradores
        /// ven todos). Filtros: tipoTramite ('fisica' | 'moral', tomado de la carpeta),
        /// status ('present' | 'missing'), carpetaId, documentoRequeridoId e
        /// incluirEliminados.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<DocumentoTramiteRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<DocumentoTramiteRespuestaDto>>> Get(
            [FromQuery] string? tipoTramite,
            [FromQuery] string? status,
            [FromQuery] int? carpetaId,
            [FromQuery] int? documentoRequeridoId,
            [FromQuery] bool incluirEliminados = false)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var query = _context.DocumentosTramites.AsNoTracking();

                if (!incluirEliminados)
                    query = query.Where(d => !d.Eliminada);

                // Aislamiento por usuario: sus carpetas y las que le compartieron (permiso ver),
                // salvo administradores. Los permisos finos se aplican en cada acción.
                if (!EsAdministrador)
                {
                    var visibles = (await new AccesoRecurso(_context).ConstruirContextoAsync(usuarioId.Value)).CarpetasVisibles;
                    query = query.Where(d => d.Carpeta != null &&
                        (d.Carpeta.UsuarioPropietarioId == usuarioId.Value || visibles.Contains(d.CarpetaId)));
                }

                if (!string.IsNullOrWhiteSpace(tipoTramite))
                {
                    string persona = tipoTramite.Trim().ToLower();
                    query = query.Where(d => d.Carpeta != null && d.Carpeta.TipoPersona != null && d.Carpeta.TipoPersona.ToLower() == persona);
                }

                if (!string.IsNullOrWhiteSpace(status))
                {
                    string estado = status.Trim().ToLower();
                    query = query.Where(d => d.Status.ToLower() == estado);
                }

                if (carpetaId.HasValue)
                    query = query.Where(d => d.CarpetaId == carpetaId.Value);

                if (documentoRequeridoId.HasValue)
                    query = query.Where(d => d.DocumentoRequeridoId == documentoRequeridoId.Value);

                var documentos = await query
                    .OrderBy(d => d.CarpetaId)
                    .ThenBy(d => d.DocumentoRequerido != null ? d.DocumentoRequerido.Orden : 0)
                    .ThenBy(d => d.IdDocumentoTramites)
                    .Select(d => new DocumentoTramiteRespuestaDto
                    {
                        IdDocumentoTramites = d.IdDocumentoTramites,
                        CarpetaId = d.CarpetaId,
                        NombreCarpeta = d.Carpeta != null ? d.Carpeta.Nombre : null,
                        TipoPersona = d.Carpeta != null ? d.Carpeta.TipoPersona : null,
                        DocumentoRequeridoId = d.DocumentoRequeridoId,
                        NombreDocumentoRequerido = d.DocumentoRequerido != null ? d.DocumentoRequerido.Nombre : null,
                        TipoCampo = d.DocumentoRequerido != null ? d.DocumentoRequerido.TipoCampo : null,
                        Status = d.Status,
                        ValorTexto = d.ValorTexto,
                        NombreArchivoOriginal = d.NombreArchivoOriginal,
                        TamanoArchivo = d.TamanoArchivo,
                        TipoMime = d.TipoMime,
                        ContenedorAzure = d.ContenedorAzure,
                        RutaBlobAzure = d.RutaBlobAzure,
                        RutaAzure = d.RutaAzure,
                        Eliminada = d.Eliminada,
                        FechaSubida = d.FechaSubida,
                        SubidoPorUsuarioId = d.SubidoPorUsuarioId,
                        NombreSubidoPor = d.SubidoPorUsuario != null ? d.SubidoPorUsuario.NombreCompleto : null,
                        ArchivoId = d.ArchivoId,
                        FechaVencimiento = d.FechaVencimiento,
                        EstadoValidacion = d.EstadoValidacion,
                        ResultadoAnalisis = d.ResultadoAnalisis,
                        AnalizadoEn = d.AnalizadoEn,
                        NombreAnalizadoPor = d.AnalizadoPorUsuario != null ? d.AnalizadoPorUsuario.NombreCompleto : null,
                        HashArchivo = d.HashArchivo,
                        FechaCreacion = d.FechaCreacion,
                        FechaModificacion = d.FechaModificacion
                    })
                    .ToListAsync();

                foreach (var d in documentos)
                    d.DiasParaVencer = d.FechaVencimiento is DateTime f ? (int)(f.Date - DateTime.Today).TotalDays : null;

                return Ok(documentos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener los documentos de trámite.");
                return StatusCode(500, new { message = "Error al obtener los documentos de trámite.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/DocumentosTramite/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Devuelve un documento de trámite por su identificador.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(DocumentoTramiteRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPorId(int id)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var documento = await _context.DocumentosTramites
                    .AsNoTracking()
                    .Include(d => d.Carpeta)
                    .Include(d => d.DocumentoRequerido)
                    .Include(d => d.SubidoPorUsuario)
                    .Include(d => d.AnalizadoPorUsuario)
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == id);

                if (documento is null || (documento.Eliminada && !EsAdministrador))
                    return NotFound(new MensajeDto("Documento de trámite no encontrado."));

                if (!await PuedeVerCarpetaAsync(documento.Carpeta, usuarioId.Value))
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este documento de trámite."));

                return Ok(MapearDocumento(documento));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar el documento de trámite {Id}", id);
                return StatusCode(500, new { message = "Error al consultar el documento de trámite.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/DocumentosTramite
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Registra un documento de trámite. Valida que la carpeta pertenezca al usuario,
        /// que el documento requerido exista y esté activo, y que el archivo referenciado
        /// (ArchivoId) exista y pertenezca al usuario. No se permite duplicar el mismo
        /// requisito dentro de la misma carpeta (409).
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Post([FromBody] DocumentoTramiteCrearDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var carpeta = await _context.Carpetas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == dto.CarpetaId && !c.Eliminada);

                if (carpeta is null)
                    return NotFound(new MensajeDto("Carpeta de trámite no encontrada."));

                if (!await PuedeModificarCarpetaAsync(carpeta, usuarioId.Value))
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este documento: se requiere permiso para modificar la carpeta."));

                var requerido = await _context.DocumentosRequeridosCatalogo
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.IdDocumentosRequeridos == dto.DocumentoRequeridoId);

                if (requerido is null)
                    return NotFound(new MensajeDto("El documento requerido no existe en el catálogo."));

                if (!requerido.Activo)
                    return BadRequest(new MensajeDto("El documento requerido está inactivo en el catálogo."));

                string status = string.IsNullOrWhiteSpace(dto.Status) ? EstadoPendiente : dto.Status.Trim().ToLower();
                if (status != EstadoPresente && status != EstadoPendiente)
                    return BadRequest(new MensajeDto("El estado debe ser 'present' o 'missing'."));

                bool duplicado = await _context.DocumentosTramites
                    .AnyAsync(d => d.CarpetaId == dto.CarpetaId && d.DocumentoRequeridoId == dto.DocumentoRequeridoId && !d.Eliminada);

                if (duplicado)
                    return Conflict(new MensajeDto("Ya existe un documento registrado para este requisito en la carpeta."));

                string tipoCampo = (requerido.TipoCampo ?? TipoCampoArchivo).Trim().ToLower();
                if (tipoCampo == TipoCampoTexto && dto.ArchivoId.HasValue)
                    return BadRequest(new MensajeDto("Este requisito se captura como texto; no debe referenciar un archivo."));

                var documento = new DocumentoTramite
                {
                    CarpetaId = dto.CarpetaId,
                    DocumentoRequeridoId = dto.DocumentoRequeridoId,
                    Status = status,
                    ValorTexto = tipoCampo == TipoCampoTexto && !string.IsNullOrWhiteSpace(dto.ValorTexto) ? dto.ValorTexto.Trim() : null,
                    ContenedorAzure = "findrive-documentos"
                };

                if (dto.ArchivoId.HasValue)
                {
                    var archivo = await ObtenerArchivoAsync(dto.ArchivoId.Value);
                    if (archivo is null)
                        return NotFound(new MensajeDto("El archivo referenciado no existe o fue eliminado."));

                    if (!EsAdministrador && archivo.UsuarioPropietarioId != usuarioId.Value)
                        return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No puede usar un archivo de otro usuario."));

                    AplicarArchivo(documento, archivo);
                    documento.ArchivoId = archivo.Id;
                }
                else
                {
                    AplicarMetadatos(documento, dto.NombreArchivoOriginal, dto.TamanoArchivo, dto.TipoMime,
                        dto.ContenedorAzure, dto.RutaBlobAzure, dto.RutaAzure);
                }

                string? error = ValidarContenido(documento, tipoCampo, requerido.Nombre);
                if (error is not null)
                    return BadRequest(new MensajeDto(error));

                if (documento.Status == EstadoPresente)
                {
                    documento.FechaSubida = DateTime.Now;
                    documento.SubidoPorUsuarioId = usuarioId.Value;
                }

                documento.FechaCreacion = DateTime.Now;
                documento.FechaModificacion = DateTime.Now;
                documento.FechaVencimiento = dto.FechaVencimiento;

                _context.DocumentosTramites.Add(documento);
                await _context.SaveChangesAsync();

                if (documento.ArchivoId.HasValue)
                    await _analisisTramite.AnalizarAsync(documento.IdDocumentoTramites, usuarioId.Value);

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "subio",
                    TipoRecurso = "documento_tramite",
                    RecursoId = documento.IdDocumentoTramites,
                    RecursoNombre = $"{requerido.Nombre} · {carpeta.Nombre}",
                    Modulo = "tramites_notariales",
                    CarpetaId = dto.CarpetaId,
                    Detalles = "Documento de trámite registrado.",
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                var creado = await _context.DocumentosTramites
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == documento.IdDocumentoTramites);

                return CreatedAtAction(nameof(GetPorId), new { id = documento.IdDocumentoTramites }, new
                {
                    message = "Documento de trámite registrado con éxito.",
                    id = documento.IdDocumentoTramites,
                    fechaVencimiento = creado?.FechaVencimiento,
                    diasParaVencer = creado?.FechaVencimiento is DateTime f ? (int)(f.Date - DateTime.Today).TotalDays : (int?)null,
                    vencido = creado?.FechaVencimiento is DateTime v && v.Date < DateTime.Today
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al registrar el documento de trámite.");
                return StatusCode(500, new { message = "Error al registrar el documento de trámite.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/DocumentosTramite/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Actualiza un documento de trámite: estado, valor de texto y metadatos del
        /// archivo. Si el documento pasa a 'present' se registra la fecha de subida y el
        /// usuario que lo entregó. La baja se hace con DELETE.
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Put(int id, [FromBody] DocumentoTramiteActualizarDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var documento = await _context.DocumentosTramites
                    .Include(d => d.Carpeta)
                    .Include(d => d.DocumentoRequerido)
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == id);

                if (documento is null || documento.Eliminada)
                    return NotFound(new MensajeDto("Documento de trámite no encontrado."));

                if (!await PuedeModificarCarpetaAsync(documento.Carpeta, usuarioId.Value))
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este documento: se requiere permiso de modificar."));

                string tipoCampo = (documento.DocumentoRequerido?.TipoCampo ?? TipoCampoArchivo).Trim().ToLower();

                if (dto.Status is not null)
                {
                    string status = dto.Status.Trim().ToLower();
                    if (status != EstadoPresente && status != EstadoPendiente)
                        return BadRequest(new MensajeDto("El estado debe ser 'present' o 'missing'."));

                    documento.Status = status;
                }

                if (dto.ArchivoId.HasValue)
                {
                    if (tipoCampo == TipoCampoTexto)
                        return BadRequest(new MensajeDto("Este requisito se captura como texto; no debe referenciar un archivo."));

                    var archivo = await ObtenerArchivoAsync(dto.ArchivoId.Value);
                    if (archivo is null)
                        return NotFound(new MensajeDto("El archivo referenciado no existe o fue eliminado."));

                    if (!EsAdministrador && archivo.UsuarioPropietarioId != usuarioId.Value)
                        return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No puede usar un archivo de otro usuario."));

                    AplicarArchivo(documento, archivo);
                    documento.ArchivoId = archivo.Id;

                    // Si se adjunta un archivo y no se indicó estado, se marca entregado.
                    if (dto.Status is null)
                        documento.Status = EstadoPresente;
                }
                else
                {
                    AplicarMetadatos(documento, dto.NombreArchivoOriginal, dto.TamanoArchivo, dto.TipoMime,
                        dto.ContenedorAzure, dto.RutaBlobAzure, dto.RutaAzure);
                }

                if (dto.ValorTexto is not null && tipoCampo == TipoCampoTexto)
                    documento.ValorTexto = string.IsNullOrWhiteSpace(dto.ValorTexto) ? null : dto.ValorTexto.Trim();

                if (dto.FechaVencimiento.HasValue)
                    documento.FechaVencimiento = dto.FechaVencimiento;
                else if (dto.ArchivoId.HasValue)
                    // Archivo nuevo: el vencimiento se recalcula con el OCR y la vigencia.
                    documento.FechaVencimiento = null;

                string? error = ValidarContenido(documento, tipoCampo, documento.DocumentoRequerido?.Nombre);
                if (error is not null)
                    return BadRequest(new MensajeDto(error));

                if (documento.Status == EstadoPresente && documento.FechaSubida is null)
                {
                    documento.FechaSubida = DateTime.Now;
                    documento.SubidoPorUsuarioId = usuarioId.Value;
                }

                documento.FechaModificacion = DateTime.Now;
                await _context.SaveChangesAsync();

                if (documento.ArchivoId.HasValue || tipoCampo == TipoCampoTexto)
                    await _analisisTramite.AnalizarAsync(documento.IdDocumentoTramites, usuarioId.Value);

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "modifico",
                    TipoRecurso = "documento_tramite",
                    RecursoId = documento.IdDocumentoTramites,
                    RecursoNombre = $"{documento.DocumentoRequerido?.Nombre ?? "Documento"} · {documento.Carpeta?.Nombre ?? "Expediente"}",
                    Modulo = "tramites_notariales",
                    CarpetaId = documento.CarpetaId,
                    Detalles = "Documento de trámite actualizado.",
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                var actualizado = await _context.DocumentosTramites
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == id);

                return Ok(new
                {
                    message = "Documento de trámite actualizado correctamente.",
                    id,
                    fechaVencimiento = actualizado?.FechaVencimiento,
                    diasParaVencer = actualizado?.FechaVencimiento is DateTime f ? (int)(f.Date - DateTime.Today).TotalDays : (int?)null,
                    vencido = actualizado?.FechaVencimiento is DateTime v && v.Date < DateTime.Today
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el documento de trámite {Id}", id);
                return StatusCode(500, new { message = "Error al actualizar el documento de trámite.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/DocumentosTramite/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Marca el documento como eliminado (bandera 'eliminada'), conservando el
        /// histórico del trámite.
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var documento = await _context.DocumentosTramites
                    .Include(d => d.Carpeta)
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == id);

                if (documento is null || documento.Eliminada)
                    return NotFound(new MensajeDto("Documento de trámite no encontrado."));

                if (!await PuedeEliminarCarpetaAsync(documento.Carpeta, usuarioId.Value))
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este documento: se requiere permiso de eliminar."));

                documento.Eliminada = true;
                documento.FechaModificacion = DateTime.Now;
                await _context.SaveChangesAsync();

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "elimino",
                    TipoRecurso = "documento_tramite",
                    RecursoId = documento.IdDocumentoTramites,
                    RecursoNombre = $"{documento.NombreArchivoOriginal ?? "Documento"} · {documento.Carpeta?.Nombre ?? "Expediente"}",
                    Modulo = "tramites_notariales",
                    CarpetaId = documento.CarpetaId,
                    Detalles = "Documento de trámite dado de baja.",
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                return Ok(new MensajeDto("Documento de trámite eliminado correctamente."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el documento de trámite {Id}", id);
                return StatusCode(500, new { message = "Error al eliminar el documento de trámite.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // Auxiliares
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>True si el usuario es administrador, dueño o se la compartieron con permiso de ver.</summary>
        private async Task<bool> PuedeVerCarpetaAsync(Carpeta? carpeta, int usuarioId)
        {
            if (carpeta is null) return false;
            if (EsAdministrador || carpeta.UsuarioPropietarioId == usuarioId) return true;
            var acceso = await new AccesoRecurso(_context).ObtenerCarpetaAsync(carpeta.Id, usuarioId);
            return acceso is not null && acceso.PuedeVer;
        }

        /// <summary>
        /// True si el usuario es administrador, dueño de la carpeta o se la compartieron
        /// con permiso efectivo de modificar (ACL: compartición ∩ nivel ∩ rol).
        /// </summary>
        private async Task<bool> PuedeModificarCarpetaAsync(Carpeta? carpeta, int usuarioId)
        {
            if (carpeta is null) return false;
            if (EsAdministrador || carpeta.UsuarioPropietarioId == usuarioId) return true;
            var acceso = await new AccesoRecurso(_context).ObtenerCarpetaAsync(carpeta.Id, usuarioId);
            return acceso is not null && acceso.PuedeEditar;
        }

        /// <summary>Igual que <see cref="PuedeModificarCarpetaAsync"/>, con permiso de eliminar.</summary>
        private async Task<bool> PuedeEliminarCarpetaAsync(Carpeta? carpeta, int usuarioId)
        {
            if (carpeta is null) return false;
            if (EsAdministrador || carpeta.UsuarioPropietarioId == usuarioId) return true;
            var acceso = await new AccesoRecurso(_context).ObtenerCarpetaAsync(carpeta.Id, usuarioId);
            return acceso is not null && acceso.PuedeEliminar;
        }

        /// <summary>Busca un archivo vigente (no eliminado) por su id.</summary>
        private async Task<Archivo?> ObtenerArchivoAsync(int archivoId)
        {
            return await _context.Archivos
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == archivoId && !a.Eliminada);
        }

        /// <summary>Copia los metadatos del archivo de Mis Archivos al documento de trámite.</summary>
        private static void AplicarArchivo(DocumentoTramite documento, Archivo archivo)
        {
            documento.NombreArchivoOriginal = archivo.Nombre;
            documento.TamanoArchivo = archivo.Tamano;
            documento.TipoMime = InferirTipoMime(archivo.Extension);
            documento.ContenedorAzure = string.IsNullOrWhiteSpace(archivo.ContenedorAzure)
                ? "findrive-documentos"
                : archivo.ContenedorAzure;
            documento.RutaBlobAzure = archivo.NombreBlobAzure;
            documento.RutaAzure = archivo.RutaAzure;
        }

        /// <summary>Aplica los metadatos de archivo enviados directamente en el cuerpo.</summary>
        private static void AplicarMetadatos(
            DocumentoTramite documento,
            string? nombreArchivoOriginal,
            long? tamanoArchivo,
            string? tipoMime,
            string? contenedorAzure,
            string? rutaBlobAzure,
            string? rutaAzure)
        {
            if (nombreArchivoOriginal is not null)
                documento.NombreArchivoOriginal = string.IsNullOrWhiteSpace(nombreArchivoOriginal) ? null : nombreArchivoOriginal.Trim();

            if (tamanoArchivo.HasValue)
                documento.TamanoArchivo = tamanoArchivo.Value < 0 ? 0 : tamanoArchivo.Value;

            if (tipoMime is not null)
                documento.TipoMime = string.IsNullOrWhiteSpace(tipoMime) ? null : tipoMime.Trim();

            if (contenedorAzure is not null && !string.IsNullOrWhiteSpace(contenedorAzure))
                documento.ContenedorAzure = contenedorAzure.Trim();

            if (rutaBlobAzure is not null)
                documento.RutaBlobAzure = string.IsNullOrWhiteSpace(rutaBlobAzure) ? null : rutaBlobAzure.Trim();

            if (rutaAzure is not null)
                documento.RutaAzure = string.IsNullOrWhiteSpace(rutaAzure) ? null : rutaAzure.Trim();
        }

        /// <summary>
        /// Valida que un documento marcado como 'present' tenga la información que exige
        /// su tipo de campo. Devuelve null cuando es válido.
        /// </summary>
        private static string? ValidarContenido(DocumentoTramite documento, string tipoCampo, string? nombreRequisito = null)
        {
            if (documento.Status != EstadoPresente)
                return null;

            if (tipoCampo == TipoCampoTexto && string.IsNullOrWhiteSpace(documento.ValorTexto))
                return "El documento es de tipo texto: debe capturar el valor antes de marcarlo como entregado.";

            if (tipoCampo == TipoCampoTexto)
            {
                string errorFormato = ValidarFormatoTexto(nombreRequisito, documento.ValorTexto);
                if (errorFormato is not null)
                    return errorFormato;
            }

            if (tipoCampo != TipoCampoTexto &&
                string.IsNullOrWhiteSpace(documento.RutaAzure) &&
                string.IsNullOrWhiteSpace(documento.NombreArchivoOriginal))
            {
                return "El documento es de tipo archivo: debe adjuntar un archivo antes de marcarlo como entregado.";
            }

            return null;
        }

        /// <summary>
        /// Reglas de captura de los datos de texto del expediente: el teléfono se
        /// guarda con exactamente 10 dígitos y el correo debe tener formato válido.
        /// </summary>
        private static string? ValidarFormatoTexto(string? nombreRequisito, string? valor)
        {
            string nombre = (nombreRequisito ?? string.Empty).ToLowerInvariant();
            string texto = (valor ?? string.Empty).Trim();

            if (nombre.Contains("tel"))
            {
                string digitos = new string(texto.Where(char.IsDigit).ToArray());
                if (digitos.Length != 10)
                    return "El teléfono debe tener exactamente 10 dígitos (solo números).";
            }

            if (nombre.Contains("correo") || nombre.Contains("email"))
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(texto, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return "El correo electrónico no tiene un formato válido.";
            }

            return null;
        }

        /// <summary>Proyección de respuesta con datos de la carpeta y del catálogo.</summary>
        private static DocumentoTramiteRespuestaDto MapearDocumento(DocumentoTramite d) => new()
        {
            IdDocumentoTramites = d.IdDocumentoTramites,
            CarpetaId = d.CarpetaId,
            NombreCarpeta = d.Carpeta?.Nombre,
            TipoPersona = d.Carpeta?.TipoPersona,
            DocumentoRequeridoId = d.DocumentoRequeridoId,
            NombreDocumentoRequerido = d.DocumentoRequerido?.Nombre,
            TipoCampo = d.DocumentoRequerido?.TipoCampo,
            Status = d.Status,
            ValorTexto = d.ValorTexto,
            NombreArchivoOriginal = d.NombreArchivoOriginal,
            TamanoArchivo = d.TamanoArchivo,
            TipoMime = d.TipoMime,
            ContenedorAzure = d.ContenedorAzure,
            RutaBlobAzure = d.RutaBlobAzure,
            RutaAzure = d.RutaAzure,
            Eliminada = d.Eliminada,
            FechaSubida = d.FechaSubida,
            SubidoPorUsuarioId = d.SubidoPorUsuarioId,
            NombreSubidoPor = d.SubidoPorUsuario?.NombreCompleto,
            ArchivoId = d.ArchivoId,
            FechaVencimiento = d.FechaVencimiento,
            EstadoValidacion = d.EstadoValidacion,
            ResultadoAnalisis = d.ResultadoAnalisis,
            AnalizadoEn = d.AnalizadoEn,
            NombreAnalizadoPor = d.AnalizadoPorUsuario?.NombreCompleto,
            HashArchivo = d.HashArchivo,
            DiasParaVencer = d.FechaVencimiento is DateTime f ? (int)(f.Date - DateTime.Today).TotalDays : null,
            FechaCreacion = d.FechaCreacion,
            FechaModificacion = d.FechaModificacion
        };

        /// <summary>Deduce el tipo MIME a partir de la extensión del archivo.</summary>
        private static string InferirTipoMime(string? extension)
        {
            return extension?.Trim().TrimStart('.').ToLowerInvariant() switch
            {
                "pdf" => "application/pdf",
                "jpg" or "jpeg" => "image/jpeg",
                "png" => "image/png",
                "gif" => "image/gif",
                "webp" => "image/webp",
                "doc" => "application/msword",
                "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "xls" => "application/vnd.ms-excel",
                "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "txt" => "text/plain",
                "xml" => "application/xml",
                "zip" => "application/zip",
                _ => "application/octet-stream"
            };
        }
    }
}
