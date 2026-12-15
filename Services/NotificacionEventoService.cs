using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Services
{
    /// <summary>Datos de un evento sobre un documento, archivo o carpeta.</summary>
    public sealed class EventoDocumento
    {
        public required int ActorId { get; init; }
        public required string Accion { get; init; }        // subio, modifico, elimino, renombro, movio, compartio
        public required string TipoRecurso { get; init; }   // archivo, carpeta, documento_tramite
        public int? RecursoId { get; init; }
        public required string RecursoNombre { get; init; }
        public required string Modulo { get; init; }
        public int? CarpetaId { get; init; }
        public string? Detalles { get; init; }
        public string? Ip { get; init; }
        public bool IncluirActor { get; init; }

        /// <summary>
        /// True para avisar a todos los usuarios activos (campana general), no solo a los
        /// relacionados con el recurso. Es lo que se usa en archivos, carpetas y trámites:
        /// cualquier alta, cambio, movimiento, copia, impresión, compartición o baja se ve en
        /// la campana de todos, además de quedar en el historial del actor.
        /// </summary>
        public bool DifusionGeneral { get; init; }
    }

    /// <summary>Resumen de lo que generó un evento.</summary>
    public sealed class ResultadoEvento
    {
        public int NotificacionesCreadas { get; init; }
        public int EntregasCreadas { get; init; }
        public List<string> Destinatarios { get; init; } = [];
    }

    /// <summary>
    /// Convierte un cambio sobre un recurso en:
    /// 1. una fila de actividad (actividad_log), que alimenta el historial por usuario;
    /// 2. una notificación in-app por cada persona relacionada con el recurso
    ///    (propietario, destinatarios de comparticiones vigentes y, en trámites,
    ///    quienes tengan acceso al expediente);
    /// 3. una entrega por cada canal disponible del destinatario: email, WhatsApp y
    ///    Web Push. Sin proveedor externo configurado la entrega queda 'simulado',
    ///    con el destinatario y el mensaje que se habrían enviado; así el historial
    ///    es auditable y el día que se configuren SMTP/Twilio/Web Push solo cambia
    ///    el estado de esas filas.
    ///
    /// El servicio es best-effort: cualquier fallo se registra y no revierte la
    /// operación principal (subida, baja o cambio) que ya se guardó.
    /// </summary>
    public sealed class NotificacionEventoService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<NotificacionEventoService> _logger;
        private readonly bool _emailConfigurado;
        private readonly bool _whatsappConfigurado;
        private readonly EmailSmtpService _email;

        public NotificacionEventoService(ApplicationDbContext context, IConfiguration configuration, ILogger<NotificacionEventoService> logger, EmailSmtpService email)
        {
            _context = context;
            _logger = logger;
            _email = email;
            _emailConfigurado = email.Configurado;
            _whatsappConfigurado = !string.IsNullOrWhiteSpace(configuration["Notificaciones:WhatsApp:Token"]);
        }

        public async Task<ResultadoEvento> RegistrarAsync(EventoDocumento evento, CancellationToken ct = default)
        {
            try
            {
                var actor = await _context.Usuarios.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.IdUsuario == evento.ActorId, ct);
                string actorNombre = actor?.NombreCompleto ?? "Un usuario";

                // La bitácora (actividad_log) la escribe el controlador con RegistroActividad
                // para no duplicar filas; aquí solo se generan las notificaciones y entregas.
                // ── 1. Destinatarios ───────────────────────────────────────────
                var destinatarios = await ObtenerDestinatariosAsync(evento, ct);

                if (evento.DifusionGeneral)
                {
                    var todos = await _context.Usuarios.AsNoTracking()
                        .Where(u => u.Activo && !u.Bloqueado)
                        .Select(u => u.IdUsuario)
                        .ToListAsync(ct);
                    foreach (var id in todos) destinatarios.Add(id);
                }

                if (!evento.IncluirActor)
                    destinatarios.Remove(evento.ActorId);

                if (destinatarios.Count == 0)
                {
                    await _context.SaveChangesAsync(ct);
                    return new ResultadoEvento();
                }

                var usuarios = await _context.Usuarios.AsNoTracking()
                    .Where(u => destinatarios.Contains(u.IdUsuario) && u.Activo && !u.Bloqueado)
                    .ToListAsync(ct);

                var suscripciones = await _context.SuscripcionesPush.AsNoTracking()
                    .Where(s => destinatarios.Contains(s.UsuarioId) && s.Activo)
                    .ToListAsync(ct);

                string titulo = Titulo(evento.Accion, evento.TipoRecurso);
                string verbo = Verbo(evento.Accion);
                string mensaje = $"{actorNombre} {verbo} «{evento.RecursoNombre}» en {NombreModulo(evento.Modulo)}.";

                int notificaciones = 0;
                int entregas = 0;
                var nombres = new List<string>();

                foreach (var usuario in usuarios)
                {
                    var notificacion = new Notificacion
                    {
                        Tipo = "app",
                        Canal = "app",
                        UsuarioRemitenteId = evento.ActorId,
                        DestinatarioTipo = "especifico",
                        DestinatarioUsuarioId = usuario.IdUsuario,
                        Titulo = titulo,
                        Mensaje = mensaje,
                        Estado = "enviada",
                        FechaEnvio = DateTime.Now
                    };
                    _context.Notificaciones.Add(notificacion);
                    await _context.SaveChangesAsync(ct);

                    _context.NotificacionesUsuario.Add(new NotificacionUsuario
                    {
                        NotificacionId = notificacion.IdNotificaciones,
                        UsuarioId = usuario.IdUsuario,
                        Leida = false,
                        FechaCreacion = DateTime.Now
                    });
                    notificaciones++;
                    nombres.Add(usuario.NombreCompleto);

                    // ── 3. Canales externos ───────────────────────────────────
                    if (!string.IsNullOrWhiteSpace(usuario.CorreoElectronico))
                    {
                        // Con SMTP configurado el correo se envía de verdad y la entrega
                        // queda 'enviada' o 'error'; sin SMTP queda 'simulado'.
                        bool correoEnviado = false;
                        if (_emailConfigurado && EmailSmtpService.CorreoValido(usuario.CorreoElectronico))
                        {
                            var r = await _email.EnviarAsync(usuario.CorreoElectronico!, titulo, mensaje, ct);
                            correoEnviado = r.Exito;
                        }
                        var entrega = NuevaEntrega(
                            notificacion.IdNotificaciones, usuario.IdUsuario, "email",
                            usuario.CorreoElectronico, _emailConfigurado);
                        if (_emailConfigurado)
                        {
                            entrega.Estado = correoEnviado ? "enviada" : "error";
                            entrega.Intentos = 1;
                            if (!correoEnviado) entrega.FechaEnvio = null;
                        }
                        _context.NotificacionesCanales.Add(entrega);
                        entregas++;
                    }

                    if (!string.IsNullOrWhiteSpace(usuario.Telefono))
                    {
                        _context.NotificacionesCanales.Add(NuevaEntrega(
                            notificacion.IdNotificaciones, usuario.IdUsuario, "whatsapp",
                            usuario.Telefono, _whatsappConfigurado));
                        entregas++;
                    }

                    foreach (var suscripcion in suscripciones.Where(s => s.UsuarioId == usuario.IdUsuario))
                    {
                        _context.NotificacionesCanales.Add(NuevaEntrega(
                            notificacion.IdNotificaciones, usuario.IdUsuario, "webpush",
                            Recortar(suscripcion.Endpoint, 200), false));
                        entregas++;
                    }
                }

                await _context.SaveChangesAsync(ct);
                return new ResultadoEvento { NotificacionesCreadas = notificaciones, EntregasCreadas = entregas, Destinatarios = nombres };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No fue posible registrar el evento {Accion} sobre {Recurso}", evento.Accion, evento.RecursoNombre);
                return new ResultadoEvento();
            }
        }

        private static NotificacionCanal NuevaEntrega(int notificacionId, int usuarioId, string canal, string? destinatario, bool proveedorConfigurado) => new()
        {
            NotificacionId = notificacionId,
            UsuarioId = usuarioId,
            Canal = canal,
            Destinatario = destinatario,
            Estado = proveedorConfigurado ? "pendiente" : "simulado",
            Intentos = 0,
            FechaCreacion = DateTime.Now,
            FechaEnvio = proveedorConfigurado ? null : DateTime.Now
        };

        /// <summary>
        /// Propietario de la carpeta/archivo y destinatarios de comparticiones vigentes.
        /// En trámites, la carpeta del expediente es el recurso compartido.
        /// </summary>
        private async Task<HashSet<int>> ObtenerDestinatariosAsync(EventoDocumento evento, CancellationToken ct)
        {
            var ids = new HashSet<int>();

            if (evento.CarpetaId is int carpetaId)
            {
                int? propietario = await _context.Carpetas.AsNoTracking()
                    .Where(c => c.Id == carpetaId)
                    .Select(c => (int?)c.UsuarioPropietarioId)
                    .FirstOrDefaultAsync(ct);
                if (propietario.HasValue) ids.Add(propietario.Value);
            }

            if (evento.TipoRecurso == "archivo" && evento.RecursoId is int archivoId)
            {
                int? propietarioArchivo = await _context.Archivos.AsNoTracking()
                    .Where(a => a.Id == archivoId)
                    .Select(a => (int?)a.UsuarioPropietarioId)
                    .FirstOrDefaultAsync(ct);
                if (propietarioArchivo.HasValue) ids.Add(propietarioArchivo.Value);

                int? carpetaArchivo = await _context.Archivos.AsNoTracking()
                    .Where(a => a.Id == archivoId)
                    .Select(a => a.CarpetaId)
                    .FirstOrDefaultAsync(ct);
                if (carpetaArchivo.HasValue) evento = CopiarConCarpeta(evento, carpetaArchivo.Value);
            }

            if (evento.CarpetaId is int carpeta)
            {
                var ahora = DateTime.Now;
                var destinos = await _context.Comparticiones.AsNoTracking()
                    .Where(c => c.Activo
                                && c.TipoRecurso == "carpeta"
                                && c.RecursoCarpetaId == carpeta
                                && (c.FechaExpiracion == null || c.FechaExpiracion > ahora))
                    .Select(c => c.UsuarioDestinoId)
                    .ToListAsync(ct);
                foreach (var id in destinos) ids.Add(id);
            }

            if (evento.TipoRecurso == "archivo" && evento.RecursoId is int archivo)
            {
                var ahora = DateTime.Now;
                var destinosArchivo = await _context.Comparticiones.AsNoTracking()
                    .Where(c => c.Activo
                                && c.TipoRecurso == "archivo"
                                && c.RecursoArchivoId == archivo
                                && (c.FechaExpiracion == null || c.FechaExpiracion > ahora))
                    .Select(c => c.UsuarioDestinoId)
                    .ToListAsync(ct);
                foreach (var id in destinosArchivo) ids.Add(id);
            }

            return ids;
        }

        private static EventoDocumento CopiarConCarpeta(EventoDocumento e, int carpetaId) => new()
        {
            ActorId = e.ActorId,
            Accion = e.Accion,
            TipoRecurso = e.TipoRecurso,
            RecursoId = e.RecursoId,
            RecursoNombre = e.RecursoNombre,
            Modulo = e.Modulo,
            CarpetaId = carpetaId,
            Detalles = e.Detalles,
            Ip = e.Ip,
            IncluirActor = e.IncluirActor
        };

        private static string Titulo(string accion, string tipoRecurso) => accion switch
        {
            "creo" => tipoRecurso switch
            {
                "usuario" => "Usuario creado",
                "archivo" => "Archivo subido",
                "documento_tramite" => "Documento agregado",
                _ => "Carpeta creada"
            },
            "subio" => "Archivo subido",
            "modifico" or "renombro" => tipoRecurso == "usuario" ? "Usuario actualizado" : "Archivo modificado",
            "elimino" => tipoRecurso == "usuario" ? "Usuario dado de baja" : "Archivo eliminado",
            "movio" => "Archivo movido",
            "copio" => "Archivo copiado",
            "imprimio" => "Archivo impreso",
            "compartio" => tipoRecurso == "carpeta" ? "Carpeta compartida" : "Archivo compartido",
            "revoco" => "Acceso revocado",
            "valido" => "Documento validado",
            _ => "Cambio en la carpeta"
        };

        private static string Verbo(string accion) => accion switch
        {
            "creo" => "creó",
            "subio" => "subió",
            "modifico" => "modificó",
            "renombro" => "renombró",
            "elimino" => "eliminó",
            "movio" => "movió",
            "compartio" => "compartió",
            "revoco" => "revocó el acceso a",
            "copio" => "copió",
            "imprimio" => "imprimió",
            "valido" => "validó",
            _ => "actualizó"
        };

        private static string NombreModulo(string modulo) => modulo switch
        {
            "tramites_notariales" or "tramites-notariales" => "Trámites Notariales",
            "mis_archivos" or "mis-archivos" => "Mis Archivos",
            "banca_primer_piso" or "banca-primer-piso" => "Banca Primer Piso",
            "banca_segundo_piso" or "banca-segundo-piso" => "Banca Segundo Piso",
            "giros_comerciales" or "giros-comerciales" => "Giros Comerciales",
            _ => modulo
        };

        private static string? Recortar(string? valor, int max)
        {
            if (string.IsNullOrEmpty(valor)) return valor;
            return valor.Length <= max ? valor : valor[..max];
        }
    }
}
