using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Filtros y paginación del listado de usuarios.
    /// </summary>
    public class UsuarioFiltroDto
    {
        /// <summary>Texto libre que se compara contra nombre completo, usuario y correo.</summary>
        [MaxLength(200)]
        public string? Busqueda { get; set; }

        /// <summary>Filtra por rol; nulo significa todos los roles.</summary>
        public int? RolId { get; set; }

        /// <summary>Filtra por estado activo/inactivo; nulo significa ambos.</summary>
        public bool? Activo { get; set; }

        /// <summary>Filtra por estado de bloqueo; nulo significa ambos.</summary>
        public bool? Bloqueado { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor o igual a 1.")]
        public int Pagina { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
        public int TamanoPagina { get; set; } = 20;
    }

    /// <summary>
    /// Datos públicos de un usuario. No incluye el hash de la contraseña.
    /// </summary>
    public class UsuarioResponseDto
    {
        public int IdUsuario { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string NombreUsuario { get; set; } = string.Empty;
        public int RolId { get; set; }
        public string? Rol { get; set; }
        public int NivelAccesoId { get; set; }
        public string? NivelAcceso { get; set; }
        public int NumeroNivel { get; set; }
        public string? Telefono { get; set; }
        public string? Avatar { get; set; }
        public bool Activo { get; set; }
        public bool Bloqueado { get; set; }
        public DateTime? UltimoAcceso { get; set; }
        public DateTime? FechaUltimoCambioPassword { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
    }

    /// <summary>
    /// Ficha ampliada del usuario con indicadores de permisos por recurso y sesiones.
    /// </summary>
    public class UsuarioDetalleDto : UsuarioResponseDto
    {
        public int TotalPermisosRecurso { get; set; }
        public int SesionesActivas { get; set; }
    }

    /// <summary>
    /// Entrada del directorio: datos mínimos y no sensibles para elegir destinatarios al
    /// compartir archivos o asignar responsabilidades. Disponible para cualquier usuario
    /// autenticado, a diferencia del listado administrativo.
    /// </summary>
    public class UsuarioDirectorioDto
    {
        public int IdUsuario { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string NombreUsuario { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public int RolId { get; set; }
        public string? Rol { get; set; }
        public int NivelAccesoId { get; set; }
        public string? NivelAcceso { get; set; }
    }

    /// <summary>
    /// Alta de usuario. La contraseña no se recibe: el sistema genera una temporal y la
    /// devuelve una sola vez en la respuesta.
    /// </summary>
    public class UsuarioCreateDto
    {
        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        [MaxLength(200)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [MaxLength(200)]
        [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
        public string CorreoElectronico { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [MaxLength(100)]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El rol debe ser un identificador válido.")]
        public int RolId { get; set; }

        /// <summary>Opcional: si no se envía se toma el nivel del rol seleccionado.</summary>
        public int? NivelAccesoId { get; set; }

        [MaxLength(20)]
        public string? Telefono { get; set; }

        public string? Avatar { get; set; }

        public bool Activo { get; set; } = true;

        /// <summary>
        /// Contraseña definida por el administrador. Si se omite (o
        /// GenerarContrasenaAutomatica = true) la API genera una segura y la devuelve una
        /// sola vez en la respuesta. En ambos casos el usuario debe cambiarla al entrar.
        /// </summary>
        [MinLength(10, ErrorMessage = "La contraseña debe tener al menos 10 caracteres.")]
        [MaxLength(128)]
        public string? Contrasena { get; set; }

        /// <summary>True (por defecto) para que la API genere la contraseña.</summary>
        public bool GenerarContrasenaAutomatica { get; set; } = true;

        /// <summary>
        /// Claves de los módulos a los que tendrá acceso (por ejemplo "banca-primer-piso").
        /// Si se omite o va vacío, hereda los módulos del rol.
        /// </summary>
        public List<string>? Modulos { get; set; }
    }

    /// <summary>
    /// Actualización parcial de los datos del usuario, su rol y su nivel de acceso.
    /// </summary>
    public class UsuarioUpdateDto
    {
        [MaxLength(200)]
        public string? NombreCompleto { get; set; }

        [MaxLength(200)]
        [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
        public string? CorreoElectronico { get; set; }

        [MaxLength(100)]
        public string? NombreUsuario { get; set; }

        public int? RolId { get; set; }

        public int? NivelAccesoId { get; set; }

        [MaxLength(20)]
        public string? Telefono { get; set; }

        public string? Avatar { get; set; }

        /// <summary>
        /// Reemplaza los módulos propios del usuario. Null = no tocar; lista vacía = heredar del rol.
        /// </summary>
        public List<string>? Modulos { get; set; }
    }

    /// <summary>
    /// Resultado del alta de usuario con la contraseña temporal (se muestra una única vez).
    /// </summary>
    public class UsuarioCreadoDto
    {
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string ContrasenaTemporal { get; set; } = string.Empty;

        /// <summary>True si la contraseña la definió el administrador y no la API.</summary>
        public bool ContrasenaManual { get; set; }

        public bool RequiereCambioPassword { get; set; } = true;
        public string Mensaje { get; set; } = string.Empty;
        public List<string> Modulos { get; set; } = [];
    }

    /// <summary>
    /// Contraseña temporal generada por el reinicio administrativo. Solo viaja una vez.
    /// </summary>
    public class PasswordTemporalDto
    {
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string ContrasenaTemporal { get; set; } = string.Empty;
        public bool RequiereCambioPassword { get; set; } = true;
        public bool Bloqueado { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    /// <summary>
    /// Petición para asignar un permiso de recurso del catálogo a un usuario.
    /// </summary>
    public class AsignarPermisoRecursoDto
    {
        [Required(ErrorMessage = "El permiso es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El permiso debe ser un identificador válido.")]
        public int PermisoUsuarioId { get; set; }
    }

    /// <summary>
    /// Permiso de recurso (documentos, carpetas, compartir...) asignado a un usuario.
    /// </summary>
    public class UsuarioPermisoResponseDto
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public int PermisoUsuarioId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaAsignacion { get; set; }
    }

    /// <summary>
    /// Sesión activa o histórica de un usuario (nunca expone el JWT).
    /// </summary>
    public class SesionUsuarioResponseDto
    {
        public int Id { get; set; }
        public int TokenId { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaExpiracion { get; set; }
        public bool Activa { get; set; }
    }

    /// <summary>
    /// Resultado del cierre masivo de sesiones de un usuario.
    /// </summary>
    public class SesionesCerradasDto
    {
        public int UsuarioId { get; set; }
        public int TokensRevocados { get; set; }
        public int SesionesCerradas { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    /// <summary>
    /// Envoltura genérica para listados paginados.
    /// </summary>
    public class ResultadoPaginadoDto<T>
    {
        public List<T> Items { get; set; } = new();
        public int Total { get; set; }
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int TotalPaginas { get; set; }
    }

    /// <summary>Módulos que se asignan directamente a un usuario.</summary>
    public class ModulosUsuarioDto
    {
        public List<string>? Modulos { get; set; }
    }

    /// <summary>
    /// Foto de perfil que envía el propio usuario (multipart/form-data, campo "Foto").
    /// Solo se aceptan imágenes PNG o JPEG de hasta 2 MB.
    /// </summary>
    public class AvatarSubirDto
    {
        public IFormFile? Foto { get; set; }
    }

    /// <summary>
    /// Respuesta del alta o borrado de la foto de perfil. <see cref="Avatar"/> es la ruta
    /// relativa que el cliente concatena con la dirección de la API (/api/Usuarios/avatar/...).
    /// </summary>
    public class AvatarRespuestaDto
    {
        public string? Avatar { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }
}
