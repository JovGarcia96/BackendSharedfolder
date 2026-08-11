using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("historial_cambios_password")]
    public class HistorialCambioPassword
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required, MaxLength(255)]
        [Column("password_hash_anterior")]
        public required string PasswordHashAnterior { get; set; }

        [Required, MaxLength(255)]
        [Column("password_hash_nueva")]
        public required string PasswordHashNueva { get; set; }

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("fecha_cambio")]
        public DateTime FechaCambio { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
