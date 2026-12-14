using System.ComponentModel.DataAnnotations;

namespace BackendSharedfolder.ModelsDto
{
    /// <summary>
    /// Segundo paso del login: el token temporal que devolvió el primer paso y el
    /// código de 6 dígitos de Google Authenticator.
    /// </summary>
    public class LoginDobleFactorDto
    {
        [Required(ErrorMessage = "El token temporal es obligatorio.")]
        public required string TokenTemporal { get; set; }

        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(10, MinimumLength = 6, ErrorMessage = "El código debe tener 6 dígitos.")]
        public required string Codigo { get; set; }
    }

    public class ActivarDobleFactorDto
    {
        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(10, MinimumLength = 6, ErrorMessage = "El código debe tener 6 dígitos.")]
        public required string Codigo { get; set; }
    }

    public class DesactivarDobleFactorDto
    {
        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MaxLength(200)]
        public required string Contrasena { get; set; }
    }

    /// <summary>
    /// Estado del doble factor del usuario. Al iniciar la activación incluye el secreto
    /// y la URI otpauth para pintar el QR; una vez activo ya no se devuelve el secreto.
    /// </summary>
    public class DobleFactorEstadoDto
    {
        public bool Habilitado { get; set; }

        /// <summary>
        /// true cuando la activación es obligatoria (cuenta nueva o primer ingreso): la
        /// vista muestra el aviso y no deja entrar a los módulos hasta vincular la app.
        /// </summary>
        public bool Obligatorio { get; set; }
        public DateTime? VerificadoEn { get; set; }
        public string? Secreto { get; set; }
        public string? Otpauth { get; set; }
        public string Emisor { get; set; } = "FinDrive Summa";
        public string Cuenta { get; set; } = string.Empty;
    }

    /// <summary>
    /// Respuesta del primer paso del login cuando la cuenta tiene doble factor.
    /// </summary>
    public class RequiereDobleFactorDto
    {
        public bool RequiereDobleFactor { get; set; } = true;
        public string TokenTemporal { get; set; } = string.Empty;
        public string Usuario { get; set; } = string.Empty;
        public string Mensaje { get; set; } = "Escribe el código de 6 dígitos de Google Authenticator.";
    }
}
