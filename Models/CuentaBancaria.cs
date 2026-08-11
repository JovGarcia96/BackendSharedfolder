using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{

    [Table("cuentas_bancarias")]
    public class CuentaBancaria
    {

        [Key]
        [Column("id_cuentas_bancarias")]
        public int IdCuentasBancarias { get; set; }

        [Required]
        [Column("banco_id")]
        public int BancoId { get; set; }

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
        [Column("direccion")]
        public string? Direccion { get; set; }

        [Column("accionistas")]
        public string? Accionistas { get; set; } // Campo exclusivo de Primer Piso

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
        [ForeignKey("BancoId")]
        public BancoPrimerPiso? Banco { get; set; }
    }
}
