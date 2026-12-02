using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Permiso de módulo (menú/sección de la aplicación) tal como se expone al frontend.
    /// </summary>
    public class PermisoModuloResponseDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int Orden { get; set; }
        public bool Activo { get; set; }
    }

    /// <summary>
    /// Alta de un permiso de módulo.
    /// </summary>
    public class PermisoModuloCreateDto
    {
        [Required(ErrorMessage = "El nombre del permiso es obligatorio.")]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La clave del permiso es obligatoria.")]
        [MaxLength(50)]
        public string Clave { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Descripcion { get; set; }

        public int Orden { get; set; } = 0;

        public bool Activo { get; set; } = true;
    }

    /// <summary>
    /// Actualización parcial de un permiso de módulo.
    /// </summary>
    public class PermisoModuloUpdateDto
    {
        [MaxLength(100)]
        public string? Nombre { get; set; }

        [MaxLength(50)]
        public string? Clave { get; set; }

        [MaxLength(255)]
        public string? Descripcion { get; set; }

        public int? Orden { get; set; }

        public bool? Activo { get; set; }
    }

    /// <summary>
    /// Permisos de módulo asignados a un rol.
    /// </summary>
    public class RolPermisosResponseDto
    {
        public int RolId { get; set; }
        public string RolNombre { get; set; } = string.Empty;
        public int NivelAccesoId { get; set; }
        public List<int> PermisoIds { get; set; } = new();
        public List<PermisoModuloResponseDto> Permisos { get; set; } = new();
    }

    /// <summary>
    /// Lista exacta de permisos que debe quedar asignada a un rol.
    /// </summary>
    public class AsignarPermisosRolDto
    {
        [Required(ErrorMessage = "La lista de permisos es obligatoria (puede ser vacía).")]
        public List<int> PermisoIds { get; set; } = new();
    }

    /// <summary>
    /// Resumen del resultado de sincronizar los permisos de un rol.
    /// </summary>
    public class ResultadoAsignacionPermisosDto
    {
        public int RolId { get; set; }
        public int Agregados { get; set; }
        public int Eliminados { get; set; }
        public int Total { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    /// <summary>
    /// Permiso del catálogo de recursos que puede asignarse de forma individual a un usuario.
    /// </summary>
    public class PermisoUsuarioCatalogoResponseDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
    }

    /// <summary>
    /// Alta de un permiso del catálogo de recursos.
    /// </summary>
    public class PermisoUsuarioCatalogoCreateDto
    {
        [Required(ErrorMessage = "El nombre del permiso es obligatorio.")]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La clave del permiso es obligatoria.")]
        [MaxLength(50)]
        public string Clave { get; set; } = string.Empty;

        [Required(ErrorMessage = "La categoría es obligatoria.")]
        [MaxLength(20)]
        public string Categoria { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Descripcion { get; set; }

        public bool Activo { get; set; } = true;
    }

    /// <summary>
    /// Actualización parcial de un permiso del catálogo de recursos.
    /// </summary>
    public class PermisoUsuarioCatalogoUpdateDto
    {
        [MaxLength(100)]
        public string? Nombre { get; set; }

        [MaxLength(50)]
        public string? Clave { get; set; }

        [MaxLength(20)]
        public string? Categoria { get; set; }

        [MaxLength(255)]
        public string? Descripcion { get; set; }

        public bool? Activo { get; set; }
    }

    /// <summary>
    /// Nodo del árbol de permisos: una categoría con sus permisos ordenados.
    /// </summary>
    public class CategoriaPermisosDto
    {
        public string Categoria { get; set; } = string.Empty;
        public int Orden { get; set; }
        public List<PermisoModuloResponseDto> Permisos { get; set; } = new();
    }
}
