using System.Security.Cryptography;
using System.Text;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Cifra y descifra la copia de la contraseña que el administrador puede consultar
    /// desde el panel. Usa AES-256 con una clave de la aplicación (variable de entorno
    /// <c>CLAVE_VISIBLE_KEY</c> o el valor por omisión) y un IV aleatorio por registro,
    /// que se guarda junto al texto cifrado en Base64.
    /// </summary>
    public static class ClaveVisible
    {
        private static readonly byte[] Llave = SHA256.HashData(
            Encoding.UTF8.GetBytes(
                Environment.GetEnvironmentVariable("CLAVE_VISIBLE_KEY")
                ?? "FinDrive-Summa-Clave-Visible-2026"
            )
        );

        public static string Cifrar(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return string.Empty;

            using var aes = Aes.Create();
            aes.Key = Llave;
            aes.GenerateIV();

            using var cifrador = aes.CreateEncryptor();
            var plano = Encoding.UTF8.GetBytes(texto);
            var cifrado = cifrador.TransformFinalBlock(plano, 0, plano.Length);

            var resultado = new byte[aes.IV.Length + cifrado.Length];
            Buffer.BlockCopy(aes.IV, 0, resultado, 0, aes.IV.Length);
            Buffer.BlockCopy(cifrado, 0, resultado, aes.IV.Length, cifrado.Length);
            return Convert.ToBase64String(resultado);
        }

        public static string? Descifrar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;

            try
            {
                var datos = Convert.FromBase64String(texto);
                if (datos.Length <= 16) return null;

                using var aes = Aes.Create();
                aes.Key = Llave;
                aes.IV = datos[..16];

                using var descifrador = aes.CreateDecryptor();
                var plano = descifrador.TransformFinalBlock(datos, 16, datos.Length - 16);
                return Encoding.UTF8.GetString(plano);
            }
            catch
            {
                return null;
            }
        }
    }
}
