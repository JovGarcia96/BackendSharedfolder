using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("respaldos")]
    public class Respaldo
    {
        [Key]
        [Column("id_respaldos")]
        public int IdRespaldos { get; set; }

        [Required, MaxLength(255)]
        [Column("nombre_respaldo")]
        public required string NombreRespaldo { get; set; }

        [Required, MaxLength(20)]
        [Column("tipo")]
        public string Tipo { get; set; } = "completo"; // 'completo', 'incremental', 'diferencial'

        [Column("tamano")]
        public long? Tamano { get; set; }

        [MaxLength(20)]
        [Column("tamano_legible")]
        public string? TamanoLegible { get; set; }

        [Required, MaxLength(20)]
        [Column("estado")]
        public string Estado { get; set; } = "programado"; // 'completado', 'en_progreso', 'fallido', 'programado'

        [MaxLength(1000)]
        [Column("ruta_almacenamiento")]
        public string? RutaAlmacenamiento { get; set; }

        [Column("fecha_ultimo_respaldo")]
        public DateTime? FechaUltimoRespaldo { get; set; }

        [Column("fecha_proximo_respaldo")]
        public DateTime? FechaProximoRespaldo { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
