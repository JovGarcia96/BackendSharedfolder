using BackendSharedfolder.Data;
using BackendSharedfolder.Models;

namespace BackendSharedfolder.Security
{
    /// <summary>
    /// Registro de actividad global (tabla actividad_log).
    ///
    /// Se usa desde los controladores que modifican recursos para que el dashboard y el
    /// historial de "compartidos" muestren acciones reales (quién subió, modificó, compartió
    /// o revocó un acceso y con quién). El registro es best-effort: si falla, la operación
    /// principal ya guardada no se revierte y solo se pierde la fila de bitácora.
    /// </summary>
    public static class RegistroActividad
    {
        public static async Task RegistrarAsync(
            ApplicationDbContext context,
            int usuarioId,
            string accion,
            string tipoRecurso,
            int? recursoId,
            string? recursoNombre,
            string modulo,
            string? detalles = null,
            int? compartidoConId = null,
            string? ip = null)
        {
            try
            {
                context.ActividadLog.Add(new ActividadLog
                {
                    UsuarioId = usuarioId,
                    UsuarioCompartidoConId = compartidoConId,
                    Accion = accion.Length > 20 ? accion[..20] : accion,
                    TipoRecurso = tipoRecurso.Length > 20 ? tipoRecurso[..20] : tipoRecurso,
                    RecursoId = recursoId,
                    RecursoNombre = recursoNombre is null || recursoNombre.Length <= 255 ? recursoNombre : recursoNombre[..255],
                    Modulo = modulo.Length > 30 ? modulo[..30] : modulo,
                    Detalles = detalles,
                    IpAddress = ip is null || ip.Length <= 45 ? ip : ip[..45],
                    FechaCreacion = DateTime.Now
                });

                await context.SaveChangesAsync();
            }
            catch (Exception)
            {
                // La bitácora nunca debe tumbar la operación de negocio que ya se completó.
            }
        }
    }
}
