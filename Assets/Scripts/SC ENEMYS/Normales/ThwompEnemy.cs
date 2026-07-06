using System.Collections;
using UnityEngine;

public class ThwompEnemy : EnemyBase
{
    public enum DireccionAtaque { Abajo, Arriba, Izquierda, Derecha }

    [Header("Configuración de Dirección")]
    [SerializeField] private DireccionAtaque direccionAtaque = DireccionAtaque.Abajo;

    [Header("Configuración Thwomp")]
    [SerializeField] private float velocidadAtaque = 15f;
    [SerializeField] private float velocidadRetorno = 2f;
    [SerializeField] private float tiempoEsperaSuelo = 1.5f;
    [SerializeField] private float rangoDeteccion = 8f;

    [Header("Detección Avanzada (Estilo Mario)")]
    [SerializeField] private LayerMask capaJugador;
    [SerializeField] private Transform puntoDeteccion;
    // Cuanto mayor sea este número, más "antes" detectará al jugador a los lados
    [SerializeField] private float anchoZonaDeteccion = 2.5f;

    private Vector3 posicionInicial;
    private bool atacando = false;

    private Vector2 vectorAtaque;
    private Vector2 vectorRetorno;

    private enum EstadoThwomp { Idle, Cayendo, EsperandoEnSuelo, Regresando }
    private EstadoThwomp estadoActual = EstadoThwomp.Idle;

    protected override void Start()
    {
        base.Start();
        posicionInicial = transform.position;
        ConfigurarDirecciones();

        if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;
    }

    protected override void Update()
    {
        if (estadoActual == EstadoThwomp.Idle)
        {
            DetectarJugador();
        }
    }

    private void ConfigurarDirecciones()
    {
        switch (direccionAtaque)
        {
            case DireccionAtaque.Abajo:
                vectorAtaque = Vector2.down;
                vectorRetorno = Vector2.up;
                break;
            case DireccionAtaque.Arriba:
                vectorAtaque = Vector2.up;
                vectorRetorno = Vector2.down;
                break;
            case DireccionAtaque.Izquierda:
                vectorAtaque = Vector2.left;
                vectorRetorno = Vector2.right;
                break;
            case DireccionAtaque.Derecha:
                vectorAtaque = Vector2.right;
                vectorRetorno = Vector2.left;
                break;
        }
    }

    private void DetectarJugador()
    {
        // Calculamos el tamaño de la caja de detección. 
        // Si el ataque es Vertical (Abajo/Arriba), el ancho de la caja es horizontal.
        // Si el ataque es Horizontal (Izquierda/Derecha), el ancho de la caja es vertical.
        Vector2 tamanoCaja = (direccionAtaque == DireccionAtaque.Abajo || direccionAtaque == DireccionAtaque.Arriba)
            ? new Vector2(anchoZonaDeteccion, 0.1f)
            : new Vector2(0.1f, anchoZonaDeteccion);

        // Lanzamos un BoxCast en lugar de un Raycast
        RaycastHit2D hit = Physics2D.BoxCast(puntoDeteccion.position, tamanoCaja, 0f, vectorAtaque, rangoDeteccion, capaJugador);

        if (hit.collider != null && !atacando)
        {
            StartCoroutine(RutinaAtaqueThwomp());
        }
    }

    private IEnumerator RutinaAtaqueThwomp()
    {
        atacando = true;

        if (animator != null)
        {
            animator.SetFloat("MirarX", vectorAtaque.x);
            animator.SetFloat("MirarY", vectorAtaque.y);
            animator.SetTrigger("Atacar");
        }

        estadoActual = EstadoThwomp.Cayendo;
        if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;

        // Guardamos la posición exacta desde donde empezó a correr/caer este ataque
        Vector3 posicionInicioAtaque = transform.position;

        while (estadoActual == EstadoThwomp.Cayendo)
        {
            rb.linearVelocity = vectorAtaque * velocidadAtaque;

            // SEGURIDAD: Si el Thwomp ya recorrió toda su distancia de detección y no chocó con nada, se detiene solo.
            if (Vector3.Distance(posicionInicioAtaque, transform.position) >= rangoDeteccion)
            {
                estadoActual = EstadoThwomp.EsperandoEnSuelo;
            }

            yield return null;
        }

        // Frenado inmediato al terminar el ataque
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        yield return new WaitForSeconds(tiempoEsperaSuelo);

        estadoActual = EstadoThwomp.Regresando;

        // Micro-despegue para evitar atascos físicos
        transform.position += (Vector3)vectorRetorno * 0.02f;

        // Regreso al origen original
        while (ProximidadAlOrigen() > 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, posicionInicial, velocidadRetorno * Time.deltaTime);
            yield return null;
        }

        // Reset total de variables de estado
        transform.position = posicionInicial;
        if (rb != null) rb.linearVelocity = Vector2.zero; // Asegurar que no mantenga inercias

        estadoActual = EstadoThwomp.Idle;
        atacando = false;

        if (animator != null)
        {
            // Forzamos el regreso a la animación Idle limpiando los parámetros anteriores
            animator.ResetTrigger("Atacar");
            animator.Play("Machacadoridle");
        }
    }

    private float ProximidadAlOrigen()
    {
        return Vector3.Distance(transform.position, posicionInicial);
    }

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        if (estadoActual == EstadoThwomp.Cayendo)
        {
            if (collision.gameObject.CompareTag("Ground"))
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                estadoActual = EstadoThwomp.EsperandoEnSuelo;
            }
            else if (collision.gameObject.CompareTag("Player"))
            {
                base.OnCollisionEnter2D(collision);
                if (rb != null) rb.linearVelocity = Vector2.zero;
                estadoActual = EstadoThwomp.EsperandoEnSuelo;
            }
        }
    }

    protected override void OnTriggerEnter2D(Collider2D collision) { }
    public override void RecibeDanio(Vector2 posicionAtacante, int cantDanio) { }

    // DIBUJAR LA CAJA INVISIBLE EN EL EDITOR PARA AJUSTARLA FÁCILMENTE
    private void OnDrawGizmosSelected()
    {
        if (puntoDeteccion == null) return;

        Gizmos.color = Color.cyan;
        ConfigurarDirecciones(); // Asegura que los vectores estén cargados en el editor

        Vector3 tamanoCaja = (direccionAtaque == DireccionAtaque.Abajo || direccionAtaque == DireccionAtaque.Arriba)
            ? new Vector3(anchoZonaDeteccion, 0.1f, 1f)
            : new Vector3(0.1f, anchoZonaDeteccion, 1f);

        Vector3 centroCajaFinal = puntoDeteccion.position + (Vector3)(vectorAtaque * (rangoDeteccion / 2f));
        Vector3 escalaCajaFinal = (direccionAtaque == DireccionAtaque.Abajo || direccionAtaque == DireccionAtaque.Arriba)
            ? new Vector3(anchoZonaDeteccion, rangoDeteccion, 1f)
            : new Vector3(rangoDeteccion, anchoZonaDeteccion, 1f);

        Gizmos.DrawWireCube(centroCajaFinal, escalaCajaFinal);
    }
}