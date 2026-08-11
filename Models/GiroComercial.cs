using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("giros_comerciales")]
    public class GiroComercial
    {
        [Key]
        [Column("id")]
        public int Id_GiroComercial { get; set; }

        [Required, MaxLength(200)]
        [Column("nombre_giro")]
        public required string NombreGiro { get; set; }

        [Required, MaxLength(10)]
        [Column("codigo")]
        public required string Codigo { get; set; }

        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        public ICollection<Dominio> Dominios { get; set; } = [];
        public ICollection<GiroDominio> GirosDominios { get; set; } = [];
    }
}