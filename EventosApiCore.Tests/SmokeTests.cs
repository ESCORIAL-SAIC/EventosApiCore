namespace EventosApiCore.Tests;

public class SmokeTests
{
    [Fact]
    public void Ensamblado_de_la_api_carga() =>
        Assert.NotNull(typeof(EventosApiCore.Models.ESCORIALContext).Assembly);
}
