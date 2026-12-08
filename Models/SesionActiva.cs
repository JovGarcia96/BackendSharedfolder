using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("sesiones_activas")]
    public class SesionActiva
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required]
        [Column("token_id")]
        public int TokenId { get; set; }

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("user_agent")]
        public string? UserAgent { get; set; }

        [Column("fecha_inicio")]
        public DateTime FechaInicio { get; set; } = DateTime.Now;

        [Column("fecha_expiracion")]
        public DateTime? FechaExpiracion { get; set; }

        [Column("activa")]
        public bool Activa { get; set; } = true;

        /// <summary>Última petición autenticada del usuario en esta sesión (para el corte por inactividad).</summary>
        [Column("ultima_actividad")]
        public DateTime? UltimaActividad { get; set; }

        /// <summary>Momento en que la sesión se cerró (logout, inactividad o cierre por administrador).</summary>
        [Column("fecha_cierre")]
        public DateTime? FechaCierre { get; set; }

        /// <summary>Motivo del cierre: "manual", "inactividad" o "administrador".</summary>
        [MaxLength(50)]
        [Column("motivo_cierre")]
        public string? MotivoCierre { get; set; }

        /// <summary>Ubicación aproximada resuelta por IP (ciudad, región, país).</summary>
        [MaxLength(150)]
        [Column("ubicacion")]
        public string? Ubicacion { get; set; }

        /// <summary>Dispositivo detectado: "Escritorio", "Móvil" o "Tablet".</summary>
        [MaxLength(50)]
        [Column("dispositivo")]
        public string? Dispositivo { get; set; }

        /// <summary>Navegador detectado a partir del User-Agent.</summary>
        [MaxLength(80)]
        [Column("navegador")]
        public string? Navegador { get; set; }

        /// <summary>Sistema operativo detectado a partir del User-Agent.</summary>
        [MaxLength(80)]
        [Column("sistema_operativo")]
        public string? SistemaOperativo { get; set; }

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }

        [ForeignKey("TokenId")]
        public Token? Token { get; set; }
    }
}
