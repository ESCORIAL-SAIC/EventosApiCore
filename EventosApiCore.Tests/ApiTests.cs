using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventosApiCore.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EventosApiCore.Tests;

public class ApiTests
{
    record Asist(int id, string codigo, string nombre);

    static WebApplicationFactory<Program> Crear(bool exigir, Action<ESCORIALContext>? seed = null)
    {
        var db = Guid.NewGuid().ToString();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("Jwt:Key", new string('k', 40));
            b.UseSetting("Jwt:Issuer", "test");
            b.UseSetting("Auth:Exigir", exigir.ToString());
            b.ConfigureServices(s =>
            {
                s.RemoveAll<DbContextOptions<ESCORIALContext>>();
                s.RemoveAll<DbContextOptions>();
                s.RemoveAll<IDbContextOptionsConfiguration<ESCORIALContext>>();
                s.AddDbContext<ESCORIALContext>(o => o.UseInMemoryDatabase(db));
                using var sp = s.BuildServiceProvider();
                using var c = sp.CreateScope();
                var ctx = c.ServiceProvider.GetRequiredService<ESCORIALContext>();
                ctx.ApiLogins.Add(new ApiLogin { Id = Guid.NewGuid(), User = "ana", Password = "pw", Rol = "2 - Usuario" });
                seed?.Invoke(ctx);
                ctx.SaveChanges();
            });
        });
    }

    static async Task<HttpClient> Logueado(WebApplicationFactory<Program> f)
    {
        var c = f.CreateClient();
        var r = await c.PostAsJsonAsync("/api/auth/login", new { usuario = "ana", clave = "pw" });
        var t = (await r.Content.ReadFromJsonAsync<Dictionary<string, string>>())!["token"];
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", t);
        return c;
    }

    // evento 1: premio 1 (cant 1), premio 2 (evento 2), asistentes 1..3
    static void Base(ESCORIALContext c, int cantidad = 1, bool soloUno = false)
    {
        c.NetPremios.Add(new NetPremios { Id = 1, EventoId = 1, Descripcion = "TV", Cantidad = cantidad });
        c.NetPremios.Add(new NetPremios { Id = 2, EventoId = 2, Descripcion = "Ajeno" });
        for (var i = 1; i <= (soloUno ? 1 : 3); i++)
            c.NetAsistentes.Add(new NetAsistentes { Id = i, EventoId = 1, Codigo = "c" + i, Nombre = "Nombre " + i });
    }

    [Fact]
    public async Task Login_ok_y_ko()
    {
        using var f = Crear(false);
        var c = f.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/api/auth/login", new { usuario = "ana", clave = "pw" })).StatusCode);
        var mala = await c.PostAsJsonAsync("/api/auth/login", new { usuario = "ana", clave = "x" });
        var inex = await c.PostAsJsonAsync("/api/auth/login", new { usuario = "zzz", clave = "pw" });
        Assert.Equal(HttpStatusCode.Unauthorized, mala.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inex.StatusCode);
        Assert.Equal(await mala.Content.ReadAsStringAsync(), await inex.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sin_token_401_con_exigir_y_abierto_sin_exigir()
    {
        using var f = Crear(true);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.CreateClient().GetAsync("/api/evento")).StatusCode);
        using var g = Crear(false);
        Assert.NotEqual(HttpStatusCode.Unauthorized, (await g.CreateClient().GetAsync("/api/evento")).StatusCode);
    }

    [Fact]
    public async Task Sortear_sin_repetir_ganadores()
    {
        using var f = Crear(false, c =>
        {
            Base(c, cantidad: 5);
            c.NetSorteos.Add(new NetSorteos { AsistenteId = 1, EventoId = "1", Premio = "TV", PremioId = 1 });
            c.NetSorteos.Add(new NetSorteos { AsistenteId = 2, EventoId = "1", Premio = "TV", PremioId = 1 });
        });
        var c = await Logueado(f);
        for (var i = 0; i < 10; i++)
        {
            var g = await (await c.PostAsJsonAsync("/api/sorteo/sortear", new { eventoId = 1, premioId = 1 })).Content.ReadFromJsonAsync<Asist>();
            Assert.Equal(3, g!.id);
        }
    }

    [Fact]
    public async Task Sortear_respeta_excluirIds_y_NoParticipa()
    {
        using var f = Crear(false, c =>
        {
            Base(c);
            c.NetNoParticipa.Add(new NetNoParticipa { EventoId = 1, Nombre = " nombre 2 " });
        });
        var c = await Logueado(f);
        for (var i = 0; i < 10; i++)
        {
            var g = await (await c.PostAsJsonAsync("/api/sorteo/sortear", new { eventoId = 1, premioId = 1, excluirIds = new[] { 1 } })).Content.ReadFromJsonAsync<Asist>();
            Assert.Equal(3, g!.id);
        }
    }

    [Fact]
    public async Task Sortear_404_sin_candidatos()
    {
        using var f = Crear(false, c => Base(c, soloUno: true));
        var c = await Logueado(f);
        var r = await c.PostAsJsonAsync("/api/sorteo/sortear", new { eventoId = 1, premioId = 1, excluirIds = new[] { 1 } });
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.Contains("No quedan asistentes presentes.", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sortear_409_sin_stock()
    {
        using var f = Crear(false, c =>
        {
            Base(c);
            c.NetSorteos.Add(new NetSorteos { AsistenteId = 1, EventoId = "1", Premio = "TV", PremioId = 1 });
        });
        var c = await Logueado(f);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/sorteo/sortear", new { eventoId = 1, premioId = 1 })).StatusCode);
    }

    [Fact]
    public async Task Sortear_400_premio_ajeno()
    {
        using var f = Crear(false, c => Base(c));
        var c = await Logueado(f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/sorteo/sortear", new { eventoId = 1, premioId = 2 })).StatusCode);
    }

    [Fact]
    public async Task Guardar_409_si_ya_gano()
    {
        using var f = Crear(false, c =>
        {
            Base(c, cantidad: 5);
            c.NetSorteos.Add(new NetSorteos { AsistenteId = 1, EventoId = "1", Premio = "TV", PremioId = 1 });
        });
        var r = await f.CreateClient().PostAsJsonAsync("/api/sorteo", new { asistenteId = 1, numeroAsignado = 1, premio = "TV", eventoId = "1" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
    }

    [Fact]
    public async Task Ingresar_201_404_409()
    {
        using var f = Crear(false, c =>
        {
            c.NetEventos.Add(new NetEventos { Id = 1, Descripcion = "e", Ubicacion = "u" });
            c.Empleados.Add(new Empleado { Id = Guid.NewGuid(), Nombre = "1 - ANA", NumeroDocumento = "111" });
        });
        var c = f.CreateClient();
        var ok = await c.PostAsJsonAsync("/api/asistente/ingresar", new { eventoId = 1, dni = "111" });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        Assert.Contains("1 - ANA", await ok.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/asistente/ingresar", new { eventoId = 1, dni = "111" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/asistente/ingresar", new { eventoId = 1, dni = "999" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/asistente/ingresar", new { eventoId = 7, dni = "111" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/asistente/ingresar", new { eventoId = 1, dni = " " })).StatusCode);
    }
}
