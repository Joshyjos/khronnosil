using UnityEngine;

public class Debugger : MonoBehaviour
{
    void Update()
    {
        // Esto confirmará si el script realmente está ejecutándose
        if (Input.GetKeyDown(KeyCode.R))
        {
            Debug.Log("¡Tecla R detectada!"); // Esto DEBE aparecer en consola
            
            PlayerPrefs.DeleteKey("HasJugadoTutorial");
            PlayerPrefs.Save();
            
            // Verificamos inmediatamente qué quedó
            int valor = PlayerPrefs.GetInt("HasJugadoTutorial", 0);
            Debug.Log("Tutorial borrado. Valor actual: " + valor);
        }
    }
}