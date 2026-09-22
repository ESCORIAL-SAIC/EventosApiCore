using EventosApiCore.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventosApiCore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmpleadoController(ESCORIALContext context) : ControllerBase
    {
        [HttpGet("{dni}")]
        public async Task<IActionResult> GetEmpleado(string dni)
        {
            try
            {
                var empleado = await context.Empleados
                    .FirstOrDefaultAsync(e => e.NumeroDocumento == dni);
                if (empleado is null)
                    return NotFound("No se encontró el empleado.");
                return Ok(empleado);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error al obtener empleado: {ex.Message}");
            }
        }
    }
}
