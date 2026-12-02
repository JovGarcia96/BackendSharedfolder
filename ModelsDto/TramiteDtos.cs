using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Registro de un documento de trámite dentro de una carpeta.
    /// Puede apuntar a un archivo ya existente (ArchivoId) o recibir los metadatos
    /// del archivo en línea; si llega ArchivoId, sus datos tienen prioridad.
    /// </summary>
    public class DocumentoTramiteCrearDto
    {
        [Required(ErrorMessage = "La carpeta del trámite es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "El identificador de la carpeta no es válido.")]
        public int CarpetaId { get; set; }

        [Required(ErrorMessage = "El documento requerido es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El identificador del documento requerido no es válido.")]
        public int DocumentoRequeridoId { get; set; }

        /// <summary>Estado del documento: 'present' (entregado) o 'missing' (pendiente).</summary>
        [MaxLength(20)]
        public string? Status { get; set; }

        /// <summary>Valor capturado cuando el documento requerido es de tipo 'texto'.</summary>
        [MaxLength(500)]
        public string? ValorTexto { get; set; }

        /// <summary>Archivo previamente subido a Mis Archivos que respalda el documento.</summary>
        public int? ArchivoId { get; set; }

        [MaxLength(255)]
        public string? NombreArchivoOriginal { get; set; }

        public long? TamanoArchivo { get; set; }

        [MaxLength(100)]
        public string? TipoMime { get; set; }

        [MaxLength(200)]
        public string? ContenedorAzure { get; set; }

        [MaxLength(1000)]
        public string? RutaBlobAzure { get; set; }

        [MaxLength(1000)]
        public string? RutaAzure { get; set; }

        /// <summary>Fecha de vencimiento del documento (opcional).</summary>
        public DateTime? FechaVencimiento { get; set; }
    }

    /// <summary>
    /// Actualización parcial del documento de trámite: estado, valor de texto y
    /// metadatos del archivo. La baja se realiza con DELETE (bandera 'eliminada').
    /// </summary>
    public class DocumentoTramiteActualizarDto
    {
        [MaxLength(20)]
        public string? Status { get; set; }

        [MaxLength(500)]
        public string? ValorTexto { get; set; }

        public int? ArchivoId { get; set; }

        [MaxLength(255)]
        public string? NombreArchivoOriginal { get; set; }

        public long? TamanoArchivo { get; set; }

        [MaxLength(100)]
        public string? TipoMime { get; set; }

        [MaxLength(200)]
        public string? ContenedorAzure { get; set; }

        [MaxLength(1000)]
        public string? RutaBlobAzure { get; set; }

        [MaxLength(1000)]
        public string? RutaAzure { get; set; }

        /// <summary>Fecha de vencimiento del documento (opcional).</summary>
        public DateTime? FechaVencimiento { get; set; }
    }

    /// <summary>Documento de trámite con los datos de su catálogo y de la carpeta.</summary>
    public class DocumentoTramiteRespuestaDto
    {
        public int IdDocumentoTramites { get; set; }
        public int CarpetaId { get; set; }
        public string? NombreCarpeta { get; set; }
        public string? TipoPersona { get; set; }
        public int DocumentoRequeridoId { get; set; }
        public string? NombreDocumentoRequerido { get; set; }
        public string? TipoCampo { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ValorTexto { get; set; }
        public string? NombreArchivoOriginal { get; set; }
        public long TamanoArchivo { get; set; }
        public string? TipoMime { get; set; }
        public string ContenedorAzure { get; set; } = string.Empty;
        public string? RutaBlobAzure { get; set; }
        public string? RutaAzure { get; set; }
        public bool Eliminada { get; set; }
        public DateTime? FechaSubida { get; set; }
        public int? SubidoPorUsuarioId { get; set; }
        public string? NombreSubidoPor { get; set; }
        public int? ArchivoId { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public string EstadoValidacion { get; set; } = "sin_analizar";
        public string? ResultadoAnalisis { get; set; }
        public DateTime? AnalizadoEn { get; set; }
        public string? NombreAnalizadoPor { get; set; }
        public string? HashArchivo { get; set; }

        /// <summary>Días para vencer (negativo = vencido); null si no aplica.</summary>
        public int? DiasParaVencer { get; set; }

        public DateTime FechaCreacion { get; set; }
        public DateTime FechaModificacion { get; set; }
    }

    /// <summary>Documento del catálogo de requisitos por tipo de persona.</summary>
    public class DocumentoRequeridoRespuestaDto
    {
        public int IdDocumentosRequeridos { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string TipoPersona { get; set; } = string.Empty;
        public string TipoCampo { get; set; } = string.Empty;
        public string? Placeholder { get; set; }
        public int Orden { get; set; }
        public bool Activo { get; set; }
        public int? VigenciaDias { get; set; }
        public bool Obligatorio { get; set; } = true;
    }

    /// <summary>Resultado del análisis de un documento.</summary>
    public class AnalisisDocumentoRespuestaDto
    {
        public int DocumentoId { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int Confianza { get; set; }
        public string Resumen { get; set; } = string.Empty;
        public List<string> Hallazgos { get; set; } = [];
        public List<string> Advertencias { get; set; } = [];
        public string? TipoDetectado { get; set; }
        public string? Hash { get; set; }
        public long Tamano { get; set; }
        public DateTime? VencimientoSugerido { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public bool Vencido { get; set; }
        public bool PorVencer { get; set; }
    }

    /// <summary>Fila del expediente: un requisito del catálogo y su estado real.</summary>
    public class RequisitoExpedienteDto
    {
        public int DocumentoRequeridoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string TipoCampo { get; set; } = string.Empty;
        public string? Placeholder { get; set; }
        public int Orden { get; set; }
        public bool Obligatorio { get; set; }
        public int? VigenciaDias { get; set; }
        public int? DocumentoId { get; set; }
        public string Estado { get; set; } = "faltante"; // presente, faltante, vencido, por_vencer, observado
        public string EstadoValidacion { get; set; } = "sin_analizar";
        public string? ResultadoAnalisis { get; set; }
        public string? NombreArchivo { get; set; }
        public long? TamanoArchivo { get; set; }
        public string? ValorTexto { get; set; }
        public DateTime? FechaSubida { get; set; }
        public string? SubidoPor { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public int? DiasParaVencer { get; set; }
    }

    /// <summary>Expediente completo con faltantes y vencimientos.</summary>
    public class ExpedienteDto
    {
        public int CarpetaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? TipoPersona { get; set; }
        public int TotalRequisitos { get; set; }
        public int Presentes { get; set; }
        public int Faltantes { get; set; }
        public int Observados { get; set; }
        public int Vencidos { get; set; }
        public int PorVencer { get; set; }
        public int Completitud { get; set; }
        public DateTime? ProximoVencimiento { get; set; }
        public List<RequisitoExpedienteDto> Requisitos { get; set; } = [];
    }

    /// <summary>Fila del resumen de expedientes de Trámites.</summary>
    public class ResumenExpedienteDto
    {
        public int CarpetaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? TipoPersona { get; set; }
        public int TotalRequisitos { get; set; }
        public int Presentes { get; set; }
        public int Faltantes { get; set; }
        public int Observados { get; set; }
        public int Vencidos { get; set; }
        public int PorVencer { get; set; }
        public int Completitud { get; set; }
        public DateTime? ProximoVencimiento { get; set; }
        public string? Propietario { get; set; }
    }

    /// <summary>Totales del módulo de Trámites para las tarjetas del encabezado.</summary>
    public class ResumenTramitesDto
    {
        public int Expedientes { get; set; }
        public int Completos { get; set; }
        public int ConFaltantes { get; set; }
        public int DocumentosVencidos { get; set; }
        public int DocumentosPorVencer { get; set; }
        public int DocumentosObservados { get; set; }
        public int TotalRequisitos { get; set; }
        public int Presentes { get; set; }
        public List<ResumenExpedienteDto> ExpedientesDetalle { get; set; } = [];
    }
}
