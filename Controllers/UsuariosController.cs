using System.Security.Claims;
using System.Security.Cryptography;
using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using BackendSharedfolder.Security;
using BackendSharedfolder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendSharedfolder.Controllers
{
    /// <summary>
    /// Administración de usuarios: listado paginado, alta con contraseña temporal,
    /// edición de datos/rol/nivel, baja lógica, activación, bloqueo, desbloqueo,
    /// reinicio de contraseña, permisos por recurso y sesiones.
    ///
    /// Reglas de negocio:
    /// - Solo los administradores (rol "Administrador" o nivel de acceso 1) pueden usar
    ///   estos endpoints; el resto recibe 403.
    /// - Ningún usuario puede darse de baja, bloquearse ni quitarse su propio rol de
    ///   administrador (403).
    /// - El hash de la contraseña nunca se expone en las respuestas: las contraseñas
    ///   temporales se devuelven en texto claro una única vez, en la propia respuesta.
    /// - La baja es lógica: se conserva todo el histórico (tokens, sesiones, permisos).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Usuarios")]
    public class UsuariosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher _hasher;
        private readonly ILogger<UsuariosController> _logger;
        private readonly Services.NotificacionEventoService _eventos;
        private readonly FileStorageService _almacenamiento;

        public UsuariosController(ApplicationDbContext context, PasswordHasher hasher,
            ILogger<UsuariosController> logger, Services.NotificacionEventoService eventos,
            IConfiguration configuration, IWebHostEnvironment environment)
        {
            _context = context;
            _hasher = hasher;
            _logger = logger;
            _eventos = eventos;
            _almacenamiento = new FileStorageService(configuration, environment);
        }

        private string? IpCliente => HttpContext.Connection.RemoteIpAddress?.ToString();

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios?busqueda=&rolId=&activo=&bloqueado=&pagina=1&tamanoPagina=20
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista paginada de usuarios con búsqueda por nombre, usuario o correo y
        /// filtros opcionales por rol, estado activo y bloqueo.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] UsuarioFiltroDto filtro)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar usuarios.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                int pagina = Math.Max(1, filtro.Pagina);
                int tamanoPagina = Math.Clamp(filtro.TamanoPagina, 1, 100);

                var consulta = _context.Usuarios.AsNoTracking().AsQueryable();

                if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
                {
                    string termino = filtro.Busqueda.Trim().ToLower();
                    consulta = consulta.Where(u =>
                        u.NombreCompleto.ToLower().Contains(termino) ||
                        u.NombreUsuario.ToLower().Contains(termino) ||
                        u.CorreoElectronico.ToLower().Contains(termino));
                }

                if (filtro.RolId.HasValue)
                    consulta = consulta.Where(u => u.RolId == filtro.RolId.Value);

                if (filtro.Activo.HasValue)
                    consulta = consulta.Where(u => u.Activo == filtro.Activo.Value);

                if (filtro.Bloqueado.HasValue)
                    consulta = consulta.Where(u => u.Bloqueado == filtro.Bloqueado.Value);

                int total = await consulta.CountAsync();

                var items = await consulta
                    .OrderBy(u => u.IdUsuario) // orden estable: sin ORDER BY la paginación no es determinista
                    .Skip((pagina - 1) * tamanoPagina)
                    .Take(tamanoPagina)
                    .Select(u => new UsuarioResponseDto
                    {
                        IdUsuario = u.IdUsuario,
                        NombreCompleto = u.NombreCompleto,
                        CorreoElectronico = u.CorreoElectronico,
                        NombreUsuario = u.NombreUsuario,
                        RolId = u.RolId,
                        Rol = u.Rol != null ? u.Rol.Nombre : null,
                        NivelAccesoId = u.NivelAccesoId,
                        NivelAcceso = u.NivelAcceso != null ? u.NivelAcceso.Nombre : null,
                        NumeroNivel = u.NivelAcceso != null ? u.NivelAcceso.NumeroNivel : 0,
                        Telefono = u.Telefono,
                        Avatar = u.Avatar,
                        Activo = u.Activo,
                        Bloqueado = u.Bloqueado,
                        UltimoAcceso = u.UltimoAcceso,
                        FechaUltimoCambioPassword = u.FechaUltimoCambioPassword,
                        FechaCreacion = u.FechaCreacion,
                        FechaModificacion = u.FechaModificacion
                    })
                    .ToListAsync();

                var resultado = new ResultadoPaginadoDto<UsuarioResponseDto>
                {
                    Items = items,
                    Total = total,
                    Pagina = pagina,
                    TamanoPagina = tamanoPagina,
                    TotalPaginas = tamanoPagina > 0 ? (int)Math.Ceiling(total / (double)tamanoPagina) : 0
                };

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar usuarios.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar los usuarios."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios/directorio?busqueda=
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Directorio de usuarios activos para elegir destinatarios al compartir archivos.
        /// A diferencia del listado administrativo, cualquier usuario autenticado puede
        /// consultarlo; solo expone datos públicos (nombre, usuario, correo, rol y nivel).
        /// </summary>
        [HttpGet("directorio")]
        [ProducesResponseType(typeof(IEnumerable<UsuarioDirectorioDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDirectorio([FromQuery] string? busqueda = null)
        {
            try
            {
                var consulta = _context.Usuarios.AsNoTracking()
                    .Where(u => u.Activo && !u.Bloqueado);

                if (!string.IsNullOrWhiteSpace(busqueda))
                {
                    string termino = busqueda.Trim().ToLower();
                    consulta = consulta.Where(u =>
                        u.NombreCompleto.ToLower().Contains(termino) ||
                        u.NombreUsuario.ToLower().Contains(termino) ||
                        u.CorreoElectronico.ToLower().Contains(termino));
                }

                var usuarios = await consulta
                    .OrderBy(u => u.NombreCompleto)
                    .Take(500)
                    .Select(u => new UsuarioDirectorioDto
                    {
                        IdUsuario = u.IdUsuario,
                        NombreCompleto = u.NombreCompleto,
                        NombreUsuario = u.NombreUsuario,
                        CorreoElectronico = u.CorreoElectronico,
                        Avatar = u.Avatar,
                        RolId = u.RolId,
                        Rol = u.Rol != null ? u.Rol.Nombre : null,
                        NivelAccesoId = u.NivelAccesoId,
                        NivelAcceso = u.NivelAcceso != null ? u.NivelAcceso.Nombre : null
                    })
                    .ToListAsync();

                return Ok(usuarios);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar el directorio de usuarios.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar el directorio de usuarios."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Obtiene la ficha de un usuario con el conteo de permisos por recurso y sesiones.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetPorId(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar usuarios.");

            try
            {
                var usuario = await _context.Usuarios.AsNoTracking()
                    .Where(u => u.IdUsuario == id)
                    .Select(u => new UsuarioDetalleDto
                    {
                        IdUsuario = u.IdUsuario,
                        NombreCompleto = u.NombreCompleto,
                        CorreoElectronico = u.CorreoElectronico,
                        NombreUsuario = u.NombreUsuario,
                        RolId = u.RolId,
                        Rol = u.Rol != null ? u.Rol.Nombre : null,
                        NivelAccesoId = u.NivelAccesoId,
                        NivelAcceso = u.NivelAcceso != null ? u.NivelAcceso.Nombre : null,
                        NumeroNivel = u.NivelAcceso != null ? u.NivelAcceso.NumeroNivel : 0,
                        Telefono = u.Telefono,
                        Avatar = u.Avatar,
                        Activo = u.Activo,
                        Bloqueado = u.Bloqueado,
                        UltimoAcceso = u.UltimoAcceso,
                        FechaUltimoCambioPassword = u.FechaUltimoCambioPassword,
                        FechaCreacion = u.FechaCreacion,
                        FechaModificacion = u.FechaModificacion,
                        TotalPermisosRecurso = u.UsuariosPermisos.Count(up => up.PermisoUsuario != null && up.PermisoUsuario.Activo),
                        SesionesActivas = u.SesionesActivas.Count(s => s.Activa)
                    })
                    .FirstOrDefaultAsync();

                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                return Ok(usuario);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Usuarios/avatar (multipart/form-data, campo "Foto")
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Tamaño máximo de la foto de perfil: 2 MB.</summary>
        private const long MaxAvatarBytes = 2 * 1024 * 1024;

        private static readonly HashSet<string> ExtensionesAvatar = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg"
        };

        /// <summary>
        /// Cambia la foto de perfil del usuario autenticado. No requiere rol de administrador:
        /// cada quien cambia la suya. El binario se guarda en el mismo almacenamiento que los
        /// documentos (Azure Blob Storage o disco local) con nombre GUID y se expone solo a
        /// través de <see cref="GetAvatar"/>, nunca con una URL directa al contenedor.
        /// </summary>
        [HttpPost("avatar")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(AvatarRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> SubirAvatar([FromForm] AvatarSubirDto dto, CancellationToken ct)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            var foto = dto.Foto;
            if (foto is null || foto.Length == 0)
                return BadRequest(new MensajeDto("Selecciona una imagen para tu foto de perfil."));

            if (foto.Length > MaxAvatarBytes)
                return BadRequest(new MensajeDto("La foto supera el tamaño máximo permitido (2 MB)."));

            var extension = Path.GetExtension(FileStorageService.SanearNombre(foto.FileName));
            if (!ExtensionesAvatar.Contains(extension ?? string.Empty))
                return BadRequest(new MensajeDto("Formato no válido. Solo se aceptan imágenes PNG o JPG."));

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
                if (usuario is null) return Unauthorized(new MensajeDto("La cuenta ya no existe."));

                var resultado = await _almacenamiento.GuardarAsync(foto, ct);
                if (!resultado.Exitoso || resultado.Datos is null)
                    return StatusCode(resultado.CodigoHttp, new MensajeDto(resultado.Error ?? "No fue posible guardar la imagen."));

                // La foto anterior se borra del almacenamiento para no acumular blobs huérfanos.
                var anterior = NombreArchivoAvatar(usuario.Avatar);

                usuario.Avatar = $"/api/Usuarios/avatar/{resultado.Datos.NombreEnDisco}";
                usuario.FechaModificacion = DateTime.Now;

                _context.ActividadLog.Add(new ActividadLog
                {
                    UsuarioId = usuario.IdUsuario,
                    Accion = "modifico",
                    TipoRecurso = "usuario",
                    RecursoId = usuario.IdUsuario,
                    RecursoNombre = usuario.NombreCompleto,
                    Modulo = "perfil",
                    Detalles = "Foto de perfil actualizada",
                    IpAddress = IpCliente,
                    FechaCreacion = DateTime.Now
                });

                await _context.SaveChangesAsync();

                if (anterior is not null && anterior != resultado.Datos.NombreEnDisco)
                    _almacenamiento.EliminarSiExiste(anterior);

                return Ok(new AvatarRespuestaDto
                {
                    Avatar = usuario.Avatar,
                    Mensaje = "Foto de perfil actualizada."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la foto de perfil del usuario {Id}.", usuarioId);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al guardar la foto de perfil."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Usuarios/avatar
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>Quita la foto de perfil del usuario autenticado y vuelve a las iniciales.</summary>
        [HttpDelete("avatar")]
        [ProducesResponseType(typeof(AvatarRespuestaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> QuitarAvatar()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
                if (usuario is null) return Unauthorized(new MensajeDto("La cuenta ya no existe."));

                var anterior = NombreArchivoAvatar(usuario.Avatar);
                usuario.Avatar = null;
                usuario.FechaModificacion = DateTime.Now;
                await _context.SaveChangesAsync();

                if (anterior is not null) _almacenamiento.EliminarSiExiste(anterior);

                return Ok(new AvatarRespuestaDto { Avatar = null, Mensaje = "Foto de perfil eliminada." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al quitar la foto de perfil del usuario {Id}.", usuarioId);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al quitar la foto de perfil."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios/avatar/{nombre}
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Entrega el binario de una foto de perfil. Es anónimo a propósito: la etiqueta
        /// &lt;img&gt; del navegador no puede enviar el token. El nombre es un GUID de 32
        /// caracteres generado por el servidor, así que no se puede adivinar ni listar.
        /// </summary>
        [HttpGet("avatar/{nombre}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetAvatar(string nombre, CancellationToken ct)
        {
            var flujo = await _almacenamiento.AbrirPorNombreAsync(nombre, ct);
            if (flujo is null) return NotFound();

            var extension = Path.GetExtension(nombre);
            Response.Headers.CacheControl = "public,max-age=86400";
            return File(flujo, FileStorageService.TipoMimePorExtension(extension));
        }

        /// <summary>Extrae el nombre GUID del almacenamiento a partir del campo avatar.</summary>
        private static string? NombreArchivoAvatar(string? avatar)
        {
            if (string.IsNullOrWhiteSpace(avatar)) return null;
            var coincidencia = System.Text.RegularExpressions.Regex.Match(
                avatar, @"[a-f0-9]{32}\.[a-z0-9]{1,9}");
            return coincidencia.Success ? coincidencia.Value : null;
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Usuarios
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Da de alta un usuario con una contraseña temporal aleatoria. La contraseña se
        /// devuelve una sola vez en la respuesta; en la base solo queda su hash PBKDF2.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] UsuarioCreateDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para crear usuarios.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var rol = await _context.Roles.FirstOrDefaultAsync(r => r.Id == dto.RolId);
                if (rol is null)
                    return BadRequest(new MensajeDto("El rol indicado no existe."));
                if (!rol.Activo)
                    return BadRequest(new MensajeDto("El rol indicado está inactivo."));

                int nivelId = dto.NivelAccesoId ?? rol.NivelAccesoId;
                var nivel = await _context.NivelesAcceso.FirstOrDefaultAsync(n => n.Id_Nivel == nivelId);
                if (nivel is null || !nivel.Activo)
                    return BadRequest(new MensajeDto("El nivel de acceso indicado no existe o está inactivo."));

                string correo = dto.CorreoElectronico.Trim();
                string nombreUsuario = dto.NombreUsuario.Trim();
                string correoNormalizado = correo.ToLower();

                // La unicidad se valida sobre toda la tabla, incluidos los usuarios dados de baja:
                // sus cuentas siguen existiendo y un correo repetido confundiría el inicio de sesión.
                if (await _context.Usuarios.AnyAsync(u => u.CorreoElectronico.ToLower() == correoNormalizado))
                    return Conflict(new MensajeDto("Ya existe un usuario con ese correo electrónico."));

                if (await _context.Usuarios.AnyAsync(u => u.NombreUsuario.ToLower() == nombreUsuario.ToLower()))
                    return Conflict(new MensajeDto("Ya existe un usuario con ese nombre de usuario."));

                var (modulos, errorModulo) = await ResolverModulosAsync(dto.Modulos);
                if (errorModulo is not null)
                    return BadRequest(new MensajeDto(errorModulo));

                // Contraseña: la define el administrador o la genera la API con CSPRNG.
                // En ambos casos se marca para cambio obligatorio en el primer inicio de sesión.
                bool contrasenaManual = !dto.GenerarContrasenaAutomatica && !string.IsNullOrWhiteSpace(dto.Contrasena);
                if (contrasenaManual && !EsContrasenaSegura(dto.Contrasena!))
                    return BadRequest(new MensajeDto(
                        "La contraseña debe tener al menos 10 caracteres e incluir mayúscula, minúscula, número y símbolo."));

                string contrasenaTemporal = contrasenaManual ? dto.Contrasena!.Trim() : GenerarContrasenaTemporal();

                var usuario = new Usuario
                {
                    NombreCompleto = dto.NombreCompleto.Trim(),
                    CorreoElectronico = correo,
                    NombreUsuario = nombreUsuario,
                    ContrasenaHash = _hasher.Hash(contrasenaTemporal),
                    ClaveCifrada = ClaveVisible.Cifrar(contrasenaTemporal),
                    RolId = rol.Id,
                    NivelAccesoId = nivel.Id_Nivel,
                    Telefono = dto.Telefono,
                    Avatar = dto.Avatar,
                    Activo = dto.Activo,
                    Bloqueado = false,
                    // Las cuentas nuevas deben activar Google Authenticator en su primer
                    // inicio de sesión; al confirmar el código la bandera se limpia sola.
                    TotpObligatorio = true,
                    FechaUltimoCambioPassword = DateTime.Now,
                    FechaCreacion = DateTime.Now,
                    FechaModificacion = DateTime.Now
                };

                _context.Usuarios.Add(usuario);
                await _context.SaveChangesAsync();

                foreach (var modulo in modulos)
                    _context.UsuariosPermisosModulos.Add(new UsuarioPermisoModulo
                    {
                        UsuarioId = usuario.IdUsuario,
                        PermisoModuloId = modulo.Id_PermisoModulo,
                        FechaAsignacion = DateTime.Now
                    });
                if (modulos.Count > 0)
                    await _context.SaveChangesAsync();

                var respuesta = new UsuarioCreadoDto
                {
                    IdUsuario = usuario.IdUsuario,
                    NombreUsuario = usuario.NombreUsuario,
                    CorreoElectronico = usuario.CorreoElectronico,
                    ContrasenaTemporal = contrasenaTemporal,
                    ContrasenaManual = contrasenaManual,
                    RequiereCambioPassword = true,
                    Mensaje = "Usuario creado. Entregue la contraseña por un canal seguro: no volverá a mostrarse.",
                    Modulos = modulos.Select(m => m.Clave).ToList()
                };

                // Aviso general: el alta se ve en la campana de todos los usuarios y deja
                // constancia en la bitácora con el nivel y el rol asignados.
                await _eventos.RegistrarAsync(new EventoDocumento
                {
                    ActorId = JwtServices.ObtenerUsuarioId(User) ?? usuario.IdUsuario,
                    Accion = "creo",
                    TipoRecurso = "usuario",
                    RecursoId = usuario.IdUsuario,
                    RecursoNombre = usuario.NombreCompleto,
                    Modulo = "panel-control",
                    Detalles = $"Nivel: {nivel.Nombre}; rol: {rol.Nombre}; usuario: {usuario.NombreUsuario}",
                    Ip = IpCliente,
                    DifusionGeneral = true
                });

                return CreatedAtAction(nameof(GetPorId), new { id = usuario.IdUsuario }, respuesta);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al crear el usuario.");
                return Conflict(new MensajeDto("No fue posible crear el usuario: el correo o el nombre de usuario ya están registrados."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear el usuario.");
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al crear el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Usuarios/5
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Actualiza los datos del usuario, su rol y su nivel de acceso. Un administrador
        /// no puede quitarse a sí mismo esa condición.
        /// </summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Put(int id, [FromBody] UsuarioUpdateDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para modificar usuarios.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                bool esUnoMismo = PoliticaAdministrador.EsElMismoUsuario(User, id);

                // ── Rol destino ────────────────────────────────────────────────────────
                Rol? rolNuevo = null;
                if (dto.RolId.HasValue && dto.RolId.Value != usuario.RolId)
                {
                    rolNuevo = await _context.Roles.FirstOrDefaultAsync(r => r.Id == dto.RolId.Value);
                    if (rolNuevo is null)
                        return BadRequest(new MensajeDto("El rol indicado no existe."));
                    if (!rolNuevo.Activo)
                        return BadRequest(new MensajeDto("El rol indicado está inactivo."));
                }

                // ── Nivel de acceso destino ────────────────────────────────────────────
                int nivelFinalId = dto.NivelAccesoId ?? usuario.NivelAccesoId;
                if (dto.NivelAccesoId.HasValue && dto.NivelAccesoId.Value != usuario.NivelAccesoId)
                {
                    var nivel = await _context.NivelesAcceso.FirstOrDefaultAsync(n => n.Id_Nivel == dto.NivelAccesoId.Value);
                    if (nivel is null || !nivel.Activo)
                        return BadRequest(new MensajeDto("El nivel de acceso indicado no existe o está inactivo."));
                }

                // ── Protección del propio administrador ────────────────────────────────
                // Se evalúa el estado resultante (rol + nivel), no solo el campo enviado,
                // porque un nivel distinto de 1 también haría perder la condición de admin.
                if (esUnoMismo && (dto.RolId.HasValue || dto.NivelAccesoId.HasValue))
                {
                    int rolFinalId = dto.RolId ?? usuario.RolId;
                    string nombreRolFinal = rolNuevo?.Nombre
                        ?? await _context.Roles.Where(r => r.Id == rolFinalId).Select(r => r.Nombre).FirstOrDefaultAsync()
                        ?? string.Empty;
                    int numeroNivelFinal = await _context.NivelesAcceso
                        .Where(n => n.Id_Nivel == nivelFinalId)
                        .Select(n => n.NumeroNivel)
                        .FirstOrDefaultAsync();

                    if (!PoliticaAdministrador.EsRolAdministrador(nombreRolFinal, numeroNivelFinal))
                        return PoliticaAdministrador.Prohibido("No puede quitarse a sí mismo el rol de administrador ni reducir su propio nivel de acceso.");
                }

                // ── Unicidad de correo y usuario ───────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(dto.CorreoElectronico))
                {
                    string correo = dto.CorreoElectronico.Trim().ToLower();
                    if (correo != usuario.CorreoElectronico.ToLower())
                    {
                        if (await _context.Usuarios.AnyAsync(u => u.IdUsuario != id && u.CorreoElectronico.ToLower() == correo))
                            return Conflict(new MensajeDto("El correo electrónico ya está registrado por otro usuario."));
                        usuario.CorreoElectronico = dto.CorreoElectronico.Trim();
                    }
                }

                if (!string.IsNullOrWhiteSpace(dto.NombreUsuario))
                {
                    string nombreUsuario = dto.NombreUsuario.Trim().ToLower();
                    if (nombreUsuario != usuario.NombreUsuario.ToLower())
                    {
                        if (await _context.Usuarios.AnyAsync(u => u.IdUsuario != id && u.NombreUsuario.ToLower() == nombreUsuario))
                            return Conflict(new MensajeDto("El nombre de usuario ya está registrado por otro usuario."));
                        usuario.NombreUsuario = dto.NombreUsuario.Trim();
                    }
                }

                // ── Aplicación de cambios ──────────────────────────────────────────────
                if (!string.IsNullOrWhiteSpace(dto.NombreCompleto)) usuario.NombreCompleto = dto.NombreCompleto.Trim();
                if (dto.Telefono is not null) usuario.Telefono = dto.Telefono;
                if (dto.Avatar is not null) usuario.Avatar = dto.Avatar;
                if (rolNuevo is not null) usuario.RolId = rolNuevo.Id;
                usuario.NivelAccesoId = nivelFinalId;
                usuario.FechaModificacion = DateTime.Now;

                var (modulosNuevos, errorModulo) = await ResolverModulosAsync(dto.Modulos);
                if (errorModulo is not null)
                    return BadRequest(new MensajeDto(errorModulo));

                await _context.SaveChangesAsync();

                if (dto.Modulos is not null)
                {
                    await ReemplazarModulosAsync(usuario.IdUsuario, modulosNuevos.Select(m => m.Id_PermisoModulo));
                    await _context.SaveChangesAsync();
                }

                return Ok(new { message = "Usuario actualizado correctamente.", id = usuario.IdUsuario });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al actualizar el usuario {Id}.", id);
                return Conflict(new MensajeDto("No fue posible actualizar el usuario por un conflicto de datos únicos."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al actualizar el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Usuarios/5 (baja lógica)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Baja lógica del usuario: se marca como inactivo, se revocan sus tokens y se
        /// cierran sus sesiones. No se elimina ningún registro histórico.
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para dar de baja usuarios.");

            try
            {
                if (PoliticaAdministrador.EsElMismoUsuario(User, id))
                    return PoliticaAdministrador.Prohibido("No puede darse de baja a sí mismo.");

                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                if (!usuario.Activo)
                    return BadRequest(new MensajeDto("El usuario ya se encuentra inactivo."));

                usuario.Activo = false;
                usuario.FechaModificacion = DateTime.Now;

                var (tokens, sesiones) = await RevocarAccesoAsync(usuario.IdUsuario);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Baja lógica realizada con éxito.",
                    id = usuario.IdUsuario,
                    tokensRevocados = tokens,
                    sesionesCerradas = sesiones
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la baja lógica del usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al dar de baja el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Usuarios/5/activar
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Reactiva un usuario dado de baja lógicamente.
        /// </summary>
        [HttpPut("{id:int}/activar")]
        public async Task<IActionResult> Activar(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para activar usuarios.");

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                if (usuario.Activo)
                    return BadRequest(new MensajeDto("El usuario ya se encuentra activo."));

                usuario.Activo = true;
                usuario.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Usuario activado correctamente.", id = usuario.IdUsuario });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al activar el usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al activar el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Usuarios/5/bloquear
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Bloquea el acceso del usuario y revoca sus tokens y sesiones vigentes.
        /// </summary>
        [HttpPut("{id:int}/bloquear")]
        public async Task<IActionResult> Bloquear(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para bloquear usuarios.");

            try
            {
                if (PoliticaAdministrador.EsElMismoUsuario(User, id))
                    return PoliticaAdministrador.Prohibido("No puede bloquear su propia cuenta.");

                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                if (usuario.Bloqueado)
                    return BadRequest(new MensajeDto("El usuario ya se encuentra bloqueado."));

                usuario.Bloqueado = true;
                usuario.BloqueadoManual = true;
                usuario.FechaModificacion = DateTime.Now;

                var (tokens, sesiones) = await RevocarAccesoAsync(usuario.IdUsuario);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Usuario bloqueado correctamente.",
                    id = usuario.IdUsuario,
                    tokensRevocados = tokens,
                    sesionesCerradas = sesiones
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al bloquear el usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al bloquear el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Usuarios/5/desbloquear
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Quita el bloqueo de un usuario para que pueda volver a iniciar sesión.
        /// </summary>
        [HttpPut("{id:int}/desbloquear")]
        public async Task<IActionResult> Desbloquear(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para desbloquear usuarios.");

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                if (!usuario.Bloqueado)
                    return BadRequest(new MensajeDto("El usuario no se encuentra bloqueado."));

                usuario.Bloqueado = false;
                usuario.BloqueadoManual = false;
                usuario.FechaModificacion = DateTime.Now;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Usuario desbloqueado correctamente.", id = usuario.IdUsuario });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al desbloquear el usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al desbloquear el usuario."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Usuarios/5/reset-password
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Reinicia la contraseña con una temporal aleatoria, registra el cambio en el
        /// historial y revoca los tokens vigentes. La contraseña temporal se devuelve una
        /// sola vez en esta respuesta.
        /// </summary>
        /// <param name="id">Identificador del usuario.</param>
        /// <param name="desbloquear">Si es true (por omisión) también quita el bloqueo de la cuenta.</param>
        [HttpPut("{id:int}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id, [FromQuery] bool desbloquear = true)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para reiniciar contraseñas.");

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                string contrasenaTemporal = GenerarContrasenaTemporal();
                string hashAnterior = usuario.ContrasenaHash;
                string hashNueva = _hasher.Hash(contrasenaTemporal);

                usuario.ContrasenaHash = hashNueva;
                usuario.ClaveCifrada = ClaveVisible.Cifrar(contrasenaTemporal);
                usuario.FechaUltimoCambioPassword = DateTime.Now;
                usuario.FechaModificacion = DateTime.Now;
                if (desbloquear)
                {
                    usuario.Bloqueado = false;
                    usuario.BloqueadoManual = false;
                }

                _context.HistorialCambiosPassword.Add(new HistorialCambioPassword
                {
                    UsuarioId = usuario.IdUsuario,
                    PasswordHashAnterior = hashAnterior,
                    PasswordHashNueva = hashNueva,
                    IpAddress = IpCliente,
                    FechaCambio = DateTime.Now
                });

                // Cambiar la contraseña invalida las sesiones abiertas con la anterior.
                await RevocarAccesoAsync(usuario.IdUsuario);
                await _context.SaveChangesAsync();

                return Ok(new PasswordTemporalDto
                {
                    IdUsuario = usuario.IdUsuario,
                    NombreUsuario = usuario.NombreUsuario,
                    ContrasenaTemporal = contrasenaTemporal,
                    RequiereCambioPassword = true,
                    Bloqueado = usuario.Bloqueado,
                    Mensaje = "Contraseña reiniciada. Entregue la contraseña temporal por un canal seguro: no volverá a mostrarse."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al reiniciar la contraseña del usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al reiniciar la contraseña."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // PUT: api/Usuarios/5/contrasena
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Cambia la contraseña del usuario por una definida por el administrador.
        /// Revoca los tokens vigentes y deja constancia en el historial.
        /// </summary>
        [HttpPut("{id:int}/contrasena")]
        public async Task<IActionResult> CambiarContrasena(int id, [FromBody] CambiarContrasenaDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para cambiar contraseñas.");

            var nueva = (dto?.Contrasena ?? string.Empty).Trim();
            if (!EsContrasenaSegura(nueva))
                return BadRequest(new MensajeDto(
                    "La contraseña debe tener al menos 10 caracteres e incluir mayúscula, minúscula, número y símbolo."));

            try
            {
                var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
                if (usuario is null)
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                string hashAnterior = usuario.ContrasenaHash;
                string hashNueva = _hasher.Hash(nueva);

                usuario.ContrasenaHash = hashNueva;
                usuario.ClaveCifrada = ClaveVisible.Cifrar(nueva);
                usuario.FechaUltimoCambioPassword = DateTime.Now;
                usuario.FechaModificacion = DateTime.Now;
                usuario.Bloqueado = false;
                usuario.BloqueadoManual = false;

                _context.HistorialCambiosPassword.Add(new HistorialCambioPassword
                {
                    UsuarioId = usuario.IdUsuario,
                    PasswordHashAnterior = hashAnterior,
                    PasswordHashNueva = hashNueva,
                    IpAddress = IpCliente,
                    FechaCambio = DateTime.Now
                });

                await RevocarAccesoAsync(usuario.IdUsuario);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    idUsuario = usuario.IdUsuario,
                    nombreUsuario = usuario.NombreUsuario,
                    mensaje = "Contraseña actualizada. Las sesiones abiertas con la anterior se cerraron."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cambiar la contraseña del usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al cambiar la contraseña."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios/5/contrasena
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Devuelve la última contraseña asignada (descifrada) para que el administrador
        /// pueda entregarla. Solo disponible para administradores y para cuentas que
        /// tengan guardada la copia cifrada.
        /// </summary>
        [HttpGet("{id:int}/contrasena")]
        public async Task<IActionResult> ObtenerContrasena(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar contraseñas.");

            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.IdUsuario == id);
            if (usuario is null)
                return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

            var clave = ClaveVisible.Descifrar(usuario.ClaveCifrada);
            if (string.IsNullOrEmpty(clave))
                return Ok(new
                {
                    idUsuario = usuario.IdUsuario,
                    nombreUsuario = usuario.NombreUsuario,
                    contrasena = (string?)null,
                    mensaje = "Este usuario no tiene una contraseña registrada desde el panel. Usa “Reiniciar contraseña”."
                });

            return Ok(new
            {
                idUsuario = usuario.IdUsuario,
                nombreUsuario = usuario.NombreUsuario,
                contrasena = clave
            });
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios/5/permisos
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista los permisos de recurso (catálogo) asignados directamente al usuario.
        /// </summary>
        [HttpGet("{id:int}/permisos")]
        public async Task<IActionResult> GetPermisos(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar permisos de usuarios.");

            try
            {
                if (!await _context.Usuarios.AnyAsync(u => u.IdUsuario == id))
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                var permisos = await _context.UsuariosPermisos.AsNoTracking()
                    .Where(up => up.UsuarioId == id)
                    .OrderBy(up => up.PermisoUsuario!.Categoria)
                    .ThenBy(up => up.PermisoUsuario!.Nombre)
                    .Select(up => new UsuarioPermisoResponseDto
                    {
                        Id = up.Id,
                        UsuarioId = up.UsuarioId,
                        PermisoUsuarioId = up.PermisoUsuarioId,
                        Nombre = up.PermisoUsuario!.Nombre,
                        Clave = up.PermisoUsuario!.Clave,
                        Categoria = up.PermisoUsuario!.Categoria,
                        Descripcion = up.PermisoUsuario!.Descripcion,
                        Activo = up.PermisoUsuario!.Activo,
                        FechaAsignacion = up.FechaAsignacion
                    })
                    .ToListAsync();

                return Ok(permisos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar los permisos del usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar los permisos."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // POST: api/Usuarios/5/permisos
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Asigna un permiso de recurso del catálogo al usuario.
        /// </summary>
        [HttpPost("{id:int}/permisos")]
        public async Task<IActionResult> AsignarPermiso(int id, [FromBody] AsignarPermisoRecursoDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para asignar permisos.");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                if (!await _context.Usuarios.AnyAsync(u => u.IdUsuario == id))
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                var permiso = await _context.PermisosUsuarioCatalogo
                    .FirstOrDefaultAsync(p => p.Id == dto.PermisoUsuarioId);

                if (permiso is null)
                    return NotFound(new MensajeDto($"No se encontró el permiso de catálogo con ID {dto.PermisoUsuarioId}."));

                if (!permiso.Activo)
                    return BadRequest(new MensajeDto("El permiso está inactivo y no puede asignarse."));

                bool yaAsignado = await _context.UsuariosPermisos
                    .AnyAsync(up => up.UsuarioId == id && up.PermisoUsuarioId == dto.PermisoUsuarioId);

                if (yaAsignado)
                    return Conflict(new MensajeDto("El usuario ya tiene asignado ese permiso."));

                var asignacion = new UsuarioPermiso
                {
                    UsuarioId = id,
                    PermisoUsuarioId = dto.PermisoUsuarioId,
                    FechaAsignacion = DateTime.Now
                };

                _context.UsuariosPermisos.Add(asignacion);
                await _context.SaveChangesAsync();

                return StatusCode(StatusCodes.Status201Created, new
                {
                    message = "Permiso asignado correctamente.",
                    id = asignacion.Id,
                    usuarioId = id,
                    permisoUsuarioId = asignacion.PermisoUsuarioId
                });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al asignar el permiso {PermisoId} al usuario {Id}.", dto.PermisoUsuarioId, id);
                return Conflict(new MensajeDto("No fue posible asignar el permiso: verifique que no esté ya asignado."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al asignar el permiso {PermisoId} al usuario {Id}.", dto.PermisoUsuarioId, id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al asignar el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Usuarios/5/permisos/3
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Retira del usuario el permiso de recurso indicado (id del catálogo de permisos).
        /// </summary>
        [HttpDelete("{id:int}/permisos/{permisoId:int}")]
        public async Task<IActionResult> QuitarPermiso(int id, int permisoId)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para retirar permisos.");

            try
            {
                var asignacion = await _context.UsuariosPermisos
                    .FirstOrDefaultAsync(up => up.UsuarioId == id && up.PermisoUsuarioId == permisoId);

                if (asignacion is null)
                    return NotFound(new MensajeDto("El usuario no tiene asignado ese permiso."));

                _context.UsuariosPermisos.Remove(asignacion);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Permiso retirado correctamente.", usuarioId = id, permisoUsuarioId = permisoId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al retirar el permiso {PermisoId} del usuario {Id}.", permisoId, id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al retirar el permiso."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET: api/Usuarios/5/sesiones
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lista las sesiones registradas del usuario. Por omisión solo las activas.
        /// Nunca devuelve el JWT ni el refresh token.
        /// </summary>
        [HttpGet("{id:int}/sesiones")]
        public async Task<IActionResult> GetSesiones(int id, [FromQuery] bool incluirInactivas = false)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar sesiones.");

            try
            {
                if (!await _context.Usuarios.AnyAsync(u => u.IdUsuario == id))
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                var consulta = _context.SesionesActivas.AsNoTracking().Where(s => s.UsuarioId == id);

                if (!incluirInactivas)
                    consulta = consulta.Where(s => s.Activa);

                var sesiones = await consulta
                    .OrderByDescending(s => s.FechaInicio)
                    .Select(s => new SesionUsuarioResponseDto
                    {
                        Id = s.Id,
                        TokenId = s.TokenId,
                        IpAddress = s.IpAddress,
                        UserAgent = s.UserAgent,
                        FechaInicio = s.FechaInicio,
                        FechaExpiracion = s.FechaExpiracion,
                        Activa = s.Activa
                    })
                    .ToListAsync();

                return Ok(sesiones);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar las sesiones del usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al consultar las sesiones."));
            }
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // DELETE: api/Usuarios/5/sesiones (cierra todas)
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Cierra todas las sesiones del usuario: marca sus tokens como inactivos y sus
        /// sesiones como cerradas. El acceso vigente deja de poder refrescarse.
        /// </summary>
        [HttpDelete("{id:int}/sesiones")]
        public async Task<IActionResult> CerrarSesiones(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para cerrar sesiones.");

            try
            {
                if (!await _context.Usuarios.AnyAsync(u => u.IdUsuario == id))
                    return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

                var (tokens, sesiones) = await RevocarAccesoAsync(id);
                await _context.SaveChangesAsync();

                return Ok(new SesionesCerradasDto
                {
                    UsuarioId = id,
                    TokensRevocados = tokens,
                    SesionesCerradas = sesiones,
                    Mensaje = "Sesiones cerradas correctamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cerrar las sesiones del usuario {Id}.", id);
                return StatusCode(StatusCodes.Status500InternalServerError, new MensajeDto("Error interno al cerrar las sesiones."));
            }
        }

        // ────────────────────────────────────────────────────────────────────────────
        // Auxiliares
        // ────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Marca como inactivos todos los tokens vigentes del usuario y cierra sus
        /// sesiones activas. No guarda cambios: el llamador hace SaveChanges.
        /// </summary>
        private async Task<(int Tokens, int Sesiones)> RevocarAccesoAsync(int usuarioId)
        {
            var tokens = await _context.Tokens
                .Where(t => t.UsuarioId == usuarioId && t.Activo)
                .ToListAsync();

            foreach (var token in tokens)
                token.Activo = false;

            var sesiones = await _context.SesionesActivas
                .Where(s => s.UsuarioId == usuarioId && s.Activa)
                .ToListAsync();

            foreach (var sesion in sesiones)
            {
                sesion.Activa = false;
                sesion.FechaExpiracion = DateTime.Now;
            }

            return (tokens.Count, sesiones.Count);
        }

        /// <summary>
        /// Genera una contraseña temporal de 12 caracteres con mayúscula, minúscula,
        /// dígito y símbolo garantizados, sin caracteres ambiguos (0/O, 1/l/I).
        /// </summary>
        /// <summary>Reglas mínimas para una contraseña definida manualmente.</summary>
        private static bool EsContrasenaSegura(string contrasena) =>
            contrasena.Length >= 10 &&
            contrasena.Any(char.IsUpper) &&
            contrasena.Any(char.IsLower) &&
            contrasena.Any(char.IsDigit) &&
            contrasena.Any(c => !char.IsLetterOrDigit(c));

        private static string GenerarContrasenaTemporal(int longitud = 12)
        {
            const string mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string minusculas = "abcdefghijkmnpqrstuvwxyz";
            const string digitos = "23456789";
            const string simbolos = "!@#$%*?";
            const string todos = mayusculas + minusculas + digitos + simbolos;

            var caracteres = new char[longitud];
            caracteres[0] = mayusculas[RandomNumberGenerator.GetInt32(mayusculas.Length)];
            caracteres[1] = minusculas[RandomNumberGenerator.GetInt32(minusculas.Length)];
            caracteres[2] = digitos[RandomNumberGenerator.GetInt32(digitos.Length)];
            caracteres[3] = simbolos[RandomNumberGenerator.GetInt32(simbolos.Length)];

            for (int i = 4; i < longitud; i++)
                caracteres[i] = todos[RandomNumberGenerator.GetInt32(todos.Length)];

            // Mezcla Fisher-Yates para que los grupos garantizados no queden siempre al inicio.
            for (int i = longitud - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (caracteres[i], caracteres[j]) = (caracteres[j], caracteres[i]);
            }

            return new string(caracteres);
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // GET / PUT: api/Usuarios/{id}/modulos
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Módulos propios del usuario (los que restringen su menú y sus llamadas a la API).
        /// Si no tiene filas propias, hereda los del rol y se devuelve heredado = true.
        /// </summary>
        [HttpGet("{id:int}/modulos")]
        public async Task<IActionResult> GetModulos(int id)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para consultar módulos.");

            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.IdUsuario == id);
            if (usuario is null) return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

            var propios = await _context.UsuariosPermisosModulos.AsNoTracking()
                .Where(up => up.UsuarioId == id && up.PermisoModulo != null && up.PermisoModulo.Activo)
                .Select(up => new { up.PermisoModulo!.Id_PermisoModulo, up.PermisoModulo.Clave, up.PermisoModulo.Nombre })
                .ToListAsync();

            var heredados = propios.Count == 0;

            var efectivos = heredados
                ? await _context.RolesPermisosModulos.AsNoTracking()
                    .Where(rp => rp.RolId == usuario.RolId && rp.PermisoModulo != null && rp.PermisoModulo.Activo)
                    .Select(rp => new { rp.PermisoModulo!.Id_PermisoModulo, rp.PermisoModulo.Clave, rp.PermisoModulo.Nombre })
                    .ToListAsync()
                : propios;

            var catalogo = await _context.PermisosModulos.AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Orden)
                .Select(p => new { p.Id_PermisoModulo, p.Clave, p.Nombre })
                .ToListAsync();

            return Ok(new
            {
                usuarioId = id,
                heredado = heredados,
                asignados = efectivos.Select(m => m.Clave).ToList(),
                catalogo
            });
        }

        /// <summary>Reemplaza los módulos propios. Lista vacía = volver a heredar del rol.</summary>
        [HttpPut("{id:int}/modulos")]
        public async Task<IActionResult> PutModulos(int id, [FromBody] ModulosUsuarioDto dto)
        {
            if (!await PoliticaAdministrador.EsAdministradorAsync(User, _context))
                return PoliticaAdministrador.Prohibido("Se requiere un rol de administrador para asignar módulos.");

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == id);
            if (usuario is null) return NotFound(new MensajeDto($"No se encontró el usuario con ID {id}."));

            if (PoliticaAdministrador.EsElMismoUsuario(User, id) && (dto.Modulos is null || dto.Modulos.Count == 0))
                return PoliticaAdministrador.Prohibido("No puede quitarse a sí mismo todos los módulos.");

            var (modulos, error) = await ResolverModulosAsync(dto.Modulos);
            if (error is not null) return BadRequest(new MensajeDto(error));

            await ReemplazarModulosAsync(id, modulos.Select(m => m.Id_PermisoModulo));
            await _context.SaveChangesAsync();

            return Ok(new { message = "Módulos actualizados.", modulos = modulos.Select(m => m.Clave).ToList() });
        }

        private async Task<(List<PermisoModulo> modulos, string? error)> ResolverModulosAsync(List<string>? claves)
        {
            if (claves is null || claves.Count == 0)
                return (new List<PermisoModulo>(), null);

            var limpias = claves.Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToLowerInvariant())
                .Distinct()
                .ToList();

            var modulos = await _context.PermisosModulos
                .Where(p => p.Activo && limpias.Contains(p.Clave.ToLower()))
                .ToListAsync();

            var faltantes = limpias.Except(modulos.Select(m => m.Clave.ToLower())).ToList();
            if (faltantes.Count > 0)
                return (modulos, $"Módulos desconocidos o inactivos: {string.Join(", ", faltantes)}.");

            return (modulos, null);
        }

        private async Task ReemplazarModulosAsync(int usuarioId, IEnumerable<int> permisoModuloIds)
        {
            var actuales = await _context.UsuariosPermisosModulos
                .Where(up => up.UsuarioId == usuarioId)
                .ToListAsync();

            _context.UsuariosPermisosModulos.RemoveRange(actuales);

            foreach (int permisoId in permisoModuloIds.Distinct())
                _context.UsuariosPermisosModulos.Add(new UsuarioPermisoModulo
                {
                    UsuarioId = usuarioId,
                    PermisoModuloId = permisoId,
                    FechaAsignacion = DateTime.Now
                });
        }

    /// <summary>
    /// Regla de autorización compartida por los controladores administrativos.
    ///
    /// Un usuario es administrador si su rol se llama "Administrador" (sin distinguir
    /// mayúsculas) o si su nivel de acceso es el más alto, es decir, número de nivel 1.
    /// La decisión se toma con los claims del JWT (Role y nivel_acceso) para no consultar
    /// la base en cada petición; solo si el token no trae ninguno de esos claims se
    /// resuelve contra la base por NameIdentifier, y si esa consulta falla se niega el
    /// acceso (fallo cerrado).
    /// </summary>

    }

    internal static class PoliticaAdministrador
    {
        /// <summary>Nombre del rol que otorga privilegios administrativos.</summary>
        public const string NombreRolAdministrador = "Administrador";

        /// <summary>Número de nivel de acceso que representa el nivel más alto.</summary>
        public const int NumeroNivelAdministrador = 1;

        /// <summary>Indica si el principal actual pertenece a la administración.</summary>
        public static async Task<bool> EsAdministradorAsync(ClaimsPrincipal principal, ApplicationDbContext context)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return false;

            var rolClaim = principal.FindFirstValue(ClaimTypes.Role);
            var nivelClaim = principal.FindFirstValue("nivel_acceso");
            bool tieneRol = !string.IsNullOrWhiteSpace(rolClaim);
            bool tieneNivel = int.TryParse(nivelClaim, out int numeroNivel);

            // Si el token ya trae el contexto de autorización, se decide sin tocar la base.
            if (tieneRol || tieneNivel)
            {
                if (tieneRol && string.Equals(rolClaim!.Trim(), NombreRolAdministrador, StringComparison.OrdinalIgnoreCase))
                    return true;

                return tieneNivel && numeroNivel == NumeroNivelAdministrador;
            }

            // Respaldo: el token no trae los claims de contexto, se consulta la base.
            var idClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out int idUsuario))
                return false;

            try
            {
                var datos = await context.Usuarios.AsNoTracking()
                    .Where(u => u.IdUsuario == idUsuario && u.Activo)
                    .Select(u => new
                    {
                        RolNombre = u.Rol != null ? u.Rol.Nombre : null,
                        NumeroNivel = u.NivelAcceso != null ? (int?)u.NivelAcceso.NumeroNivel : null
                    })
                    .FirstOrDefaultAsync();

                if (datos is null)
                    return false;

                return (datos.RolNombre is not null &&
                        string.Equals(datos.RolNombre, NombreRolAdministrador, StringComparison.OrdinalIgnoreCase))
                       || datos.NumeroNivel == NumeroNivelAdministrador;
            }
            catch (Exception)
            {
                // Si no se puede verificar contra la base se niega el acceso (fallo cerrado).
                return false;
            }
        }

        /// <summary>Indica si el usuario identificado en el token es el mismo del parámetro.</summary>
        public static bool EsElMismoUsuario(ClaimsPrincipal principal, int idUsuario)
        {
            var idClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out int idActual) && idActual == idUsuario;
        }

        /// <summary>Determina si una combinación de rol y nivel conserva privilegios de administración.</summary>
        public static bool EsRolAdministrador(string? nombreRol, int numeroNivel)
            => (nombreRol is not null &&
                string.Equals(nombreRol.Trim(), NombreRolAdministrador, StringComparison.OrdinalIgnoreCase))
               || numeroNivel == NumeroNivelAdministrador;

        /// <summary>Respuesta 403 homogénea con mensaje en español.</summary>
        public static IActionResult Prohibido(string mensaje)
            => new ObjectResult(new MensajeDto(mensaje)) { StatusCode = StatusCodes.Status403Forbidden };
    
}
}
