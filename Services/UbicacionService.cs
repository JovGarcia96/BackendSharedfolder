using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Ubicación aproximada de una IP para el módulo de supervisión de sesiones.
    ///
    /// - Direcciones privadas o locales → "Red local" (no se consulta nada).
    /// - Si no hay internet o el proveedor no responde en 2 segundos → "No disponible".
    ///   La sesión se registra igual: la geolocalización nunca bloquea el inicio de sesión.
    /// - El resultado se guarda en caché por IP para no repetir la consulta.
    ///
    /// El proveedor es ip-api.com (gratuito, sin clave). Se puede cambiar por otro
    /// modificando solo este archivo.
    /// </summary>
    public static class UbicacionService
    {
        private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(2) };

        public static async Task<string> ResolverAsync(string? ip, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ip)) return "No disponible";

            // X-Forwarded-For puede traer varias IPs: se toma la primera.
            var limpia = ip.Split(',')[0].Trim();
            if (!IPAddress.TryParse(limpia, out var direccion)) return "No disponible";

            if (EsPrivada(direccion)) return "Red local";

            var clave = direccion.ToString();
            if (Cache.TryGetValue(clave, out var guardada)) return guardada;

            try
            {
                using var respuesta = await Http.GetAsync(
                    $"http://ip-api.com/json/{clave}?fields=status,country,regionName,city&lang=es", ct);

                if (respuesta.IsSuccessStatusCode)
                {
                    using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));
                    var raiz = json.RootElement;

                    if (raiz.TryGetProperty("status", out var estado) && estado.GetString() == "success")
                    {
                        var partes = new List<string>();
                        foreach (var campo in new[] { "city", "regionName", "country" })
                        {
                            if (raiz.TryGetProperty(campo, out var valor) &&
                                !string.IsNullOrWhiteSpace(valor.GetString()))
                                partes.Add(valor.GetString()!);
                        }

                        if (partes.Count > 0)
                        {
                            var texto = string.Join(", ", partes.Distinct(StringComparer.OrdinalIgnoreCase));
                            Cache[clave] = texto;
                            return texto;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Sin internet o proveedor caído: la ubicación queda como no disponible.
            }

            Cache[clave] = "No disponible";
            return "No disponible";
        }

        private static bool EsPrivada(IPAddress direccion)
        {
            if (IPAddress.IsLoopback(direccion)) return true;

            if (direccion.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                var bytes = direccion.GetAddressBytes();
                return bytes[0] == 10 ||
                       (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                       (bytes[0] == 192 && bytes[1] == 168) ||
                       (bytes[0] == 169 && bytes[1] == 254);
            }

            return direccion.IsIPv6LinkLocal || direccion.IsIPv6SiteLocal;
        }
    }
}
