using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Datos para compartir un archivo o una carpeta con otro usuario.
    /// El permiso puede vencer en una fecha concreta (<see cref="FechaExpiracion"/>); si se omite,
    /// dura hasta que se revoque con DELETE /api/Comparticiones/{id}.
    /// </summary>
    public class ComparticionCrearDto
    {
        /// <summary>Tipo de recurso a compartir: "archivo" o "carpeta".</summary>
        [Required(ErrorMessage = "El tipo de recurso es obligatorio.")]
        [StringLength(10, ErrorMessage = "El tipo de recurso no puede exceder 10 caracteres.")]
        public required string TipoRecurso { get; set; }

        /// <summary>Identificador del archivo o de la carpeta según <see cref="TipoRecurso"/>.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "El identificador del recurso debe ser mayor a cero.")]
        public int RecursoId { get; set; }

        /// <summary>Usuario que recibe el acceso.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "El usuario destino es obligatorio.")]
        public int UsuarioDestinoId { get; set; }

        /// <summary>Nivel solicitado: "ver", "leer", "editar" o "compartir".</summary>
        [Required(ErrorMessage = "El permiso es obligatorio.")]
        [StringLength(20, ErrorMessage = "El permiso no puede exceder 20 caracteres.")]
        public required string Permiso { get; set; }

        // ── Permisos granulares opcionales ────────────────────────────────────────────
        // Si se envían, mandan sobre el nivel resumido. El servidor valida que el usuario no
        // otorgue más de lo que él mismo tiene sobre el recurso.
        public bool? Ver { get; set; }
        public bool? Leer { get; set; }
        public bool? Descargar { get; set; }
        public bool? Imprimir { get; set; }
        public bool? Modificar { get; set; }
        public bool? Mover { get; set; }
        public bool? Copiar { get; set; }
        public bool? Eliminar { get; set; }
        public bool? Compartir { get; set; }

        /// <summary>Fecha y hora de vencimiento del acceso; null = sin vencimiento.</summary>
        public DateTime? FechaExpiracion { get; set; }
    }

    /// <summary>Datos para cambiar el nivel o el vencimiento de una compartición existente.</summary>
    public class ComparticionActualizarDto
    {
        /// <summary>Nuevo nivel: "ver", "leer", "editar" o "compartir".</summary>
        [Required(ErrorMessage = "El permiso es obligatorio.")]
        [StringLength(20, ErrorMessage = "El permiso no puede exceder 20 caracteres.")]
        public required string Permiso { get; set; }

        public bool? Ver { get; set; }
        public bool? Leer { get; set; }
        public bool? Descargar { get; set; }
        public bool? Imprimir { get; set; }
        public bool? Modificar { get; set; }
        public bool? Mover { get; set; }
        public bool? Copiar { get; set; }
        public bool? Eliminar { get; set; }
        public bool? Compartir { get; set; }

        /// <summary>Nueva fecha de vencimiento; null = sin vencimiento.</summary>
        public DateTime? FechaExpiracion { get; set; }
    }

    /// <summary>
    /// Representación pública de una compartición. Se exponen tanto el nivel resumido
    /// (<see cref="Permiso"/>) como los flags granulares que guarda la tabla.
    /// </summary>
    public class ComparticionRespuestaDto
    {
        public int Id { get; set; }
        public string TipoRecurso { get; set; } = string.Empty;
        public int RecursoId { get; set; }
        public string NombreRecurso { get; set; } = string.Empty;
        public int UsuarioOrigenId { get; set; }
        public string? NombreUsuarioOrigen { get; set; }
        public int UsuarioDestinoId { get; set; }
        public string? NombreUsuarioDestino { get; set; }
        public string? CorreoUsuarioDestino { get; set; }
        public string Permiso { get; set; } = string.Empty;
        public bool CanVer { get; set; }
        public bool CanLeer { get; set; }
        public bool CanEscribir { get; set; }
        public bool CanModificar { get; set; }
        public bool CanEliminar { get; set; }
        public bool CanImprimir { get; set; }
        public bool CanDescargar { get; set; }
        public bool CanMover { get; set; }
        public bool CanCopiar { get; set; }
        public bool CanCompartir { get; set; }

        /// <summary>Permisos en texto: "ver", "leer", "descargar", "imprimir", ...</summary>
        public List<string> Permisos { get; set; } = [];

        public bool Activo { get; set; }
        public DateTime FechaComparticion { get; set; }
        public DateTime FechaModificacion { get; set; }

        /// <summary>Fecha de vencimiento; null cuando el permiso no expira.</summary>
        public DateTime? FechaExpiracion { get; set; }

        /// <summary>True si el permiso venció (el acceso ya no se aplica aunque Activo sea true).</summary>
        public bool Expirada { get; set; }
    }
}
