using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("roles_permisos_modulos")]
    public class RolPermisoModulo
    {
        [Key]
        [Column("id")]
        public int Id_RolPermisoModulo { get; set; }

        [Required]
        [Column("rol_id")]
        public int RolId { get; set; }

        [Required]
        [Column("permiso_modulo_id")]
        public int PermisoModuloId { get; set; }

        [Column("fecha_asignacion")]
        public DateTime FechaAsignacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("RolId")]
        public Rol? Rol { get; set; }

        [ForeignKey("PermisoModuloId")]
        public PermisoModulo? PermisoModulo { get; set; }
    }

}