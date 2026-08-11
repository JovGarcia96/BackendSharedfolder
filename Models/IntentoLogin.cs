using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("intentos_login")]
    public class IntentoLogin
    {
        [Key]
        [Column("id")]
        public int Id_intentoslogin{ get; set; }

        [Column("usuario_id")]
        public int? UsuarioId { get; set; }

        [Required, MaxLength(100)]
        [Column("nombre_usuario_intento")]
        public required string NombreUsuarioIntento { get; set; }

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("user_agent")]
        public string? UserAgent { get; set; }

        [Column("exitoso")]
        public bool Exitoso { get; set; } = false;

        [MaxLength(200)]
        [Column("motivo")]
        public string? Motivo { get; set; }

        [Column("fecha_intento")]
        public DateTime FechaIntento { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
