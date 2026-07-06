using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialManager : MonoBehaviour
{
    // Nombre de la variable que guardaremos en el registro
    private string tutorialKey = "HasJugadoTutorial";
    [ContextMenu("Reset Tutorial")]
    public void ResetTutorialFlag()
    {
        PlayerPrefs.DeleteKey(tutorialKey);
        Debug.Log("Tutorial reiniciado. La próxima vez se volverá a ejecutar.");
    }

  void Start()
{
    if (PlayerPrefs.GetInt(tutorialKey, 0) == 1)
    {
        string sceneName = "NombreDeTuNivelPrincipal";
        // Solo carga si no estamos ya en esa escena
        if (SceneManager.GetActiveScene().name != sceneName)
        {
            SceneManager.LoadScene(sceneName);
        }
    }
    else
    {
        PlayerPrefs.SetInt(tutorialKey, 1);
        PlayerPrefs.Save();
    }
}
}