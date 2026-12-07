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
    /// Vista central de Trámites Notariales: el módulo que concentra el control de
    /// expedientes, faltantes, vencimientos y accesos.
    ///
    /// - Resumen: tarjetas por expediente con completitud, faltantes y vencimientos.
    /// - Expediente: catálogo de requisitos contra lo realmente registrado.
    /// - Análisis: valida el binario, detecta duplicados y sugiere vencimiento.
    /// - Vencimientos: documentos vencidos o por vencer en los próximos N días.
    /// - Acceso: comparte el expediente con otro usuario y avisa por los canales.
    ///
    /// Un usuario ve los expedientes de los que es propietario o que le compartieron
    /// (compartición vigente); los administradores ven todos.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Trámites notariales")]
    [Authorize]
    [RequiereModulo("tramites-notariales")]
    public class TramitesController : ControllerBase
    {
        private const string Modulo = "tramites_notariales";

        private readonly ApplicationDbContext _context;
        private readonly TramiteAnalisisService _analisis;
        private readonly NotificacionEventoService _eventos;
        private readonly ILogger<TramitesController> _logger;

        public TramitesController(
            ApplicationDbContext context,
            TramiteAnalisisService analisis,
            NotificacionEventoService eventos,
            ILogger<TramitesController> logger)
        {
            _context = context;
            _analisis = analisis;
            _eventos = eventos;
            _logger = logger;
        }

        private int? UsuarioId => JwtServices.ObtenerUsuarioId(User);

        private bool EsAdministrador =>
            User.FindAll(ClaimTypes.Role).Any(r => r.Value.Contains("admin", StringComparison.OrdinalIgnoreCase));

        // ═══════════════════════════════════════════════════════════════════════════
        // GET api/Tramites/resumen
        // ═══════════════════════════════════════════════════════════════════════════

        [HttpGet("resumen")]
        public async Task<IActionResult> Resumen()
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                var carpetas = await ObtenerCarpetasAccesiblesAsync(usuarioId.Value);
                var resumen = new ResumenTramitesDto();

                foreach (var carpeta in carpetas)
                {
                    var exp = await ConstruirExpedienteAsync(carpeta);
                    resumen.Expedientes++;
                    resumen.TotalRequisitos += exp.TotalRequisitos;
                    resumen.Presentes += exp.Presentes;
                    resumen.DocumentosVencidos += exp.Vencidos;
                    resumen.DocumentosPorVencer += exp.PorVencer;
                    resumen.DocumentosObservados += exp.Observados;
                    if (exp.Faltantes == 0) resumen.Completos++; else resumen.ConFaltantes++;

                    resumen.ExpedientesDetalle.Add(new ResumenExpedienteDto
                    {
                        CarpetaId = exp.CarpetaId,
                        Nombre = exp.Nombre,
                        TipoPersona = exp.TipoPersona,
                        TotalRequisitos = exp.TotalRequisitos,
                        Presentes = exp.Presentes,
                        Faltantes = exp.Faltantes,
                        Observados = exp.Observados,
                        Vencidos = exp.Vencidos,
                        PorVencer = exp.PorVencer,
                        Completitud = exp.Completitud,
                        ProximoVencimiento = exp.ProximoVencimiento,
                        Propietario = carpeta.UsuarioPropietario?.NombreCompleto
                    });
                }

                return Ok(resumen);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al calcular el resumen de trámites.");
                return StatusCode(500, new { message = "Error al calcular el resumen de trámites.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // GET api/Tramites/expediente/{carpetaId}
        // ═══════════════════════════════════════════════════════════════════════════

        [HttpGet("expediente/{carpetaId:int}")]
        public async Task<IActionResult> Expediente(int carpetaId)
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                var carpeta = await ObtenerCarpetaAccesibleAsync(carpetaId, usuarioId.Value);
                if (carpeta is null)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este expediente."));

                return Ok(await ConstruirExpedienteAsync(carpeta));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar el expediente {CarpetaId}", carpetaId);
                return StatusCode(500, new { message = "Error al consultar el expediente.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // POST api/Tramites/expediente/{carpetaId}/analizar
        // ═══════════════════════════════════════════════════════════════════════════

        /// <summary>Analiza todos los documentos del expediente y devuelve el conteo por estado.</summary>
        [HttpPost("expediente/{carpetaId:int}/analizar")]
        public async Task<IActionResult> AnalizarExpediente(int carpetaId)
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                var carpeta = await ObtenerCarpetaAccesibleAsync(carpetaId, usuarioId.Value);
                if (carpeta is null)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este expediente."));

                var documentos = await _context.DocumentosTramites
                    .Where(d => d.CarpetaId == carpetaId && !d.Eliminada)
                    .Select(d => d.IdDocumentoTramites)
                    .ToListAsync();

                int validos = 0, observados = 0, rechazados = 0;
                foreach (int id in documentos)
                {
                    var resultado = await _analisis.AnalizarAsync(id, usuarioId.Value);
                    if (resultado is null) continue;
                    switch (resultado.Estado)
                    {
                        case "valido": validos++; break;
                        case "observado": observados++; break;
                        default: rechazados++; break;
                    }
                }

                var expediente = await ConstruirExpedienteAsync(carpeta);

                return Ok(new
                {
                    message = "Expediente analizado.",
                    analizados = documentos.Count,
                    validos,
                    observados,
                    rechazados,
                    expediente
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al analizar el expediente {CarpetaId}", carpetaId);
                return StatusCode(500, new { message = "Error al analizar el expediente.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // POST api/Tramites/documento/{id}/analizar
        // ═══════════════════════════════════════════════════════════════════════════

        [HttpPost("documento/{id:int}/analizar")]
        public async Task<IActionResult> AnalizarDocumento(int id)
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                var documento = await _context.DocumentosTramites.AsNoTracking()
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == id && !d.Eliminada);
                if (documento is null) return NotFound(new MensajeDto("Documento de trámite no encontrado."));

                var carpeta = await ObtenerCarpetaAccesibleAsync(documento.CarpetaId, usuarioId.Value);
                if (carpeta is null)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este documento."));

                var resultado = await _analisis.AnalizarAsync(id, usuarioId.Value);
                return resultado is null
                    ? NotFound(new MensajeDto("Documento de trámite no encontrado."))
                    : Ok(resultado);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al analizar el documento {Id}", id);
                return StatusCode(500, new { message = "Error al analizar el documento.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // POST api/Tramites/documento/{id}/validar
        // ═══════════════════════════════════════════════════════════════════════════

        /// <summary>Validación manual del responsable del expediente (aprobar u observar).</summary>
        [HttpPost("documento/{id:int}/validar")]
        public async Task<IActionResult> ValidarDocumento(int id, [FromBody] ValidarDocumentoDto dto)
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                string estado = (dto.Estado ?? string.Empty).Trim().ToLowerInvariant();
                if (estado is not ("valido" or "observado" or "rechazado"))
                    return BadRequest(new MensajeDto("El estado debe ser 'valido', 'observado' o 'rechazado'."));

                var documento = await _context.DocumentosTramites
                    .Include(d => d.DocumentoRequerido)
                    .Include(d => d.Carpeta)
                    .FirstOrDefaultAsync(d => d.IdDocumentoTramites == id && !d.Eliminada);
                if (documento is null) return NotFound(new MensajeDto("Documento de trámite no encontrado."));

                var carpeta = await ObtenerCarpetaAccesibleAsync(documento.CarpetaId, usuarioId.Value);
                if (carpeta is null)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este documento."));

                documento.EstadoValidacion = estado;
                documento.AnalizadoEn = DateTime.Now;
                documento.AnalizadoPorUsuarioId = usuarioId.Value;
                documento.FechaModificacion = DateTime.Now;

                string nota = $"Validación manual ({estado})" +
                              (string.IsNullOrWhiteSpace(dto.Comentario) ? "." : $": {dto.Comentario.Trim()}");
                string previo = documento.ResultadoAnalisis ?? string.Empty;
                string texto = string.IsNullOrWhiteSpace(previo) ? nota : $"{previo} · {nota}";
                documento.ResultadoAnalisis = texto.Length <= 2000 ? texto : texto[..2000];

                await _context.SaveChangesAsync();

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "valido",
                    TipoRecurso = "documento_tramite",
                    RecursoId = documento.IdDocumentoTramites,
                    RecursoNombre = $"{documento.DocumentoRequerido?.Nombre ?? "Documento"} · {documento.Carpeta?.Nombre ?? "Expediente"}",
                    Modulo = Modulo,
                    CarpetaId = documento.CarpetaId,
                    Detalles = nota,
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                return Ok(new MensajeDto($"Documento marcado como {estado}."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al validar el documento {Id}", id);
                return StatusCode(500, new { message = "Error al validar el documento.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // GET api/Tramites/vencimientos?dias=30
        // ═══════════════════════════════════════════════════════════════════════════

        [HttpGet("vencimientos")]
        public async Task<IActionResult> Vencimientos([FromQuery] int dias = 30)
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                if (dias < 0) dias = 0;
                var limite = DateTime.Today.AddDays(dias);
                var carpetas = await ObtenerCarpetasAccesiblesAsync(usuarioId.Value);
                var ids = carpetas.Select(c => c.Id).ToList();

                var documentos = await _context.DocumentosTramites.AsNoTracking()
                    .Include(d => d.DocumentoRequerido)
                    .Include(d => d.Carpeta)
                    .Where(d => ids.Contains(d.CarpetaId) && !d.Eliminada && d.FechaVencimiento != null && d.FechaVencimiento <= limite)
                    .OrderBy(d => d.FechaVencimiento)
                    .ToListAsync();

                var filas = documentos.Select(d => new
                {
                    documentoId = d.IdDocumentoTramites,
                    carpetaId = d.CarpetaId,
                    expediente = d.Carpeta?.Nombre,
                    requisito = d.DocumentoRequerido?.Nombre,
                    nombreArchivo = d.NombreArchivoOriginal,
                    fechaVencimiento = d.FechaVencimiento,
                    diasParaVencer = (int)(d.FechaVencimiento!.Value.Date - DateTime.Today).TotalDays,
                    vencido = d.FechaVencimiento!.Value.Date < DateTime.Today,
                    estadoValidacion = d.EstadoValidacion
                }).ToList();

                return Ok(filas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar vencimientos.");
                return StatusCode(500, new { message = "Error al consultar vencimientos.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // POST api/Tramites/expediente/{carpetaId}/acceso
        // ═══════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Comparte el expediente con otro usuario. El acceso queda limitado a esa
        /// carpeta (no a todo el módulo) y se avisa al destinatario por los canales.
        /// </summary>
        [HttpPost("expediente/{carpetaId:int}/acceso")]
        public async Task<IActionResult> Compartir(int carpetaId, [FromBody] AccesoExpedienteDto dto)
        {
            try
            {
                int? usuarioId = UsuarioId;
                if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

                if (dto.UsuarioId == usuarioId.Value)
                    return BadRequest(new MensajeDto("No puede compartir el expediente con usted mismo."));

                string? nivel = PermisosRecurso.Normalizar(dto.Permiso ?? PermisosRecurso.Leer);
                if (nivel is null)
                    return BadRequest(new MensajeDto("El permiso debe ser ver, leer, editar o compartir."));

                var carpeta = await ObtenerCarpetaAccesibleAsync(carpetaId, usuarioId.Value);
                if (carpeta is null)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No tiene acceso a este expediente."));

                var destino = await _context.Usuarios.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.IdUsuario == dto.UsuarioId && u.Activo && !u.Bloqueado);
                if (destino is null)
                    return NotFound(new MensajeDto("El usuario destinatario no existe o está inactivo."));

                if (dto.DiasExpiracion is int dias && dias <= 0)
                    return BadRequest(new MensajeDto("Los días de expiración deben ser mayores que cero."));

                DateTime? expiracion = dto.DiasExpiracion is int d ? DateTime.Now.AddDays(d) : null;

                var comparticion = await _context.Comparticiones
                    .FirstOrDefaultAsync(c => c.TipoRecurso == "carpeta"
                                              && c.RecursoCarpetaId == carpetaId
                                              && c.UsuarioDestinoId == dto.UsuarioId
                                              && c.Activo);

                if (comparticion is null)
                {
                    comparticion = new Comparticion
                    {
                        TipoRecurso = "carpeta",
                        RecursoCarpetaId = carpetaId,
                        UsuarioOrigenId = usuarioId.Value,
                        UsuarioDestinoId = dto.UsuarioId,
                        ModuloOrigen = Modulo,
                        FechaComparticion = DateTime.Now,
                        FechaModificacion = DateTime.Now
                    };
                    _context.Comparticiones.Add(comparticion);
                }

                PermisosRecurso.Aplicar(comparticion, nivel);
                comparticion.FechaExpiracion = expiracion;
                comparticion.FechaModificacion = DateTime.Now;
                await _context.SaveChangesAsync();

                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = usuarioId.Value,
                    Accion = "compartio",
                    TipoRecurso = "carpeta",
                    RecursoId = carpetaId,
                    RecursoNombre = carpeta.Nombre,
                    Modulo = Modulo,
                    CarpetaId = carpetaId,
                    Detalles = $"Acceso «{nivel}» para {destino.NombreCompleto}." +
                               (expiracion is null ? string.Empty : $" Vence el {expiracion:dd/MM/yyyy}."),
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    DifusionGeneral = true
                });

                return Ok(new
                {
                    message = $"Expediente compartido con {destino.NombreCompleto} ({nivel}).",
                    comparticionId = comparticion.Id,
                    fechaExpiracion = expiracion
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al compartir el expediente {CarpetaId}", carpetaId);
                return StatusCode(500, new { message = "Error al compartir el expediente.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════
        // Auxiliares
        // ═══════════════════════════════════════════════════════════════════════════

        private async Task<List<Carpeta>> ObtenerCarpetasAccesiblesAsync(int usuarioId)
        {
            var query = _context.Carpetas.AsNoTracking()
                .Include(c => c.UsuarioPropietario)
                .Where(c => !c.Eliminada
                            && c.Activo
                            && c.ModuloOrigen == Modulo
                            && c.CarpetaPadreId == null);

            if (EsAdministrador) return await query.ToListAsync();

            var ahora = DateTime.Now;
            var compartidas = _context.Comparticiones.AsNoTracking()
                .Where(c => c.Activo
                            && c.TipoRecurso == "carpeta"
                            && c.RecursoCarpetaId != null
                            && c.UsuarioDestinoId == usuarioId
                            && (c.FechaExpiracion == null || c.FechaExpiracion > ahora))
                .Select(c => c.RecursoCarpetaId!.Value);

            return await query
                .Where(c => c.UsuarioPropietarioId == usuarioId || compartidas.Contains(c.Id))
                .ToListAsync();
        }

        private async Task<Carpeta?> ObtenerCarpetaAccesibleAsync(int carpetaId, int usuarioId)
        {
            var carpeta = await _context.Carpetas.AsNoTracking()
                .Include(c => c.UsuarioPropietario)
                .FirstOrDefaultAsync(c => c.Id == carpetaId && !c.Eliminada && c.Activo);
            if (carpeta is null) return null;
            if (EsAdministrador || carpeta.UsuarioPropietarioId == usuarioId) return carpeta;

            var ahora = DateTime.Now;
            bool compartida = await _context.Comparticiones.AsNoTracking()
                .AnyAsync(c => c.Activo
                               && c.TipoRecurso == "carpeta"
                               && c.RecursoCarpetaId == carpetaId
                               && c.UsuarioDestinoId == usuarioId
                               && (c.FechaExpiracion == null || c.FechaExpiracion > ahora));
            return compartida ? carpeta : null;
        }

        private async Task<ExpedienteDto> ConstruirExpedienteAsync(Carpeta carpeta)
        {
            string tipoPersona = (carpeta.TipoPersona ?? "moral").Trim().ToLowerInvariant();

            var requeridos = await _context.DocumentosRequeridosCatalogo.AsNoTracking()
                .Where(d => d.Activo && d.TipoPersona.ToLower() == tipoPersona)
                .OrderBy(d => d.Orden)
                .ToListAsync();

            var documentos = await _context.DocumentosTramites.AsNoTracking()
                .Include(d => d.DocumentoRequerido)
                .Include(d => d.SubidoPorUsuario)
                .Where(d => d.CarpetaId == carpeta.Id && !d.Eliminada)
                .ToListAsync();

            var expediente = new ExpedienteDto
            {
                CarpetaId = carpeta.Id,
                Nombre = carpeta.Nombre,
                TipoPersona = carpeta.TipoPersona
            };

            foreach (var requerido in requeridos)
            {
                var documento = documentos.FirstOrDefault(d => d.DocumentoRequeridoId == requerido.IdDocumentosRequeridos);
                int? dias = documento?.FechaVencimiento is DateTime f ? (int)(f.Date - DateTime.Today).TotalDays : null;

                string estado;
                if (documento is null || documento.Status != "present")
                    estado = "faltante";
                else if (dias < 0)
                    estado = "vencido";
                else if (dias <= 30)
                    estado = "por_vencer";
                else if (documento.EstadoValidacion is "observado" or "rechazado")
                    estado = "observado";
                else
                    estado = "presente";

                expediente.Requisitos.Add(new RequisitoExpedienteDto
                {
                    DocumentoRequeridoId = requerido.IdDocumentosRequeridos,
                    Nombre = requerido.Nombre,
                    TipoCampo = requerido.TipoCampo,
                    Placeholder = requerido.Placeholder,
                    Orden = requerido.Orden,
                    Obligatorio = requerido.Obligatorio,
                    VigenciaDias = requerido.VigenciaDias,
                    DocumentoId = documento?.IdDocumentoTramites,
                    Estado = estado,
                    EstadoValidacion = documento?.EstadoValidacion ?? "sin_analizar",
                    ResultadoAnalisis = documento?.ResultadoAnalisis,
                    NombreArchivo = documento?.NombreArchivoOriginal,
                    TamanoArchivo = documento?.TamanoArchivo,
                    ValorTexto = documento?.ValorTexto,
                    FechaSubida = documento?.FechaSubida,
                    SubidoPor = documento?.SubidoPorUsuario?.NombreCompleto,
                    FechaVencimiento = documento?.FechaVencimiento,
                    DiasParaVencer = dias
                });

                if (requerido.Obligatorio) expediente.TotalRequisitos++;
                if (estado == "faltante") { if (requerido.Obligatorio) expediente.Faltantes++; }
                else
                {
                    expediente.Presentes++;
                    if (estado == "vencido") expediente.Vencidos++;
                    if (estado == "por_vencer") expediente.PorVencer++;
                    // Un documento vencido también puede estar observado: se cuentan aparte.
                    if (documento?.EstadoValidacion is "observado" or "rechazado") expediente.Observados++;
                }

                if (documento?.FechaVencimiento is DateTime fecha &&
                    (expediente.ProximoVencimiento is null || fecha < expediente.ProximoVencimiento))
                    expediente.ProximoVencimiento = fecha;
            }

            expediente.Completitud = expediente.TotalRequisitos == 0
                ? 0
                : (int)Math.Round((expediente.TotalRequisitos - expediente.Faltantes) * 100.0 / expediente.TotalRequisitos);

            return expediente;
        }
    }

    /// <summary>Validación manual de un documento.</summary>
    public class ValidarDocumentoDto
    {
        public string? Estado { get; set; }
        public string? Comentario { get; set; }
    }

    /// <summary>Acceso de un usuario a un expediente.</summary>
    public class AccesoExpedienteDto
    {
        public int UsuarioId { get; set; }
        public string? Permiso { get; set; }
        public int? DiasExpiracion { get; set; }
    }
}
