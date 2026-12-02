using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    /// <summary>
    /// Administración de permisos: catálogo de permisos de módulo (CRUD), asignación de
    /// permisos por rol (sincronización exacta), catálogo de permisos de recurso que se
    /// asignan a usuarios y árbol agrupado para pintar la matriz de permisos.
    ///
    /// Todos los endpoints son administrativos: rol "Administrador" o nivel de acceso 1.
    /// Las bajas de permisos son lógicas (Activo = false) para no perder el histórico de
    /// asignaciones; las asignaciones inactivas dejan de surtir efecto porque el login
    /// solo emite claims de permisos activos.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("panel-control")]
    [Tags("Permisos")]
    public class PermisosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PermisosController> _logger;

        public PermisosController(ApplicationDbContext context, ILogger<PermisosController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Permisos?activo=&busqueda=
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista el catálogo de permisos de módulo, ordenado por orden y nombre.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] bool? activo, [FromQuery] string? busqueda)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar permisos.");

            try
            {
                var consulta = _context.PermisosModulos.AsNoTracking().AsQueryable();

                if (activo.HasValue)
                    consulta = consulta.Where(p => p.Activo == activo.Value);

                if (!string.IsNullOrWhiteSpace(busqueda))
                {
                    string termino = busqueda.Trim().ToLower();
                    consulta = consulta.Where(p =>
                        p.Nombre.ToLower().Contains(termino) ||
                        p.Clave.ToLower().Contains(termino));
                }

                var permisos = await consulta
                    .OrderBy(p => p.Orden)
                    .ThenBy(p => p.Nombre)
                    .Select(p => new PermisoModuloResponseDto
                    {
                        Id = p.Id_PermisoModulo,
                        Nombre = p.Nombre,
                        Clave = p.Clave,
                        Descripcion = p.Descripcion,
                        Orden = p.Orden,
                        Activo = p.Activo
                    })
                    .ToListAsync();

                return Ok(permisos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar los permisos de módulo.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar los permisos."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Permisos/arbol
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Devuelve los permisos activos agrupados por categoría y ordenados, para que el
        /// frontend pinte la matriz de permisos.
        ///
        /// La tabla permisos_modulos no tiene columna de categoría: la categoría se deriva
        /// del prefijo de la clave antes del primer separador ('.', '_', '-', ':' o '/'),
        /// por ejemplo "documentos.crear" → categoría "documentos". Las claves sin
        /// separador se agrupan en la categoría "general".
        /// </summary>
        [HttpGet("arbol")]
        public async Task<IActionResult> GetArbol()
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar permisos.");

            try
            {
                var permisos = await _context.PermisosModulos.AsNoTracking()
                    .Where(p => p.Activo)
                    .OrderBy(p => p.Orden)
                    .ThenBy(p => p.Nombre)
                    .Select(p => new PermisoModuloResponseDto
                    {
                        Id = p.Id_PermisoModulo,
                        Nombre = p.Nombre,
                        Clave = p.Clave,
                        Descripcion = p.Descripcion,
                        Orden = p.Orden,
                        Activo = p.Activo
                    })
                    .ToListAsync();

                // Se agrupa en memoria porque la categoría es una derivación de la clave
                // que SQL Server no puede calcular de forma portable.
                var arbol = permisos
                    .GroupBy(p => ObtenerCategoria(p.Clave))
                    .Select(g => new CategoriaPermisosDto
                    {
                        Categoria = g.Key,
                        Orden = g.Min(p => p.Orden),
                        Permisos = g.OrderBy(p => p.Orden).ThenBy(p => p.Nombre).ToList()
                    })
                    .OrderBy(c => c.Orden)
                    .ThenBy(c => c.Categoria)
                    .ToList();

                return Ok(arbol);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al construir el árbol de permisos.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al construir el árbol de permisos."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Permisos/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Obtiene un permiso de módulo por su identificador.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetPorId(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar permisos.");

            try
            {
                var permiso = await _context.PermisosModulos.AsNoTracking()
                    .Where(p => p.Id_PermisoModulo == id)
                    .Select(p => new PermisoModuloResponseDto
                    {
                        Id = p.Id_PermisoModulo,
                        Nombre = p.Nombre,
                        Clave = p.Clave,
                        Descripcion = p.Descripcion,
                        Orden = p.Orden,
                        Activo = p.Activo
                    })
                    .FirstOrDefaultAsync();

                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso con ID {id}."));

                return Ok(permiso);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el permiso {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Permisos
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Crea un permiso de módulo. La clave debe ser única (409 si ya existe).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] PermisoModuloCreateDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para crear permisos.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                string clave = dto.Clave.Trim().ToLower();

                if (await _context.PermisosModulos.AnyAsync(p => p.Clave.ToLower() == clave))
                    return Conflict(new MensajeDto("Ya existe un permiso con esa clave."));

                var permiso = new PermisoModulo
                {
                    Nombre = dto.Nombre.Trim(),
                    Clave = clave,
                    Descripcion = dto.Descripcion,
                    Orden = dto.Orden,
                    Activo = dto.Activo
                };

                _context.PermisosModulos.Add(permiso);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetPorId), new { id = permiso.Id_PermisoModulo }, new
                {
                    message = "Permiso creado correctamente.",
                    id = permiso.Id_PermisoModulo,
                    clave = permiso.Clave
                });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al crear el permiso.");
                return Conflict(new MensajeDto("No fue posible crear el permiso: la clave ya está registrada."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el permiso.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al crear el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Permisos/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Actualiza parcialmente un permiso de módulo.
        /// </summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Put(int id, [FromBody] PermisoModuloUpdateDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para modificar permisos.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var permiso = await _context.PermisosModulos.FirstOrDefaultAsync(p => p.Id_PermisoModulo == id);
                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso con ID {id}."));

                if (!string.IsNullOrWhiteSpace(dto.Clave))
                {
                    string clave = dto.Clave.Trim().ToLower();
                    if (clave != permiso.Clave.ToLower() &&
                        await _context.PermisosModulos.AnyAsync(p => p.Id_PermisoModulo != id && p.Clave.ToLower() == clave))
                        return Conflict(new MensajeDto("La clave ya está registrada por otro permiso."));

                    permiso.Clave = clave;
                }

                if (!string.IsNullOrWhiteSpace(dto.Nombre)) permiso.Nombre = dto.Nombre.Trim();
                if (dto.Descripcion is not null) permiso.Descripcion = dto.Descripcion;
                if (dto.Orden.HasValue) permiso.Orden = dto.Orden.Value;
                if (dto.Activo.HasValue) permiso.Activo = dto.Activo.Value;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Permiso actualizado correctamente.", id = permiso.Id_PermisoModulo });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al actualizar el permiso {Id}.", id);
                return Conflict(new MensajeDto("No fue posible actualizar el permiso: la clave ya está registrada."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el permiso {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al actualizar el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Permisos/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Baja lógica de un permiso de módulo. Las filas de roles_permisos_modulos se
        /// conservan como histórico, pero dejan de emitirse en el token al estar inactivo.
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para dar de baja permisos.");

            try
            {
                var permiso = await _context.PermisosModulos.FirstOrDefaultAsync(p => p.Id_PermisoModulo == id);
                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso con ID {id}."));

                if (!permiso.Activo)
                    return BadRequest(new MensajeDto("El permiso ya se encuentra inactivo."));

                permiso.Activo = false;
                await _context.SaveChangesAsync();

                return Ok(new { message = "Baja lógica del permiso realizada con éxito.", id = permiso.Id_PermisoModulo });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la baja lógica del permiso {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al dar de baja el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Permisos/roles/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Devuelve el rol con la lista de permisos de módulo que tiene asignados.
        /// </summary>
        [HttpGet("roles/{rolId:int}")]
        public async Task<IActionResult> GetPermisosRol(int rolId)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar permisos de roles.");

            try
            {
                var rol = await _context.Roles.AsNoTracking()
                    .Where(r => r.Id == rolId)
                    .Select(r => new { r.Id, r.Nombre, r.NivelAccesoId })
                    .FirstOrDefaultAsync();

                if (rol is null)
                    return NotFound(new MensajeDto($"No se encontró el rol con ID {rolId}."));

                var permisos = await _context.RolesPermisosModulos.AsNoTracking()
                    .Where(rp => rp.RolId == rolId && rp.PermisoModulo != null)
                    .OrderBy(rp => rp.PermisoModulo!.Orden)
                    .ThenBy(rp => rp.PermisoModulo!.Nombre)
                    .Select(rp => new PermisoModuloResponseDto
                    {
                        Id = rp.PermisoModulo!.Id_PermisoModulo,
                        Nombre = rp.PermisoModulo!.Nombre,
                        Clave = rp.PermisoModulo!.Clave,
                        Descripcion = rp.PermisoModulo!.Descripcion,
                        Orden = rp.PermisoModulo!.Orden,
                        Activo = rp.PermisoModulo!.Activo
                    })
                    .ToListAsync();

                return Ok(new RolPermisosResponseDto
                {
                    RolId = rol.Id,
                    RolNombre = rol.Nombre,
                    NivelAccesoId = rol.NivelAccesoId,
                    PermisoIds = permisos.Select(p => p.Id).ToList(),
                    Permisos = permisos
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar los permisos del rol {RolId}.", rolId);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar los permisos del rol."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Permisos/roles/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Sincroniza los permisos de un rol: deja exactamente los identificadores
        /// recibidos, agregando los nuevos y eliminando los que sobran.
        /// </summary>
        [HttpPut("roles/{rolId:int}")]
        public async Task<IActionResult> PutPermisosRol(int rolId, [FromBody] AsignarPermisosRolDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para asignar permisos a roles.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                if (!await _context.Roles.AnyAsync(r => r.Id == rolId))
                    return NotFound(new MensajeDto($"No se encontró el rol con ID {rolId}."));

                var solicitados = (dto.PermisoIds ?? new List<int>()).Distinct().ToList();

                // Validar que todos los identificadores existan antes de tocar la asignación.
                if (solicitados.Count > 0)
                {
                    var existentes = await _context.PermisosModulos
                        .Where(p => solicitados.Contains(p.Id_PermisoModulo))
                        .Select(p => p.Id_PermisoModulo)
                        .ToListAsync();

                    var inexistentes = solicitados.Except(existentes).ToList();
                    if (inexistentes.Count > 0)
                        return BadRequest(new MensajeDto($"Los siguientes permisos no existen: {string.Join(", ", inexistentes)}."));
                }

                var actuales = await _context.RolesPermisosModulos
                    .Where(rp => rp.RolId == rolId)
                    .ToListAsync();

                var idsActuales = actuales.Select(rp => rp.PermisoModuloId).ToHashSet();

                var porAgregar = solicitados.Where(id => !idsActuales.Contains(id)).ToList();
                var porEliminar = actuales.Where(rp => !solicitados.Contains(rp.PermisoModuloId)).ToList();

                if (porEliminar.Count > 0)
                    _context.RolesPermisosModulos.RemoveRange(porEliminar);

                foreach (int permisoId in porAgregar)
                {
                    _context.RolesPermisosModulos.Add(new RolPermisoModulo
                    {
                        RolId = rolId,
                        PermisoModuloId = permisoId,
                        FechaAsignacion = DateTime.Now
                    });
                }

                await _context.SaveChangesAsync();

                return Ok(new ResultadoAsignacionPermisosDto
                {
                    RolId = rolId,
                    Agregados = porAgregar.Count,
                    Eliminados = porEliminar.Count,
                    Total = solicitados.Count,
                    Mensaje = "Permisos del rol sincronizados correctamente."
                });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al sincronizar los permisos del rol {RolId}.", rolId);
                return Conflict(new MensajeDto("No fue posible sincronizar los permisos del rol por un conflicto de datos."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al sincronizar los permisos del rol {RolId}.", rolId);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al sincronizar los permisos del rol."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Permisos/catalogo-usuario?activo=&categoria=
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista el catálogo de permisos de recurso que pueden asignarse a usuarios.
        /// </summary>
        [HttpGet("catalogo-usuario")]
        public async Task<IActionResult> GetCatalogoUsuario([FromQuery] bool? activo, [FromQuery] string? categoria)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar el catálogo de permisos.");

            try
            {
                var consulta = _context.PermisosUsuarioCatalogo.AsNoTracking().AsQueryable();

                if (activo.HasValue)
                    consulta = consulta.Where(p => p.Activo == activo.Value);

                if (!string.IsNullOrWhiteSpace(categoria))
                {
                    string categoriaFiltro = categoria.Trim().ToLower();
                    consulta = consulta.Where(p => p.Categoria.ToLower() == categoriaFiltro);
                }

                var permisos = await consulta
                    .OrderBy(p => p.Categoria)
                    .ThenBy(p => p.Nombre)
                    .Select(p => new PermisoUsuarioCatalogoResponseDto
                    {
                        Id = p.Id,
                        Nombre = p.Nombre,
                        Clave = p.Clave,
                        Categoria = p.Categoria,
                        Descripcion = p.Descripcion,
                        Activo = p.Activo
                    })
                    .ToListAsync();

                return Ok(permisos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar el catálogo de permisos de usuario.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar el catálogo de permisos."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Permisos/catalogo-usuario/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Obtiene un permiso del catálogo de recursos por su identificador.
        /// </summary>
        [HttpGet("catalogo-usuario/{id:int}")]
        public async Task<IActionResult> GetCatalogoUsuarioPorId(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar el catálogo de permisos.");

            try
            {
                var permiso = await _context.PermisosUsuarioCatalogo.AsNoTracking()
                    .Where(p => p.Id == id)
                    .Select(p => new PermisoUsuarioCatalogoResponseDto
                    {
                        Id = p.Id,
                        Nombre = p.Nombre,
                        Clave = p.Clave,
                        Categoria = p.Categoria,
                        Descripcion = p.Descripcion,
                        Activo = p.Activo
                    })
                    .FirstOrDefaultAsync();

                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso de catálogo con ID {id}."));

                return Ok(permiso);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el permiso de catálogo {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Permisos/catalogo-usuario
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Crea un permiso del catálogo de recursos. La clave debe ser única (409 si ya existe).
        /// </summary>
        [HttpPost("catalogo-usuario")]
        public async Task<IActionResult> PostCatalogoUsuario([FromBody] PermisoUsuarioCatalogoCreateDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para crear permisos.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                string clave = dto.Clave.Trim().ToLower();

                if (await _context.PermisosUsuarioCatalogo.AnyAsync(p => p.Clave.ToLower() == clave))
                    return Conflict(new MensajeDto("Ya existe un permiso de catálogo con esa clave."));

                var permiso = new PermisoUsuarioCatalogo
                {
                    Nombre = dto.Nombre.Trim(),
                    Clave = clave,
                    Categoria = dto.Categoria.Trim().ToLower(),
                    Descripcion = dto.Descripcion,
                    Activo = dto.Activo
                };

                _context.PermisosUsuarioCatalogo.Add(permiso);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetCatalogoUsuarioPorId), new { id = permiso.Id }, new
                {
                    message = "Permiso de catálogo creado correctamente.",
                    id = permiso.Id,
                    clave = permiso.Clave
                });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al crear el permiso de catálogo.");
                return Conflict(new MensajeDto("No fue posible crear el permiso: la clave ya está registrada."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el permiso de catálogo.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al crear el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Permisos/catalogo-usuario/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Actualiza parcialmente un permiso del catálogo de recursos.
        /// </summary>
        [HttpPut("catalogo-usuario/{id:int}")]
        public async Task<IActionResult> PutCatalogoUsuario(int id, [FromBody] PermisoUsuarioCatalogoUpdateDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para modificar permisos.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var permiso = await _context.PermisosUsuarioCatalogo.FirstOrDefaultAsync(p => p.Id == id);
                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso de catálogo con ID {id}."));

                if (!string.IsNullOrWhiteSpace(dto.Clave))
                {
                    string clave = dto.Clave.Trim().ToLower();
                    if (clave != permiso.Clave.ToLower() &&
                        await _context.PermisosUsuarioCatalogo.AnyAsync(p => p.Id != id && p.Clave.ToLower() == clave))
                        return Conflict(new MensajeDto("La clave ya está registrada por otro permiso de catálogo."));

                    permiso.Clave = clave;
                }

                if (!string.IsNullOrWhiteSpace(dto.Nombre)) permiso.Nombre = dto.Nombre.Trim();
                if (!string.IsNullOrWhiteSpace(dto.Categoria)) permiso.Categoria = dto.Categoria.Trim().ToLower();
                if (dto.Descripcion is not null) permiso.Descripcion = dto.Descripcion;
                if (dto.Activo.HasValue) permiso.Activo = dto.Activo.Value;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Permiso de catálogo actualizado correctamente.", id = permiso.Id });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al actualizar el permiso de catálogo {Id}.", id);
                return Conflict(new MensajeDto("No fue posible actualizar el permiso: la clave ya está registrada."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el permiso de catálogo {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al actualizar el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Permisos/catalogo-usuario/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Baja lógica de un permiso del catálogo de recursos. Las asignaciones existentes
        /// se conservan como histórico pero dejan de contar al estar el permiso inactivo.
        /// </summary>
        [HttpDelete("catalogo-usuario/{id:int}")]
        public async Task<IActionResult> DeleteCatalogoUsuario(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para dar de baja permisos.");

            try
            {
                var permiso = await _context.PermisosUsuarioCatalogo.FirstOrDefaultAsync(p => p.Id == id);
                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso de catálogo con ID {id}."));

                if (!permiso.Activo)
                    return BadRequest(new MensajeDto("El permiso de catálogo ya se encuentra inactivo."));

                permiso.Activo = false;
                await _context.SaveChangesAsync();

                return Ok(new { message = "Baja lógica del permiso de catálogo realizada con éxito.", id = permiso.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la baja lógica del permiso de catálogo {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al dar de baja el permiso."));
            }
        }

        // ────────────────────────────────────────────────────────────────────────────
        // Auxiliares
        // ────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Deriva la categoría de un permiso a partir del prefijo de su clave antes del
        /// primer separador. Sin separador se usa "general".
        /// </summary>
        private static string ObtenerCategoria(string clave)
        {
            if (string.IsNullOrWhiteSpace(clave))
                return "general";

            int corte = clave.IndexOfAny(new[] { '.', '_', '-', ':', '/' });
            return corte > 0 ? clave[..corte].Trim().ToLower() : "general";
        }
    }
}
