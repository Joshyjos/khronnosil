using Postgrest.Attributes;
using Postgrest.Models;

[Table("jugadores")]
public class JugadorModel : BaseModel
{
    [PrimaryKey("id_jugador", false)]
    public string id_jugador { get; set; }

    [Column("nickname")]
    public string nickname { get; set; }
}