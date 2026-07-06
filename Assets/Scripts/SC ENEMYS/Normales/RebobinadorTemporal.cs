using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))] // Requerido para el feedback visual
public class RebobinadorTemporal : EnemyBase
{
    [Header("Configuración de IA (Flotante)")]
    [SerializeField] private float distanciaMinimaJugador = 2f;

    [Header("Mecánica de Ataque (Pulso Temporal)")]
    [SerializeField] private float radioDeteccion = 5f;
    [SerializeField] private float radioAtaquePulso = 3f;
    [SerializeField] private float cooldownAtaque = 4f;
    [SerializeField] private float tiempoAnticipacion = 0.5f;
    [SerializeField] private LayerMask capaJugador;

    [Header("Mecánica de Evasión (Paradoja Aleatoria)")]
    [SerializeField] private float radioEvasion = 2f;
    [SerializeField] private float cooldownEvasion = 5f;
    [SerializeField] private float duracionIntangibilidad = 0.4f;
    [SerializeField] private LayerMask capaObstaculos; // Para evitar teletransportarse dentro de paredes

    [Header("Feedback Visual (Efecto Azul)")]
    [SerializeField] private Color colorAlertaAzul = new Color(0f, 0.5f, 1f, 1f); // Azul brillante
    
    [Header("Indicador en Pantalla")]
    [SerializeField] private RadioVisualAtaque indicadorVisual; // <-- Conectado al LineRenderer del gameplay

    // Cronómetros internos
    private float cronometroAtaque;
    private float cronometroEvasion;

    // Estados internos del Rebobinador
    private bool estaAtacando;
    private bool estaEvadiendo;
    private Transform jugadorTransform;
    private SpriteRenderer spriteRenderer;
    private Color colorOriginal;

    protected override void Start()
    {
        base.Start();

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            colorOriginal = spriteRenderer.color;
        }

        if (rb != null)
        {
            rb.gravityScale = 0f;
        }

        GameObject jugadorGo = GameObject.FindGameObjectWithTag("Player");
        if (jugadorGo != null)
        {
            jugadorTransform = jugadorGo.transform;
        }

        // --- NUEVO: Inicializar el tamaño del anillo en base al radio de ataque ---
        if (indicadorVisual != null)
        {
            indicadorVisual.InicializarRadio(radioAtaquePulso);
        }

        cronometroAtaque = cooldownAtaque;
    }

    protected override void Update()
    {
        if (muerto || recibiendoDanio) return;

        if (cronometroAtaque > 0) cronometroAtaque -= Time.deltaTime;
        if (cronometroEvasion > 0) cronometroEvasion -= Time.deltaTime;

        if (jugadorTransform == null) return;

        float distanciaAlJugador = Vector2.Distance(transform.position, jugadorTransform.position);

        // Prioridad 1: Evasión con Teletransporte Aleatorio
        if (distanciaAlJugador <= radioEvasion && cronometroEvasion <= 0 && !estaAtacando && !estaEvadiendo)
        {
            StartCoroutine(CoroutineEvasionAleatoria());
            return;
        }

        // Prioridad 2: Ataque (Pulso Temporal con feedback azul)
        if (distanciaAlJugador <= radioDeteccion && cronometroAtaque <= 0 && !estaAtacando && !estaEvadiendo)
        {
            StartCoroutine(CoroutineAtaquePulso());
            return;
        }

        // Prioridad 3: Movimiento base
        if (!estaAtacando && !estaEvadiendo)
        {
            ControlarMovimientoFlotante(distanciaAlJugador);
        }
    }

    private void ControlarMovimientoFlotante(float distanciaAlJugador)
    {
        GirarObjetivo(jugadorTransform.position);

        if (distanciaAlJugador > distanciaMinimaJugador)
        {
            Vector2 direccion = (jugadorTransform.position - transform.position).normalized;
            rb.linearVelocity = direccion * velocidad;
            enMovimiento = true;
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            enMovimiento = false;
        }

        ActualizarAnimacionesBase();
    }

    private IEnumerator CoroutineAtaquePulso()
    {
        estaAtacando = true;
        enMovimiento = false;
        rb.linearVelocity = Vector2.zero;
        ActualizarAnimacionesBase();

        // --- NUEVO: Mostrar el domo translúcido en el mapa de juego ---
        if (indicadorVisual != null)
        {
            Color colorGameplay = new Color(colorAlertaAzul.r, colorAlertaAzul.g, colorAlertaAzul.b, 0.4f);
            indicadorVisual.MostrarAnillo(tiempoAnticipacion, colorGameplay);
        }

        // 1. Fase de Anticipación e Iluminación Azul
        animator.SetTrigger("CargarAtaque");

        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorAlertaAzul;
        }

        yield return new WaitForSeconds(tiempoAnticipacion);

        // --- NUEVO: Apagar el anillo del juego justo en el estallido ---
        if (indicadorVisual != null)
        {
            indicadorVisual.DesactivarAnillo();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorOriginal;
        }

        if (muerto || recibiendoDanio)
        {
            estaAtacando = false;
            yield break;
        }

        // 2. Fase de Impacto (Estallido de cristal)
        animator.SetTrigger("Ataque");

        // Detección radial
        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioAtaquePulso, capaJugador);
        if (jugadorDetectado != null)
        {
            var player = jugadorDetectado.GetComponent<PlayerController>();
            if (player != null)
            {
                player.AplicarRalentizacion(2f, 0.5f);
            }
        }

        cronometroAtaque = cooldownAtaque;
        estaAtacando = false;
    }

    private IEnumerator CoroutineEvasionAleatoria()
    {
        estaEvadiendo = true;
        enMovimiento = false;
        rb.linearVelocity = Vector2.zero;

        // 1. Iniciar animación de desaparición (Punto A)
        animator.SetTrigger("Evasion");

        if (miCollider != null) miCollider.isTrigger = true;

        yield return new WaitForSeconds(0.2f);

        // 2. Teletransporte (Movimiento invisible al Punto B)
        Vector2 puntoDestino = CalcularPuntoAleatorioSeguro();
        transform.position = puntoDestino;

        // 3. Lanzar animación de reaparición (Punto B)
        animator.SetTrigger("Reaparecer");

        yield return new WaitForSeconds(duracionIntangibilidad - 0.2f);

        if (miCollider != null) miCollider.isTrigger = false;

        cronometroEvasion = cooldownEvasion;
        estaEvadiendo = false;
    }

    private Vector2 CalcularPuntoAleatorioSeguro()
    {
        Vector2 puntoCandidato = transform.position;
        int intentosMaximos = 10;
        float radioValidacionObstaculo = 0.4f;

        for (int i = 0; i < intentosMaximos; i++)
        {
            Vector2 desplazamientoAleatorio = Random.insideUnitCircle * radioDeteccion;
            Vector2 posiblePunto = (Vector2)transform.position + desplazamientoAleatorio;

            if (jugadorTransform != null && Vector2.Distance(posiblePunto, jugadorTransform.position) < radioEvasion)
            {
                continue;
            }

            Collider2D colisionObstaculo = Physics2D.OverlapCircle(posiblePunto, radioValidacionObstaculo, capaObstaculos);
            if (colisionObstaculo == null)
            {
                puntoCandidato = posiblePunto;
                break;
            }
        }

        return puntoCandidato;
    }

    protected override void Morir()
    {
        base.Morir();
        estaAtacando = false;
        estaEvadiendo = false;

        // --- NUEVO: Forzar el apagado del indicador si el enemigo muere cargando el ataque ---
        if (indicadorVisual != null)
        {
            indicadorVisual.DesactivarAnillo();
        }

        if (spriteRenderer != null) spriteRenderer.color = colorOriginal;

        if (animator != null)
        {
            animator.SetTrigger("Muerte");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);

        Gizmos.color = new Color(0f, 0.5f, 1f, 0.3f);
        Gizmos.DrawSphere(transform.position, radioAtaquePulso);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radioEvasion);
    }
}