using System.Security.Cryptography;
using System.Text;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Implementación de TOTP (RFC 6238) compatible con Google Authenticator y
    /// Microsoft Authenticator: secreto aleatorio en Base32, pasos de 30 segundos,
    /// 6 dígitos y HMAC-SHA1.
    ///
    /// El servidor guarda únicamente el secreto (no hay códigos precomputados) y
    /// acepta el código del paso actual y de los pasos vecinos, para tolerar relojes
    /// desfasados unos segundos sin abrir la puerta a códigos viejos.
    /// </summary>
    public static class TotpService
    {
        private const string Alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const int Paso = 30;
        private const int Digitos = 6;

        /// <summary>
        /// Secreto nuevo de 160 bits en Base32 (32 caracteres), que es lo que Google
        /// Authenticator recomienda y admite sin problema.
        /// </summary>
        public static string GenerarSecreto()
        {
            var bytes = RandomNumberGenerator.GetBytes(20);
            return Base32Cifrar(bytes);
        }

        /// <summary>
        /// Código válido para el instante indicado (por defecto, ahora).
        /// </summary>
        public static string CodigoEnMomento(string secreto, DateTime? momento = null)
        {
            long contador = (long)Math.Floor((momento ?? DateTime.UtcNow).Subtract(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds) / Paso;
            return CodigoParaContador(secreto, contador);
        }

        /// <summary>
        /// Valida un código de 6 dígitos con una ventana de ±1 paso (±30 segundos).
        /// </summary>
        public static bool Verificar(string? secreto, string? codigo, int ventana = 1)
        {
            if (string.IsNullOrWhiteSpace(secreto) || string.IsNullOrWhiteSpace(codigo))
                return false;

            string limpio = codigo.Replace(" ", string.Empty).Replace("-", string.Empty);
            if (limpio.Length != Digitos || !limpio.All(char.IsDigit))
                return false;

            long contador = (long)Math.Floor(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds) / Paso;

            for (int i = -ventana; i <= ventana; i++)
            {
                string esperado = CodigoParaContador(secreto, contador + i);
                if (CryptographicOperations.FixedTimeEquals(
                        Encoding.ASCII.GetBytes(esperado),
                        Encoding.ASCII.GetBytes(limpio)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// URI otpauth:// que se convierte en QR para escanear con la app autenticadora.
        /// </summary>
        public static string ConstruirOtpauth(string emisor, string cuenta, string secreto)
            => $"otpauth://totp/{Uri.EscapeDataString(emisor)}:{Uri.EscapeDataString(cuenta)}" +
               $"?secret={secreto}&issuer={Uri.EscapeDataString(emisor)}&algorithm=SHA1&digits={Digitos}&period={Paso}";

        private static string CodigoParaContador(string secreto, long contador)
        {
            byte[] clave = Base32Descifrar(secreto);
            byte[] contadorBytes = BitConverter.GetBytes(contador);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(contadorBytes);

            using var hmac = new HMACSHA1(clave);
            byte[] hash = hmac.ComputeHash(contadorBytes);
            int offset = hash[^1] & 0x0F;
            int binario =
                ((hash[offset] & 0x7F) << 24) |
                ((hash[offset + 1] & 0xFF) << 16) |
                ((hash[offset + 2] & 0xFF) << 8) |
                (hash[offset + 3] & 0xFF);

            return (binario % (int)Math.Pow(10, Digitos)).ToString(new string('0', Digitos));
        }

        private static string Base32Cifrar(byte[] datos)
        {
            var salida = new StringBuilder();
            int bits = 0;
            int valor = 0;

            foreach (byte b in datos)
            {
                valor = (valor << 8) | b;
                bits += 8;
                while (bits >= 5)
                {
                    salida.Append(Alfabeto[(valor >> (bits - 5)) & 0x1F]);
                    bits -= 5;
                }
            }

            if (bits > 0)
                salida.Append(Alfabeto[(valor << (5 - bits)) & 0x1F]);

            return salida.ToString();
        }

        private static byte[] Base32Descifrar(string texto)
        {
            string limpio = texto.Trim().TrimEnd('=').ToUpperInvariant().Replace(" ", string.Empty);
            var salida = new List<byte>();
            int bits = 0;
            int valor = 0;

            foreach (char c in limpio)
            {
                int indice = Alfabeto.IndexOf(c);
                if (indice < 0)
                    throw new FormatException("El secreto TOTP no es Base32 válido.");

                valor = (valor << 5) | indice;
                bits += 5;
                if (bits >= 8)
                {
                    salida.Add((byte)((valor >> (bits - 8)) & 0xFF));
                    bits -= 8;
                }
            }

            return salida.ToArray();
        }
    }
}
