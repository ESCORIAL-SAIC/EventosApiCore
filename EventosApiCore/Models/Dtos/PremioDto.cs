using System.ComponentModel.DataAnnotations;

namespace EventosApiCore.Models.Dtos
{
    public class PremioDto
    {
        public int Id { get; set; }
        public int EventoId { get; set; }
        [Required, StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;
        [Range(1, 100000)]
        public int Cantidad { get; set; } = 1;
        public bool Activo { get; set; } = true;
        public int Disponibles { get; set; }
    }

    public class NoParticipaDto
    {
        public int Id { get; set; }
        public int EventoId { get; set; }
        [Required, StringLength(200)]
        public string Nombre { get; set; } = string.Empty;
    }
}
