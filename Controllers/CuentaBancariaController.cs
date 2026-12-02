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
    /// Cuentas de la banca de primer piso (tabla cuentas_bancarias).
    ///
    /// - El alta valida que el banco exista y esté activo y que el número de cuenta no se
    ///   repita (la CLABE es opcional pero, si viene, también debe ser única).
    /// - La baja es lógica: el estado pasa a "inactiva" para conservar el histórico; los
    ///   listados solo muestran "activa" salvo que se pida incluirInactivas=true.
    /// - Cada cambio queda en actividad_log para el dashboard y la auditoría visual.
    /// </summary>
    [Route("api/[controller]")]
    [Authorize]
    [RequiereModulo("banca-primer-piso")]
    [ApiController]
    [Tags("Gestión de Bancos")]
    public class CuentaBancariaController : ControllerBase
    {
        private static readonly HashSet<string> EstadosValidos = new(StringComparer.OrdinalIgnoreCase)
        {
            "activa", "suspendida", "inactiva"
        };

        private readonly ApplicationDbContext _context;
        private readonly ILogger<CuentaBancariaController> _logger;

        public CuentaBancariaController(ApplicationDbContext context, ILogger<CuentaBancariaController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private string? IpCliente => HttpContext.Connection.RemoteIpAddress?.ToString();

        /// <summary>Lista las cuentas bancarias; por defecto solo las activas.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CuentaBancariaResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get([FromQuery] int? bancoId, [FromQuery] bool incluirInactivas = false)
        {
            try
            {
                var consulta = _context.CuentasBancarias.AsNoTracking().AsQueryable();

                if (!incluirInactivas)
                    consulta = consulta.Where(c => c.Estado == "activa");

                if (bancoId.HasValue)
                    consulta = consulta.Where(c => c.BancoId == bancoId.Value);

                var cuentas = await consulta
                    .OrderBy(c => c.BancoId)
                    .ThenBy(c => c.Cliente)
                    .Select(c => Mapear(c))
                    .ToListAsync();

                return Ok(cuentas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener cuentas bancarias");
                return StatusCode(500, new MensajeDto("Error interno al listar cuentas bancarias."));
            }
        }

        /// <summary>Obtiene una cuenta por su identificador.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(CuentaBancariaResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPorId(int id)
        {
            var cuenta = await _context.CuentasBancarias.AsNoTracking().FirstOrDefaultAsync(c => c.IdCuentasBancarias == id);
            if (cuenta is null) return NotFound(new MensajeDto("La cuenta bancaria no existe."));
            return Ok(Mapear(cuenta));
        }

        /// <summary>Da de alta una cuenta bancaria.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(CuentaBancariaResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Post([FromBody] CuentaBancariaCreateDto dto)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            if (string.IsNullOrWhiteSpace(dto.NumeroCuenta) || string.IsNullOrWhiteSpace(dto.Cliente))
                return BadRequest(new MensajeDto("El número de cuenta y el cliente son obligatorios."));

            var estado = (dto.Estado ?? "activa").Trim().ToLowerInvariant();
            if (!EstadosValidos.Contains(estado))
                return BadRequest(new MensajeDto("Estado inválido. Use 'activa', 'suspendida' o 'inactiva'."));

            if (!await _context.BancosPrimerPiso.AnyAsync(b => b.IdBancaPrimerPiso == dto.BancoId && b.Activo))
                return BadRequest(new MensajeDto("El banco indicado no existe o está inactivo."));

            var numero = dto.NumeroCuenta.Trim();
            if (await _context.CuentasBancarias.AnyAsync(c => c.NumeroCuenta == numero))
                return Conflict(new MensajeDto("Ya existe una cuenta bancaria con ese número."));

            var clabe = string.IsNullOrWhiteSpace(dto.Clabe) ? null : dto.Clabe.Trim();
            if (clabe is not null && await _context.CuentasBancarias.AnyAsync(c => c.Clabe == clabe))
                return Conflict(new MensajeDto("Ya existe una cuenta bancaria con esa CLABE."));

            var cuenta = new CuentaBancaria
            {
                BancoId = dto.BancoId,
                NumeroCuenta = numero,
                Clabe = clabe,
                Sucursal = Limpiar(dto.Sucursal),
                Cliente = dto.Cliente.Trim(),
                Telefono = Limpiar(dto.Telefono),
                Correo = Limpiar(dto.Correo),
                Direccion = Limpiar(dto.Direccion),
                Accionistas = Limpiar(dto.Accionistas),
                Firmante = Limpiar(dto.Firmante),
                Estado = estado,
                FechaCreacion = DateTime.Now,
                FechaModificacion = DateTime.Now
            };

            _context.CuentasBancarias.Add(cuenta);
            await _context.SaveChangesAsync();

            await RegistroActividad.RegistrarAsync(
                _context, usuarioId.Value, "creo", "cuenta", cuenta.IdCuentasBancarias, cuenta.NumeroCuenta,
                "banca_primerpiso", $"Cliente: {cuenta.Cliente}", ip: IpCliente);

            return CreatedAtAction(nameof(GetPorId), new { id = cuenta.IdCuentasBancarias }, Mapear(cuenta));
        }

        /// <summary>Actualiza los datos de una cuenta bancaria.</summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(CuentaBancariaResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Put(int id, [FromBody] CuentaBancariaUpdateDto dto)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            var cuenta = await _context.CuentasBancarias.FirstOrDefaultAsync(c => c.IdCuentasBancarias == id);
            if (cuenta is null) return NotFound(new MensajeDto("La cuenta bancaria no existe."));

            if (dto.BancoId.HasValue)
            {
                if (!await _context.BancosPrimerPiso.AnyAsync(b => b.IdBancaPrimerPiso == dto.BancoId.Value && b.Activo))
                    return BadRequest(new MensajeDto("El banco indicado no existe o está inactivo."));
                cuenta.BancoId = dto.BancoId.Value;
            }

            if (dto.NumeroCuenta is not null)
            {
                var numero = dto.NumeroCuenta.Trim();
                if (numero.Length == 0) return BadRequest(new MensajeDto("El número de cuenta no puede quedar vacío."));
                if (await _context.CuentasBancarias.AnyAsync(c => c.IdCuentasBancarias != id && c.NumeroCuenta == numero))
                    return Conflict(new MensajeDto("Ya existe una cuenta bancaria con ese número."));
                cuenta.NumeroCuenta = numero;
            }

            if (dto.Clabe is not null)
            {
                var clabe = Limpiar(dto.Clabe);
                if (clabe is not null && await _context.CuentasBancarias.AnyAsync(c => c.IdCuentasBancarias != id && c.Clabe == clabe))
                    return Conflict(new MensajeDto("Ya existe una cuenta bancaria con esa CLABE."));
                cuenta.Clabe = clabe;
            }

            if (dto.Estado is not null)
            {
                var estado = dto.Estado.Trim().ToLowerInvariant();
                if (!EstadosValidos.Contains(estado))
                    return BadRequest(new MensajeDto("Estado inválido. Use 'activa', 'suspendida' o 'inactiva'."));
                cuenta.Estado = estado;
            }

            if (dto.Cliente is not null)
            {
                if (dto.Cliente.Trim().Length == 0) return BadRequest(new MensajeDto("El cliente no puede quedar vacío."));
                cuenta.Cliente = dto.Cliente.Trim();
            }

            if (dto.Sucursal is not null) cuenta.Sucursal = Limpiar(dto.Sucursal);
            if (dto.Telefono is not null) cuenta.Telefono = Limpiar(dto.Telefono);
            if (dto.Correo is not null) cuenta.Correo = Limpiar(dto.Correo);
            if (dto.Direccion is not null) cuenta.Direccion = Limpiar(dto.Direccion);
            if (dto.Accionistas is not null) cuenta.Accionistas = Limpiar(dto.Accionistas);
            if (dto.Firmante is not null) cuenta.Firmante = Limpiar(dto.Firmante);

            cuenta.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            await RegistroActividad.RegistrarAsync(
                _context, usuarioId.Value, "modifico", "cuenta", cuenta.IdCuentasBancarias, cuenta.NumeroCuenta,
                "banca_primerpiso", $"Estado: {cuenta.Estado}", ip: IpCliente);

            return Ok(Mapear(cuenta));
        }

        /// <summary>Baja lógica: la cuenta pasa a estado "inactiva".</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(MensajeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id)
        {
            int? usuarioId = JwtServices.ObtenerUsuarioId(User);
            if (usuarioId is null) return Unauthorized(new MensajeDto("Sesión no válida."));

            var cuenta = await _context.CuentasBancarias.FirstOrDefaultAsync(c => c.IdCuentasBancarias == id);
            if (cuenta is null) return NotFound(new MensajeDto("La cuenta bancaria no existe."));
            if (cuenta.Estado == "inactiva") return Conflict(new MensajeDto("La cuenta ya está inactiva."));

            cuenta.Estado = "inactiva";
            cuenta.FechaModificacion = DateTime.Now;
            await _context.SaveChangesAsync();

            await RegistroActividad.RegistrarAsync(
                _context, usuarioId.Value, "elimino", "cuenta", cuenta.IdCuentasBancarias, cuenta.NumeroCuenta,
                "banca_primerpiso", "Baja lógica", ip: IpCliente);

            return Ok(new MensajeDto("Cuenta bancaria desactivada correctamente."));
        }

        private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static CuentaBancariaResponseDto Mapear(CuentaBancaria c) => new()
        {
            IdCuentasBancarias = c.IdCuentasBancarias,
            BancoId = c.BancoId,
            NumeroCuenta = c.NumeroCuenta,
            Clabe = c.Clabe,
            Sucursal = c.Sucursal,
            Cliente = c.Cliente,
            Telefono = c.Telefono,
            Correo = c.Correo,
            Direccion = c.Direccion,
            Accionistas = c.Accionistas,
            Firmante = c.Firmante,
            Estado = c.Estado,
            FechaCreacion = c.FechaCreacion
        };
    }
}
