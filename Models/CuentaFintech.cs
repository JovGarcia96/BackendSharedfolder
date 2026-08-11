using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("cuentas_fintech")]
    public class CuentaFintech
    {
        [Key]
        [Column("id_cuentas_fintech")]
        public int IdCuentasFintech { get; set; }

        [Required]
        [Column("plataforma_id")]
        public int PlataformaId { get; set; }

        [Required, MaxLength(50)]
        [Column("numero_cuenta")]
        public required string NumeroCuenta { get; set; }

        [MaxLength(18)]
        [Column("clabe")]
        public string? Clabe { get; set; }

        [MaxLength(100)]
        [Column("sucursal")]
        public string? Sucursal { get; set; }

        [Required, MaxLength(200)]
        [Column("cliente")]
        public required string Cliente { get; set; }

        [MaxLength(20)]
        [Column("telefono")]
        public string? Telefono { get; set; }

        [MaxLength(200)]
        [Column("correo")]
        public string? Correo { get; set; }

        [MaxLength(500)]
        [Column("domicilio")]
        public string? Domicilio { get; set; } // En Segundo Piso se usa "domicilio" no "dirección"

        [MaxLength(200)]
        [Column("firmante")]
        public string? Firmante { get; set; }

        [Required, MaxLength(20)]
        [Column("estado")]
        public string Estado { get; set; } = "activa"; // 'activa', 'suspendida', 'inactiva'

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("PlataformaId")]
        public PlataformaFintech? Plataforma { get; set; }
    }
}

