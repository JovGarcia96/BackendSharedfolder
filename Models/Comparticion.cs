using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("comparticiones")]
    public class Comparticion
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required, MaxLength(10)]
        [Column("tipo_recurso")]
        public required string TipoRecurso { get; set; } // 'carpeta', 'archivo'

        [Column("recurso_carpeta_id")]
        public int? RecursoCarpetaId { get; set; }

        [Column("recurso_archivo_id")]
        public int? RecursoArchivoId { get; set; }

        [Required]
        [Column("usuario_origen_id")]
        public int UsuarioOrigenId { get; set; }

        [Required]
        [Column("usuario_destino_id")]
        public int UsuarioDestinoId { get; set; }

        [Required, MaxLength(30)]
        [Column("modulo_origen")]
        public required string ModuloOrigen { get; set; }

        // Permisos granulares
        [Column("can_ver")]
        public bool CanVer { get; set; } = true;

        [Column("can_leer")]
        public bool CanLeer { get; set; } = true;

        [Column("can_escribir")]
        public bool CanEscribir { get; set; } = false;

        [Column("can_modificar")]
        public bool CanModificar { get; set; } = false;

        [Column("can_eliminar")]
        public bool CanEliminar { get; set; } = false;

        [Column("can_imprimir")]
        public bool CanImprimir { get; set; } = false;

        [Column("can_descargar")]
        public bool CanDescargar { get; set; } = false;

        [Column("can_mover")]
        public bool CanMover { get; set; } = false;

        [Column("can_copiar")]
        public bool CanCopiar { get; set; } = false;

        [Column("can_compartir")]
        public bool CanCompartir { get; set; } = false;

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("fecha_comparticion")]
        public DateTime FechaComparticion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        /// <summary>
        /// Fecha y hora en que el permiso deja de ser válido. NULL significa que la compartición
        /// no vence y permanece hasta que se revoque manualmente.
        /// </summary>
        [Column("fecha_expiracion")]
        public DateTime? FechaExpiracion { get; set; }

        // Navegación
        [ForeignKey("RecursoCarpetaId")]
        public Carpeta? RecursoCarpeta { get; set; }

        [ForeignKey("RecursoArchivoId")]
        public Archivo? RecursoArchivo { get; set; }

        [ForeignKey("UsuarioOrigenId")]
        public Usuario? UsuarioOrigen { get; set; }

        [ForeignKey("UsuarioDestinoId")]
        public Usuario? UsuarioDestino { get; set; }
    }
}
