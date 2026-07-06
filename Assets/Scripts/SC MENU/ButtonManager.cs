using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonManager : MonoBehaviour
{
   public void CargarEscena(string nombreEscena)
    {
        // UX: Puedes imprimir en consola para estar seguro de que el clic funciona
        Debug.Log("Cargando escena: " + nombreEscena);
        
        SceneManager.LoadScene(nombreEscena);
    }

    // Tip de UX: Siempre añade una función para cerrar el juego
    public void SalirDelJuego()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }
}
