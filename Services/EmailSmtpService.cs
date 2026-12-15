using System.Net;
using System.Net.Mail;
using System.Text;

namespace BackendSharedfolder.Services
{
    /// <summary>Resultado del intento de entrega de un correo.</summary>
    public sealed record ResultadoCorreo(bool Exito, string Mensaje, string? Error)
    {
        public static ResultadoCorreo NoConfigurado() =>
            new(false, "No hay servidor SMTP configurado. Defina la sección Notificaciones:Smtp en appsettings.json o por variables de entorno (Notificaciones__Smtp__Host, __Puerto, __Usuario, __Contrasena, __Remitente).", null);
    }

    /// <summary>
    /// Envío de correos por SMTP estándar (Gmail, Outlook/M365, SendGrid SMTP,
    /// servidor propio, etc.). Lee la configuración de la sección
    /// <c>Notificaciones:Smtp</c>; si no hay Host, el servicio queda deshabilitado
    /// y devuelve NoConfigurado sin lanzar excepción.
    ///
    ///   "Notificaciones": {
    ///     "Smtp": {
    ///       "Host": "smtp.gmail.com",
    ///       "Puerto": 587,
    ///       "Usuario": "correo@dominio.com",
    ///       "Contrasena": "clave-de-aplicacion",
    ///       "Remitente": "notificaciones@dominio.com",
    ///       "RemitenteNombre": "FinDrive",
    ///       "UsarSsl": true
    ///     }
    ///   }
    /// </summary>
    public sealed class EmailSmtpService
    {
        private readonly ILogger<EmailSmtpService> _logger;
        private readonly string _host = string.Empty;
        private readonly int _puerto = 587;
        private readonly string _usuario = string.Empty;
        private readonly string _contrasena = string.Empty;
        private readonly string _remitente = string.Empty;
        private readonly string _nombreRemitente;
        private readonly bool _usarSsl;

        public EmailSmtpService(IConfiguration configuration, ILogger<EmailSmtpService> logger)
        {
            _logger = logger;
            var seccion = configuration.GetSection("Notificaciones:Smtp");

            _host = seccion["Host"]?.Trim() ?? string.Empty;
            _puerto = int.TryParse(seccion["Puerto"], out int puerto) && puerto > 0 ? puerto : 587;
            _usuario = seccion["Usuario"]?.Trim() ?? string.Empty;
            _contrasena = seccion["Contrasena"] ?? string.Empty;
            _remitente = seccion["Remitente"]?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_remitente)) _remitente = _usuario;
            _nombreRemitente = string.IsNullOrWhiteSpace(seccion["RemitenteNombre"]) ? "FinDrive" : seccion["RemitenteNombre"]!.Trim();
            _usarSsl = !bool.TryParse(seccion["UsarSsl"], out bool ssl) || ssl;
        }

        public bool Configurado => !string.IsNullOrWhiteSpace(_host) && !string.IsNullOrWhiteSpace(_remitente);

        public static bool CorreoValido(string? correo) =>
            !string.IsNullOrWhiteSpace(correo) && MailAddress.TryCreate(correo.Trim(), out _);

        public async Task<ResultadoCorreo> EnviarAsync(string para, string? asunto, string mensaje, CancellationToken ct = default)
        {
            if (!Configurado)
                return ResultadoCorreo.NoConfigurado();

            if (!CorreoValido(para))
                return new ResultadoCorreo(false, "El correo del destinatario no es válido.", null);

            try
            {
                using var cliente = new SmtpClient(_host, _puerto)
                {
                    EnableSsl = _usarSsl,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = string.IsNullOrWhiteSpace(_usuario),
                    Timeout = 30000
                };

                if (!string.IsNullOrWhiteSpace(_usuario))
                    cliente.Credentials = new NetworkCredential(_usuario, _contrasena);

                using var correo = new MailMessage
                {
                    From = new MailAddress(_remitente, _nombreRemitente, Encoding.UTF8),
                    Subject = string.IsNullOrWhiteSpace(asunto) ? "(sin asunto)" : asunto.Trim(),
                    Body = mensaje ?? string.Empty,
                    IsBodyHtml = false,
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8
                };
                correo.To.Add(para.Trim());

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(30));
                await cliente.SendMailAsync(correo, cts.Token);

                _logger.LogInformation("Correo enviado a {Destinatario} vía {Host}:{Puerto}", para, _host, _puerto);
                return new ResultadoCorreo(true, $"Correo enviado a {para.Trim()}.", null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No fue posible enviar el correo a {Destinatario}", para);
                return new ResultadoCorreo(false, $"No fue posible enviar el correo a {para.Trim()}.", ex.Message);
            }
        }
    }
}
