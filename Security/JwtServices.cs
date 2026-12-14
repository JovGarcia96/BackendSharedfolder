using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;

namespace BackendSharedfolder.Security
{
    /// <summary>
    /// Generación de tokens de acceso (JWT) y de refresco.
    ///
    /// El JWT lleva: identificador del usuario, nombre, rol, nivel de acceso y la lista
    /// de permisos de módulo (claves). Con eso el frontend puede construir el menú y el
    /// backend puede autorizar sin consultar la base en cada petición; las decisiones
    /// sensibles (por ejemplo, acceso a un archivo concreto) siempre se revalidan contra
    /// la base porque dependen de permisos por recurso, no solo del rol.
    /// </summary>
    public class JwtServices
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public JwtServices(IConfiguration configuration, ApplicationDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        public int MinutosExpiracion =>
            int.TryParse(_configuration["Jwt:ExpiresInMinutes"], out int minutos) ? minutos : 75;

        // Firma original conservada para no romper llamadas existentes.
        public string GenerateToken(int userId, string userRole)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, userRole)
            };

            return CrearToken(claims, DateTime.Now.AddMinutes(MinutosExpiracion));
        }

        /// <summary>
        /// Token completo para un usuario autenticado, con su contexto de autorización.
        /// </summary>
        public string GenerateToken(Usuario usuario, IEnumerable<string> permisos, int? sesionId = null)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                new Claim(ClaimTypes.Name, usuario.NombreUsuario),
                new Claim(ClaimTypes.Email, usuario.CorreoElectronico),
                new Claim(ClaimTypes.Role, usuario.Rol?.Nombre ?? "Sin rol"),
                new Claim("nivel_acceso", (usuario.NivelAcceso?.NumeroNivel ?? 0).ToString()),
                new Claim("id_rol", usuario.RolId.ToString()),
                new Claim("nombre_completo", usuario.NombreCompleto)
            };

            foreach (var permiso in permisos.Distinct(StringComparer.OrdinalIgnoreCase))
                claims.Add(new Claim("permiso", permiso));

            // Identificador de la sesión: permite cortar el acceso por inactividad y
            // saber exactamente qué sesión se cierra al salir.
            if (sesionId.HasValue)
                claims.Add(new Claim("sid", sesionId.Value.ToString()));

            return CrearToken(claims, DateTime.Now.AddMinutes(MinutosExpiracion));
        }

        private string CrearToken(IEnumerable<Claim> claims, DateTime expira)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expira,
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        /// <summary>
        /// Refresh token opaco de 64 bytes aleatorios en Base64. No es un JWT: no lleva
        /// información, solo identifica la fila de la tabla tokens y puede revocarse.
        /// </summary>
        public string GenerateRefreshToken()
            => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        /// <summary>
        /// Token de 5 minutos que solo sirve para completar el segundo paso del login.
        /// No abre la API: lleva el claim "proposito" = "2fa" y no incluye permisos ni
        /// identificador de sesión, así que ningún endpoint autorizado lo acepta.
        /// </summary>
        public string GenerateTokenTemporal(int usuarioId)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuarioId.ToString()),
                new Claim("proposito", "2fa")
            };

            return CrearToken(claims, DateTime.Now.AddMinutes(5));
        }

        /// <summary>
        /// Lee el usuario de un token temporal de 2FA. Devuelve null si el token no es
        /// válido, ya expiró o no es de propósito "2fa".
        /// </summary>
        public int? ValidarTokenTemporal(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            var parametros = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            try
            {
                var principal = handler.ValidateToken(token, parametros, out _);
                if (principal.FindFirstValue("proposito") != "2fa")
                    return null;

                var valor = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(valor, out int id) ? id : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Fecha de expiración del refresh token (por configuración, 7 días por defecto).
        /// </summary>
        public DateTime ExpiracionRefreshToken
        {
            get
            {
                int dias = int.TryParse(_configuration["Jwt:RefreshExpiresInDays"], out int d) ? d : 7;
                return DateTime.Now.AddDays(dias);
            }
        }

        /// <summary>
        /// Lee el identificador de usuario del token actual, si existe.
        /// </summary>
        public static int? ObtenerUsuarioId(ClaimsPrincipal principal)
        {
            var valor = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(valor, out int id) ? id : null;
        }
    }
}
