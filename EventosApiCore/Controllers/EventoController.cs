using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventosApiCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventoController(ESCORIALContext context) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetEventos()
        {
            try
            {
                var eventosDto = await context.NetEventos
                    .OrderBy(a => a.Fecha).ThenBy(a => a.Id)
                    .Select(a => MapEventoToDto(a))
                    .ToListAsync();
                if (eventosDto == null || eventosDto.Count == 0)
                    return NotFound("No se encontraron eventos.");
                return Ok(eventosDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener los eventos: {ex.Message}");
            }
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEvento(int id)
        {
            try
            {
                var evento = await context.NetEventos
                    .FindAsync(id);
                if (evento == null)
                    return NotFound("No se encontró el evento.");
                var eventoDto = MapEventoToDto(evento);
                return Ok(eventoDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener el evento: {ex.Message}");
            }
        }
        [HttpGet("{id}/asistentes")]
        public async Task<IActionResult> GetAsistentesEvento(int id)
        {
            try
            {
                var asistentes = await context.NetAsistentes
                    .Where(a => a.EventoId == id)
                    .Select(a => MapAsistenteToDto(a))
                    .ToListAsync();
                if (asistentes == null || asistentes.Count == 0)
                    return NotFound("No se encontraron asistentes para este evento.");
                return Ok(asistentes);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener los asistentes del evento: {ex.Message}");
            }
        }
        [HttpGet("{eventoId}/asistente/{dni}")]
        public async Task<IActionResult> GetAsistenteEvento(int eventoId, string dni)
        {
            try
            {
                var asistente = await context.NetAsistentes
                    .FirstOrDefaultAsync(a => a.EventoId == eventoId && a.Codigo == dni);
                if (asistente == null)
                    return NotFound("No se encontró el asistente para este evento.");
                var asistenteDto = MapAsistenteToDto(asistente);
                return Ok(asistenteDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener el asistente del evento: {ex.Message}");
            }
        }
        [HttpPost]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> CreateEvento([FromBody] EventoDto eventoDto)
        {
            try
            {
                if (eventoDto is null)
                    return BadRequest("El evento no puede ser nulo.");
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);
                var nuevoEvento = new NetEventos
                {
                    Descripcion = eventoDto.Descripcion,
                    Ubicacion = eventoDto.Ubicacion,
                    Fecha = eventoDto.Fecha
                };
                context.NetEventos.Add(nuevoEvento);
                await context.SaveChangesAsync();
                var createdEventoDto = MapEventoToDto(nuevoEvento);
                return CreatedAtAction(
                    nameof(GetEvento), 
                    new { id = createdEventoDto.Id },
                    createdEventoDto
                );
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al crear el evento: {ex.Message}");
            }
        }

        private static EventoDto MapEventoToDto(NetEventos e) =>
            new()
            {
                Id = e.Id,
                Fecha = e.Fecha,
                Ubicacion = e.Ubicacion,
                Descripcion = e.Descripcion
            };
        private static AsistenteDto MapAsistenteToDto(NetAsistentes a) =>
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
