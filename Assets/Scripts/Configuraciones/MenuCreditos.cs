using UnityEngine;
using UnityEngine.UI;

public class MenuCreditos : MonoBehaviour
{
    [Header("Referencias de UI")]
    [SerializeField] private Button botonVolver;

    private void Start()
    {
        // Vinculación automática y limpia para la escena de Créditos
        if (botonVolver != null)
        {
            botonVolver.onClick.RemoveAllListeners();
            botonVolver.onClick.AddListener(VolverAlMenuPrincipal);
        }
    }

    private void VolverAlMenuPrincipal()
    {
        if (SceneLoadManager.Instance != null)
        {
            // Carga tu escena del menú usando tu pantalla de carga asíncrona
            SceneLoadManager.Instance.CargarEscena("Ajustes");
        }
        else
        {
            Debug.LogError("No se encontró el SceneLoadManager.Instance en la escena de Créditos.");
        }
    }

    private void OnDestroy()
    {
        // Limpieza obligatoria para evitar errores de MissingReferenceException
        if (botonVolver != null)
        {
            botonVolver.onClick.RemoveAllListeners();
        }
    }
}