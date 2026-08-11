using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("suscripciones_push")]
    public class SuscripcionPush
    {
        [Key]
        [Column("id_suscripciones_push")]
        public int IdSuscripcionesPush { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required, MaxLength(1000)]
        [Column("endpoint")]
        public required string Endpoint { get; set; }

        [MaxLength(500)]
        [Column("p256dh_key")]
        public string? P256dhKey { get; set; }

        [MaxLength(500)]
        [Column("auth_key")]
        public string? AuthKey { get; set; }

        [MaxLength(100)]
        [Column("navegador")]
        public string? Navegador { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("fecha_suscripcion")]
        public DateTime FechaSuscripcion { get; set; } = DateTime.Now;

        [Column("ultima_notificacion")]
        public DateTime? UltimaNotificacion { get; set; }

        [MaxLength(500)]
        [Column("ultimo_error")]
        public string? UltimoError { get; set; }

        [Column("fecha_expiracion")]
        public DateTime? FechaExpiracion { get; set; }

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
