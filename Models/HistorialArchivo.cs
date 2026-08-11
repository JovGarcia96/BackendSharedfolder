using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("historial_archivos")]
    public class HistorialArchivo
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("archivo_id")]
        public int ArchivoId { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Required, MaxLength(20)]
        [Column("accion")]
        public required string Accion { get; set; } // 'creado', 'modificado', 'renombrado', 'movido', 'restaurado'

        [MaxLength(255)]
        [Column("nombre_anterior")]
        public string? NombreAnterior { get; set; }

        [MaxLength(255)]
        [Column("nombre_nuevo")]
        public string? NombreNuevo { get; set; }

        [Column("carpeta_anterior_id")]
        public int? CarpetaAnteriorId { get; set; }

        [Column("carpeta_nueva_id")]
        public int? CarpetaNuevaId { get; set; }

        [MaxLength(1000)]
        [Column("ruta_azure_anterior")]
        public string? RutaAzureAnterior { get; set; }

        [MaxLength(1000)]
        [Column("ruta_azure_nueva")]
        public string? RutaAzureNueva { get; set; }

        [Column("tamano_anterior")]
        public long? TamanoAnterior { get; set; }

        [Column("tamano_nuevo")]
        public long? TamanoNuevo { get; set; }

        [Column("detalles")]
        public string? Detalles { get; set; }

        [Column("fecha_accion")]
        public DateTime FechaAccion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("ArchivoId")]
        public Archivo? Archivo { get; set; }

        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }

        [ForeignKey("CarpetaAnteriorId")]
        public Carpeta? CarpetaAnterior { get; set; }

        [ForeignKey("CarpetaNuevaId")]
        public Carpeta? CarpetaNueva { get; set; }
    }
}
