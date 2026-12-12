using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventosApiCore.Models;

[Table("net_no_participa", Schema = "web")]
public class NetNoParticipa
{
    [Key, Column("id")]
    public int Id { get; set; }

    [Column("evento_id")]
    public int EventoId { get; set; }

    [Column("nombre")]
    public string Nombre { get; set; } = string.Empty;
}
