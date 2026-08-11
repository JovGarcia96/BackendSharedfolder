using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    public class EstadoSistema
    {
       
            [Key]
            [Column("id_estado_sistema")]
            public int IdEstadoSistema { get; set; }

            [Required, MaxLength(100)]
            [Column("nombre_servicio")]
            public required string NombreServicio { get; set; }

            [Required, MaxLength(20)]
            [Column("estado")]
            public string Estado { get; set; } = "operativo"; // 'operativo', 'pendiente', 'error', 'mantenimiento'

            [MaxLength(255)]
            [Column("descripcion")]
            public string? Descripcion { get; set; }

            [Column("fecha_verificacion")]
            public DateTime FechaVerificacion { get; set; } = DateTime.Now;
        }

    }

