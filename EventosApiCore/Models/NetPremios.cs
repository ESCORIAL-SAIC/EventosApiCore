using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventosApiCore.Models;

[Table("net_premios", Schema = "web")]
public class NetPremios
{
    [Key, Column("id")]
    public int Id { get; set; }

    [Column("evento_id")]
    public int EventoId { get; set; }

    [Column("descripcion")]
    public string Descripcion { get; set; } = string.Empty;

    [Column("cantidad")]
    public int Cantidad { get; set; } = 1;

    [Column("activo")]
    public bool Activo { get; set; } = true;
}
