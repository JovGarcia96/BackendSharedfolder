using System.Text.RegularExpressions;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Deduce dispositivo, navegador y sistema operativo a partir del User-Agent.
    /// No pretende ser exhaustivo: es una clasificación legible para el módulo de
    /// supervisión de sesiones (Escritorio/Móvil/Tablet, Chrome/Edge/Safari…).
    /// </summary>
    public static class DispositivoService
    {
        public static (string Dispositivo, string Navegador, string SistemaOperativo) Describir(string? userAgent)
        {
            var ua = userAgent ?? string.Empty;

            return (DetectarDispositivo(ua), DetectarNavegador(ua), DetectarSistema(ua));
        }

        private static string DetectarDispositivo(string ua)
        {
            if (string.IsNullOrWhiteSpace(ua)) return "Desconocido";
            if (Regex.IsMatch(ua, "iPad|Tablet|PlayBook|Silk", RegexOptions.IgnoreCase)) return "Tablet";
            if (Regex.IsMatch(ua, "Mobi|iPhone|iPod|Android.*Mobile|Windows Phone", RegexOptions.IgnoreCase)) return "Móvil";
            return "Escritorio";
        }

        private static string DetectarNavegador(string ua)
        {
            if (string.IsNullOrWhiteSpace(ua)) return "Desconocido";
            if (ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase)) return "Microsoft Edge";
            if (ua.Contains("OPR/", StringComparison.OrdinalIgnoreCase) || ua.Contains("Opera", StringComparison.OrdinalIgnoreCase)) return "Opera";
            if (ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase)) return "Firefox";
            if (ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase) && !ua.Contains("Chromium", StringComparison.OrdinalIgnoreCase)) return "Chrome";
            if (ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase)) return "Safari";
            if (ua.Contains("PostmanRuntime", StringComparison.OrdinalIgnoreCase)) return "Postman";
            if (ua.Contains("curl/", StringComparison.OrdinalIgnoreCase)) return "curl";
            if (ua.Contains("python", StringComparison.OrdinalIgnoreCase)) return "Cliente Python";
            return "Otro";
        }

        private static string DetectarSistema(string ua)
        {
            if (string.IsNullOrWhiteSpace(ua)) return "Desconocido";
            if (ua.Contains("Windows NT 10.0", StringComparison.OrdinalIgnoreCase)) return "Windows 10/11";
            if (ua.Contains("Windows", StringComparison.OrdinalIgnoreCase)) return "Windows";
            if (ua.Contains("Android", StringComparison.OrdinalIgnoreCase)) return "Android";
            if (Regex.IsMatch(ua, "iPhone|iPad|iPod", RegexOptions.IgnoreCase)) return "iOS";
            if (ua.Contains("Mac OS X", StringComparison.OrdinalIgnoreCase) || ua.Contains("Macintosh", StringComparison.OrdinalIgnoreCase)) return "macOS";
            if (ua.Contains("Linux", StringComparison.OrdinalIgnoreCase)) return "Linux";
            return "Otro";
        }
    }
}
