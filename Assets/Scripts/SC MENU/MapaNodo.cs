using UnityEngine;
using UnityEngine.SceneManagement; // Necesario para cargar escenas

public class MapaNodo : MonoBehaviour
{
    [Header("Conexiones")]
    public MapaNodo arriba;
    public MapaNodo abajo;
    public MapaNodo izquierda;
    public MapaNodo derecha;

    [Header("Configuración del Nivel")]
    public string nombreEscena;
    public bool estaBloqueado = true;
    public bool jugadorEncima = false; // Se activa cuando el cursor/jugador llega aquí

    [Header("Referencias Visuales")]
    public Material materialGris; 
    private Material materialOriginal;
    private SpriteRenderer spriteRenderer;
    private EntradasMovimiento entradasMovimiento;
    
    private void Awake()
    {
        entradasMovimiento= new EntradasMovimiento();
    }

    private void OnEnable(){
        entradasMovimiento.Enable();
    }

    private void OnDisable(){
        entradasMovimiento.Disable();
    }

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) materialOriginal = spriteRenderer.material;
        
        ActualizarAspecto();
    }

    void Update()
    {
        // Si el jugador está en este nodo, no está bloqueado y presiona Z
        if (jugadorEncima && !estaBloqueado && (entradasMovimiento.MovimientoM.Ingresar.ReadValue<float>()>0))
        {
            EntrarAlNivel();
        }
    }

    private void EntrarAlNivel()
    {
        if (string.IsNullOrWhiteSpace(nombreEscena))
        {
            Debug.LogWarning("Este nivel todavía no tiene escena asignada.");
            return;
        }

        Debug.Log("Cargando: " + nombreEscena);
        SceneManager.LoadScene(nombreEscena);
    }

    public void ActualizarAspecto()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.material = estaBloqueado ? materialGris : materialOriginal;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = estaBloqueado ? Color.red : Color.green;
        if (derecha != null) Gizmos.DrawLine(transform.position, derecha.transform.position);
        if (abajo != null) Gizmos.DrawLine(transform.position, abajo.transform.position);
    }
}