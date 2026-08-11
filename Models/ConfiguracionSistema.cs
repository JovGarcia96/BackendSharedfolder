using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("configuraciones_sistema")]
    public class ConfiguracionSistema
    {
        [Key]
        [Column("id_configuraciones_sistema")]
        public int IdConfiguracionesSistema { get; set; }

        [Required, MaxLength(100)]
        [Column("clave")]
        public required string Clave { get; set; }

        [MaxLength(500)]
        [Column("valor")]
        public string? Valor { get; set; }

        [Required, MaxLength(20)]
        [Column("tipo")]
        public string Tipo { get; set; } = "string"; // 'boolean', 'string', 'number'

        [MaxLength(255)]
        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;
    }
}