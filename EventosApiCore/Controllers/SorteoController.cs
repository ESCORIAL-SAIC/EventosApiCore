using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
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
        [HttpPost("sortear")]
        public async Task<IActionResult> Sortear([FromBody] SortearDto dto)
        {
            var premio = await context.NetPremios.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.PremioId);
            if (premio is null || premio.EventoId != dto.EventoId || !premio.Activo)
                return BadRequest("Premio inexistente, ajeno al evento o inactivo.");
            if (await context.NetSorteos.CountAsync(s => s.PremioId == premio.Id) >= premio.Cantidad)
                return Conflict("El premio ya no tiene unidades disponibles.");

            var evId = dto.EventoId.ToString();
            var excluir = dto.ExcluirIds ?? [];
            var ganadores = context.NetSorteos.Where(s => s.EventoId == evId).Select(s => s.AsistenteId);
            var noPart = (await context.NetNoParticipa.Where(n => n.EventoId == dto.EventoId)
                .Select(n => n.Nombre).ToListAsync())
                .Select(n => n.Trim().ToUpperInvariant()).ToHashSet();
            var candidatos = (await context.NetAsistentes.AsNoTracking()
                .Where(a => a.EventoId == dto.EventoId && !excluir.Contains(a.Id) && !ganadores.Contains(a.Id))
                .ToListAsync())
                .Where(a => !noPart.Contains(a.Nombre.Trim().ToUpperInvariant()))
                .ToList();
            if (candidatos.Count == 0)
                return NotFound("No quedan asistentes presentes.");
            var g = candidatos[RandomNumberGenerator.GetInt32(candidatos.Count)];
            return Ok(new { id = g.Id, codigo = g.Codigo, nombre = g.Nombre });
        }

        [HttpPost]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> GuardarSorteo([FromBody] SorteoDto sorteoDto)
        {
            try
            {
                if (sorteoDto == null)
                    return BadRequest("El sorteo no puede ser nulo.");
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);
                if (await context.NetSorteos.AnyAsync(s => s.AsistenteId == sorteoDto.AsistenteId && s.EventoId == sorteoDto.EventoId))
                    return Conflict("El asistente ya ganó en este evento.");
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
