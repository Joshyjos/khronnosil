using UnityEngine;
using UnityEngine.UI;

public class SelectorNavegacion : MonoBehaviour
{
    [Header("Referencias de UI")]
    [SerializeField] private RectTransform contenedorContenido; // El 'Content_Container'
    [SerializeField] private Button botonIzquierda;
    [SerializeField] private Button botonDerecha;

    [Header("Configuración de Movimiento")]
    [SerializeField] private int totalSecciones = 4; // AX1, AX2, AX3, AX4
    [SerializeField] private float velocidadTransicion = 10f;
    
    private int seccionActual = 0;
    private float anchoSeccion;
    private Vector2 posicionObjetivo;

    void Start()
    {
        // Asumimos que el ancho de la sección es el ancho del contenedor dividido por el total,
        // o directamente el ancho de la pantalla/canvas base.
        if (contenedorContenido.childCount > 0)
        {
            RectTransform primerHijo = contenedorContenido.GetChild(0).GetComponent<RectTransform>();
            anchoSeccion = primerHijo.rect.width;
        }
        else
        {
            anchoSeccion = Screen.width; // Failsafe
        }

        posicionObjetivo = contenedorContenido.anchoredPosition;

        // Asignar eventos a los botones de las flechas
        if (botonIzquierda != null) botonIzquierda.onClick.AddListener(CambiarSeccionIzquierda);
        if (botonDerecha != null) botonDerecha.onClick.AddListener(CambiarSeccionDerecha);

        ActualizarBotones();
    }

    void Update()
    {
        // Interpola suavemente la posición actual hacia la posición objetivo en el eje X
        float nuevoX = Mathf.Lerp(contenedorContenido.anchoredPosition.x, posicionObjetivo.x, Time.deltaTime * velocidadTransicion);
        contenedorContenido.anchoredPosition = new Vector2(nuevoX, contenedorContenido.anchoredPosition.y);
    }

    public void CambiarSeccionDerecha()
    {
        if (seccionActual < totalSecciones - 1)
        {
            seccionActual++;
            CalcularPosicionObjetivo();
        }
    }

    public void CambiarSeccionIzquierda()
    {
        if (seccionActual > 0)
        {
            seccionActual--;
            CalcularPosicionObjetivo();
        }
    }

    private void CalcularPosicionObjetivo()
    {
        // En UI, para avanzar a la derecha, el contenedor debe moverse hacia coordenadas X negativas
        float destinoX = -seccionActual * (anchoSeccion + ObtenerEspaciadoLayout());
        posicionObjetivo = new Vector2(destinoX, contenedorContenido.anchoredPosition.y);
        ActualizarBotones();
    }

    private float ObtenerEspaciadoLayout()
    {
        HorizontalLayoutGroup layout = contenedorContenido.GetComponent<HorizontalLayoutGroup>();
        return layout != null ? layout.spacing : 0f;
    }

    private void ActualizarBotones()
    {
        // Desactiva visualmente o deshabilita los botones si estás en los extremos
        if (botonIzquierda != null) botonIzquierda.interactable = (seccionActual > 0);
        if (botonDerecha != null) botonDerecha.interactable = (seccionActual < totalSecciones - 1);
    }
}