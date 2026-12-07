using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Datos para crear una carpeta. Si se indica <see cref="CarpetaPadreId"/> el servidor
    /// valida que el padre exista y que el usuario tenga permiso de edición sobre él.
    /// </summary>
    public class CarpetaCrearDto
    {
        [Required(ErrorMessage = "El nombre de la carpeta es obligatorio.")]
        [StringLength(255, MinimumLength = 1, ErrorMessage = "El nombre debe tener entre 1 y 255 caracteres.")]
        public required string Nombre { get; set; }

        /// <summary>Carpeta padre; null o ausente significa raíz del usuario.</summary>
        public int? CarpetaPadreId { get; set; }

        /// <summary>Módulo de origen; por defecto "mis_archivos" (valor por defecto del modelo).</summary>
        [StringLength(30, ErrorMessage = "El módulo de origen no puede exceder 30 caracteres.")]
        public string? ModuloOrigen { get; set; }

        /// <summary>Tipo de persona asociado a la carpeta: 'moral' o 'fisica'.</summary>
        [StringLength(10, ErrorMessage = "El tipo de persona no puede exceder 10 caracteres.")]
        public string? TipoPersona { get; set; }
    }

    /// <summary>
    /// Datos para renombrar y, opcionalmente, mover una carpeta.
    /// El movimiento solo se aplica cuando <see cref="MoverCarpeta"/> es true, para poder
    /// distinguir "no tocar la ubicación" de "mover a la raíz" (null).
    /// </summary>
    public class CarpetaActualizarDto
    {
        [Required(ErrorMessage = "El nombre de la carpeta es obligatorio.")]
        [StringLength(255, MinimumLength = 1, ErrorMessage = "El nombre debe tener entre 1 y 255 caracteres.")]
        public required string Nombre { get; set; }

        /// <summary>Nueva carpeta padre; null = raíz.</summary>
        public int? CarpetaPadreId { get; set; }

        /// <summary>Indica si se debe aplicar <see cref="CarpetaPadreId"/>.</summary>
        public bool MoverCarpeta { get; set; }

        [StringLength(10, ErrorMessage = "El tipo de persona no puede exceder 10 caracteres.")]
        public string? TipoPersona { get; set; }
    }

    /// <summary>
    /// Representación pública de una carpeta. Nunca se devuelve la entidad cruda para no
    /// exponer la navegación de EF ni campos internos de almacenamiento.
    /// </summary>
    public class CarpetaRespuestaDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int? CarpetaPadreId { get; set; }
        public int UsuarioPropietarioId { get; set; }

        /// <summary>True si el usuario autenticado es dueño de la carpeta (o de un ancestro).</summary>
        public bool EsPropietario { get; set; }

        /// <summary>Nivel efectivo del usuario: propietario, compartir, editar, leer, ver o ninguno.</summary>
        public string NivelAcceso { get; set; } = "ninguno";

        /// <summary>Permisos granulares efectivos del usuario sobre la carpeta.</summary>
        public List<string> Permisos { get; set; } = new();

        public string ModuloOrigen { get; set; } = string.Empty;
        public string? TipoPersona { get; set; }
        public long TamanoTotal { get; set; }
        public string TamanoTotalLegible { get; set; } = "0 B";
        public int TotalSubcarpetas { get; set; }
        public int TotalArchivos { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }

        /// <summary>Subcarpetas; solo se llena en la consulta de árbol.</summary>
        public List<CarpetaRespuestaDto> Subcarpetas { get; set; } = new();
    }
}
