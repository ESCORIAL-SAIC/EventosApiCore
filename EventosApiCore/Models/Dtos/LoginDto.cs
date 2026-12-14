namespace EventosApiCore.Models.Dtos
{
    public record LoginDto(string? Usuario, string? Clave);
    public record IngresarDto(int EventoId, string? Dni);
    public record SortearDto(int EventoId, int PremioId, int[]? ExcluirIds);
}
