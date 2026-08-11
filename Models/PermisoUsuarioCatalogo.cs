using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{

    [Table("permisos_usuario_catalogo")]
    public class PermisoUsuarioCatalogo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Required, MaxLength(50)]
        [Column("clave")]
        public required string Clave { get; set; }

        [Required, MaxLength(20)]
        [Column("categoria")]
        public required string Categoria { get; set; } // 'documentos', 'carpetas', 'compartir'

        [MaxLength(255)]
        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        // Navegación
        public ICollection<UsuarioPermiso> UsuariosPermisos { get; set; } = [];
    }
}