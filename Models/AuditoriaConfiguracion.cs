using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    // El nombre debe coincidir con la tabla real (plural). Antes apuntaba a
    // "auditoria_configuracion" y en SQL Server el historial de configuraciones
    // fallaba por tabla inexistente.
    [Table("auditoria_configuraciones")]
    public class AuditoriaConfiguracion
    {
        [Key]
        [Column("id_auditoria_configuraciones")]
        public int IdAuditoriaConfiguraciones { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required, MaxLength(100)]
        [Column("configuracion_clave")]
        public required string ConfiguracionClave { get; set; }

        [MaxLength(500)]
        [Column("valor_anterior")]
        public string? ValorAnterior { get; set; }

        [MaxLength(500)]
        [Column("valor_nuevo")]
        public string? ValorNuevo { get; set; }

        [MaxLength(100)]
        [Column("accion")]
        public string? Accion { get; set; }

        [Column("fecha_cambio")]
        public DateTime FechaCambio { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
