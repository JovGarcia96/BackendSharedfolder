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

        // ── Permisos máximos sobre archivos y carpetas que otorga este nivel ──────────────
        // El permiso efectivo de un usuario es la intersección de su nivel, su rol y la
        // compartición concreta: nunca puede hacer más de lo que aquí se permita.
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
        public ICollection<Rol> Roles { get; set; } = [];
        public ICollection<Usuario> Usuarios { get; set; } = [];
    }
}
