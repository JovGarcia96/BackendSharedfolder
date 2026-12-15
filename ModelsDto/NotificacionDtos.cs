using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Datos para crear una notificación y repartirla a uno o varios usuarios.
    /// El remitente nunca se recibe desde el cuerpo: siempre sale del token JWT.
    /// </summary>
    public class NotificacionCrearDto
    {
        /// <summary>Tipo de notificación: 'app', 'email', 'whatsapp' o 'webpush'.</summary>
        [Required(ErrorMessage = "El tipo de notificación es obligatorio.")]
        [MaxLength(20)]
        public required string Tipo { get; set; }

        /// <summary>Canal de envío; si se omite se usa el mismo tipo.</summary>
        [MaxLength(50)]
        public string? Canal { get; set; }

        /// <summary>
        /// Alcance de la notificación: 'especifico', 'todos', 'grupo_whatsapp' o 'suscritos_push'.
        /// </summary>
        [Required(ErrorMessage = "El tipo de destinatario es obligatorio.")]
        [MaxLength(30)]
        public required string DestinatarioTipo { get; set; }

        /// <summary>Destinatario único (compatibilidad con el modelo).</summary>
        public int? DestinatarioUsuarioId { get; set; }

        /// <summary>Lista de destinatarios cuando se envía a varios usuarios a la vez.</summary>
        public List<int>? DestinatariosUsuarioIds { get; set; }

        /// <summary>Correo de destino cuando el canal es email.</summary>
        [MaxLength(200)]
        [EmailAddress(ErrorMessage = "El correo del destinatario no es válido.")]
        public string? DestinatarioEmail { get; set; }

        /// <summary>Teléfono o identificador del grupo cuando el canal es WhatsApp.</summary>
        [MaxLength(20)]
        public string? DestinatarioTelefono { get; set; }

        [MaxLength(500)]
        public string? Titulo { get; set; }

        [Required(ErrorMessage = "El mensaje es obligatorio.")]
        [MaxLength(4000, ErrorMessage = "El mensaje no puede exceder 4000 caracteres.")]
        public required string Mensaje { get; set; }
    }

    /// <summary>
    /// Notificación tal como la ve un destinatario concreto, incluyendo su estado de lectura.
    /// </summary>
    public class NotificacionRespuestaDto
    {
        public int IdNotificaciones { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string? Canal { get; set; }
        public int UsuarioRemitenteId { get; set; }
        public string? NombreRemitente { get; set; }
        public string DestinatarioTipo { get; set; } = string.Empty;
        public int? DestinatarioUsuarioId { get; set; }
        public string? NombreDestinatario { get; set; }
        public string? DestinatarioEmail { get; set; }
        public string? DestinatarioTelefono { get; set; }
        public string? Titulo { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaEnvio { get; set; }
        public bool Leida { get; set; }
        public DateTime? FechaLectura { get; set; }

        /// <summary>Identificador de la fila de bandeja (notificaciones_usuario).</summary>
        public int IdNotificacionesUsuario { get; set; }
    }

    /// <summary>Resultado de crear una notificación: una fila por destinatario en su bandeja.</summary>
    public class NotificacionEnvioRespuestaDto
    {
        public int IdNotificaciones { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int TotalDestinatarios { get; set; }
        public List<int> DestinatariosUsuarioIds { get; set; } = new();
        public string Mensaje { get; set; } = string.Empty;

        /// <summary>Para WhatsApp: enlace https://wa.me/&lt;número&gt;?text=... con el mensaje listo para enviar.</summary>
        public string? UrlWhatsApp { get; set; }

        /// <summary>Para WhatsApp: número de destino normalizado (solo dígitos, con lada 52).</summary>
        public string? NumeroWhatsApp { get; set; }
    }

    /// <summary>Resultado de marcar como leídas todas las notificaciones pendientes.</summary>
    public class NotificacionesLeidasRespuestaDto
    {
        public int Actualizadas { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    /// <summary>Suscripción web push enviada por el navegador del usuario.</summary>
    public class SuscripcionPushCrearDto
    {
        [Required(ErrorMessage = "El endpoint de la suscripción es obligatorio.")]
        [MaxLength(1000)]
        [Url(ErrorMessage = "El endpoint debe ser una URL válida.")]
        public required string Endpoint { get; set; }

        [MaxLength(500)]
        public string? P256dhKey { get; set; }

        [MaxLength(500)]
        public string? AuthKey { get; set; }

        [MaxLength(100)]
        public string? Navegador { get; set; }

        public DateTime? FechaExpiracion { get; set; }
    }

    /// <summary>
    /// Suscripción registrada. No se devuelven las claves p256dh/auth por seguridad:
    /// solo se usan en el servidor para firmar los envíos.
    /// </summary>
    public class SuscripcionPushRespuestaDto
    {
        public int IdSuscripcionesPush { get; set; }
        public int UsuarioId { get; set; }
        public string Endpoint { get; set; } = string.Empty;
        public string? Navegador { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaSuscripcion { get; set; }
        public DateTime? UltimaNotificacion { get; set; }
        public DateTime? FechaExpiracion { get; set; }
    }
}
