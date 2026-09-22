namespace EventosApiCore.Models.Dtos
{
    public class EventoDto
    {
        public int Id { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public string Ubicacion { get; set; } = string.Empty;   
        public DateOnly Fecha { get; set; }
    }
}
