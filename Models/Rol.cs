using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("roles")]
    public class Rol
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Required]
        [Column("nivel_acceso_id")]
        public int NivelAccesoId { get; set; }

        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        // ── Permisos máximos sobre archivos y carpetas que heredan los usuarios del rol ──
        [Column("can_ver")]
        public bool CanVer { get; set; } = true;

        [Column("can_leer")]
        public bool CanLeer { get; set; } = true;

        [Column("can_descargar")]
        public bool CanDescargar { get; set; } = true;

        [Column("can_imprimir")]
        public bool CanImprimir { get; set; } = true;

        [Column("can_modificar")]
        public bool CanModificar { get; set; } = true;

        [Column("can_mover")]
        public bool CanMover { get; set; } = true;

        [Column("can_copiar")]
        public bool CanCopiar { get; set; } = true;

        [Column("can_eliminar")]
        public bool CanEliminar { get; set; } = true;

        [Column("can_compartir")]
        public bool CanCompartir { get; set; } = false;

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("NivelAccesoId")]
        public NivelAcceso? NivelAcceso { get; set; }

        public ICollection<RolPermisoModulo> RolesPermisosModulos { get; set; } = [];
        public ICollection<Usuario> Usuarios { get; set; } = [];
    }
}
