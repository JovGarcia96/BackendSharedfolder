using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    public class ArchivoDescarga
    {

        [Key]
        [Column("id")]
        public int Id_ArchivoDescarga { get; set; }

        [Required]
        [Column("archivo_id")]
        public int ArchivoId { get; set; }

        [Required]
        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("fecha_descarga")]
        public DateTime FechaDescarga { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("ArchivoId")]
        public Archivo? Archivo { get; set; }

        [ForeignKey("UsuarioId")]
        public Usuario? Usuario { get; set; }
    }
}
