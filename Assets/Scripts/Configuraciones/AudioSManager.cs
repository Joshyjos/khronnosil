using UnityEngine;
using UnityEngine.Audio;

public class AudioSManager : MonoBehaviour
{
    public static AudioSManager Instance { get; private set; }

    [Header("Configuración de Audio")]
    [SerializeField] private AudioMixer miMixer;

    private void Awake()
    {
        // Control de Singleton para que no se duplique al cambiar de escena
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Cargamos y aplicamos el volumen guardado inmediatamente al arrancar el juego
        CargarYAplicarVolumen();
    }

    public void CargarYAplicarVolumen()
    {
        float volMusica = PlayerPrefs.GetFloat("MusicaGuardada", 1.0f);
        float volSFX = PlayerPrefs.GetFloat("SFXGuardada", 1.0f);

        ActualizarMixer("MusicVol", volMusica);
        ActualizarMixer("SFXVol", volSFX);
    }

    public void CambiarVolumenMusica(float valor)
    {
        ActualizarMixer("MusicVol", valor);
        PlayerPrefs.SetFloat("MusicaGuardada", valor);
    }

    public void CambiarVolumenSFX(float valor)
    {
        ActualizarMixer("SFXVol", valor);
        PlayerPrefs.SetFloat("SFXGuardada", valor);
    }

    private void ActualizarMixer(string nombreParametro, float valor)
    {
        if (valor <= 0.0001f)
        {
            miMixer.SetFloat(nombreParametro, -80f);
        }
        else
        {
            float db = Mathf.Log10(valor) * 20;
            miMixer.SetFloat(nombreParametro, db);
        }
    }
}