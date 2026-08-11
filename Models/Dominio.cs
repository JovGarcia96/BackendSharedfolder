using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    public class Dominio
    {
        [Key]
        [Column("id_dominios")]
        public int IdDominios { get; set; }

        [Required, MaxLength(200)]
        [Column("nombre_dominio")]
        public required string NombreDominio { get; set; }

        [Column("descripcion")]
        public string? Descripcion { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        // Clasificación
        [MaxLength(100)]
        [Column("categoria")]
        public string? Categoria { get; set; }

        [Column("giro_comercial_id")]
        public int? GiroComercialId { get; set; }

        [Required, MaxLength(10)]
        [Column("trafico")]
        public string Trafico { get; set; } = "medio"; // 'alto', 'medio', 'bajo'

        // Información Técnica
        [MaxLength(200)]
        [Column("registrador")]
        public string? Registrador { get; set; }

        [MaxLength(200)]
        [Column("hosting")]
        public string? Hosting { get; set; }

        [MaxLength(500)]
        [Column("servidor_dns")]
        public string? ServidorDns { get; set; }

        [MaxLength(45)]
        [Column("ip_address")]
        public string? IpAddress { get; set; }

        [Column("ssl_habilitado")]
        public bool SslHabilitado { get; set; } = false;

        [MaxLength(200)]
        [Column("certificado_ssl")]
        public string? CertificadoSsl { get; set; }

        // Contacto
        [MaxLength(200)]
        [Column("administrador")]
        public string? Administrador { get; set; }

        [MaxLength(200)]
        [Column("email")]
        public string? Email { get; set; }

        [MaxLength(20)]
        [Column("telefono")]
        public string? Telefono { get; set; }

        // Fechas
        [Column("fecha_vencimiento")]
        public DateOnly? FechaVencimiento { get; set; }

        [Column("fecha_renovacion")]
        public DateOnly? FechaRenovacion { get; set; }

        [Column("requiere_renovacion")]
        public bool RequiereRenovacion { get; set; } = false;

        [Column("proxima_renovacion")]
        public DateOnly? ProximaRenovacion { get; set; }

        // Auditoría
        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación
        [ForeignKey("GiroComercialId")]
        public GiroComercial? GiroComercial { get; set; }

        public ICollection<GiroDominio> GirosDominios { get; set; } = [];
    }
}