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
    /// Notificaciones del sistema.
    ///
    /// Modelo de datos: cada notificación (notificaciones) se crea una sola vez y se
    /// reparte a cada destinatario con una fila en notificaciones_usuario, que es la que
    /// guarda el estado de lectura. Así una notificación enviada a varios usuarios no
    /// duplica el mensaje y cada persona marca la suya como leída por separado.
    ///
    /// El remitente siempre se toma del token JWT; nunca del cuerpo de la petición.
    /// No hay proveedor externo de email/WhatsApp/push configurado: el estado 'enviada'
    /// significa que la notificación ya quedó en la bandeja de los destinatarios.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Notificaciones")]
    [Authorize]
    public class NotificacionesController : ControllerBase
    {
        private static readonly string[] TiposValidos = { "app", "email", "whatsapp", "webpush" };
        private static readonly string[] DestinatariosValidos = { "todos", "especifico", "externo", "grupo_whatsapp", "suscritos_push" };

        private readonly ApplicationDbContext _context;
        private readonly ILogger<NotificacionesController> _logger;
        private readonly EmailSmtpService _email;
        private readonly IConfiguration _configuration;

        public NotificacionesController(ApplicationDbContext context, ILogger<NotificacionesController> logger, EmailSmtpService email, IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _email = email;
            _configuration = configuration;
        }

        /// <summary>Id del usuario autenticado tomado del claim NameIdentifier.</summary>
        private int? UsuarioActualId => JwtServices.ObtenerUsuarioId(User);

        /// <summary>
        /// Un usuario se considera administrador cuando alguno de sus roles contiene
        /// la palabra "admin" (por ejemplo "Administrador" o "SuperAdministrador").
        /// </summary>
        private bool EsAdministrador =>
            User.FindAll(ClaimTypes.Role).Any(r => r.Value.Contains("admin", StringComparison.OrdinalIgnoreCase));

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Notificaciones (bandeja del usuario autenticado)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Devuelve las notificaciones del usuario autenticado, con filtro opcional por
        /// estado de lectura, tipo y estado de envío. Solo se ven filas propias.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<NotificacionRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<NotificacionRespuestaDto>>> Get(
            [FromQuery] bool? leida,
            [FromQuery] string? tipo,
            [FromQuery] string? estado,
            [FromQuery] int? limite)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var query = _context.NotificacionesUsuario
                    .AsNoTracking()
                    .Where(nu => nu.UsuarioId == usuarioId.Value);

                if (leida.HasValue)
                    query = query.Where(nu => nu.Leida == leida.Value);

                if (!string.IsNullOrWhiteSpace(tipo))
                {
                    string tipoFiltro = tipo.Trim().ToLower();
                    query = query.Where(nu => nu.Notificacion != null && nu.Notificacion.Tipo.ToLower() == tipoFiltro);
                }

                if (!string.IsNullOrWhiteSpace(estado))
                {
                    string estadoFiltro = estado.Trim().ToLower();
                    query = query.Where(nu => nu.Notificacion != null && nu.Notificacion.Estado.ToLower() == estadoFiltro);
                }

                var lista = await query
                    .OrderByDescending(nu => nu.Notificacion!.FechaEnvio)
                    .ThenByDescending(nu => nu.IdNotificacionesUsuario)
                    .Take(Math.Clamp(limite ?? 200, 1, 500))
                    .Select(nu => new NotificacionRespuestaDto
                    {
                        IdNotificaciones = nu.NotificacionId,
                        Tipo = nu.Notificacion!.Tipo,
                        Canal = nu.Notificacion.Canal,
                        UsuarioRemitenteId = nu.Notificacion.UsuarioRemitenteId,
                        NombreRemitente = nu.Notificacion.UsuarioRemitente != null
                            ? nu.Notificacion.UsuarioRemitente.NombreCompleto
                            : null,
                        DestinatarioTipo = nu.Notificacion.DestinatarioTipo,
                        DestinatarioUsuarioId = nu.Notificacion.DestinatarioUsuarioId,
                        DestinatarioEmail = nu.Notificacion.DestinatarioEmail,
                        DestinatarioTelefono = nu.Notificacion.DestinatarioTelefono,
                        Titulo = nu.Notificacion.Titulo,
                        Mensaje = nu.Notificacion.Mensaje,
                        Estado = nu.Notificacion.Estado,
                        FechaEnvio = nu.Notificacion.FechaEnvio,
                        Leida = nu.Leida,
                        FechaLectura = nu.FechaLectura,
                        IdNotificacionesUsuario = nu.IdNotificacionesUsuario
                    })
                    .ToListAsync();

                return Ok(lista);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener las notificaciones del usuario.");
                return StatusCode(500, new { message = "Error interno al obtener las notificaciones.", error = ex.Message });
            }
        }

        /// <summary>
        /// Historial global de envíos para administradores: todas las notificaciones
        /// creadas, con su estado, canal y destinatario. No depende de la bandeja.
        /// </summary>
        [HttpGet("enviadas")]
        [ProducesResponseType(typeof(IEnumerable<NotificacionRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetEnviadas([FromQuery] int? limite)
        {
            try
            {
                // Los administradores ven todo; quien tiene el módulo de envío ve el historial
                // de los avisos que él mismo envió.
                bool esAdministrador = await PoliticaAdministrador.EsAdministradorAsync(User, _context);
                bool tieneModulo = User.FindAll("permiso").Any(c => c.Value == "enviar-notificaciones");
                if (!esAdministrador && !tieneModulo)
                    return PoliticaAdministrador.Prohibido("Se requiere el módulo Enviar notificaciones para ver el historial de envíos.");

                int? usuarioId = JwtServices.ObtenerUsuarioId(User);
                var consulta = _context.Notificaciones.AsNoTracking().AsQueryable();
                if (!esAdministrador)
                    consulta = consulta.Where(n => n.UsuarioRemitenteId == usuarioId);

                var lista = await consulta
                    .OrderByDescending(n => n.FechaEnvio)
                    .ThenByDescending(n => n.IdNotificaciones)
                    .Take(Math.Clamp(limite ?? 200, 1, 500))
                    .Select(n => new NotificacionRespuestaDto
                    {
                        IdNotificaciones = n.IdNotificaciones,
                        Tipo = n.Tipo,
                        Canal = n.Canal,
                        UsuarioRemitenteId = n.UsuarioRemitenteId,
                        NombreRemitente = n.UsuarioRemitente != null ? n.UsuarioRemitente.NombreCompleto : null,
                        DestinatarioTipo = n.DestinatarioTipo,
                        DestinatarioUsuarioId = n.DestinatarioUsuarioId,
                        NombreDestinatario = n.DestinatarioUsuario != null ? n.DestinatarioUsuario.NombreCompleto : null,
                        DestinatarioEmail = n.DestinatarioEmail,
                        DestinatarioTelefono = n.DestinatarioTelefono,
                        Titulo = n.Titulo,
                        Mensaje = n.Mensaje,
                        Estado = n.Estado,
                        FechaEnvio = n.FechaEnvio,
                        Leida = true
                    })
                    .ToListAsync();

                return Ok(lista);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el historial de notificaciones enviadas.");
                return StatusCode(500, new { message = "Error interno al obtener el historial.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Notificaciones/5 (detalle)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Devuelve el detalle de una notificación. Un destinatario ve la suya; el
        /// remitente o un administrador pueden consultarla aunque no la hayan recibido.
        /// </summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(NotificacionRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPorId(int id)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var fila = await _context.NotificacionesUsuario
                    .AsNoTracking()
                    .Where(nu => nu.NotificacionId == id && nu.UsuarioId == usuarioId.Value)
                    .Select(nu => new NotificacionRespuestaDto
                    {
                        IdNotificaciones = nu.NotificacionId,
                        Tipo = nu.Notificacion!.Tipo,
                        Canal = nu.Notificacion.Canal,
                        UsuarioRemitenteId = nu.Notificacion.UsuarioRemitenteId,
                        NombreRemitente = nu.Notificacion.UsuarioRemitente != null
                            ? nu.Notificacion.UsuarioRemitente.NombreCompleto
                            : null,
                        DestinatarioTipo = nu.Notificacion.DestinatarioTipo,
                        DestinatarioUsuarioId = nu.Notificacion.DestinatarioUsuarioId,
                        DestinatarioEmail = nu.Notificacion.DestinatarioEmail,
                        DestinatarioTelefono = nu.Notificacion.DestinatarioTelefono,
                        Titulo = nu.Notificacion.Titulo,
                        Mensaje = nu.Notificacion.Mensaje,
                        Estado = nu.Notificacion.Estado,
                        FechaEnvio = nu.Notificacion.FechaEnvio,
                        Leida = nu.Leida,
                        FechaLectura = nu.FechaLectura,
                        IdNotificacionesUsuario = nu.IdNotificacionesUsuario
                    })
                    .FirstOrDefaultAsync();

                if (fila != null)
                    return Ok(fila);

                // No es destinatario: se permite al remitente y a los administradores.
                var notificacion = await _context.Notificaciones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(n => n.IdNotificaciones == id);

                if (notificacion is null)
                    return NotFound(new MensajeDto("Notificación no encontrada."));

                if (!EsAdministrador && notificacion.UsuarioRemitenteId != usuarioId.Value)
                    return NotFound(new MensajeDto("Notificación no encontrada."));

                return Ok(new NotificacionRespuestaDto
                {
                    IdNotificaciones = notificacion.IdNotificaciones,
                    Tipo = notificacion.Tipo,
                    Canal = notificacion.Canal,
                    UsuarioRemitenteId = notificacion.UsuarioRemitenteId,
                    DestinatarioTipo = notificacion.DestinatarioTipo,
                    DestinatarioUsuarioId = notificacion.DestinatarioUsuarioId,
                    DestinatarioEmail = notificacion.DestinatarioEmail,
                    DestinatarioTelefono = notificacion.DestinatarioTelefono,
                    Titulo = notificacion.Titulo,
                    Mensaje = notificacion.Mensaje,
                    Estado = notificacion.Estado,
                    FechaEnvio = notificacion.FechaEnvio,
                    Leida = false
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar la notificación {Id}", id);
                return StatusCode(500, new { message = "Error al consultar la notificación.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Notificaciones (crear y enviar)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Crea una notificación y la reparte a uno o varios usuarios según
        /// DestinatarioTipo: 'especifico', 'todos', 'suscritos_push' o 'grupo_whatsapp'.
        /// </summary>
        [HttpPost]
        [RequiereModulo("enviar-notificaciones")]
        [ProducesResponseType(typeof(NotificacionEnvioRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Post([FromBody] NotificacionCrearDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                string tipo = dto.Tipo.Trim().ToLower();
                if (!TiposValidos.Contains(tipo))
                    return BadRequest(new MensajeDto($"El tipo '{dto.Tipo}' no es válido. Use: {string.Join(", ", TiposValidos)}."));

                string destinatarioTipo = dto.DestinatarioTipo.Trim().ToLower();
                if (!DestinatariosValidos.Contains(destinatarioTipo))
                    return BadRequest(new MensajeDto($"El tipo de destinatario '{dto.DestinatarioTipo}' no es válido. Use: {string.Join(", ", DestinatariosValidos)}."));

                if (string.IsNullOrWhiteSpace(dto.Mensaje))
                    return BadRequest(new MensajeDto("El mensaje es obligatorio."));

                // ── Resolución de destinatarios ────────────────────────────────────
                var destinatarios = new List<int>();

                string? numeroWhatsApp = null;
                switch (destinatarioTipo)
                {
                    case "especifico":
                        var solicitados = (dto.DestinatariosUsuarioIds ?? new List<int>())
                            .Where(id => id > 0)
                            .Distinct()
                            .ToList();

                        if (dto.DestinatarioUsuarioId.HasValue && dto.DestinatarioUsuarioId.Value > 0)
                            solicitados.Add(dto.DestinatarioUsuarioId.Value);

                        destinatarios = solicitados.Distinct().ToList();

                        if (destinatarios.Count == 0)
                            return BadRequest(new MensajeDto("Debe indicar al menos un usuario destinatario."));

                        var activos = await _context.Usuarios
                            .Where(u => destinatarios.Contains(u.IdUsuario) && u.Activo)
                            .Select(u => u.IdUsuario)
                            .ToListAsync();

                        var inexistentes = destinatarios.Except(activos).ToList();
                        if (inexistentes.Count > 0)
                            return BadRequest(new MensajeDto($"Uno o más destinatarios no existen o están inactivos: {string.Join(", ", inexistentes)}."));

                        destinatarios = activos;
                        break;

                    case "todos":
                        destinatarios = await _context.Usuarios
                            .Where(u => u.Activo)
                            .Select(u => u.IdUsuario)
                            .ToListAsync();
                        break;

                    case "suscritos_push":
                        destinatarios = await _context.SuscripcionesPush
                            .Where(s => s.Activo && (s.FechaExpiracion == null || s.FechaExpiracion > DateTime.Now))
                            .Select(s => s.UsuarioId)
                            .Distinct()
                            .ToListAsync();
                        break;

                    case "externo":
                        // Correo externo: cualquier dirección válida; se entrega por SMTP.
                        if (!EmailSmtpService.CorreoValido(dto.DestinatarioEmail))
                            return BadRequest(new MensajeDto("Indique un correo de destino válido (por ejemplo jcastro@moneki.com.mx)."));
                        dto.DestinatarioEmail = dto.DestinatarioEmail!.Trim();
                        break;

                    case "grupo_whatsapp":
                        // Un grupo de WhatsApp no se resuelve a usuarios internos: se exige
                        // el teléfono/identificador del grupo y queda en estado 'pendiente'
                        // porque no hay proveedor de WhatsApp integrado.
                        // Si el formulario no trae número se usa el número principal configurado
                        // (Notificaciones:WhatsApp:NumeroPrincipal). No hay proveedor de WhatsApp Cloud
                        // API integrado: el mensaje queda registrado y el frontend abre WhatsApp con el texto.
                        var numeroBruto = string.IsNullOrWhiteSpace(dto.DestinatarioTelefono)
                            ? _configuration["Notificaciones:WhatsApp:NumeroPrincipal"]
                            : dto.DestinatarioTelefono;
                        numeroWhatsApp = NormalizarTelefono(numeroBruto);
                        if (numeroWhatsApp is null)
                            return BadRequest(new MensajeDto("Indique un número de WhatsApp válido (por ejemplo +52 56 1511 6952)."));
                        dto.DestinatarioTelefono = FormatearTelefono(numeroWhatsApp);
                        break;
                }

                // ── Creación de la notificación y de las filas de bandeja ───────────
                var ahora = DateTime.Now;
                var notificacion = new Notificacion
                {
                    Tipo = tipo,
                    Canal = string.IsNullOrWhiteSpace(dto.Canal) ? tipo : dto.Canal.Trim(),
                    UsuarioRemitenteId = usuarioId.Value,
                    DestinatarioTipo = destinatarioTipo,
                    DestinatarioUsuarioId = destinatarios.Count == 1 ? destinatarios[0] : null,
                    DestinatarioEmail = string.IsNullOrWhiteSpace(dto.DestinatarioEmail) ? null : dto.DestinatarioEmail.Trim(),
                    DestinatarioTelefono = string.IsNullOrWhiteSpace(dto.DestinatarioTelefono) ? null : dto.DestinatarioTelefono.Trim(),
                    Titulo = string.IsNullOrWhiteSpace(dto.Titulo) ? null : dto.Titulo.Trim(),
                    Mensaje = dto.Mensaje.Trim(),
                    Estado = destinatarios.Count > 0 ? "enviada" : "pendiente",
                    FechaEnvio = ahora
                };

                _context.Notificaciones.Add(notificacion);
                await _context.SaveChangesAsync();

                foreach (int destinatario in destinatarios)
                {
                    _context.NotificacionesUsuario.Add(new NotificacionUsuario
                    {
                        NotificacionId = notificacion.IdNotificaciones,
                        UsuarioId = destinatario,
                        Leida = true,
                        FechaCreacion = ahora
                    });
                }

                if (destinatarios.Count > 0)
                    await _context.SaveChangesAsync();

                // ── Entrega real por SMTP cuando el canal es email ───────────────
                string mensajeRespuesta = destinatarios.Count > 0
                    ? "Notificación creada y entregada a la bandeja de los destinatarios."
                    : "Notificación registrada; quedó pendiente porque no tiene destinatarios internos.";

                if (tipo == "email")
                {
                    // Correos a entregar: el externo indicado y/o los de los usuarios internos.
                    var correos = new List<(int? usuarioId, string correo)>();
                    if (!string.IsNullOrWhiteSpace(notificacion.DestinatarioEmail))
                        correos.Add((destinatarios.Count == 1 ? destinatarios[0] : null, notificacion.DestinatarioEmail!));
                    if (destinatarios.Count > 0)
                    {
                        var internos = await _context.Usuarios.AsNoTracking()
                            .Where(u => destinatarios.Contains(u.IdUsuario) && u.CorreoElectronico != null && u.CorreoElectronico != "")
                            .Select(u => new { u.IdUsuario, u.CorreoElectronico })
                            .ToListAsync();
                        foreach (var u in internos)
                            correos.Add((u.IdUsuario, u.CorreoElectronico!));
                    }

                    // Un mismo correo no se envía dos veces (destinatario indicado = correo del usuario).
                    correos = correos
                        .GroupBy(c => c.correo.Trim().ToLowerInvariant())
                        .Select(g => g.OrderByDescending(c => c.usuarioId.HasValue).First())
                        .ToList();
                    int ok = 0, fallos = 0;
                    string? primerError = null;
                    foreach (var (usuarioIdDest, correo) in correos)
                    {
                        var resultado = await _email.EnviarAsync(correo, notificacion.Titulo, notificacion.Mensaje);
                        if (resultado.Exito) ok++; else { fallos++; primerError ??= resultado.Mensaje; }

                        // La tabla de canales exige usuario_id (NOT NULL): los correos a
                        // direcciones externas se reflejan en la notificación misma
                        // (destinatario_email + estado), sin cambiar el esquema.
                        if (usuarioIdDest.HasValue)
                            _context.NotificacionesCanales.Add(new NotificacionCanal
                            {
                            NotificacionId = notificacion.IdNotificaciones,
                            UsuarioId = usuarioIdDest.Value,
                            Canal = "email",
                            Destinatario = correo,
                            Estado = resultado.Exito ? "enviada" : (_email.Configurado ? "error" : "pendiente"),
                            Intentos = _email.Configurado ? 1 : 0,
                            FechaCreacion = ahora,
                            FechaEnvio = resultado.Exito ? DateTime.Now : null
                        });
                    }

                    if (correos.Count > 0)
                    {
                        notificacion.Estado = ok > 0 ? "enviada" : (_email.Configurado ? "error" : "pendiente");
                        await _context.SaveChangesAsync();

                        if (ok > 0)
                            mensajeRespuesta = $"Correo enviado a {string.Join(", ", correos.Select(c => c.correo).Distinct())}." + (fallos > 0 ? $" {fallos} no se pudieron entregar." : "");
                        else
                            mensajeRespuesta = !_email.Configurado
                                ? "El correo quedó registrado, pero no hay servidor SMTP configurado para enviarlo."
                                : $"No fue posible enviar el correo. {primerError}";
                    }

                    if (ok == 0 && _email.Configurado)
                        return StatusCode(StatusCodes.Status502BadGateway, new NotificacionEnvioRespuestaDto
                        {
                            IdNotificaciones = notificacion.IdNotificaciones,
                            Estado = notificacion.Estado,
                            TotalDestinatarios = destinatarios.Count,
                            DestinatariosUsuarioIds = destinatarios,
                            Mensaje = mensajeRespuesta
                        });
                }

                if (numeroWhatsApp is not null)
                    mensajeRespuesta = $"Mensaje de WhatsApp registrado para {FormatearTelefono(numeroWhatsApp)}.";

                return CreatedAtAction(nameof(GetPorId), new { id = notificacion.IdNotificaciones }, new NotificacionEnvioRespuestaDto
                {
                    IdNotificaciones = notificacion.IdNotificaciones,
                    Estado = notificacion.Estado,
                    TotalDestinatarios = destinatarios.Count,
                    DestinatariosUsuarioIds = destinatarios,
                    Mensaje = mensajeRespuesta,
                    NumeroWhatsApp = numeroWhatsApp,
                    UrlWhatsApp = numeroWhatsApp is null
                        ? null
                        : $"https://wa.me/{numeroWhatsApp}?text={Uri.EscapeDataString(notificacion.Mensaje)}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la notificación.");
                return StatusCode(500, new { message = "Error al crear la notificación.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // Utilidades de teléfono para WhatsApp
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Deja solo dígitos, agrega la lada 52 si vienen 10 dígitos y quita el 1 de móvil antiguo (52 1 xxx).</summary>
        private static string? NormalizarTelefono(string? numero)
        {
            if (string.IsNullOrWhiteSpace(numero)) return null;
            var digitos = new string(numero.Where(char.IsDigit).ToArray());
            if (digitos.Length == 10) digitos = "52" + digitos;
            if (digitos.Length == 13 && digitos.StartsWith("521")) digitos = "52" + digitos.Substring(3);
            if (digitos.Length < 11 || digitos.Length > 15) return null;
            return digitos;
        }

        /// <summary>Da formato legible a un número mexicano de 12 dígitos (+52 xx xxxx xxxx).</summary>
        private static string FormatearTelefono(string numero) =>
            numero.StartsWith("52") && numero.Length == 12
                ? $"+{numero.Substring(0, 2)} {numero.Substring(2, 2)} {numero.Substring(4, 4)} {numero.Substring(8, 4)}"
                : "+" + numero;

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Notificaciones/5/leer (marcar como leída)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Marca como leída una notificación. Solo el destinatario puede hacerlo;
        /// si ya estaba leída la operación es idempotente.
        /// </summary>
        [HttpPut("{id:int}/leer")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MarcarLeida(int id)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var fila = await _context.NotificacionesUsuario
                    .FirstOrDefaultAsync(nu => nu.NotificacionId == id && nu.UsuarioId == usuarioId.Value);

                if (fila is null)
                {
                    bool existe = await _context.Notificaciones.AnyAsync(n => n.IdNotificaciones == id);
                    if (!existe)
                        return NotFound(new MensajeDto("Notificación no encontrada."));

                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("Solo el destinatario puede marcar esta notificación como leída."));
                }

                if (!fila.Leida)
                {
                    fila.Leida = true;
                    fila.FechaLectura = DateTime.Now;
                    await _context.SaveChangesAsync();
                }

                return Ok(new MensajeDto("Notificación marcada como leída."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al marcar como leída la notificación {Id}", id);
                return StatusCode(500, new { message = "Error al marcar la notificación.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Notificaciones/leer-todas
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Marca como leídas todas las notificaciones pendientes del usuario autenticado.
        /// </summary>
        [HttpPut("leer-todas")]
        [ProducesResponseType(typeof(NotificacionesLeidasRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> MarcarTodasLeidas()
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var ahora = DateTime.Now;

                int actualizadas = await _context.NotificacionesUsuario
                    .Where(nu => nu.UsuarioId == usuarioId.Value && !nu.Leida)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(nu => nu.Leida, true)
                        .SetProperty(nu => nu.FechaLectura, ahora));

                return Ok(new NotificacionesLeidasRespuestaDto
                {
                    Actualizadas = actualizadas,
                    Mensaje = actualizadas > 0
                        ? $"{actualizadas} notificación(es) marcada(s) como leída(s)."
                        : "No había notificaciones pendientes."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al marcar todas las notificaciones como leídas.");
                return StatusCode(500, new { message = "Error al actualizar las notificaciones.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Notificaciones/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Elimina una notificación. Un destinatario elimina solo su fila de bandeja;
        /// un administrador elimina la notificación completa para todos.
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

                var notificacion = await _context.Notificaciones
                    .Include(n => n.NotificacionesUsuarios)
                    .FirstOrDefaultAsync(n => n.IdNotificaciones == id);

                if (notificacion is null)
                    return NotFound(new MensajeDto("Notificación no encontrada."));

                if (EsAdministrador)
                {
                    _context.NotificacionesUsuario.RemoveRange(notificacion.NotificacionesUsuarios);
                    _context.Notificaciones.Remove(notificacion);
                    await _context.SaveChangesAsync();
                    return Ok(new MensajeDto("Notificación eliminada para todos los destinatarios."));
                }

                var fila = notificacion.NotificacionesUsuarios.FirstOrDefault(nu => nu.UsuarioId == usuarioId.Value);
                if (fila is null)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("Solo un destinatario o un administrador puede eliminar esta notificación."));

                bool quedanOtros = notificacion.NotificacionesUsuarios.Any(nu => nu.IdNotificacionesUsuario != fila.IdNotificacionesUsuario);

                _context.NotificacionesUsuario.Remove(fila);

                // Si era el último destinatario, se limpia también la notificación.
                if (!quedanOtros)
                    _context.Notificaciones.Remove(notificacion);

                await _context.SaveChangesAsync();
                return Ok(new MensajeDto("Notificación eliminada de su bandeja."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar la notificación {Id}", id);
                return StatusCode(500, new { message = "Error al eliminar la notificación.", error = ex.Message });
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // Suscripciones web push
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista las suscripciones push del usuario autenticado. Un administrador puede
        /// pedir todas con ?todos=true.
        /// </summary>
        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Notificaciones/canales (entregas por email, WhatsApp y Web Push)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Entregas de las notificaciones de eventos por canal externo. Los administradores
        /// ven todas; un usuario solo las suyas. El estado 'simulado' indica que no hay
        /// proveedor configurado y que la entrega queda registrada con su destinatario.
        /// </summary>
        [HttpGet("canales")]
        public async Task<IActionResult> GetCanales([FromQuery] int limite = 50)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            bool esAdministrador = User.FindAll(System.Security.Claims.ClaimTypes.Role)
                .Any(r => r.Value.Contains("admin", StringComparison.OrdinalIgnoreCase));

            if (limite < 1) limite = 1;
            if (limite > 200) limite = 200;

            var query = _context.NotificacionesCanales.AsNoTracking()
                .Include(c => c.Usuario)
                .Include(c => c.Notificacion)
                .AsQueryable();

            if (!esAdministrador)
                query = query.Where(c => c.UsuarioId == usuarioId.Value);

            var filas = await query
                .OrderByDescending(c => c.FechaCreacion)
                .Take(limite)
                .Select(c => new
                {
                    id = c.IdNotificacionCanal,
                    notificacionId = c.NotificacionId,
                    mensaje = c.Notificacion != null ? c.Notificacion.Mensaje : null,
                    titulo = c.Notificacion != null ? c.Notificacion.Titulo : null,
                    usuarioId = c.UsuarioId,
                    usuario = c.Usuario != null ? c.Usuario.NombreCompleto : null,
                    canal = c.Canal,
                    destinatario = c.Destinatario,
                    estado = c.Estado,
                    fechaCreacion = c.FechaCreacion,
                    fechaEnvio = c.FechaEnvio
                })
                .ToListAsync();

            return Ok(filas);
        }

        [HttpGet("suscripciones")]
        [ProducesResponseType(typeof(IEnumerable<SuscripcionPushRespuestaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<SuscripcionPushRespuestaDto>>> GetSuscripciones([FromQuery] bool todos = false)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                bool verTodas = todos && EsAdministrador;

                var query = _context.SuscripcionesPush.AsNoTracking();
                if (!verTodas)
                    query = query.Where(s => s.UsuarioId == usuarioId.Value);

                var lista = await query
                    .OrderByDescending(s => s.FechaSuscripcion)
                    .Select(s => new SuscripcionPushRespuestaDto
                    {
                        IdSuscripcionesPush = s.IdSuscripcionesPush,
                        UsuarioId = s.UsuarioId,
                        Endpoint = s.Endpoint,
                        Navegador = s.Navegador,
                        Activo = s.Activo,
                        FechaSuscripcion = s.FechaSuscripcion,
                        UltimaNotificacion = s.UltimaNotificacion,
                        FechaExpiracion = s.FechaExpiracion
                    })
                    .ToListAsync();

                return Ok(lista);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener las suscripciones push.");
                return StatusCode(500, new { message = "Error al obtener las suscripciones.", error = ex.Message });
            }
        }

        /// <summary>
        /// Registra (o reactiva) la suscripción web push del navegador actual. El
        /// endpoint y las claves p256dh/auth se guardan tal como los envía el navegador.
        /// </summary>
        [HttpPost("suscripciones")]
        [ProducesResponseType(typeof(SuscripcionPushRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(SuscripcionPushRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> RegistrarSuscripcion([FromBody] SuscripcionPushCrearDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return ValidationProblem(ModelState);

                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                string endpoint = dto.Endpoint.Trim();

                var suscripcion = await _context.SuscripcionesPush
                    .FirstOrDefaultAsync(s => s.UsuarioId == usuarioId.Value && s.Endpoint == endpoint);

                if (suscripcion is not null)
                {
                    // El navegador puede rotar sus claves: se actualizan y se reactiva.
                    suscripcion.P256dhKey = dto.P256dhKey;
                    suscripcion.AuthKey = dto.AuthKey;
                    suscripcion.Navegador = string.IsNullOrWhiteSpace(dto.Navegador) ? suscripcion.Navegador : dto.Navegador.Trim();
                    suscripcion.FechaExpiracion = dto.FechaExpiracion;
                    suscripcion.Activo = true;
                    suscripcion.UltimoError = null;

                    await _context.SaveChangesAsync();
                    return Ok(MapearSuscripcion(suscripcion));
                }

                suscripcion = new SuscripcionPush
                {
                    UsuarioId = usuarioId.Value,
                    Endpoint = endpoint,
                    P256dhKey = dto.P256dhKey,
                    AuthKey = dto.AuthKey,
                    Navegador = string.IsNullOrWhiteSpace(dto.Navegador) ? null : dto.Navegador.Trim(),
                    Activo = true,
                    FechaSuscripcion = DateTime.Now,
                    FechaExpiracion = dto.FechaExpiracion
                };

                _context.SuscripcionesPush.Add(suscripcion);
                await _context.SaveChangesAsync();

                return Created($"/api/Notificaciones/suscripciones/{suscripcion.IdSuscripcionesPush}", MapearSuscripcion(suscripcion));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al registrar la suscripción push.");
                return StatusCode(500, new { message = "Error al registrar la suscripción.", error = ex.Message });
            }
        }

        /// <summary>
        /// Da de baja una suscripción push (baja lógica: activo = false). Solo su dueño
        /// o un administrador pueden quitarla.
        /// </summary>
        [HttpDelete("suscripciones/{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> EliminarSuscripcion(int id)
        {
            try
            {
                int? usuarioId = UsuarioActualId;
                if (usuarioId is null)
                    return Unauthorized(new MensajeDto("Sesión no válida."));

                var suscripcion = await _context.SuscripcionesPush.FindAsync(id);
                if (suscripcion is null)
                    return NotFound(new MensajeDto("Suscripción no encontrada."));

                if (suscripcion.UsuarioId != usuarioId.Value && !EsAdministrador)
                    return StatusCode(StatusCodes.Status403Forbidden, new MensajeDto("No puede eliminar una suscripción de otro usuario."));

                if (!suscripcion.Activo)
                    return Ok(new MensajeDto("La suscripción ya estaba inactiva."));

                suscripcion.Activo = false;
                await _context.SaveChangesAsync();

                return Ok(new MensajeDto("Suscripción push eliminada."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar la suscripción push {Id}", id);
                return StatusCode(500, new { message = "Error al eliminar la suscripción.", error = ex.Message });
            }
        }

        /// <summary>Proyección pública de una suscripción (sin exponer las claves).</summary>
        private static SuscripcionPushRespuestaDto MapearSuscripcion(SuscripcionPush s) => new()
        {
            IdSuscripcionesPush = s.IdSuscripcionesPush,
            UsuarioId = s.UsuarioId,
            Endpoint = s.Endpoint,
            Navegador = s.Navegador,
            Activo = s.Activo,
            FechaSuscripcion = s.FechaSuscripcion,
            UltimaNotificacion = s.UltimaNotificacion,
            FechaExpiracion = s.FechaExpiracion
        };
    }
}
