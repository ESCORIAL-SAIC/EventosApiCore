using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventosApiCore.Models;

[Table("api_login", Schema = "web")]
public class ApiLogin
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }
    [Column("user")]
    public string? User { get; set; }
    [Column("password")]
    public string? Password { get; set; }
    [Column("rol")]
    public string? Rol { get; set; }
}
