using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventosApiCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SorteoController(ESCORIALContext context) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetSorteos()
        {
            try
            {
                var sorteosDto = await context.NetSorteos
                    .Select(s => MapToDto(s))
                    .ToListAsync();
                if (sorteosDto.Count == 0)
                    return NotFound("No se encontraron sorteos.");
                return Ok(sorteosDto);

            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener los asistentes: {ex.Message}");
            }
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSorteo(int id)
        {
            try
            {
                var sorteo = await context.NetSorteos
                    .FindAsync(id);
                if (sorteo is null)
                    return NotFound("No se encontró el sorteo especificado.");
                var sorteoDto = MapToDto(sorteo);
                return Ok(sorteoDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener el sorteo: {ex.Message}");
            }
        }
        [HttpGet("asistente/{asistenteId}")]
        public async Task<IActionResult> GetAsistenteSorteo(int asistenteId)
        {
            try
            {
                var sorteo = await context.NetSorteos
                .FirstOrDefaultAsync(s => s.AsistenteId == asistenteId);
                if (sorteo is null)
                    return NotFound("No se encontró un sorteo para el asistente especificado.");
                var sorteoDto = MapToDto(sorteo);
                return Ok(sorteoDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener el sorteo del asistente: {ex.Message}");
            }
        }
        [HttpPost]
        public async Task<IActionResult> GuardarSorteo([FromBody] SorteoDto sorteoDto)
        {
            try
            {
                if (sorteoDto == null)
                    return BadRequest("El sorteo no puede ser nulo.");
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);
                var premioTexto = sorteoDto.Premio;
                if (sorteoDto.PremioId is int pid)
                {
                    var premio = await context.NetPremios.FindAsync(pid);
                    if (premio is null || !premio.Activo)
                        return NotFound("No se encontró el premio.");
                    var usados = await context.NetSorteos.CountAsync(x => x.PremioId == pid);
                    if (usados >= premio.Cantidad)
                        return Conflict("El premio no tiene unidades disponibles.");
                    premioTexto = premio.Descripcion;
                }
                var sorteo = new NetSorteos
                {
                    AsistenteId = sorteoDto.AsistenteId,
                    NumeroAsignado = sorteoDto.NumeroAsignado,
                    Premio = premioTexto,
                    PremioId = sorteoDto.PremioId,
                    EventoId = sorteoDto.EventoId
                };
                context.NetSorteos.Add(sorteo);
                await context.SaveChangesAsync();
                sorteoDto.Id = sorteo.Id;
                return CreatedAtAction(nameof(GetSorteos), new { id = sorteoDto.Id }, sorteoDto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al guardar el sorteo: {ex.Message}");
            }
        }

        private static SorteoDto MapToDto(NetSorteos s) =>
            new()
            {
                Id = s.Id,
                AsistenteId = s.AsistenteId,
                NumeroAsignado = s.NumeroAsignado,
                Premio = s.Premio,
                PremioId = s.PremioId,
                EventoId = s.EventoId
            };
    }
}
