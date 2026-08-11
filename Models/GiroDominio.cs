using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("giros_dominios")]
    public class GiroDominio
    {
        [Key]
        [Column("id_giros_dominios")]
        public int IdGirosDominios { get; set; }

        [Required]
        [Column("giro_comercial_id")]
        public int GiroComercialId { get; set; }

        [Required]
        [Column("dominio_id")]
        public int DominioId { get; set; }

        [Column("fecha_asignacion")]
        public DateTime FechaAsignacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("GiroComercialId")]
        public GiroComercial? GiroComercial { get; set; }

        [ForeignKey("DominioId")]
        public Dominio? Dominio { get; set; }
    }
}
