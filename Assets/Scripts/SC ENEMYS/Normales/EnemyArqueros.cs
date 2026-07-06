using UnityEngine;

public class EnemyArqueros : EnemyBase
{
    [Header("Parámetros de movimiento (Patrulla)")]
    public float velocidadPatrulla = 2f;
    public float distanciaRaycast = 1f;

    [Header("Detección Terreno")]
    public Transform groundDetection;
    public Transform wallDetection;
    public LayerMask layerObstaculos;
    public LayerMask layerSuelo;

    [Header("Detección Jugador y Ataque")]
    public float radioBusqueda = 6f; 
    public float tiempoEntreDisparos = 2f;
    public LayerMask layerJugador;
    public GameObject prefabProyectil;

    private bool estaAtacando;
    private float cronometroDisparo;
    private Transform transformJugador;

    protected override void Start()
    {
        base.Start(); // Registra rb, animator, miCollider y modo Continuous
    }

    protected override void Update()
    {
        if (muerto) return;

        if (!recibiendoDanio)
        {
            // Escaneamos si el jugador está en el rango circular de ataque
            Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioBusqueda, layerJugador);

            if (jugadorDetectado != null)
            {
                // === COMPORTAMIENTO A: RANGO DE ATAQUE (ESTÁTICO) ===
                transformJugador = jugadorDetectado.transform;

                // Frenado en X manteniendo físicas verticales
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                enMovimiento = false;

                // Apunta hacia la posición exacta del jugador usando el método del padre
                GirarObjetivo(transformJugador.position);

                // Cadencia de fuego
                ManejarAtaque();
            }
            else
            {
                // === COMPORTAMIENTO B: PATRULLA POR DEFECTO ===
                transformJugador = null;
                estaAtacando = false;

                float direccion = mirandoDerecha ? 1f : -1f;
                rb.linearVelocity = new Vector2(direccion * velocidadPatrulla, rb.linearVelocity.y);
                enMovimiento = true;

                // Raycast para abismos
                RaycastHit2D sueloDetectado = Physics2D.Raycast(groundDetection.position, Vector2.down, distanciaRaycast, layerSuelo);
                if (sueloDetectado.collider == null) Girar();

                // Raycast para paredes u obstáculos
                RaycastHit2D obstaculoDetectado = Physics2D.Raycast(wallDetection.position, mirandoDerecha ? Vector2.right : Vector2.left, 0.2f, layerObstaculos);
                if (obstaculoDetectado.collider != null) Girar();
            }
        }
        else
        {
            // Forzar quieto si está reproduciendo la animación de "Golpe"
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            enMovimiento = false;
        }

        base.Update(); // Envía los estados unificados de animación al Animator
    }

    private void ManejarAtaque()
    {
        cronometroDisparo += Time.deltaTime;

        if (cronometroDisparo >= tiempoEntreDisparos && !estaAtacando)
        {
            estaAtacando = true;

            if (animator != null)
            {
                animator.SetTrigger("Atacar");
            }

            cronometroDisparo = 0f;
        }
    }

    // Vinculado a tu Animation Event en el frame exacto de disparo
    public void InstanciarProyectilAnimacion()
    {
        if (muerto || recibiendoDanio) return;

        Vector2 direccionDisparo = mirandoDerecha ? Vector2.right : Vector2.left;

        if (transformJugador != null)
        {
            direccionDisparo = (transformJugador.position - transform.position).normalized;
        }

        GameObject proyectilNuevo = Instantiate(prefabProyectil, transform.position, Quaternion.identity);

        EnemyProjectile scriptProyectil = proyectilNuevo.GetComponent<EnemyProjectile>();
        if (scriptProyectil != null)
        {
            scriptProyectil.InicializarProyectil(direccionDisparo);
        }
    }

    // Vinculado al final de la animación de ataque
    public void FinalizarAtaque()
    {
        estaAtacando = false;
    }

    public override void RecibeDanio(Vector2 posicionAtacante, int cantDanio)
    {
        if (recibiendoDanio || muerto) return;

        estaAtacando = false; // Interrumpe la acción de tensar el arco inmediatamente
        base.RecibeDanio(posicionAtacante, cantDanio);
    }

    protected override void Morir()
    {
        base.Morir();
        rb.bodyType = RigidbodyType2D.Static;
        if (miCollider != null) miCollider.enabled = false; // Desactivar físicas al morir
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (groundDetection != null) Gizmos.DrawLine(groundDetection.position, groundDetection.position + Vector3.down * distanciaRaycast);

        Gizmos.color = Color.red;
        if (wallDetection != null) Gizmos.DrawLine(wallDetection.position, wallDetection.position + (mirandoDerecha ? Vector3.right : Vector3.left) * 0.2f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioBusqueda);
    }
}