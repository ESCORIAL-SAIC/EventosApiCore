using Microsoft.AspNetCore.Authorization;
using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventosApiCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NoParticipaController(ESCORIALContext context) : ControllerBase
    {
        private static NoParticipaDto Map(NetNoParticipa n) =>
            new() { Id = n.Id, EventoId = n.EventoId, Nombre = n.Nombre };

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int? eventoId)
        {
            var q = context.NetNoParticipa.AsQueryable();
            if (eventoId is int e) q = q.Where(n => n.EventoId == e);
            return Ok((await q.OrderBy(n => n.Nombre).ToListAsync()).Select(Map));
        }

        [HttpPost]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> Create([FromBody] NoParticipaDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (!await context.NetEventos.AnyAsync(e => e.Id == dto.EventoId))
                return BadRequest("El evento no existe.");
            var nombre = dto.Nombre.Trim().ToUpperInvariant();
            if (await context.NetNoParticipa.AnyAsync(n => n.EventoId == dto.EventoId && n.Nombre == nombre))
                return Conflict("Ya existe.");
            var n = new NetNoParticipa { EventoId = dto.EventoId, Nombre = nombre };
            context.NetNoParticipa.Add(n);
            await context.SaveChangesAsync();
            return Ok(Map(n));
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] NoParticipaDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var n = await context.NetNoParticipa.FindAsync(id);
            if (n is null) return NotFound();
            var nombre = dto.Nombre.Trim().ToUpperInvariant();
            if (await context.NetNoParticipa.AnyAsync(x => x.Id != id && x.EventoId == n.EventoId && x.Nombre == nombre))
                return Conflict("Ya existe.");
            n.Nombre = nombre;
            await context.SaveChangesAsync();
            return Ok(Map(n));
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var n = await context.NetNoParticipa.FindAsync(id);
            if (n is null) return NotFound();
            context.NetNoParticipa.Remove(n);
            await context.SaveChangesAsync();
            return NoContent();
        }
    }
}
