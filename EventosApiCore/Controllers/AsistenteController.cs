using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventosApiCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AsistenteController(ESCORIALContext context) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAsistentes()
        {
            try
            {
                var asistentesDto = await context.NetAsistentes
                    .Select(a => MapToDto(a))
                    .ToListAsync();
                if (asistentesDto.Count == 0)
                    return NotFound("No se encontraron asistentes.");
                return Ok(asistentesDto);

            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener los asistentes: {ex.Message}");
            }
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetAsistente(int id)
        {
            try
            {
                var asistente = await context.NetAsistentes
                    .FindAsync(id);
                if (asistente == null)
                    return NotFound("No se encontró el asistente.");
                var asistenteDto = MapToDto(asistente);
                return Ok(asistenteDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener los asistentes: {ex.Message}");
            }
        }
        [HttpPost]
        public async Task<IActionResult> GuardarAsistente([FromBody] AsistenteDto asistenteDto)
        {
            try
            {
                if (asistenteDto == null)
                    return BadRequest("El asistente no puede ser nulo.");
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);
                var asistente = new NetAsistentes
                {
                    EventoId = asistenteDto.EventoId,
                    Codigo = asistenteDto.Codigo,
                    Nombre = asistenteDto.Nombre,
                    HoraIngreso = asistenteDto.HoraIngreso
                };
                context.NetAsistentes.Add(asistente);
                await context.SaveChangesAsync();
                return CreatedAtAction(
                    nameof(GetAsistente),
                    new { id = asistente.Id },
                    MapToDto(asistente)
                );
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al guardar el asistente: {ex.Message}");
            }
        }

        [HttpPost("ingresar")]
        public async Task<IActionResult> Ingresar([FromBody] IngresarDto dto)
        {
            var dni = dto?.Dni?.Trim();
            if (string.IsNullOrEmpty(dni))
                return BadRequest("El DNI es obligatorio.");
            try
            {
                if (!await context.NetEventos.AnyAsync(e => e.Id == dto!.EventoId))
                    return NotFound("No se encontró el evento.");
                var empleado = await context.Empleados.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.NumeroDocumento == dni);
                if (empleado is null)
                    return NotFound("No se encontró el empleado.");
                var existente = await context.NetAsistentes.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.EventoId == dto!.EventoId && a.Codigo == dni);
                if (existente is not null)
                    return Conflict(MapToDto(existente));
                var asistente = new NetAsistentes
                {
                    EventoId = dto!.EventoId,
                    Codigo = dni,
                    Nombre = empleado.Nombre,
                    HoraIngreso = DateTime.Now
                };
                context.NetAsistentes.Add(asistente);
                await context.SaveChangesAsync();
                return CreatedAtAction(nameof(GetAsistente), new { id = asistente.Id }, MapToDto(asistente));
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
            {
                var ya = await context.NetAsistentes.AsNoTracking()
                    .FirstAsync(a => a.EventoId == dto!.EventoId && a.Codigo == dni);
                return Conflict(MapToDto(ya));
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al registrar el ingreso: {ex.Message}");
            }
        }

        private static AsistenteDto MapToDto(NetAsistentes a) =>
            new()
            {
                Id = a.Id,
                Nombre = a.Nombre,
                Codigo = a.Codigo,
                EventoId = a.EventoId,
                HoraIngreso = a.HoraIngreso
            };
    }
}
