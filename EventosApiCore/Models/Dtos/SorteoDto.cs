namespace EventosApiCore.Models.Dtos
{
    public class SorteoDto
    {
        public int Id { get; set; }
        public int AsistenteId { get; set; }
        public int NumeroAsignado { get; set; }
        public string Premio { get; set; } = string.Empty;
        public int? PremioId { get; set; }
        public string EventoId { get; set; } = string.Empty;
    }
}
