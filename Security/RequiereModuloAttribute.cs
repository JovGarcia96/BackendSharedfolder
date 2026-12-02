using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BackendSharedfolder.Security
{
    /// <summary>
    /// Exige que el usuario tenga al menos uno de los módulos indicados.
    ///
    /// El menú del frontend ya oculta los módulos sin permiso, pero eso es solo
    /// presentación: este filtro es el que impide que un usuario con acceso a
    /// Trámites, por ejemplo, llame por API a Banca o al Panel de Control.
    ///
    /// Los administradores (rol cuyo nombre contiene "admin") pasan siempre, igual
    /// que en el resto de controladores. Si el usuario no está autenticado no se
    /// responde aquí: lo hace [Authorize] con 401.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class RequiereModuloAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _claves;

        public RequiereModuloAttribute(params string[] claves)
        {
            _claves = claves;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var usuario = context.HttpContext.User;
            if (usuario?.Identity?.IsAuthenticated != true)
                return;

            bool esAdministrador = usuario.FindAll(ClaimTypes.Role)
                .Any(r => r.Value.Contains("admin", StringComparison.OrdinalIgnoreCase));
            if (esAdministrador)
                return;

            var permisos = usuario.FindAll("permiso")
                .Select(c => c.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (_claves.Any(permisos.Contains))
                return;

            context.Result = new ObjectResult(new
            {
                message = $"Su usuario no tiene acceso al módulo {_claves.FirstOrDefault()}.",
                modulosRequeridos = _claves
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
