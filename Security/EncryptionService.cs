using System.Security.Cryptography;
using System.Text;

namespace BackendSharedfolder.Security
{
    public class EncryptionService
    {
        private const int IVSize = 16;        // Tamaño del IV (128 bits)
        private const int HMACSize = 32;      // Tamaño del HMAC-SHA256 (256 bits)
    
    /// <summary>
    /// Encripta un texto plano usando AES-256-CBC con HMAC-SHA256.
    /// 
    /// Proceso:
    /// 1. Convierte la clave Base64 a bytes (256 bits)
    /// 2. Genera un IV aleatorio (16 bytes)
    /// 3. Encripta el texto usando AES-256 en modo CBC
    /// 4. Genera un HMAC-SHA256 para autenticación
    /// 5. Combina: IV + CipherText + HMAC
    /// 6. Codifica en Base64 para almacenamiento
    /// </summary>
    /// <param name="source">Texto a encriptar</param>
    /// <param name="cypherKey">Clave maestra en formato Base64 (256 bits / 32 bytes)</param>
    /// <returns>Texto encriptado en Base64</returns>
    /// <exception cref="ArgumentNullException">Si source o cypherKey es nulo</exception>
    /// <exception cref="ArgumentException">Si la clave no es válida</exception>
    /// 
     public static string Encrypt(string source, string cypherKey)
        {
            if (string.IsNullOrEmpty(source))
                throw new ArgumentNullException(nameof(source), "El texto a encriptar no puede estar vacío.");

            if (string.IsNullOrEmpty(cypherKey))
                throw new ArgumentNullException(nameof(cypherKey), "La clave no puede estar vacía.");

            try
            {
                // Convertir clave Base64 a bytes
                byte[] key = Convert.FromBase64String(cypherKey);

                // Validar que la clave sea exactamente 256 bits (32 bytes)
                if (key.Length != 32)
                    throw new ArgumentException(
                        $"La clave debe ser de exactamente 256 bits (32 bytes). Se recibieron {key.Length} bytes.",
                        nameof(cypherKey));

                byte[] plainBytes = Encoding.UTF8.GetBytes(source);
                byte[] iv = new byte[IVSize];

                // Generar un IV aleatorio criptográficamente seguro
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(iv);
                }

                // Encriptar usando AES-256-CBC
                byte[] cipherBytes;
                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                    {
                        cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                    }
                }

                // Generar HMAC-SHA256 para autenticación
                byte[] hmac;
                using (var hmacSha256 = new HMACSHA256(key))
                {
                    // HMAC sobre IV + CipherText
                    byte[] dataToHash = new byte[iv.Length + cipherBytes.Length];
                    Buffer.BlockCopy(iv, 0, dataToHash, 0, iv.Length);
                    Buffer.BlockCopy(cipherBytes, 0, dataToHash, iv.Length, cipherBytes.Length);
                    hmac = hmacSha256.ComputeHash(dataToHash);
                }

                // Combinar IV + CipherText + HMAC en un solo array
                byte[] result = new byte[IVSize + cipherBytes.Length + hmac.Length];
                Buffer.BlockCopy(iv, 0, result, 0, IVSize);
                Buffer.BlockCopy(cipherBytes, 0, result, IVSize, cipherBytes.Length);
                Buffer.BlockCopy(hmac, 0, result, IVSize + cipherBytes.Length, hmac.Length);

                // Retornar como Base64 para almacenamiento seguro
                return Convert.ToBase64String(result);
            }
            catch (FormatException ex)
            {
                throw new ArgumentException(
                    "La clave debe estar en formato Base64 válido.",
                    nameof(cypherKey), ex);
            }
        }

        /// <summary>
        /// Desencripta un texto cifrado usando AES-256-CBC con HMAC-SHA256.
        /// 
        /// Proceso:
        /// 1. Decodifica el Base64
        /// 2. Extrae: IV (16 bytes) + CipherText + HMAC (32 bytes)
        /// 3. Verifica el HMAC (autenticación)
        /// 4. Desencripta el texto
        /// 5. Normaliza barras (compatibilidad con sistema anterior)
        /// 6. Retorna el texto plano
        /// 
        /// Nota: Si el HMAC no coincide, lanza CryptographicException (datos manipulados)
        /// </summary>
        /// <param name="encrypted">Texto encriptado en Base64</param>
        /// <param name="cypherKey">Clave maestra en formato Base64 (256 bits / 32 bytes)</param>
        /// <returns>Texto desencriptado</returns>
        /// <exception cref="ArgumentNullException">Si encrypted o cypherKey es nulo</exception>
        /// <exception cref="ArgumentException">Si la clave no es válida</exception>
        /// <exception cref="CryptographicException">Si el texto está corrupto o ha sido manipulado</exception>
        public static string Decrypt(string encrypted, string cypherKey)
        {
            if (string.IsNullOrEmpty(encrypted))
                throw new ArgumentNullException(nameof(encrypted), "El texto a desencriptar no puede estar vacío.");

            if (string.IsNullOrEmpty(cypherKey))
                throw new ArgumentNullException(nameof(cypherKey), "La clave no puede estar vacía.");

            try
            {
                // Convertir clave Base64 a bytes
                byte[] key = Convert.FromBase64String(cypherKey);

                // Validar que la clave sea exactamente 256 bits (32 bytes)
                if (key.Length != 32)
                    throw new ArgumentException(
                        $"La clave debe ser de exactamente 256 bits (32 bytes). Se recibieron {key.Length} bytes.",
                        nameof(cypherKey));

                byte[] fullData = Convert.FromBase64String(encrypted);

                // Validar tamaño mínimo: IV (16) + al menos 1 byte de ciphertext + HMAC (32)
                if (fullData.Length < IVSize + 1 + HMACSize)
                    throw new CryptographicException(
                        "El texto cifrado es inválido o está corrupto. Tamaño insuficiente.");

                byte[] iv = new byte[IVSize];
                byte[] cipherBytes = new byte[fullData.Length - IVSize - HMACSize];
                byte[] hmacReceived = new byte[HMACSize];

                // Extraer componentes del array combinado
                Buffer.BlockCopy(fullData, 0, iv, 0, IVSize);
                Buffer.BlockCopy(fullData, IVSize, cipherBytes, 0, cipherBytes.Length);
                Buffer.BlockCopy(fullData, IVSize + cipherBytes.Length, hmacReceived, 0, HMACSize);

                // Verificar HMAC
                byte[] hmacCalculated;
                using (var hmacSha256 = new HMACSHA256(key))
                {
                    // HMAC sobre IV + CipherText
                    byte[] dataToHash = new byte[iv.Length + cipherBytes.Length];
                    Buffer.BlockCopy(iv, 0, dataToHash, 0, iv.Length);
                    Buffer.BlockCopy(cipherBytes, 0, dataToHash, iv.Length, cipherBytes.Length);
                    hmacCalculated = hmacSha256.ComputeHash(dataToHash);
                }

                // Comparar HMACs de forma segura (timing-safe comparison)
                if (!ConstantTimeEquals(hmacReceived, hmacCalculated))
                {
                    throw new CryptographicException(
                        "El HMAC no coincide. Los datos pueden estar corruptos o manipulados.");
                }

                // Desencriptar
                byte[] plainBytes;
                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                    {
                        plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                    }
                }

                string result = Encoding.UTF8.GetString(plainBytes);

                // ✓ MANTENER: Lógica original de normalización de barras para compatibilidad
                // Esta lógica es específica del negocio y se preserva intacta
                result = result.Replace(@"\\", @"\");      // Elimina duplicados innecesarios
                return result.Replace(@"\", @"\\");        // Asegura exactamente barras dobles
            }
            catch (FormatException ex)
            {
                throw new ArgumentException(
                    "El texto cifrado o la clave no están en formato Base64 válido.",
                    nameof(encrypted), ex);
            }
            catch (CryptographicException)
            {
                // Re-lanzar excepciones criptográficas (datos manipulados, HMAC inválido, etc.)
                throw;
            }
        }

        /// <summary>
        /// Comparación segura de arrays (timing-safe) para evitar ataques de timing.
        /// Compara dos arrays sin revelar información a través del tiempo de ejecución.
        /// </summary>
        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;

            int result = 0;
            for (int i = 0; i < a.Length; i++)
            {
                result |= a[i] ^ b[i];
            }

            return result == 0;
        }
    }
}
