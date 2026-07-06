using UnityEngine;
using UnityEngine.UI;

public class OpcionesMenu : MonoBehaviour
{
    [Header("Referencias de UI")]
    [SerializeField] private Slider sliderMusica;
    [SerializeField] private Slider sliderSFX;
    [SerializeField] private Button botonVolver; 
    [SerializeField] private Button botonCreditos;


    private void Start()
    {
        // 1. Sincronizamos los sliders con el valor actual guardado
        float volMusica = PlayerPrefs.GetFloat("MusicaGuardada", 1.0f);
        float volSFX = PlayerPrefs.GetFloat("SFXGuardada", 1.0f);

        if (sliderMusica != null) sliderMusica.value = volMusica;
        if (sliderSFX != null) sliderSFX.value = volSFX;

        // 2. Escuchamos los cambios del usuario y se los mandamos al AudioSManager
        if (sliderMusica != null)
            sliderMusica.onValueChanged.AddListener(OnMusicaSliderChanged);

        if (sliderSFX != null)
            sliderSFX.onValueChanged.AddListener(OnSFXSliderChanged);

        // 3. VINCULACIÓN AUTOMÁTICA DE LOS BOTONES
        if (botonVolver != null)
        {
            botonVolver.onClick.RemoveAllListeners();
            botonVolver.onClick.AddListener(PresionarBotonVolver);
        }
        if (botonCreditos != null)
        {
            botonCreditos.onClick.RemoveAllListeners();
            botonCreditos.onClick.AddListener(Creditos);
        }

    }

    private void PresionarBotonVolver()
    {
        if (SceneLoadManager.Instance != null)
        {
            SceneLoadManager.Instance.CargarEscena("EscMenPrinc"); 
        }
        else
        {
            Debug.LogError("No se encontró el SceneLoadManager.Instance en esta escena.");
        }
    }

    private void Creditos()
    {
        if (SceneLoadManager.Instance != null)
        {
            SceneLoadManager.Instance.CargarEscena("Creditos"); 
        }
        else
        {
            Debug.LogError("No se encontró el SceneLoadManager.Instance en esta escena.");
        }
    }



    private void OnMusicaSliderChanged(float valor)
    {
        if (AudioSManager.Instance != null)
        {
            AudioSManager.Instance.CambiarVolumenMusica(valor);
        }
    }

    private void OnSFXSliderChanged(float valor)
    {
        if (AudioSManager.Instance != null)
        {
            AudioSManager.Instance.CambiarVolumenSFX(valor);
        }
    }

    // 🛠️ AGREGA ESTO AQUÍ ABAJO PARA EVITAR FUTUROS ERRORES EN LA CONSOLA:
    private void OnDestroy()
    {
        // Desvinculamos los eventos para que no intenten ejecutarse mientras la escena muere
        if (sliderMusica != null) sliderMusica.onValueChanged.RemoveListener(OnMusicaSliderChanged);
        if (sliderSFX != null) sliderSFX.onValueChanged.RemoveListener(OnSFXSliderChanged);

        if (botonVolver != null) botonVolver.onClick.RemoveAllListeners();
        if (botonCreditos != null) botonCreditos.onClick.RemoveAllListeners();

    }
}