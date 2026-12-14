using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EventosApiCore.Models;
using EventosApiCore.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EventosApiCore.Controllers
{
    [Route("api/auth")]
    [ApiController]
    [AllowAnonymous]
    public class AuthController(ESCORIALContext context, IConfiguration config) : ControllerBase
    {
        [HttpPost("login")]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var key = config["Jwt:Key"];
            if (string.IsNullOrEmpty(key) || Encoding.UTF8.GetByteCount(key) < 32)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Autenticación no configurada.");
            if (string.IsNullOrWhiteSpace(dto?.Usuario) || string.IsNullOrEmpty(dto.Clave))
                return Unauthorized("Usuario o clave incorrectos.");

            var u = await context.ApiLogins.AsNoTracking()
                .Where(x => x.User == dto.Usuario)
                .OrderBy(x => x.Id)
                .FirstOrDefaultAsync();

            // ponytail: claves en texto plano en origen (web.api_login); comparar en tiempo constante. Pasar a hash en origen.
            var real = Encoding.UTF8.GetBytes(u?.Password ?? Guid.NewGuid().ToString());
            var dada = Encoding.UTF8.GetBytes(dto.Clave);
            var ok = real.Length == dada.Length && CryptographicOperations.FixedTimeEquals(real, dada);
            if (u is null || !ok)
                return Unauthorized("Usuario o clave incorrectos.");

            // rol llega como "1 - Administrador": el claim guarda el id ("1")
            var rol = (u.Rol ?? "").Split(' ')[0];
            var horas = config.GetValue("Jwt:Horas", 8);
            var jwt = new JwtSecurityToken(
                issuer: config["Jwt:Issuer"],
                claims: [new Claim(ClaimTypes.Name, u.User!), new Claim(ClaimTypes.Role, rol)],
                expires: DateTime.UtcNow.AddHours(horas),
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
            return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(jwt) });
        }
    }
}
