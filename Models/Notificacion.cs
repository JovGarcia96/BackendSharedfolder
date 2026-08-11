using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("notificaciones")]
    public class Notificacion
    {
        [Key]
        [Column("id_notificaciones")]
        public int IdNotificaciones { get; set; }

        [Required, MaxLength(20)]
        [Column("tipo")]
        public required string Tipo { get; set; } // 'app', 'email', 'whatsapp', 'webpush'

        [MaxLength(50)]
        [Column("canal")]
        public string? Canal { get; set; }

        [Required]
        [Column("usuario_remitente_id")]
        public int UsuarioRemitenteId { get; set; }

        [Required, MaxLength(30)]
        [Column("destinatario_tipo")]
        public required string DestinatarioTipo { get; set; } // 'todos', 'especifico', 'grupo_whatsapp', 'suscritos_push'

        [Column("destinatario_usuario_id")]
        public int? DestinatarioUsuarioId { get; set; }

        [MaxLength(200)]
        [Column("destinatario_email")]
        public string? DestinatarioEmail { get; set; }

        [MaxLength(20)]
        [Column("destinatario_telefono")]
        public string? DestinatarioTelefono { get; set; }

        [MaxLength(500)]
        [Column("titulo")]
        public string? Titulo { get; set; }

        [Required]
        [Column("mensaje")]
        public required string Mensaje { get; set; }

        [Required, MaxLength(20)]
        [Column("estado")]
        public string Estado { get; set; } = "pendiente"; // 'enviada', 'fallida', 'pendiente'

        [Column("fecha_envio")]
        public DateTime FechaEnvio { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioRemitenteId")]
        public Usuario? UsuarioRemitente { get; set; }

        [ForeignKey("DestinatarioUsuarioId")]
        public Usuario? DestinatarioUsuario { get; set; }

        public ICollection<NotificacionUsuario> NotificacionesUsuarios { get; set; } = [];
    }
}