using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("tokens")]
    public class Token
    {
        [Key]
        [Column("id")]
        public int Id_Token { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required]
        [Column("jwt_token")]
        public required string JwtToken { get; set; }

        [Required, MaxLength(500)]
        [Column("refresh_token")]
        public required string RefreshToken { get; set; }

        [Column("fecha_emision")]
        public DateTime FechaEmision { get; set; } = DateTime.Now;

        [Required]
        [Column("fecha_expiracion")]
        public DateTime FechaExpiracion { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("user_agent")]
        public string? UserAgent { get; set; }

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }

        public ICollection<SesionActiva> Sesiones { get; set; } = [];
    }
}