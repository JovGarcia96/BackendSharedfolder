using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    /// <summary>
    /// Módulos asignados directamente a un usuario, independientes de su rol.
    ///
    /// Regla de composición (AuthController): si el usuario tiene al menos una fila
    /// aquí, sus módulos son EXACTAMENTE estos; si no tiene ninguna, hereda los del
    /// rol. Así el Panel de Control puede dar acceso a un módulo puntual sin crear un
    /// rol nuevo, y quitar el acceso a otro sin tocar el rol compartido.
    /// </summary>
    [Table("usuarios_permisos_modulos")]
    public class UsuarioPermisoModulo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required]
        [Column("permiso_modulo_id")]
        public int PermisoModuloId { get; set; }

        [Column("fecha_asignacion")]
        public DateTime FechaAsignacion { get; set; } = DateTime.Now;

        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }

        [ForeignKey("PermisoModuloId")]
        public PermisoModulo? PermisoModulo { get; set; }
    }
}
