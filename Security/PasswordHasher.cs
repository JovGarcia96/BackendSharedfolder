using System.Security.Cryptography;
using System.Text;

namespace BackendSharedfolder.Security
{
    /// <summary>
    /// Servicio de hash y verificación de contraseñas.
    ///
    /// Diseño:
    /// - Formato nuevo: PBKDF2-SHA256 con 100 000 iteraciones y sal aleatoria de 16 bytes.
    ///   Se almacena como "PBKDF2$iteraciones$salBase64$hashBase64" para poder subir el
    ///   número de iteraciones en el futuro sin invalidar las contraseñas existentes.
    /// - Compatibilidad: la base actual puede contener contraseñas en formatos anteriores.
    ///   Se reconocen también SHA-256 (hex o Base64) y texto plano, y la verificación
    ///   reporta si el valor debe re-hashearse para migrarlo al formato nuevo.
    ///
    /// Por qué PBKDF2 y no SHA-256 simple: SHA-256 es rápido, lo que favorece ataques por
    /// fuerza bruta; PBKDF2 encarece deliberadamente cada intento. No se usa BCrypt/Argon2
    /// para no agregar dependencias al proyecto en esta etapa.
    /// </summary>
    public class PasswordHasher
    {
        private const int Iteraciones = 100_000;
        private const int TamanoSal = 16;
        private const int TamanoHash = 32;
        private const string Prefijo = "PBKDF2";

        public string Hash(string contrasena)
        {
            if (string.IsNullOrEmpty(contrasena))
                throw new ArgumentNullException(nameof(contrasena));

            byte[] sal = RandomNumberGenerator.GetBytes(TamanoSal);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(contrasena), sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);

            return $"{Prefijo}${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Verifica una contraseña contra el valor almacenado.
        /// Devuelve true/false y, por referencia, si el hash almacenado es de un formato
        /// anterior (para re-hashearlo tras un inicio de sesión correcto).
        /// </summary>
        public bool Verify(string contrasena, string hashAlmacenado, out bool requiereRehash)
        {
            requiereRehash = false;
            if (string.IsNullOrEmpty(contrasena) || string.IsNullOrEmpty(hashAlmacenado))
                return false;

            if (hashAlmacenado.StartsWith(Prefijo + "$", StringComparison.Ordinal))
            {
                var partes = hashAlmacenado.Split('$');
                if (partes.Length != 4 || !int.TryParse(partes[1], out int iteraciones))
                    return false;

                try
                {
                    byte[] sal = Convert.FromBase64String(partes[2]);
                    byte[] esperado = Convert.FromBase64String(partes[3]);
                    byte[] calculado = Rfc2898DeriveBytes.Pbkdf2(
                        Encoding.UTF8.GetBytes(contrasena), sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);

                    return CryptographicOperations.FixedTimeEquals(esperado, calculado);
                }
                catch (FormatException)
                {
                    return false;
                }
            }

            // Formatos heredados: se aceptan para no romper usuarios existentes y se
            // marcan para migración inmediata al formato PBKDF2.
            requiereRehash = true;

            // SHA-256 en hexadecimal (64 caracteres) o en Base64.
            byte[] sha = SHA256.HashData(Encoding.UTF8.GetBytes(contrasena));
            if (hashAlmacenado.Length == 64 &&
                hashAlmacenado.Equals(Convert.ToHexString(sha), StringComparison.OrdinalIgnoreCase))
                return true;

            if (hashAlmacenado.Equals(Convert.ToBase64String(sha), StringComparison.Ordinal))
                return true;

            // Texto plano (solo para bases heredadas; debe migrarse en el primer acceso).
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(contrasena), Encoding.UTF8.GetBytes(hashAlmacenado));
        }
    }
}
