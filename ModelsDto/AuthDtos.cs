using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    // Petición de inicio de sesión: acepta nombre de usuario o correo electrónico.
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "El usuario es obligatorio")]
        [MaxLength(200)]
        public required string Usuario { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [MaxLength(200)]
        public required string Contrasena { get; set; }
    }

    // Datos públicos del usuario que se devuelven al iniciar sesión.
    public class UsuarioSesionDto
    {
        public int IdUsuario { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string NombreUsuario { get; set; } = string.Empty;
        public string CorreoElectronico { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public int RolId { get; set; }
        public string Rol { get; set; } = string.Empty;
        public int NivelAccesoId { get; set; }
        public string NivelAcceso { get; set; } = string.Empty;
        public int NumeroNivel { get; set; }
    }

    // Respuesta del login y del refresco: par de tokens + contexto del usuario.
    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiraEn { get; set; }
        public UsuarioSesionDto Usuario { get; set; } = new();
        public List<string> Permisos { get; set; } = new();
        public List<string> PermisosRecurso { get; set; } = new();

        /// <summary>
        /// True si la contraseña debe cambiarse (nunca se cambió o superó la vigencia
        /// configurada en Security:DiasCambioPassword). El frontend muestra el aviso.
        /// </summary>
        public bool RequiereCambioPassword { get; set; }

        /// <summary>
        /// True si la cuenta todavía debe activar el doble factor (usuario nuevo o primer
        /// inicio de sesión). El frontend lo lleva directo a /seguridad/2fa y bloquea el
        /// resto de la aplicación hasta que vincule Google Authenticator.
        /// </summary>
        public bool RequiereConfigurarDobleFactor { get; set; }
    }

    /// <summary>
    /// Cambio de contraseña del usuario autenticado. La política mínima se valida también
    /// en el servidor: 10 caracteres con mayúscula, minúscula, número y símbolo. La
    /// contraseña nunca se registra en claro ni se devuelve en la respuesta.
    /// </summary>
    public class CambioPasswordDto
    {
        [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
        [MaxLength(200)]
        public required string ContrasenaActual { get; set; }

        [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
        [StringLength(200, MinimumLength = 10, ErrorMessage = "La nueva contraseña debe tener al menos 10 caracteres.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
            ErrorMessage = "La nueva contraseña debe incluir mayúscula, minúscula, número y símbolo.")]
        public required string ContrasenaNueva { get; set; }
    }

    public class RefreshTokenRequestDto
    {
        [Required(ErrorMessage = "El refresh token es obligatorio")]
        public required string RefreshToken { get; set; }
    }

    public class LogoutRequestDto
    {
        public string? RefreshToken { get; set; }

        /// <summary>
        /// "inactividad" cuando el cierre lo provoca el control de inactividad del
        /// cliente; cualquier otro valor (o nulo) se registra como "manual".
        /// </summary>
        public string? Motivo { get; set; }
    }

    public class MensajeDto
    {
        public string Mensaje { get; set; } = string.Empty;
        public MensajeDto() { }
        public MensajeDto(string mensaje) { Mensaje = mensaje; }
    }
}
