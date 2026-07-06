using UnityEngine;

public class MuerteNivelReporter : MonoBehaviour
{
    [SerializeField] private NivelEventoProgreso eventosNivel;

    public void RegistrarMuerteJugador()
    {
        if (eventosNivel == null)
        {
            Debug.LogWarning("MuerteNivelReporter no tiene asignado Eventos_Nivel.");
            return;
        }

        eventosNivel.RegistrarVidaPerdida();
    }

    public void RegistrarGameOver()
    {
        if (eventosNivel == null)
        {
            Debug.LogWarning("MuerteNivelReporter no tiene asignado Eventos_Nivel.");
            return;
        }

        eventosNivel.PerderNivel();
    }
}