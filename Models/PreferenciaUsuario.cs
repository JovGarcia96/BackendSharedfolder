using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("preferencias_usuario")]
    public class PreferenciaUsuario
    {
        [Key]
        [Column("id")]
        public int Id_PreferenciaUsuario{ get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [MaxLength(10)]
        [Column("idioma")]
        public string Idioma { get; set; } = "es";

        [Column("notificaciones_email")]
        public bool NotificacionesEmail { get; set; } = true;

        [Column("notificaciones_app")]
        public bool NotificacionesApp { get; set; } = true;

        [Column("notificaciones_whatsapp")]
        public bool NotificacionesWhatsapp { get; set; } = true;

        [Column("notificaciones_push")]
        public bool NotificacionesPush { get; set; } = true;

        [Column("notificaciones_sistema")]
        public bool NotificacionesSistema { get; set; } = true;

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }

    }
}