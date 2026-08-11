using BackendSharedfolder.Data;
using BackendSharedfolder.Models;
using BackendSharedfolder.ModelsDto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace BackendSharedfolder.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public partial class NivelAcesso : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public NivelAcesso(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/NivelesAcceso
        [HttpGet]
        public async Task<IEnumerable<NivelAcceso>> Get()
        {
            return await _context.NivelesAcceso
                .OrderBy(n => n.NumeroNivel)
                .ToListAsync();
        }


        // POST api/NivelesAcceso
        [HttpPost]
        public async Task<ActionResult<NivelAcceso>> Post([FromBody] NivelAccesoDto dto)
        {
            // Validar que el nombre no esté vacío
            if (string.IsNullOrEmpty(dto.Nombre))
                return BadRequest(new { message = "El nombre del nivel es requerido." });

            // Validar que el número de nivel no exista
            var existeNumero = await _context.NivelesAcceso
                .AnyAsync(n => n.NumeroNivel == dto.NumeroNivel && n.Activo);

            if (existeNumero)
                return BadRequest(new { message = "Ya existe un nivel de acceso con ese número." });

            // Validar que el nombre no exista
            var existeNombre = await _context.NivelesAcceso
                .AnyAsync(n => n.Nombre == dto.Nombre && n.Activo);

            if (existeNombre)
                return BadRequest(new { message = "Ya existe un nivel de acceso con ese nombre." });

            var nivel = new NivelAcceso
            {
                Nombre = dto.Nombre,
                NumeroNivel = dto.NumeroNivel,
                Descripcion = dto.Descripcion,
                Activo = dto.Activo,
                FechaCreacion = DateTime.Now,
                FechaModificacion = DateTime.Now
            };

            _context.NivelesAcceso.Add(nivel);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = nivel.Id_Nivel }, nivel);
        }

        // PUT api/NivelesAcceso/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] NivelAccesoUpdateDto dto)
        {
            // Validar que el nivel exista
            var existente = await _context.NivelesAcceso.FindAsync(id);

            if (existente == null)
                return NotFound(new { message = "No se encontró el nivel de acceso." });

            // Validar que esté activo (no se puede editar un registro eliminado lógicamente)
            if (!existente.Activo)
                return BadRequest(new { message = "No se puede editar un nivel de acceso inactivo." });

            // Validar que el número de nivel no esté en uso por otro registro
            if (dto.NumeroNivel.HasValue)
            {
                var existeNumero = await _context.NivelesAcceso
                    .AnyAsync(n => n.NumeroNivel == dto.NumeroNivel.Value && n.Id_Nivel != id && n.Activo);

                if (existeNumero)
                    return BadRequest(new { message = "Ya existe otro nivel de acceso con ese número." });

                existente.NumeroNivel = dto.NumeroNivel.Value;
            }

            // Validar que el nombre no esté en uso por otro registro
            if (!string.IsNullOrEmpty(dto.Nombre))
            {
                var existeNombre = await _context.NivelesAcceso
                    .AnyAsync(n => n.Nombre == dto.Nombre && n.Id_Nivel != id && n.Activo);

                if (existeNombre)
                    return BadRequest(new { message = "Ya existe otro nivel de acceso con ese nombre." });

                existente.Nombre = dto.Nombre;
            }

            if (dto.Descripcion != null)
                existente.Descripcion = dto.Descripcion;

            existente.FechaModificacion = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Nivel de acceso actualizado correctamente.", data = existente });
        }

        // DELETE api/NivelesAcceso/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var nivel = await _context.NivelesAcceso.FindAsync(id);

            if (nivel == null)
                return NotFound(new { message = "No se encontró el nivel de acceso." });

            if (!nivel.Activo)
                return BadRequest(new { message = "Este nivel de acceso ya fue eliminado." });

            var rolesUsandoNivel = await _context.Roles
                .AnyAsync(r => r.NivelAccesoId == id && r.Activo);

            if (rolesUsandoNivel)
                return BadRequest(new { message = "No se puede eliminar, hay roles activos asignados a este nivel." });

            var usuariosUsandoNivel = await _context.Usuarios
                .AnyAsync(u => u.NivelAccesoId == id && u.Activo);

            if (usuariosUsandoNivel)
                return BadRequest(new { message = "No se puede eliminar, hay usuarios activos asignados a este nivel." });

            // Eliminación lógica
            nivel.Activo = false;
            nivel.FechaModificacion = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Nivel de acceso eliminado correctamente." });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var nivel = await _context.NivelesAcceso
                .Where(n => n.Id_Nivel == id)
                .Select(n => new NivelAccesoResponseDto
                {
                    Id_Nivel = n.Id_Nivel,
                    Nombre = n.Nombre,
                    NumeroNivel = n.NumeroNivel,
                    Descripcion = n.Descripcion,
                    Activo = n.Activo,
                    FechaCreacion = n.FechaCreacion,
                    FechaModificacion = n.FechaModificacion
                })
                .FirstOrDefaultAsync();

            if (nivel == null)
                return NotFound(new { message = "No se encontró el nivel de acceso." });

            return Ok(nivel);
        }
    }
}
