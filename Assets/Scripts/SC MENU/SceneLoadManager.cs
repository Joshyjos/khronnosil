using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class SceneLoadManager : MonoBehaviour
{
    public static SceneLoadManager Instance; // Patrón Singleton
    
    [Header("Referencias")]
    public GameObject transitionPrefab; // ARRASTRA AQUÍ TU PREFAB DE 'TransitionManager'
    private GameObject currentLoadingScreen;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    public void CargarEscena(string nombreEscena)
    {
        StartCoroutine(ProcesoDeCarga(nombreEscena));
    }

    IEnumerator ProcesoDeCarga(string nombreEscena)
    {
        // 1. Instanciar la pantalla de carga si no existe
        if (currentLoadingScreen == null)
        {
            currentLoadingScreen = Instantiate(transitionPrefab);
            DontDestroyOnLoad(currentLoadingScreen); // ¡Vital!
        }

        currentLoadingScreen.SetActive(true);

        // 2. Obtener referencias internas (Barra y Texto) del objeto instanciado
        Slider barra = currentLoadingScreen.GetComponentInChildren<Slider>(true);
        TextMeshProUGUI texto = currentLoadingScreen.GetComponentInChildren<TextMeshProUGUI>(true);

        // 3. Carga asíncrona
        AsyncOperation operacion = SceneManager.LoadSceneAsync(nombreEscena);

        while (!operacion.isDone)
        {
            float progreso = Mathf.Clamp01(operacion.progress / 0.9f);
            if (barra != null) barra.value = progreso;
            if (texto != null) texto.text = (progreso * 100).ToString("F0") + "%";
            yield return null;
        }

        currentLoadingScreen.SetActive(false);
    }
}