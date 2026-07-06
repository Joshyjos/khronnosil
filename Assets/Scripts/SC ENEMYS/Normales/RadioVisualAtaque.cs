using System.Collections;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class RadioVisualAtaque : MonoBehaviour
{
    private LineRenderer lineRenderer;
    private SpriteRenderer fondoSpriteRenderer; // <-- NUEVO: Para el relleno azul

    [SerializeField] private int segmentosCirculo = 50;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = segmentosCirculo + 1;
        lineRenderer.useWorldSpace = false;
        lineRenderer.loop = true;
        lineRenderer.sortingOrder = 3; // Un número arriba del fondo para que no se tape

        // --- NUEVO: Buscar el SpriteRenderer en el mismo objeto ---
        fondoSpriteRenderer = GetComponent<SpriteRenderer>();
        if (fondoSpriteRenderer != null)
        {
            fondoSpriteRenderer.sortingOrder = 2; // Detrás de la línea exterior
        }
        
        DesactivarAnillo();
    }

    /// <summary>
    /// Configura el tamaño tanto de la línea como del fondo circular.
    /// </summary>
    public void InicializarRadio(float radio)
    {
        // 1. Configurar la línea exterior
        float deltaTheta = (2f * Mathf.PI) / segmentosCirculo;
        float theta = 0f;

        for (int i = 0; i < segmentosCirculo + 1; i++)
        {
            float x = radio * Mathf.Cos(theta);
            float y = radio * Mathf.Sin(theta);
            lineRenderer.SetPosition(i, new Vector3(x, y, 0f));
            theta += deltaTheta;
        }

        // --- NUEVO: 2. Escalar el Sprite circular para que llene exactamente el radio ---
        if (fondoSpriteRenderer != null)
        {
            // El sprite circular por defecto mide 1 unidad de diámetro (0.5 de radio). 
            // Lo multiplicamos por 2 para adaptarlo al radio real del ataque.
            float escalaDiametro = radio * 2f;
            fondoSpriteRenderer.transform.localScale = new Vector3(escalaDiametro, escalaDiametro, 1f);
        }
    }

    public void MostrarAnillo(float tiempoCarga, Color colorAnillo)
    {
        gameObject.SetActive(true);
        StartCoroutine(EfectoAparicion(tiempoCarga, colorAnillo));
    }

    public void DesactivarAnillo()
    {
        if (this != null && gameObject != null)
        {
            gameObject.SetActive(false);
        }
    }

    private IEnumerator EfectoAparicion(float tiempo, Color colorObjetivo)
    {
        float t = 0f;
        Color colorInicioBorde = new Color(colorObjetivo.r, colorObjetivo.g, colorObjetivo.b, 0f);
        
        // El fondo lo hacemos un poco más transparente (ej. la mitad) que la línea para que no tape al jugador
        Color colorObjetivoFondo = new Color(colorObjetivo.r, colorObjetivo.g, colorObjetivo.b, colorObjetivo.a * 0.4f);
        Color colorInicioFondo = new Color(colorObjetivo.r, colorObjetivo.g, colorObjetivo.b, 0f);

        while (t < tiempo)
        {
            t += Time.deltaTime;
            float progreso = t / tiempo;
            
            // Transición del borde
            Color colorActualBorde = Color.Lerp(colorInicioBorde, colorObjetivo, progreso);
            lineRenderer.startColor = colorActualBorde;
            lineRenderer.endColor = colorActualBorde;

            // --- NUEVO: Transición del fondo ---
            if (fondoSpriteRenderer != null)
            {
                fondoSpriteRenderer.color = Color.Lerp(colorInicioFondo, colorObjetivoFondo, progreso);
            }

            yield return null;
        }
    }
}