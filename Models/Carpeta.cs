using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("carpetas")]
    public class Carpeta
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required, MaxLength(255)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Required]
        [Column("usuario_propietario_id")]
        public int UsuarioPropietarioId { get; set; }

        [Column("carpeta_padre_id")]
        public int? CarpetaPadreId { get; set; }

        [Required, MaxLength(30)]
        [Column("modulo_origen")]
        public string ModuloOrigen { get; set; } = "mis_archivos";

        [MaxLength(10)]
        [Column("tipo_persona")]
        public string? TipoPersona { get; set; } // 'moral', 'fisica'

        [Column("tamano_total")]
        public long TamanoTotal { get; set; } = 0;

        [Column("eliminada")]
        public bool Eliminada { get; set; } = false;

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioPropietarioId")]
        public Usuario? UsuarioPropietario { get; set; }

        [ForeignKey("CarpetaPadreId")]
        public Carpeta? CarpetaPadre { get; set; }

        public ICollection<Carpeta> Subcarpetas { get; set; } = [];
        public ICollection<Archivo> Archivos { get; set; } = [];
    }

}