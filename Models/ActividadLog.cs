using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    public class ActividadLog
    {
        [Key]
        [Column("id_log")]
        public int IdLog { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Column("usuario_compartido_con_id")]
        public int? UsuarioCompartidoConId { get; set; }

        [Required, MaxLength(20)]
        [Column("accion")]
        public required string Accion { get; set; } // 'creo', 'modifico', 'elimino', 'compartio', etc.

        [Required, MaxLength(20)]
        [Column("tipo_recurso")]
        public required string TipoRecurso { get; set; } // 'archivo', 'carpeta', 'usuario', etc.

        [Column("recurso_id")]
        public int? RecursoId { get; set; }

        [MaxLength(255)]
        [Column("recurso_nombre")]
        public string? RecursoNombre { get; set; }

        [Required, MaxLength(30)]
        [Column("modulo")]
        public required string Modulo { get; set; }

        [Column("detalles")]
        public string? Detalles { get; set; }

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }

        [ForeignKey("UsuarioCompartidoConId")]
        public Usuario? UsuarioCompartidoCon { get; set; }
    }
}
