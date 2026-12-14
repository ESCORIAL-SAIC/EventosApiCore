namespace EventosApiCore.Models.Dtos
{
    public record LoginDto(string? Usuario, string? Clave);
    public record SortearDto(int EventoId, int PremioId, int[]? ExcluirIds);
}
