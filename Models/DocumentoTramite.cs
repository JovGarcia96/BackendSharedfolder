using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{

    /// <summary>
    /// Instancia real de un documento por subcarpeta.
    /// SE LLENA DINÁMICAMENTE DESDE LA API - NO LLEVA INSERTS.
    /// 
    /// Flujo Persona Física:
    ///   - tipo_campo='archivo' (INE, Comprobante, Constancia) → se sube a Azure → ruta_azure se llena
    ///   - tipo_campo='texto' (Correo, Teléfono) → usuario escribe valor → valor_texto se llena
    /// 
    /// Flujo Persona Moral:
    ///   - Todos son tipo_campo='archivo' → se suben a Azure → ruta_azure se llena
    /// 
    /// Progreso = (status='present' / total) * 100
    /// </summary>
    [Table("documentos_tramites")]
    public class DocumentoTramite
    {
        [Key]
        [Column("id_documentotramites")]
        public int IdDocumentoTramites { get; set; }

        [Required]
        [Column("carpeta_id")]
        public int CarpetaId { get; set; }

        [Required]
        [Column("documento_requerido_id")]
        public int DocumentoRequeridoId { get; set; }

        // Archivo de Mis Archivos que respalda este requisito (null en documentos de texto).
        [Column("archivo_id")]
        public int? ArchivoId { get; set; }

        [Required, MaxLength(20)]
        [Column("status")]
        public string Status { get; set; } = "missing"; // 'present' = subido/guardado, 'missing' = pendiente

        // Campo para documentos tipo TEXTO (Persona Física: Correo y Teléfono)
        [MaxLength(500)]
        [Column("valor_texto")]
        public string? ValorTexto { get; set; } // Se usa SOLO cuando tipo_campo='texto'

        // Campos para documentos tipo ARCHIVO (Azure Blob Storage)
        [MaxLength(255)]
        [Column("nombre_archivo_original")]
        public string? NombreArchivoOriginal { get; set; }

        [Column("tamano_archivo")]
        public long TamanoArchivo { get; set; } = 0;

        [MaxLength(100)]
        [Column("tipo_mime")]
        public string? TipoMime { get; set; }

        [MaxLength(200)]
        [Column("contenedor_azure")]
        public string ContenedorAzure { get; set; } = "findrive-documentos";

        [MaxLength(1000)]
        [Column("ruta_blob_azure")]
        public string? RutaBlobAzure { get; set; } // Key/path dentro del contenedor

        [MaxLength(1000)]
        [Column("ruta_azure")]
        public string? RutaAzure { get; set; } // URL COMPLETA para acceder al archivo

        // Metadata
        [Column("eliminada")]
        public bool Eliminada { get; set; } = false;

        [Column("fecha_subida")]
        public DateTime? FechaSubida { get; set; }

        [Column("subido_por_usuario_id")]
        public int? SubidoPorUsuarioId { get; set; }

        // ── Vigencia y análisis del documento ─────────────────────────────────
        // La fecha de vencimiento puede capturarse a mano o calcularse con la
        // vigencia del catálogo (vigencia_dias) al momento de la subida.
        [Column("fecha_vencimiento")]
        public DateTime? FechaVencimiento { get; set; }

        // 'sin_analizar', 'valido', 'observado', 'rechazado'
        [MaxLength(20)]
        [Column("estado_validacion")]
        public string EstadoValidacion { get; set; } = "sin_analizar";

        [MaxLength(2000)]
        [Column("resultado_analisis")]
        public string? ResultadoAnalisis { get; set; }

        [Column("analizado_en")]
        public DateTime? AnalizadoEn { get; set; }

        [Column("analizado_por_usuario_id")]
        public int? AnalizadoPorUsuarioId { get; set; }

        // Huella del binario analizado: detecta el mismo archivo subido dos veces
        // (por ejemplo, la misma INE usada para dos requisitos distintos).
        [MaxLength(64)]
        [Column("hash_archivo")]
        public string? HashArchivo { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("CarpetaId")]
        public Carpeta? Carpeta { get; set; }

        [ForeignKey("DocumentoRequeridoId")]
        public DocumentoRequeridoCatalogo? DocumentoRequerido { get; set; }

        [ForeignKey("ArchivoId")]
        public Archivo? Archivo { get; set; }

        [ForeignKey("SubidoPorUsuarioId")]
        public Usuario? SubidoPorUsuario { get; set; }

        [ForeignKey("AnalizadoPorUsuarioId")]
        public Usuario? AnalizadoPorUsuario { get; set; }
    }
}
