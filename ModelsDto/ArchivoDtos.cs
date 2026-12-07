using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Formulario multipart para subir un archivo. El archivo viaja en el campo "Archivo"
    /// y la carpeta destino es opcional (sin carpeta = raíz del usuario).
    /// </summary>
    public class ArchivoSubirDto
    {
        [Required(ErrorMessage = "Debe adjuntar un archivo.")]
        public IFormFile? Archivo { get; set; }

        /// <summary>Carpeta destino; si se indica, el usuario debe tener permiso de edición sobre ella.</summary>
        public int? IdCarpeta { get; set; }

        /// <summary>Módulo de origen; por defecto "mis_archivos".</summary>
        [StringLength(30, ErrorMessage = "El módulo de origen no puede exceder 30 caracteres.")]
        public string? ModuloOrigen { get; set; }
    }

    /// <summary>
    /// Datos para renombrar y, opcionalmente, mover un archivo. Igual que en carpetas,
    /// el movimiento solo se aplica si <see cref="MoverArchivo"/> es true.
    /// </summary>
    public class ArchivoActualizarDto
    {
        [Required(ErrorMessage = "El nombre del archivo es obligatorio.")]
        [StringLength(255, MinimumLength = 1, ErrorMessage = "El nombre debe tener entre 1 y 255 caracteres.")]
        public required string Nombre { get; set; }

        /// <summary>Carpeta destino; null = raíz.</summary>
        public int? IdCarpeta { get; set; }

        /// <summary>Indica si se debe aplicar <see cref="IdCarpeta"/>.</summary>
        public bool MoverArchivo { get; set; }
    }

    /// <summary>
    /// Representación pública de un archivo. No incluye la ruta física ni el nombre en disco:
    /// esa información solo la usa el servidor para resolver la descarga.
    /// </summary>
    public class ArchivoRespuestaDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Extension { get; set; }
        public string TipoArchivo { get; set; } = string.Empty;
        public long Tamano { get; set; }
        public string? TamanoLegible { get; set; }
        public int? CarpetaId { get; set; }
        public int UsuarioPropietarioId { get; set; }
        public int? CreadoPorUsuarioId { get; set; }

        /// <summary>Nombre del dueño, para mostrar "propiedad de" en las tarjetas.</summary>
        public string? NombrePropietario { get; set; }

        /// <summary>Nombre de la carpeta contenedora, o null si está en la raíz.</summary>
        public string? CarpetaNombre { get; set; }

        /// <summary>True si el usuario autenticado es dueño del archivo (o de su carpeta contenedora).</summary>
        public bool EsPropietario { get; set; }

        /// <summary>Nivel efectivo del usuario: propietario, compartir, editar, leer, ver o ninguno.</summary>
        public string NivelAcceso { get; set; } = "ninguno";

        /// <summary>Permisos granulares efectivos del usuario sobre el archivo.</summary>
        public List<string> Permisos { get; set; } = new();

        public string Status { get; set; } = string.Empty;
        public bool Requerido { get; set; }
        public string ModuloOrigen { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
    }

    /// <summary>Entrada del historial de un archivo (quién hizo qué y cuándo).</summary>
    public class ArchivoHistorialDto
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string? NombreUsuario { get; set; }
        public string Accion { get; set; } = string.Empty;
        public string? NombreAnterior { get; set; }
        public string? NombreNuevo { get; set; }
        public int? CarpetaAnteriorId { get; set; }
        public int? CarpetaNuevaId { get; set; }
        public long? TamanoAnterior { get; set; }
        public long? TamanoNuevo { get; set; }
        public string? Detalles { get; set; }
        public DateTime FechaAccion { get; set; }
    }

    /// <summary>
    /// Resultado de una carga: metadatos del archivo más el hash SHA-256 calculado en el
    /// servidor, que el modelo Archivo no persiste como columna (se guarda en el historial).
    /// </summary>
    public class ArchivoSubidaRespuestaDto
    {
        public ArchivoRespuestaDto Archivo { get; set; } = new();
        public string HashSha256 { get; set; } = string.Empty;
        public string TipoMime { get; set; } = string.Empty;
    }
}
