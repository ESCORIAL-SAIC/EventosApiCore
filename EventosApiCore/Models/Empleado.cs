using System.ComponentModel.DataAnnotations.Schema;

namespace EventosApiCore.Models
{
    [Table("empleado", Schema = "public")]
    public class Empleado
    {
        [Column("id")]
        public Guid Id { get; set; }
        [Column("descripcion")]
        public string Nombre { get; set; } = string.Empty;
        [Column("numerodocumento")]
        public string NumeroDocumento { get; set; } = string.Empty;
    }
}
