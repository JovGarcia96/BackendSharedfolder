using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("archivos")]
    public class Archivo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required, MaxLength(255)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Column("carpeta_id")]
        public int? CarpetaId { get; set; }

        [Required]
        [Column("usuario_propietario_id")]
        public int UsuarioPropietarioId { get; set; }

        [Required, MaxLength(20)]
        [Column("tipo_archivo")]
        public string TipoArchivo { get; set; } = "other";

        [MaxLength(20)]
        [Column("extension")]
        public string? Extension { get; set; }

        [Column("tamano")]
        public long Tamano { get; set; } = 0;

        [MaxLength(20)]
        [Column("tamano_legible")]
        public string? TamanoLegible { get; set; }

        // Azure Blob Storage
        [MaxLength(1000)]
        [Column("ruta_archivo")]
        public string? RutaArchivo { get; set; }

        [MaxLength(500)]
        [Column("nombre_blob_azure")]
        public string? NombreBlobAzure { get; set; }

        [MaxLength(200)]
        [Column("contenedor_azure")]
        public string? ContenedorAzure { get; set; }

        [MaxLength(1000)]
        [Column("ruta_azure")]
        public string? RutaAzure { get; set; }

        // Estado
        [Required, MaxLength(20)]
        [Column("status")]
        public string Status { get; set; } = "missing";

        [Column("requerido")]
        public bool Requerido { get; set; } = false;

        [Required, MaxLength(30)]
        [Column("modulo_origen")]
        public string ModuloOrigen { get; set; } = "mis_archivos";

        [Column("eliminada")]
        public bool Eliminada { get; set; } = false;

        [Column("creado_por_usuario_id")]
        public int? CreadoPorUsuarioId { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("CarpetaId")]
        public Carpeta? Carpeta { get; set; }

        [ForeignKey("UsuarioPropietarioId")]
        public Usuario? UsuarioPropietario { get; set; }

        [ForeignKey("CreadoPorUsuarioId")]
        public Usuario? CreadoPorUsuario { get; set; }

        public ICollection<HistorialArchivo> Historial { get; set; } = [];
        public ICollection<ArchivoDescarga> Descargas { get; set; } = [];
    }
}