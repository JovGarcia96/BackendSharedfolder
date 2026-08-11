using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("notificaciones_usuario")]
    public class NotificacionUsuario
    {
        [Key]
        [Column("id_notificaciones_usuario")]
        public int IdNotificacionesUsuario { get; set; }

        [Required]
        [Column("notificacion_id")]
        public int NotificacionId { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Column("leida")]
        public bool Leida { get; set; } = false;

        [Column("fecha_lectura")]
        public DateTime? FechaLectura { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("NotificacionId")]
        public Notificacion? Notificacion { get; set; }

        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
