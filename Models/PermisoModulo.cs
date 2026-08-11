using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{


    [Table("permisos_modulos")]
    public class PermisoModulo
    {
        [Key]
        [Column("id")]
        public int Id_PermisoModulo{ get; set; }

        [Required, MaxLength(100)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Required, MaxLength(50)]
        [Column("clave")]
        public required string Clave { get; set; }

        [MaxLength(255)]
        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("orden")]
        public int Orden { get; set; } = 0;

        [Column("activo")]
        public bool Activo { get; set; } = true;

        // Navegación
        public ICollection<RolPermisoModulo> RolesPermisos { get; set; } = [];
    }
}