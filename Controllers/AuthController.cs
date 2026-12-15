using System.Security.Claims;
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
    /// Autenticación de usuarios: inicio de sesión, refresco de token, cierre de sesión
    /// y consulta de la sesión actual.
    ///
    /// Reglas aplicadas:
    /// - Un usuario inactivo o bloqueado no puede iniciar sesión.
    /// - Cada intento (correcto o fallido) queda registrado en IntentosLogin con IP y
    ///   agente de usuario, para auditoría.
    /// - Tras N intentos fallidos consecutivos dentro de la ventana configurada, la
    ///   cuenta se bloquea hasta que un administrador la desbloquee.
    /// - El refresh token rota en cada uso: el anterior se marca inactivo, de modo que
    ///   un token robado deja de servir en cuanto el legítimo se refresca.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("Autenticación")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly JwtServices _jwt;
        private readonly PasswordHasher _hasher;
        private readonly IConfiguration _configuration;

        public AuthController(ApplicationDbContext context, JwtServices jwt, PasswordHasher hasher, IConfiguration configuration)
        {
            _context = context;
            _jwt = jwt;
            _hasher = hasher;
            _configuration = configuration;
        }

        private int MaxIntentos => int.TryParse(_configuration["Security:MaxIntentosFallidos"], out int n) ? n : 5;
        private int MinutosBloqueo => int.TryParse(_configuration["Security:MinutosBloqueo"], out int n) ? n : 15;
        private int DiasCambioPassword => int.TryParse(_configuration["Security:DiasCambioPassword"], out int n) && n > 0 ? n : 90;

        private string? IpCliente => HttpContext.Connection.RemoteIpAddress?.ToString();
        private string? AgenteCliente => Request.Headers.UserAgent.ToString();

        /// <summary>
        /// Inicia sesión con nombre de usuario o correo electrónico.
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            string identificador = dto.Usuario.Trim();

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .Include(u => u.NivelAcceso)
                .FirstOrDefaultAsync(u => u.NombreUsuario == identificador || u.CorreoElectronico == identificador);

            if (usuario is null)
            {
                await RegistrarIntentoAsync(null, identificador, false, "Usuario no encontrado");
                return Unauthorized(new MensajeDto("Usuario y/o contraseña inválidos."));
            }

            if (!usuario.Activo)
            {
                await RegistrarIntentoAsync(usuario.IdUsuario, identificador, false, "Usuario inactivo");
                return Unauthorized(new MensajeDto("La cuenta está desactivada. Contacte al administrador."));
            }

            // Bloqueo hecho por un administrador: no hay desbloqueo automático y el
            // login responde con un código propio para mostrar el modal de aviso.
            if (usuario.Bloqueado && usuario.BloqueadoManual)
            {
                await RegistrarIntentoAsync(usuario.IdUsuario, identificador, false, "Cuenta bloqueada por administrador");
                return Unauthorized(new
                {
                    mensaje = "El usuario ha sido bloqueado. Contacta a soporte técnico o al responsable de tu área.",
                    codigo = "usuario_bloqueado"
                });
            }

            if (usuario.Bloqueado)
            {
                // Se desbloquea automáticamente cuando la ventana de bloqueo ya expiró.
                var ultimoFallo = await _context.IntentosLogin
                    .Where(i => i.UsuarioId == usuario.IdUsuario && !i.Exitoso)
                    .OrderByDescending(i => i.FechaIntento)
                    .Select(i => (DateTime?)i.FechaIntento)
                    .FirstOrDefaultAsync();

                if (ultimoFallo.HasValue && ultimoFallo.Value.AddMinutes(MinutosBloqueo) > DateTime.Now)
                {
                    await RegistrarIntentoAsync(usuario.IdUsuario, identificador, false, "Cuenta bloqueada");
                    return Unauthorized(new MensajeDto($"La cuenta está bloqueada por intentos fallidos. Intente de nuevo en {MinutosBloqueo} minutos."));
                }

                usuario.Bloqueado = false;
            }

            bool requiereRehash;
            bool valida = _hasher.Verify(dto.Contrasena, usuario.ContrasenaHash, out requiereRehash);

            if (!valida)
            {
                await RegistrarIntentoAsync(usuario.IdUsuario, identificador, false, "Contraseña incorrecta");

                int fallos = await _context.IntentosLogin.CountAsync(i =>
                    i.UsuarioId == usuario.IdUsuario &&
                    !i.Exitoso &&
                    i.FechaIntento >= DateTime.Now.AddMinutes(-MinutosBloqueo));

                if (fallos >= MaxIntentos)
                {
                    usuario.Bloqueado = true;
                    usuario.FechaModificacion = DateTime.Now;
                    await _context.SaveChangesAsync();
                }

                return Unauthorized(new MensajeDto("Usuario y/o contraseña inválidos."));
            }

            // Contraseña correcta: si venía de un formato heredado se migra al nuevo.
            if (requiereRehash)
            {
                usuario.ContrasenaHash = _hasher.Hash(dto.Contrasena);
                usuario.FechaUltimoCambioPassword = DateTime.Now;
            }

            // Toda cuenta sin doble factor activo (nueva, primer ingreso o existente que
            // aún no lo activó) debe activarlo antes de usar los módulos. Se deja marcado
            // en la base para que también se exija al recargar la página o renovar el token.
            if (!usuario.TotpHabilitado)
                usuario.TotpObligatorio = true;

            usuario.UltimoAcceso = DateTime.Now;
            usuario.FechaModificacion = DateTime.Now;

            // Cuenta con doble factor: no se abre la sesión todavía. Se devuelve un token
            // temporal de 5 minutos y el frontend pide el código de Google Authenticator.
            if (usuario.TotpHabilitado && !string.IsNullOrWhiteSpace(usuario.TotpSecret))
            {
                await _context.SaveChangesAsync();
                return Ok(new RequiereDobleFactorDto
                {
                    TokenTemporal = _jwt.GenerateTokenTemporal(usuario.IdUsuario),
                    Usuario = usuario.NombreUsuario
                });
            }

            var respuesta = await CrearSesionAsync(usuario, identificador);
            return Ok(respuesta);
        }

        /// <summary>
        /// Segundo paso del login: valida el código de 6 dígitos de Google Authenticator
        /// contra el token temporal y, si es correcto, abre la sesión igual que el login.
        /// </summary>
        [HttpPost("login/2fa")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> LoginDobleFactor([FromBody] LoginDobleFactorDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            int? usuarioId = _jwt.ValidarTokenTemporal(dto.TokenTemporal);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("El tiempo para escribir el código expiró. Vuelve a iniciar sesión."));

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .Include(u => u.NivelAcceso)
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);

            if (usuario is null || !usuario.Activo || usuario.Bloqueado)
                return Unauthorized(new MensajeDto("La cuenta ya no está habilitada."));

            if (!usuario.TotpHabilitado || string.IsNullOrWhiteSpace(usuario.TotpSecret))
                return Unauthorized(new MensajeDto("La cuenta no tiene doble factor activo."));

            if (!TotpService.Verificar(usuario.TotpSecret, dto.Codigo))
            {
                await RegistrarIntentoAsync(usuario.IdUsuario, usuario.NombreUsuario, false, "Código de doble factor incorrecto");
                return Unauthorized(new MensajeDto("El código no es válido. Revisa la hora de tu teléfono e inténtalo de nuevo."));
            }

            usuario.UltimoAcceso = DateTime.Now;
            usuario.FechaModificacion = DateTime.Now;

            var respuesta = await CrearSesionAsync(usuario, usuario.NombreUsuario);
            return Ok(respuesta);
        }

        /// <summary>
        /// Estado del doble factor del usuario autenticado.
        /// </summary>
        [HttpGet("2fa")]
        [Authorize]
        [ProducesResponseType(typeof(DobleFactorEstadoDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> EstadoDobleFactor()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
            if (usuario is null)
                return Unauthorized(new MensajeDto("El usuario ya no existe."));

            return Ok(ConstruirEstadoDobleFactor(usuario));
        }

        /// <summary>
        /// Genera un secreto nuevo (o reemplaza el anterior) y devuelve la URI otpauth
        /// para que el frontend pinte el QR. Aún no queda activo: eso pasa en /2fa/activar.
        /// </summary>
        [HttpPost("2fa/iniciar")]
        [Authorize]
        [ProducesResponseType(typeof(DobleFactorEstadoDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> IniciarDobleFactor()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
            if (usuario is null || !usuario.Activo)
                return Unauthorized(new MensajeDto("La cuenta ya no está habilitada."));

            usuario.TotpSecret = TotpService.GenerarSecreto();
            usuario.TotpHabilitado = false;
            usuario.TotpVerificadoEn = null;
            usuario.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            var estado = ConstruirEstadoDobleFactor(usuario);
            estado.Secreto = usuario.TotpSecret;
            estado.Otpauth = TotpService.ConstruirOtpauth(estado.Emisor, estado.Cuenta, usuario.TotpSecret);
            return Ok(estado);
        }

        /// <summary>
        /// Activa el doble factor cuando el usuario demuestra que su app genera los
        /// códigos correctos para el secreto recién entregado.
        /// </summary>
        [HttpPost("2fa/activar")]
        [Authorize]
        [ProducesResponseType(typeof(DobleFactorEstadoDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ActivarDobleFactor([FromBody] ActivarDobleFactorDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
            if (usuario is null || !usuario.Activo)
                return Unauthorized(new MensajeDto("La cuenta ya no está habilitada."));

            if (string.IsNullOrWhiteSpace(usuario.TotpSecret))
                return BadRequest(new MensajeDto("Primero genera el código QR para vincular tu app."));

            if (!TotpService.Verificar(usuario.TotpSecret, dto.Codigo))
                return BadRequest(new MensajeDto("El código no coincide. Verifica la hora de tu teléfono y vuelve a intentarlo."));

            usuario.TotpHabilitado = true;
            usuario.TotpVerificadoEn = DateTime.Now;
            usuario.TotpObligatorio = false;
            usuario.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            return Ok(ConstruirEstadoDobleFactor(usuario));
        }

        /// <summary>
        /// Desactiva el doble factor. Exige la contraseña actual para que nadie pueda
        /// quitarlo desde una sesión abierta sin conocerla.
        /// </summary>
        [HttpPost("2fa/desactivar")]
        [Authorize]
        [ProducesResponseType(typeof(DobleFactorEstadoDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DesactivarDobleFactor([FromBody] DesactivarDobleFactorDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
            if (usuario is null || !usuario.Activo)
                return Unauthorized(new MensajeDto("La cuenta ya no está habilitada."));

            if (!_hasher.Verify(dto.Contrasena, usuario.ContrasenaHash, out _))
                return BadRequest(new MensajeDto("La contraseña no es correcta."));

            usuario.TotpHabilitado = false;
            usuario.TotpSecret = null;
            usuario.TotpVerificadoEn = null;
            usuario.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            return Ok(ConstruirEstadoDobleFactor(usuario));
        }

        /// <summary>
        /// Reinicia (borra) el doble factor de una cuenta cuya app ya no sirve:
        /// teléfono nuevo, app desinstalada o un secreto que no corresponde a la app
        /// del usuario. Exige usuario y contraseña (el usuario perdió el segundo factor,
        /// por eso no hay código que pedir). El siguiente inicio de sesión exige la
        /// activación con un QR nuevo, igual que una cuenta sin doble factor.
        /// Los intentos fallidos cuentan para el bloqueo por intentos.
        /// </summary>
        [HttpPost("2fa/reiniciar")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ReiniciarDobleFactor([FromBody] LoginRequestDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            string identificador = (dto.Usuario ?? string.Empty).Trim();
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == identificador || u.CorreoElectronico == identificador);
            if (usuario is null || !usuario.Activo)
            {
                await RegistrarIntentoAsync(null, identificador, false, "Usuario no encontrado (reinicio 2FA)");
                return Unauthorized(new MensajeDto("Usuario y/o contraseña inválidos."));
            }

            if (usuario.Bloqueado && usuario.BloqueadoManual)
                return Unauthorized(new MensajeDto("La cuenta está bloqueada. Contacta a soporte técnico."));

            if (usuario.Bloqueado)
            {
                var ultimoFallo = await _context.IntentosLogin
                    .Where(i => i.UsuarioId == usuario.IdUsuario && !i.Exitoso)
                    .OrderByDescending(i => i.FechaIntento)
                    .Select(i => (DateTime?)i.FechaIntento)
                    .FirstOrDefaultAsync();
                if (ultimoFallo.HasValue && ultimoFallo.Value.AddMinutes(MinutosBloqueo) > DateTime.Now)
                    return Unauthorized(new MensajeDto($"La cuenta está bloqueada por intentos fallidos. Intente de nuevo en {MinutosBloqueo} minutos."));
                usuario.Bloqueado = false;
            }

            if (!_hasher.Verify(dto.Contrasena, usuario.ContrasenaHash, out _))
            {
                await RegistrarIntentoAsync(usuario.IdUsuario, identificador, false, "Contraseña incorrecta (reinicio 2FA)");
                int fallos = await _context.IntentosLogin.CountAsync(i =>
                    i.UsuarioId == usuario.IdUsuario && !i.Exitoso &&
                    i.FechaIntento >= DateTime.Now.AddMinutes(-MinutosBloqueo));
                if (fallos >= MaxIntentos)
                {
                    usuario.Bloqueado = true;
                    usuario.FechaModificacion = DateTime.Now;
                }
                await _context.SaveChangesAsync();
                return Unauthorized(new MensajeDto("Usuario y/o contraseña inválidos."));
            }

            usuario.TotpHabilitado = false;
            usuario.TotpSecret = null;
            usuario.TotpVerificadoEn = null;
            usuario.TotpObligatorio = true;
            usuario.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();
            await RegistrarIntentoAsync(usuario.IdUsuario, identificador, true, "Doble factor reiniciado por el usuario");

            return Ok(new MensajeDto("Autenticación reiniciada. Inicia sesión de nuevo: escanearás un nuevo código QR con Google Authenticator."));
        }

        /// <summary>
        /// Crea el token, la fila de tokens y la sesión activa, y deja el intento
        /// registrado como exitoso. Lo usan el login normal y el segundo paso de 2FA.
        /// </summary>
        private async Task<AuthResponseDto> CrearSesionAsync(Usuario usuario, string identificador)
        {
            var permisos = await ObtenerPermisosModuloAsync(usuario);
            var permisosRecurso = await ObtenerPermisosRecursoAsync(usuario.IdUsuario);

            var refresh = _jwt.GenerateRefreshToken();
            var expira = DateTime.Now.AddMinutes(_jwt.MinutosExpiracion);
            var (dispositivo, navegador, sistema) = DispositivoService.Describir(AgenteCliente);
            var ubicacion = await UbicacionService.ResolverAsync(IpCliente);

            var filaToken = new Token
            {
                UsuarioId = usuario.IdUsuario,
                JwtToken = "pendiente",
                RefreshToken = refresh,
                FechaEmision = DateTime.Now,
                FechaExpiracion = _jwt.ExpiracionRefreshToken,
                Activo = true,
                IpAddress = IpCliente,
                UserAgent = AgenteCliente
            };

            _context.Tokens.Add(filaToken);
            await _context.SaveChangesAsync();

            var sesion = new SesionActiva
            {
                UsuarioId = usuario.IdUsuario,
                TokenId = filaToken.Id_Token,
                IpAddress = IpCliente,
                UserAgent = AgenteCliente,
                FechaInicio = DateTime.Now,
                FechaExpiracion = expira,
                Activa = true,
                UltimaActividad = DateTime.Now,
                Ubicacion = ubicacion,
                Dispositivo = dispositivo,
                Navegador = navegador,
                SistemaOperativo = sistema
            };

            _context.SesionesActivas.Add(sesion);
            await _context.SaveChangesAsync();

            // El JWT se firma al final para incluir el id de la sesión (claim "sid").
            var token = _jwt.GenerateToken(usuario, permisos, sesion.Id);
            filaToken.JwtToken = token;

            await RegistrarIntentoAsync(usuario.IdUsuario, identificador, true, null);
            await _context.SaveChangesAsync();

            return ConstruirRespuesta(usuario, token, refresh, expira, permisos, permisosRecurso, RequiereCambioPassword(usuario));
        }

        private static DobleFactorEstadoDto ConstruirEstadoDobleFactor(Usuario usuario) => new()
        {
            Habilitado = usuario.TotpHabilitado,
            Obligatorio = !usuario.TotpHabilitado && usuario.TotpObligatorio,
            VerificadoEn = usuario.TotpVerificadoEn,
            Emisor = "FinDrive Summa",
            Cuenta = usuario.CorreoElectronico
        };

        /// <summary>
        /// Renueva el token de acceso usando el refresh token vigente.
        /// </summary>
        [HttpPost("refresh")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var fila = await _context.Tokens
                .Include(t => t.Usuario).ThenInclude(u => u!.Rol)
                .Include(t => t.Usuario).ThenInclude(u => u!.NivelAcceso)
                .FirstOrDefaultAsync(t => t.RefreshToken == dto.RefreshToken && t.Activo);

            if (fila is null || fila.FechaExpiracion <= DateTime.Now)
                return Unauthorized(new MensajeDto("El refresh token no es válido o expiró."));

            var usuario = fila.Usuario;
            if (usuario is null || !usuario.Activo || usuario.Bloqueado)
                return Unauthorized(new MensajeDto("La cuenta ya no está habilitada."));

            // Si la sesión ligada al token se cerró o rebasó el límite de inactividad,
            // no se renueva: el usuario debe autenticarse de nuevo.
            var sesionAnterior = await _context.SesionesActivas
                .FirstOrDefaultAsync(s => s.TokenId == fila.Id_Token);
            if (sesionAnterior is not null && sesionAnterior.Activa &&
                sesionAnterior.UltimaActividad.HasValue &&
                (DateTime.Now - sesionAnterior.UltimaActividad.Value).TotalMinutes >= SesionInactividadMiddleware.MinutosDesde(_configuration))
            {
                sesionAnterior.Activa = false;
                sesionAnterior.FechaCierre = DateTime.Now;
                sesionAnterior.MotivoCierre = "inactividad";
                fila.Activo = false;
                await _context.SaveChangesAsync();
                return Unauthorized(new MensajeDto("La sesión se cerró por inactividad. Vuelve a iniciar sesión."));
            }

            // Rotación: el token usado deja de ser válido.
            fila.Activo = false;
            if (sesionAnterior is not null && sesionAnterior.Activa)
            {
                sesionAnterior.Activa = false;
                sesionAnterior.FechaCierre = DateTime.Now;
                sesionAnterior.MotivoCierre = "renovacion";
            }
            await _context.SaveChangesAsync();

            var permisos = await ObtenerPermisosModuloAsync(usuario);
            var permisosRecurso = await ObtenerPermisosRecursoAsync(usuario.IdUsuario);

            var nuevoRefresh = _jwt.GenerateRefreshToken();
            var expira = DateTime.Now.AddMinutes(_jwt.MinutosExpiracion);
            var (dispositivo, navegador, sistema) = DispositivoService.Describir(AgenteCliente);
            var ubicacion = await UbicacionService.ResolverAsync(IpCliente);

            var nuevaFila = new Token
            {
                UsuarioId = usuario.IdUsuario,
                JwtToken = "pendiente",
                RefreshToken = nuevoRefresh,
                FechaEmision = DateTime.Now,
                FechaExpiracion = _jwt.ExpiracionRefreshToken,
                Activo = true,
                IpAddress = IpCliente,
                UserAgent = AgenteCliente
            };
            _context.Tokens.Add(nuevaFila);
            await _context.SaveChangesAsync();

            var nuevaSesion = new SesionActiva
            {
                UsuarioId = usuario.IdUsuario,
                TokenId = nuevaFila.Id_Token,
                IpAddress = IpCliente,
                UserAgent = AgenteCliente,
                FechaInicio = DateTime.Now,
                FechaExpiracion = expira,
                Activa = true,
                UltimaActividad = DateTime.Now,
                Ubicacion = ubicacion,
                Dispositivo = dispositivo,
                Navegador = navegador,
                SistemaOperativo = sistema
            };
            _context.SesionesActivas.Add(nuevaSesion);
            await _context.SaveChangesAsync();

            var nuevoToken = _jwt.GenerateToken(usuario, permisos, nuevaSesion.Id);
            nuevaFila.JwtToken = nuevoToken;
            await _context.SaveChangesAsync();

            return Ok(ConstruirRespuesta(usuario, nuevoToken, nuevoRefresh, expira, permisos, permisosRecurso, RequiereCambioPassword(usuario)));
        }

        /// <summary>
        /// Cierra la sesión: revoca el refresh token y marca las sesiones como inactivas.
        /// </summary>
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout([FromBody] LogoutRequestDto? dto)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var tokens = await _context.Tokens
                .Where(t => t.UsuarioId == usuarioId.Value && t.Activo)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(dto?.RefreshToken))
                tokens = tokens.Where(t => t.RefreshToken == dto.RefreshToken).ToList();

            string motivo = string.Equals(dto?.Motivo, "inactividad", StringComparison.OrdinalIgnoreCase)
                ? "inactividad"
                : "manual";

            foreach (var t in tokens)
            {
                t.Activo = false;
                var sesiones = await _context.SesionesActivas
                    .Where(s => s.TokenId == t.Id_Token)
                    .ToListAsync();
                foreach (var s in sesiones)
                {
                    if (s.Activa)
                    {
                        s.Activa = false;
                        s.FechaCierre = DateTime.Now;
                        s.MotivoCierre = motivo;
                    }
                    s.FechaExpiracion = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new MensajeDto("Sesión cerrada correctamente."));
        }

        /// <summary>
        /// Devuelve el usuario autenticado con sus permisos, para reconstruir la sesión
        /// del frontend al recargar la página.
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Me()
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .Include(u => u.NivelAcceso)
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);

            if (usuario is null)
                return Unauthorized(new MensajeDto("El usuario ya no existe."));

            var permisos = await ObtenerPermisosModuloAsync(usuario);
            var permisosRecurso = await ObtenerPermisosRecursoAsync(usuario.IdUsuario);

            return Ok(new AuthResponseDto
            {
                Token = string.Empty,
                RefreshToken = string.Empty,
                ExpiraEn = DateTime.Now.AddMinutes(_jwt.MinutosExpiracion),
                Usuario = MapearUsuario(usuario),
                Permisos = permisos,
                PermisosRecurso = permisosRecurso,
                RequiereCambioPassword = RequiereCambioPassword(usuario),
                RequiereConfigurarDobleFactor = !usuario.TotpHabilitado && usuario.TotpObligatorio
            });
        }

        /// <summary>
        /// Cambia la contraseña del usuario autenticado. Exige la contraseña actual, aplica la
        /// misma política que el alta (10+ con mayúscula, minúscula, número y símbolo), migra
        /// el formato heredado a PBKDF2, deja el cambio en el historial y revoca los refresh
        /// tokens anteriores para que otras sesiones deban volver a autenticarse.
        /// </summary>
        [HttpPut("password")]
        [Authorize]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CambiarPassword([FromBody] CambioPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null)
                return Unauthorized(new MensajeDto("Sesión no válida."));

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.IdUsuario == usuarioId.Value);
            if (usuario is null || !usuario.Activo)
                return Unauthorized(new MensajeDto("La cuenta ya no está habilitada."));

            if (!_hasher.Verify(dto.ContrasenaActual, usuario.ContrasenaHash, out _))
                return BadRequest(new MensajeDto("La contraseña actual no es correcta."));

            if (_hasher.Verify(dto.ContrasenaNueva, usuario.ContrasenaHash, out _))
                return BadRequest(new MensajeDto("La nueva contraseña debe ser distinta de la actual."));

            var hashAnterior = usuario.ContrasenaHash;
            usuario.ContrasenaHash = _hasher.Hash(dto.ContrasenaNueva);
            usuario.FechaUltimoCambioPassword = DateTime.Now;
            usuario.FechaModificacion = DateTime.Now;

            _context.HistorialCambiosPassword.Add(new HistorialCambioPassword
            {
                UsuarioId = usuario.IdUsuario,
                PasswordHashAnterior = hashAnterior,
                PasswordHashNueva = usuario.ContrasenaHash,
                IpAddress = IpCliente,
                FechaCambio = DateTime.Now
            });

            var tokens = await _context.Tokens
                .Where(t => t.UsuarioId == usuario.IdUsuario && t.Activo)
                .ToListAsync();

            foreach (var token in tokens)
            {
                token.Activo = false;

                var sesiones = await _context.SesionesActivas
                    .Where(s => s.TokenId == token.Id_Token)
                    .ToListAsync();

                foreach (var sesion in sesiones)
                {
                    sesion.Activa = false;
                    sesion.FechaExpiracion = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new MensajeDto("Contraseña actualizada. Inicie sesión de nuevo con la nueva contraseña."));
        }

        // ────────────────────────────────────────────────────────────────────────
        // Auxiliares
        // ────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Módulos visibles para el usuario. Si tiene módulos asignados directamente
        /// (usuarios_permisos_modulos), esos mandan y pueden quitar acceso que el rol
        /// concede; si no tiene ninguno, hereda los del rol. Así el Panel de Control
        /// da acceso a un módulo puntual sin crear un rol nuevo por persona.
        /// </summary>
        private async Task<List<string>> ObtenerPermisosModuloAsync(Usuario usuario)
        {
            var propios = await _context.UsuariosPermisosModulos
                .Where(up => up.UsuarioId == usuario.IdUsuario && up.PermisoModulo != null && up.PermisoModulo.Activo)
                .Select(up => up.PermisoModulo!.Clave)
                .Distinct()
                .ToListAsync();

            if (propios.Count > 0)
                return propios;

            return await _context.RolesPermisosModulos
                .Where(rp => rp.RolId == usuario.RolId && rp.PermisoModulo != null && rp.PermisoModulo.Activo)
                .Select(rp => rp.PermisoModulo!.Clave)
                .Distinct()
                .ToListAsync();
        }

        private async Task<List<string>> ObtenerPermisosRecursoAsync(int usuarioId)
        {
            return await _context.UsuariosPermisos
                .Where(up => up.UsuarioId == usuarioId && up.PermisoUsuario != null && up.PermisoUsuario.Activo)
                .Select(up => up.PermisoUsuario!.Clave)
                .Distinct()
                .ToListAsync();
        }

        private async Task RegistrarIntentoAsync(int? usuarioId, string nombreIntento, bool exitoso, string? motivo)
        {
            _context.IntentosLogin.Add(new IntentoLogin
            {
                UsuarioId = usuarioId,
                NombreUsuarioIntento = nombreIntento,
                IpAddress = IpCliente,
                UserAgent = AgenteCliente,
                Exitoso = exitoso,
                Motivo = motivo,
                FechaIntento = DateTime.Now
            });
            await _context.SaveChangesAsync();
        }

        private static AuthResponseDto ConstruirRespuesta(Usuario usuario, string token, string refresh, DateTime expira, List<string> permisos, List<string> permisosRecurso, bool requiereCambioPassword)
        {
            return new AuthResponseDto
            {
                Token = token,
                RefreshToken = refresh,
                ExpiraEn = expira,
                Usuario = MapearUsuario(usuario),
                Permisos = permisos,
                PermisosRecurso = permisosRecurso,
                RequiereCambioPassword = requiereCambioPassword,
                RequiereConfigurarDobleFactor = !usuario.TotpHabilitado && usuario.TotpObligatorio
            };
        }

        /// <summary>
        /// Vigencia de la contraseña: se exige cambiarla si nunca se registró un cambio o si
        /// el último supera Security:DiasCambioPassword (90 días por defecto).
        /// </summary>
        private bool RequiereCambioPassword(Usuario usuario) =>
            usuario.FechaUltimoCambioPassword is null ||
            usuario.FechaUltimoCambioPassword.Value.AddDays(DiasCambioPassword) < DateTime.Now;

        private static UsuarioSesionDto MapearUsuario(Usuario u) => new()
        {
            IdUsuario = u.IdUsuario,
            NombreCompleto = u.NombreCompleto,
            NombreUsuario = u.NombreUsuario,
            CorreoElectronico = u.CorreoElectronico,
            Avatar = u.Avatar,
            RolId = u.RolId,
            Rol = u.Rol?.Nombre ?? string.Empty,
            NivelAccesoId = u.NivelAccesoId,
            NivelAcceso = u.NivelAcceso?.Nombre ?? string.Empty,
            NumeroNivel = u.NivelAcceso?.NumeroNivel ?? 0
        };
    }
}
