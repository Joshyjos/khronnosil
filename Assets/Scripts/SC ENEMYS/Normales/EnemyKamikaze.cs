using UnityEngine;
using System.Collections;

public class EnemyKamikaze : EnemyBase
{
    [Header("Configuración de Detección")]
    public float radioDeteccion = 5f;
    public LayerMask capaJugador;

    [Header("Mecánica Kamikaze")]
    public float multiplicadorVelocidadCarga = 2.5f;
    public float tiempoAlertaAntesDeCarga = 0.8f;
    public float distanciaParpadeoInminente = 1.5f; // Distancia para empezar a parpadear antes de explotar
    public float tiempoParpadeoAntesDeExplotar = 0.6f; // Cuánto dura la animación de parpadeo inminente
    public float radioExplosion = 2f;
    public int danioExplosion = 2;

    [Header("Efectos Visuales de Carga")]
    public Color colorAlerta = Color.red;

    [Header("Prefab de la Explosión")]
    public GameObject prefabParticulasExplosion;

    // Estados del Kamikaze
    public enum EstadoKamikaze { Patrulla, Alerta, Cargando, Inminente }
    [Header("Monitoreo de Estado")]
    public EstadoKamikaze estadoActual = EstadoKamikaze.Patrulla;

    private Transform transformJugador;
    private Vector2 direccionCarga;
    private SpriteRenderer spriteRenderer;
    private Color colorOriginal;
    private bool yaExploto;

    protected override void Start()
    {
        base.Start(); // Inicializa rb, animator, miCollider y modo continuo
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            colorOriginal = spriteRenderer.color;
        }
    }

    protected override void Update()
    {
        if (yaExploto) return;

        switch (estadoActual)
        {
            case EstadoKamikaze.Patrulla:
                ManejarPatrulla();
                break;

            case EstadoKamikaze.Alerta:
                FrenarEnemigo();
                break;

            case EstadoKamikaze.Cargando:
                ManejarCarga();
                break;

            case EstadoKamikaze.Inminente:
                FrenarEnemigo();
                break;
        }

        ActualizarAnimacionesKamikaze();
    }

    private void ActualizarAnimacionesKamikaze()
    {
        if (animator != null)
        {
            // Controla transiciones entre Idle y EnMovimiento (persecución)
            animator.SetBool("EnMovimiento", enMovimiento);
        }
    }

    private void ManejarPatrulla()
    {
        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioDeteccion, capaJugador);

        if (jugadorDetectado != null)
        {
            transformJugador = jugadorDetectado.transform;
            estadoActual = EstadoKamikaze.Alerta;
            StartCoroutine(PrepararAtaqueKamikaze());
            return;
        }

        FrenarEnemigo();
    }

    private IEnumerator PrepararAtaqueKamikaze()
    {
        enMovimiento = false;

        if (spriteRenderer != null) spriteRenderer.color = colorAlerta;

        if (transformJugador != null)
        {
            direccionCarga = (transformJugador.position - transform.position).normalized;
        }

        yield return new WaitForSeconds(tiempoAlertaAntesDeCarga);

        if (spriteRenderer != null) spriteRenderer.color = colorOriginal;
        
        estadoActual = EstadoKamikaze.Cargando;
    }

    private void ManejarCarga()
    {
        if (transformJugador == null) return;

        float distanciaAlJugador = Vector2.Distance(transform.position, transformJugador.position);

        // Si cruza la distancia mínima, se detiene e inicia el parpadeo cercano
        if (distanciaAlJugador <= distanciaParpadeoInminente)
        {
            StartCoroutine(SecuenciaParpadeoInminente());
            return;
        }

        enMovimiento = true;
        float velocidadFinal = velocidad * multiplicadorVelocidadCarga;
        
        if (rb != null)
        {
            if (rb.gravityScale > 0)
            {
                rb.linearVelocity = new Vector2(direccionCarga.x * velocidadFinal, rb.linearVelocity.y);
            }
            else
            {
                rb.linearVelocity = direccionCarga * velocidadFinal;
            }
        }

        if (direccionCarga.x > 0 && mirandoDerecha) Girar();
        else if (direccionCarga.x < 0 && !mirandoDerecha) Girar();
    }

    private IEnumerator SecuenciaParpadeoInminente()
    {
        estadoActual = EstadoKamikaze.Inminente;
        enMovimiento = false;
        FrenarEnemigo();

        // Congelamos la posición física transformándolo a Kinematic para que la gravedad no lo hunda mientras parpadea
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (animator != null)
        {
            animator.SetTrigger("PreExplosion");
        }

        yield return new WaitForSeconds(tiempoParpadeoAntesDeExplotar);

        Explotar();
    }

    public override void RecibeDanio(Vector2 posicionAtacante, int cantDanio)
    {
        if (yaExploto) return;

        // Si es atacado en plena carga o parpadeo, cancelamos tiempos y explota inmediatamente
        if (estadoActual == EstadoKamikaze.Cargando || estadoActual == EstadoKamikaze.Inminente)
        {
            StopAllCoroutines();
            Explotar();
        }
    }

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        if (yaExploto) return;

        if (estadoActual == EstadoKamikaze.Cargando)
        {
            Explotar();
        }
        else if (collision.gameObject.CompareTag("Player"))
        {
            base.OnCollisionEnter2D(collision);
        }
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (yaExploto) return;

        if (collision.CompareTag("Sword") || collision.CompareTag("Proyectil"))
        {
            RecibeDanio(collision.transform.position, 1);
        }
    }

    private void Explotar()
    {
        yaExploto = true;
        enMovimiento = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // Apagamos colisiones físicas inmediatamente para evitar empujes o dobles cálculos
        if (miCollider != null) miCollider.enabled = false;

        if (animator != null)
        {
            animator.SetTrigger("Explota");
        }

        // Instanciamos el Prefab que tendrá el spritesheet/partículas de explosión
        if (prefabParticulasExplosion != null)
        {
            Instantiate(prefabParticulasExplosion, transform.position, Quaternion.identity);
        }

        // Escondemos el render original del enemigo para que no interfiera con el Prefab visual de explosión
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        // Daño radial al jugador
        Collider2D[] objetosAfectados = Physics2D.OverlapCircleAll(transform.position, radioExplosion, capaJugador);
        foreach (Collider2D obj in objetosAfectados)
        {
            PlayerController playerScript = obj.GetComponent<PlayerController>();
            if (playerScript != null)
            {
                playerScript.RecibirDanio(transform.position, danioExplosion);
            }
        }

        // Destrucción total definitiva del objeto
        Destroy(gameObject, 0.5f);
    }

    private void FrenarEnemigo()
    {
        enMovimiento = false;
        if (rb != null)
        {
            // CORRECCIÓN: Si es terrestre, solo frenamos en X de forma segura si mantiene velocidad horizontal previa
            if (rb.gravityScale > 0 && rb.bodyType != RigidbodyType2D.Kinematic)
            {
                if (Mathf.Abs(rb.linearVelocity.x) > 0.01f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distanciaParpadeoInminente);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioExplosion);
    }
}