using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("niveles_acceso")]
    public class NivelAcceso
    {
        [Key]
        [Column("id_nivel")]
        public int Id_Nivel { get; set; }

        [Required, MaxLength(50)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Required]
        [Column("numero_nivel")]
        public int NumeroNivel { get; set; }

        [MaxLength(255)]
        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        public ICollection<Rol> Roles { get; set; } = [];
        public ICollection<Usuario> Usuarios { get; set; } = [];
    }
}