using Postgrest.Attributes;
using Postgrest.Models;

[Table("estadisticas_jugador")]
public class EstadisticasJugadorModel : BaseModel
{
    [PrimaryKey("id_jugador", false)]
    public string id_jugador { get; set; }

    [Column("puntaje_total")]
    public int puntaje_total { get; set; }

    [Column("jefes_eliminados")]
    public int jefes_eliminados { get; set; }

    [Column("tiempo_jugado")]
    public int tiempo_jugado { get; set; }
}