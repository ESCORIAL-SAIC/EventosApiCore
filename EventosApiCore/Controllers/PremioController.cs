using Microsoft.AspNetCore.Authorization;
using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventosApiCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PremioController(ESCORIALContext context) : ControllerBase
    {
        private IQueryable<PremioDto> Query() =>
            context.NetPremios.Select(p => new PremioDto
            {
                Id = p.Id,
                EventoId = p.EventoId,
                Descripcion = p.Descripcion,
                Cantidad = p.Cantidad,
                Activo = p.Activo,
                Disponibles = p.Cantidad - context.NetSorteos.Count(s => s.PremioId == p.Id)
            });

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int? eventoId, [FromQuery] bool soloActivos = false)
        {
            var q = Query();
            if (eventoId is int e) q = q.Where(p => p.EventoId == e);
            if (soloActivos) q = q.Where(p => p.Activo);
            return Ok(await q.OrderBy(p => p.Id).ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var p = await Query().FirstOrDefaultAsync(x => x.Id == id);
            return p is null ? NotFound("No se encontró el premio.") : Ok(p);
        }

        [HttpPost]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> Create([FromBody] PremioDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (!await context.NetEventos.AnyAsync(e => e.Id == dto.EventoId))
                return BadRequest("El evento no existe.");
            var p = new NetPremios
            {
                EventoId = dto.EventoId,
                Descripcion = dto.Descripcion.Trim(),
                Cantidad = dto.Cantidad,
                Activo = dto.Activo
            };
            context.NetPremios.Add(p);
            await context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = p.Id }, await Query().FirstAsync(x => x.Id == p.Id));
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] PremioDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var p = await context.NetPremios.FindAsync(id);
            if (p is null) return NotFound("No se encontró el premio.");
            var usados = await context.NetSorteos.CountAsync(s => s.PremioId == id);
            if (dto.Cantidad < usados)
                return Conflict($"La cantidad no puede ser menor a los ya sorteados ({usados}).");
            p.Descripcion = dto.Descripcion.Trim();
            p.Cantidad = dto.Cantidad;
            p.Activo = dto.Activo;
            await context.SaveChangesAsync();
            return Ok(await Query().FirstAsync(x => x.Id == id));
        }

        // Borrado real si nunca se sorteó; baja lógica si ya tiene sorteos.
        [HttpDelete("{id}")]
        [Authorize(Policy = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await context.NetPremios.FindAsync(id);
            if (p is null) return NotFound("No se encontró el premio.");
            if (await context.NetSorteos.AnyAsync(s => s.PremioId == id))
                p.Activo = false;
            else
                context.NetPremios.Remove(p);
            await context.SaveChangesAsync();
            return NoContent();
        }
    }
}
