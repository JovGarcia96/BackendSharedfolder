using System.Collections.Concurrent;
using BackendSharedfolder.Data;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Services
{
    /// <summary>
    /// Corta el acceso cuando una sesión lleva demasiado tiempo sin actividad.
    ///
    /// Cada petición autenticada trae el claim "sid" (id de la fila en sesiones_activas).
    /// El middleware revisa esa fila: si la sesión se cerró responde 401; si superó el
    /// límite de inactividad la cierra, revoca su token y responde 401 para que el
    /// frontend mande al usuario a iniciar sesión otra vez. Si la sesión sigue viva,
    /// actualiza "ultima_actividad" como máximo cada 30 segundos para no escribir en
    /// cada petición.
    /// </summary>
    public class SesionInactividadMiddleware
    {
        /// <summary>Minutos sin actividad antes de cerrar la sesión (10 por solicitud).</summary>
        public const int MinutosInactividad = 10;

        /// <summary>
        /// Minutos configurados en "Security:MinutosInactividad" (10 si no existe o no es válido).
        /// Admite decimales para poder probar el corte sin esperar diez minutos.
        /// </summary>
        public static double MinutosDesde(IConfiguration configuracion)
            => double.TryParse(configuracion["Security:MinutosInactividad"], out double m) && m > 0
                ? m
                : MinutosInactividad;

        private const int SegundosEntreEscrituras = 30;
        private static readonly ConcurrentDictionary<int, DateTime> UltimaEscritura = new();

        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;

        public SesionInactividadMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context, ApplicationDbContext db)
        {
            double minutos = MinutosDesde(_configuration);

            if (context.User?.Identity?.IsAuthenticated == true &&
                int.TryParse(context.User.FindFirst("sid")?.Value, out int sesionId))
            {
                var ahora = DateTime.Now;
                var sesion = await db.SesionesActivas.FirstOrDefaultAsync(s => s.Id == sesionId);
                bool esLogout = context.Request.Path.Value?.EndsWith("/api/Auth/logout", StringComparison.OrdinalIgnoreCase) == true;

                if (sesion is null)
                {
                    await RechazarAsync(context, "sesion_cerrada", "Tu sesión ya no está activa. Vuelve a iniciar sesión.");
                    return;
                }

                bool vencida = sesion.UltimaActividad.HasValue &&
                               (ahora - sesion.UltimaActividad.Value).TotalMinutes >= minutos;

                if (!sesion.Activa)
                {
                    // Un logout repetido responde 200 para que el frontend cierre sin ruido.
                    if (esLogout)
                    {
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = "application/json; charset=utf-8";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            mensaje = "La sesión ya estaba cerrada.",
                            codigo = "sesion_cerrada"
                        });
                        return;
                    }

                    await RechazarAsync(context, "sesion_cerrada", "Tu sesión ya no está activa. Vuelve a iniciar sesión.");
                    return;
                }

                if (vencida)
                {
                    sesion.Activa = false;
                    sesion.FechaCierre = ahora;
                    sesion.MotivoCierre = "inactividad";

                    var token = await db.Tokens.FirstOrDefaultAsync(t => t.Id_Token == sesion.TokenId);
                    if (token is not null)
                        token.Activo = false;

                    await db.SaveChangesAsync();
                    UltimaEscritura.TryRemove(sesionId, out _);

                    if (esLogout)
                    {
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = "application/json; charset=utf-8";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            mensaje = $"La sesión se cerró por inactividad ({minutos} min).",
                            codigo = "sesion_inactiva"
                        });
                        return;
                    }

                    await RechazarAsync(context, "sesion_inactiva", $"Tu sesión se cerró por inactividad. Vuelve a iniciar sesión.");
                    return;
                }

                // Sesión viva: se refresca la marca de actividad con un límite de escritura.
                if (!UltimaEscritura.TryGetValue(sesionId, out var ultima) ||
                    (ahora - ultima).TotalSeconds >= SegundosEntreEscrituras)
                {
                    sesion.UltimaActividad = ahora;
                    await db.SaveChangesAsync();
                    UltimaEscritura[sesionId] = ahora;
                }
            }

            await _next(context);
        }

        private static async Task RechazarAsync(HttpContext context, string codigo, string mensaje)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new { mensaje, codigo });
        }
    }
}
