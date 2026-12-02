using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("documentos_requeridos_catalogo")]
    public class DocumentoRequeridoCatalogo
    {
        [Key]
        [Column("id_documentosrequeridos")]
        public int IdDocumentosRequeridos { get; set; }

        [Required, MaxLength(200)]
        [Column("nombre")]
        public required string Nombre { get; set; }

        [Required, MaxLength(10)]
        [Column("tipo_persona")]
        public required string TipoPersona { get; set; } // 'moral', 'fisica'

        [Required, MaxLength(20)]
        [Column("tipo_campo")]
        public string TipoCampo { get; set; } = "archivo"; // 'archivo' = se sube a Azure, 'texto' = se guarda valor

        [MaxLength(200)]
        [Column("placeholder")]
        public string? Placeholder { get; set; }

        [Column("orden")]
        public int Orden { get; set; } = 0;

        [Column("activo")]
        public bool Activo { get; set; } = true;

        // Días de vigencia sugeridos (constancias, identificaciones). Null = sin vencimiento.
        [Column("vigencia_dias")]
        public int? VigenciaDias { get; set; }

        // Si es falso, el requisito se muestra como recomendado pero no cuenta para completitud.
        [Column("obligatorio")]
        public bool Obligatorio { get; set; } = true;

        // Navegación
        public ICollection<DocumentoTramite> DocumentosTramites { get; set; } = [];
    }

}
