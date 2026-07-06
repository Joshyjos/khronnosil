using UnityEngine;
using UnityEngine.SceneManagement;

public class MetaNivel : MonoBehaviour
{
    [SerializeField] private NivelEventoProgreso eventosNivel;
    [SerializeField] private string tagJugador = "Player";
    [SerializeField] private string escenaTutorial = "NivelPrueba";

    private bool metaActivada = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (SceneManager.GetActiveScene().name == escenaTutorial)
            return;

        if (metaActivada)
            return;

        if (!other.CompareTag(tagJugador))
            return;

        metaActivada = true;

        if (eventosNivel != null)
        {
            eventosNivel.CompletarNivel();
        }
        else
        {
            Debug.LogWarning("MetaNivel no tiene asignado Eventos_Nivel.");
        }
    }
}
