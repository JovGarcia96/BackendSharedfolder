using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("recursos_sistema")]
    public class RecursoSistema
    {
        [Key]
        [Column("id_recursos_sistema")]
        public int IdRecursosSistema { get; set; }

        [Column("porcentaje_cpu")]
        public decimal PorcentajeCpu { get; set; } = 0;

        [Column("porcentaje_memoria")]
        public decimal PorcentajeMemoria { get; set; } = 0;

        [Column("porcentaje_almacenamiento")]
        public decimal PorcentajeAlmacenamiento { get; set; } = 0;

        [Column("almacenamiento_total_gb")]
        public decimal AlmacenamientoTotalGb { get; set; } = 0;

        [Column("almacenamiento_usado_gb")]
        public decimal AlmacenamientoUsadoGb { get; set; } = 0;

        [Column("almacenamiento_disponible_gb")]
        public decimal AlmacenamientoDisponibleGb { get; set; } = 0;

        [Column("fecha_registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}
