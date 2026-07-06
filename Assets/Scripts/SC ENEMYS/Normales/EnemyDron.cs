using System.Collections;
using UnityEngine;

public class EnemyDron : EnemyBase
{
    [Header("Configuración de Vuelo y Ataque")]
    public float rangoDeteccion = 8f;
    public float alturaSobreJugador = 4f;
    public float velocidadAjusteY = 2f;

    [Header("Ataque de Rayo")]
    public GameObject proyectilRayoPrefab; // El prefab del rayo vertical
    public Transform puntoDisparo;        // Objeto vacío debajo de la nave
    public float tiempoEntreAtaques = 3f;

    private Transform jugador;
    private float cronometroAtaque;
    private bool detectado;
    private bool tocandoSueloMuerto = false; // Controla la transición de la muerte en el suelo

    protected override void Start()
    {
        base.Start();

        // Buscamos al jugador por su Tag en la escena
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            jugador = playerObj.transform;
        }

        // Asegurar que no caiga por gravedad mientras esté vivo
        if (rb != null)
        {
            rb.gravityScale = 0f;
        }
    }

    protected override void Update()
    {
        if (muerto) return;

        base.Update(); // Mantiene la actualización de animaciones base de EnemyBase

        if (jugador != null)
        {
            float distancia = Vector2.Distance(transform.position, jugador.position);

            if (distancia <= rangoDeteccion)
            {
                detectado = true;
                enMovimiento = true;
                GirarObjetivo(jugador.position);
            }
            else
            {
                detectado = false;
                enMovimiento = false;
            }
        }

        if (detectado)
        {
            GestionarAtaque();
        }
    }

    private void FixedUpdate()
    {
        if (muerto || !detectado || jugador == null) return;

        // Calcular la posición objetivo: la X del jugador, pero más arriba (Y)
        Vector2 posicionObjetivo = new Vector2(jugador.position.x, jugador.position.y + alturaSobreJugador);

        // Nos movemos suavemente hacia esa posición horizontal y verticalmente
        Vector2 nuevaPosicion = Vector2.MoveTowards(rb.position, posicionObjetivo, velocidad * Time.fixedDeltaTime);
        rb.MovePosition(nuevaPosicion);
    }

    private void GestionarAtaque()
    {
        cronometroAtaque += Time.deltaTime;

        // Solo ataca si está relativamente alineado sobre el jugador en el eje X
        float diferenciaX = Mathf.Abs(transform.position.x - jugador.position.x);

        if (cronometroAtaque >= tiempoEntreAtaques && diferenciaX < 1.5f)
        {
            Atacar();
            cronometroAtaque = 0f;
        }
    }

    private void Atacar()
    {
        if (animator != null)
        {
            animator.SetTrigger("Atacar"); // Dispara la animación de disparo/rayo si tienes el trigger
        }

        if (proyectilRayoPrefab != null && puntoDisparo != null)
        {
            Instantiate(proyectilRayoPrefab, puntoDisparo.position, Quaternion.identity);
        }
    }

    // Mecánica unificada de colisiones: detecta el salto del jugador o el choque con el suelo si ya murió
    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        // FASE DE MUERTE: Si el dron ya fue destruido, buscamos que choque contra el suelo
        if (muerto)
        {
            if (collision.gameObject.CompareTag("Ground") || collision.gameObject.layer == LayerMask.NameToLayer("Suelo"))
            {
                if (!tocandoSueloMuerto)
                {
                    tocandoSueloMuerto = true;

                    // Frenamos el impacto físico por completo en el suelo
                    if (rb != null)
                    {
                        rb.linearVelocity = Vector2.zero;
                        rb.bodyType = RigidbodyType2D.Kinematic;
                    }

                    if (animator != null)
                    {
                        // APAGAMOS "Muerto" para forzar al Any State a soltar el control del Animator
                        animator.SetBool("Muerto", false);

                        // Disparamos el Trigger para ejecutar de inmediato el paso a DronDie2 (Impacto en el suelo)
                        animator.SetTrigger("EnElSuelo");
                    }
                }
            }
            return; // Evita que se aplique daño al jugador o lógicas vivas
        }

        // FASE VIVO: Comportamiento normal cuando el jugador interactúa con el dron
        if (collision.gameObject.CompareTag("Player"))
        {
            // Validamos si el jugador está cayendo y está por encima de la nave
            Collider2D jugadorCollider = collision.collider;
            float puntoBajoJugador = jugadorCollider.bounds.min.y;
            float puntoAltoEnemigo = miCollider.bounds.max.y;

            // Margen de error tolerante (0.1f o 0.2f)
            if (puntoBajoJugador >= puntoAltoEnemigo - 0.2f)
            {
                // El jugador saltó encima de la nave
                Rigidbody2D jugadorRb = collision.gameObject.GetComponent<Rigidbody2D>();
                if (jugadorRb != null)
                {
                    // Hacemos que el jugador rebote hacia arriba
                    jugadorRb.linearVelocity = new Vector2(jugadorRb.linearVelocity.x, 10f);
                }

                // Daño letal directo para destruirla e iniciar la caída
                RecibeDanio(collision.transform.position, vida);
                return; // Evitamos que ejecute el daño base al jugador
            }
        }

        // Si no le saltó encima y sigue vivo, aplica el daño físico base al jugador de EnemyBase
        base.OnCollisionEnter2D(collision);
    }

    // --- CORRECCIÓN CLAVE: REESCRITURA TOTAL DE LA MUERTE PARA EL DRON ---
    protected override void Morir()
    {
        // Forzar estados de muerte manuales ignorando el "miCollider.enabled = false" del padre
        muerto = true;
        enMovimiento = false;
        golpe = false;

        // Activamos gravedad aumentada para simular que el dron se desploma con peso muerto
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 1.5f;
            rb.constraints = RigidbodyConstraints2D.None; // Deja que caiga rotando/desplomándose
        }

        // En lugar de apagar el collider completo, hacemos que el jugador e instrumentos lo ignoren
        // Esto permite que el dron siga interactuando físicamente SÓLO con la capa del suelo
        if (jugador != null && miCollider != null)
        {
            Collider2D jugadorCollider = jugador.GetComponent<Collider2D>();
            if (jugadorCollider != null)
            {
                Physics2D.IgnoreCollision(miCollider, jugadorCollider, true);
            }
        }

        // Actualizamos los parámetros de animación básicos
        if (animator != null)
        {
            animator.SetBool("EnMovimiento", false);
            animator.SetBool("Muerto", true);
            animator.SetBool("Golpe", false);
        }
    }
}