using UnityEngine;

public class MainMenuManager : MonoBehaviour
{


    public void OnPlayClick()
    {
        // BUSCAMOS el cargador al momento del clic
        // Esto siempre encontrará la instancia viva gracias al DontDestroyOnLoad
        EstadoJugadorLocal.ActivarInvitado();
        SceneLoadManager loader = FindFirstObjectByType<SceneLoadManager>();

        if (loader != null)
        {
            if (PlayerPrefs.GetInt("HasJugadoTutorial", 0) == 1)
            {
                loader.CargarEscena("Selector2");
            }
            else
            {
                loader.CargarEscena("NivelPrueba");
            }
        }
        else
        {
            Debug.LogError("No se encuentra el SceneLoadManager.");
        }
    }


   public void OnPlayClickScene(string nombreEscena)
    {
        SceneLoadManager loader = FindFirstObjectByType<SceneLoadManager>();

        if (loader != null)
        {
            loader.CargarEscena(nombreEscena);
        }
        else
        {
            Debug.LogError("No se encuentra el SceneLoadManager al intentar cargar: " + nombreEscena);
        }
    }
    public void ResetearInvitado()
    {
        PlayerPrefs.DeleteKey("JugadorInvitadoActivo");
        PlayerPrefs.Save();

        Debug.Log("JugadorInvitadoActivo limpiado.");
    }
}
