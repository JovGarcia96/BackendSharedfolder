using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{

    [Table("plataformas_fintech")]
    public class PlataformaFintech
    {

        [Key]
        [Column("id")]
        public int Id_PlataformaFintech { get; set; }

        [Required, MaxLength(200)]
        [Column("nombre_plataforma")]
        public required string NombrePlataforma { get; set; }

        [Required, MaxLength(10)]
        [Column("codigo")]
        public required string Codigo { get; set; }

        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [MaxLength(500)]
        [Column("direccion")]
        public string? Direccion { get; set; }

        [MaxLength(20)]
        [Column("telefono")]
        public string? Telefono { get; set; }

        [MaxLength(200)]
        [Column("email")]
        public string? Email { get; set; }

        [MaxLength(300)]
        [Column("sitio_web")]
        public string? SitioWeb { get; set; }

        [MaxLength(13)]
        [Column("rfc")]
        public string? Rfc { get; set; }

        [MaxLength(200)]
        [Column("representante_legal")]
        public string? RepresentanteLegal { get; set; }

        [MaxLength(500)]
        [Column("icono_url")]
        public string? IconoUrl { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("disponibilidad")]
        public decimal Disponibilidad { get; set; } = 99.90m;

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        public ICollection<CuentaFintech> CuentasFintech { get; set; } = [];
    }
}
