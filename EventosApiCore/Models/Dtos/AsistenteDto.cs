namespace EventosApiCore.Models.Dtos
{
    public class AsistenteDto
    {
        public int Id { get; set; }
        public int EventoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public DateTime HoraIngreso { get; set; }
    }
}
