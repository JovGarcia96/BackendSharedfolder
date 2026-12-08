using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackendSharedfolder.Models
{
    [Table("Usuarios")]
    public class Usuario
    {
        [Key]
        [Column("id_usuario")]
        public int IdUsuario { get; set; }

        [Required, MaxLength(200)]
        [Column("nombre_completo")]
        public required string NombreCompleto { get; set; }

        [Required, MaxLength(200)]
        [Column("correo_electronico")]
        public required string CorreoElectronico { get; set; }

        [Required, MaxLength(100)]
        [Column("nombre_usuario")]
        public required string NombreUsuario { get; set; }

        [Required, MaxLength(255)]
        [Column("contrasena_hash")]
        public required string ContrasenaHash { get; set; }

        /// <summary>
        /// Copia cifrada (AES) de la última contraseña asignada, solo para que un
        /// administrador pueda consultarla con su permiso desde el panel. No se usa
        /// para autenticar: el login siempre valida contra <see cref="ContrasenaHash"/>.
        /// </summary>
        [MaxLength(400)]
        [Column("clave_cifrada")]
        public string? ClaveCifrada { get; set; }

        [Required]
        [Column("rol_id")]
        public int RolId { get; set; }

        [Required]
        [Column("nivel_acceso_id")]
        public int NivelAccesoId { get; set; }

        [MaxLength(20)]
        [Column("telefono")]
        public string? Telefono { get; set; }

        [Column("avatar")]
        public string? Avatar { get; set; }

        [Column("activo")]
        public bool Activo { get; set; } = true;

        [Column("bloqueado")]
        public bool Bloqueado { get; set; } = false;

        /// <summary>
        /// true cuando un administrador bloqueó la cuenta a propósito (no por intentos
        /// fallidos). Permite mostrar el aviso de "contacta a soporte" en el login.
        /// </summary>
        [Column("bloqueado_manual")]
        public bool BloqueadoManual { get; set; } = false;

        [Column("ultimo_acceso")]
        public DateTime? UltimoAcceso { get; set; }

        [Column("fecha_ultimo_cambio_password")]
        public DateTime? FechaUltimoCambioPassword { get; set; }

        [Column("fecha_creacion")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Column("fecha_modificacion")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        // Navegación 

        [ForeignKey("RolId")]
        public Rol? Rol { get; set; }

        [ForeignKey("NivelAccesoId")]
        public NivelAcceso? NivelAcceso { get; set; }

        public ICollection<UsuarioPermiso> UsuariosPermisos { get; set; } = [];
        public ICollection<Token> Tokens { get; set; } = [];
        public ICollection<SesionActiva> SesionesActivas { get; set; } = [];
        public PreferenciaUsuario? Preferencias { get; set; }
    }
}
