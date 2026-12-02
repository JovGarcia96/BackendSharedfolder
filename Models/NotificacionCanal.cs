using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    /// <summary>
    /// Entrega de una notificación por un canal externo (email, WhatsApp o Web Push).
    ///
    /// Cuando ocurre un evento sobre un archivo, carpeta o documento de trámite se
    /// crea una notificación in-app y una fila por cada canal disponible del
    /// destinatario. Sin proveedor configurado (SMTP, WhatsApp Cloud API o Web Push)
    /// la fila queda en estado 'simulado' con el payload que se enviaría, de modo
    /// que el historial refleja exactamente qué se habría entregado y por dónde.
    /// Con proveedor configurado, el servicio marca 'enviado' o 'fallido'.
    /// </summary>
    [Table("notificaciones_canales")]
    public class NotificacionCanal
    {
        [Key]
        [Column("id_notificacion_canal")]
        public int IdNotificacionCanal { get; set; }

        [Required]
        [Column("notificacion_id")]
        public int NotificacionId { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        // 'email', 'whatsapp', 'webpush'
        [Required, MaxLength(20)]
        [Column("canal")]
        public string Canal { get; set; } = "email";

        [MaxLength(200)]
        [Column("destinatario")]
        public string? Destinatario { get; set; }

        // 'pendiente', 'enviado', 'fallido', 'simulado'
        [Required, MaxLength(20)]
        [Column("estado")]
        public string Estado { get; set; } = "pendiente";

        [Column("intentos")]
        public int Intentos { get; set; }

        [MaxLength(500)]
        [Column("error")]
        public string? Error { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_envio")]
        public DateTime? FechaEnvio { get; set; }

        [ForeignKey("NotificacionId")]
        public Notificacion? Notificacion { get; set; }

        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
