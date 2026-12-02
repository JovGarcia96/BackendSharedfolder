using BackendSharedfolder.Data;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using BackendSharedfolder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    /// <summary>
    /// Búsqueda global del encabezado.
    ///
    /// Reglas:
    /// - Solo devuelve archivos y carpetas que el usuario puede ver según la ACL (propios,
    ///   heredados por carpeta compartida o compartidos directamente). No es un buscador
    ///   administrativo: un usuario no puede descubrir nombres de archivos ajenos.
    /// - El directorio de usuarios solo se incluye para administradores, con datos públicos.
    /// - El término mínimo es de 2 caracteres y el límite por categoría está acotado para
    ///   que una consulta amplia no bloquee la base.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("mis-archivos", "banca-primer-piso", "banca-segundo-piso", "tramites-notariales")]
    [Tags("Búsqueda")]
    public class BusquedaController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AccesoRecurso _acceso;
        private readonly ILogger<BusquedaController> _logger;

        public BusquedaController(ApplicationDbContext context, ILogger<BusquedaController> logger)
        {
            _context = context;
            _logger = logger;
            _acceso = new AccesoRecurso(context);
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> Buscar([FromQuery] string? q, [FromQuery] int limite = 20)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            var termino = (q ?? string.Empty).Trim();
            limite = Math.Clamp(limite, 1, 50);

            if (termino.Length < 2)
                return Ok(new { termino, archivos = Array.Empty<object>(), carpetas = Array.Empty<object>(), usuarios = Array.Empty<object>(), otros = Array.Empty<object>() });

            try
            {
                var contexto = await _acceso.ConstruirContextoAsync(usuarioId.Value);
                var carpetasVisibles = contexto.CarpetasVisibles;
                var compartidosDirectos = contexto.ArchivosConComparticionDirecta.ToList();

                var archivos = await _context.Archivos
                    .AsNoTracking()
                    .Include(a => a.Carpeta)
                    .Where(a => !a.Eliminada && a.Nombre.Contains(termino))
                    .Where(a =>
                        a.UsuarioPropietarioId == usuarioId.Value ||
                        (a.CarpetaId != null && carpetasVisibles.Contains(a.CarpetaId.Value)) ||
                        compartidosDirectos.Contains(a.Id))
                    .OrderByDescending(a => a.FechaModificacion)
                    .Take(limite)
                    .Select(a => new
                    {
                        id = a.Id,
                        nombre = a.Nombre,
                        tipoArchivo = a.TipoArchivo,
                        extension = a.Extension,
                        tamano = a.Tamano,
                        tamanoLegible = a.TamanoLegible ?? FileStorageService.FormatearTamano(a.Tamano),
                        carpetaId = a.CarpetaId,
                        carpetaNombre = a.Carpeta != null ? a.Carpeta.Nombre : null,
                        moduloOrigen = a.ModuloOrigen
                    })
                    .ToListAsync();

                var carpetas = await _context.Carpetas
                    .AsNoTracking()
                    .Where(c => !c.Eliminada && c.Activo && c.Nombre.Contains(termino) &&
                                (c.UsuarioPropietarioId == usuarioId.Value || carpetasVisibles.Contains(c.Id)))
                    .OrderBy(c => c.Nombre)
                    .Take(limite)
                    .Select(c => new { id = c.Id, nombre = c.Nombre, carpetaPadreId = c.CarpetaPadreId, moduloOrigen = c.ModuloOrigen })
                    .ToListAsync();

                var otros = new List<object>();
                var usuarios = new List<object>();

                if (await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                {
                    var encontrados = await _context.Usuarios
                        .AsNoTracking()
                        .Where(u => u.Activo && (u.NombreCompleto.Contains(termino) || u.CorreoElectronico.Contains(termino)))
                        .OrderBy(u => u.NombreCompleto)
                        .Take(Math.Min(limite, 10))
                        .Select(u => new
                        {
                            idUsuario = u.IdUsuario,
                            nombreCompleto = u.NombreCompleto,
                            correoElectronico = u.CorreoElectronico,
                            rol = u.Rol != null ? u.Rol.Nombre : null
                        })
                        .ToListAsync();

                    usuarios.AddRange(encontrados);

                    otros.AddRange(encontrados.Select(u => new
                    {
                        id = u.idUsuario,
                        nombre = u.nombreCompleto,
                        categoria = "Usuario",
                        tipo = "usuario"
                    }));
                }

                return Ok(new { termino, archivos, carpetas, usuarios, otros });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la búsqueda global para el usuario {UsuarioId}", usuarioId);
                return StatusCode(500, new MensajeDto("Error interno al realizar la búsqueda."));
            }
        }
    }
}
