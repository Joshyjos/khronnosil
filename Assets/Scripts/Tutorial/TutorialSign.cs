using UnityEngine;
using System.Collections;
using TMPro; // Obligatorio para detectar las fuentes de TextMeshPro

public class TutorialSign : MonoBehaviour
{
    [Header("UI del Tutorial")]
    // Volvemos a TextMeshProUGUI porque tu texto está dentro de un Canvas
    public TextMeshProUGUI textoUI; 

    [Header("Configuración del Fade")]
    [Range(0.1f, 2f)] public float duracionFade = 0.3f;
    private Coroutine corrutinaFade; 

    private void Start()
    {
        if (textoUI != null)
        {
            // Forzamos el Alfa a 0 de forma limpia al iniciar
            Color colorActual = textoUI.color;
            colorActual.a = 0f;
            textoUI.color = colorActual;
            
            // Truco de Unity: Nos aseguramos de que el componente de renderizado actualice el cambio
            textoUI.canvasRenderer.SetAlpha(0f);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && textoUI != null)
        {
            if (corrutinaFade != null) StopCoroutine(corrutinaFade);
            corrutinaFade = StartCoroutine(FadeTexto(1f)); // Aparecer
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && textoUI != null)
        {
            if (corrutinaFade != null) StopCoroutine(corrutinaFade);
            corrutinaFade = StartCoroutine(FadeTexto(0f)); // Desaparecer
        }
    }

    private IEnumerator FadeTexto(float alfaObjetivo)
    {
        Color colorActual = textoUI.color;
        float alfaInicial = colorActual.a;
        float tiempoTranscurrido = 0f;

        while (tiempoTranscurrido < duracionFade)
        {
            tiempoTranscurrido += Time.deltaTime;
            float porcentaje = tiempoTranscurrido / duracionFade;

            // Interpolación matemática del canal Alfa
            colorActual.a = Mathf.Lerp(alfaInicial, alfaObjetivo, porcentaje);
            textoUI.color = colorActual;
            
            // Obligamos al CanvasRenderer a renderizar la nueva transparencia en el frame actual
            textoUI.canvasRenderer.SetAlpha(colorActual.a);

            yield return null; 
        }

        colorActual.a = alfaObjetivo;
        textoUI.color = colorActual;
        textoUI.canvasRenderer.SetAlpha(alfaObjetivo);
    }
}