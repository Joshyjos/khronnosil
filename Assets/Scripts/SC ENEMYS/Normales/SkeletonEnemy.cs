using System.Collections;
using UnityEngine;

public class SkeletonEnemy : EnemyBase
{
    [Header("Rangos de Comportamiento")]
    public float radioDeteccion = 7f;
    public float radioAtaque = 1.5f;
    public float cooldownAtaque = 1.5f;

    [Header("Mecánica de Resurrección")]
    public float tiempoEnElSuelo = 3.5f;
    
    private int vidaMaxima; // Guarda el valor inicial para restaurarlo al revivir
    private Transform jugador;
    private bool puedeAtacar = true;
    private bool atacando;
    private bool reviviendo;

    protected override void Start()
    {
        // Ejecuta la inicialización de EnemyBase (GetComponent de Rb, Animator, Collider y Continuous collision)
        base.Start();
        
        vidaMaxima = vida; 

        // Buscar al jugador automáticamente por su Tag
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            jugador = playerObj.transform;
        }
    }

    protected override void Update()
    {
        // Si está en el suelo (muerto) o en proceso de levantarse, congelamos su IA
        if (muerto || reviviendo) return;

        // Si el jugador no existe, o el esqueleto está sufriendo knockback o atacando, no se mueve voluntariamente
        if (jugador == null || recibiendoDanio || atacando)
        {
            enMovimiento = false;
            base.Update(); // Llama a la actualización de animaciones base
            return;
        }

        float distanciaAlJugador = Vector2.Distance(transform.position, jugador.position);

        if (distanciaAlJugador <= radioAtaque)
        {
            enMovimiento = false;
            if (puedeAtacar)
            {
                StartCoroutine(EjecutarAtaque());
            }
        }
        else if (distanciaAlJugador <= radioDeteccion)
        {
            enMovimiento = true;
            GirarObjetivo(jugador.position);
        }
        else
        {
            enMovimiento = false;
        }

        // Actualiza los bools del Animator (EnMovimiento, Muerto, Golpe)
        base.Update();
    }

    private void FixedUpdate()
    {
        // Evitamos que las fuerzas de movimiento interfieran con el knockback o estados pasivos
        if (muerto || recibiendoDanio || atacando || reviviendo) return;

        if (enMovimiento && jugador != null)
        {
            // Persecución usando tu estándar de linearVelocity
            float direccionX = Mathf.Sign(jugador.position.x - transform.position.x);
            rb.linearVelocity = new Vector2(direccionX * velocidad, rb.linearVelocity.y);
        }
        else
        {
            // Mantiene la física de gravedad vertical pero frena por completo el avance horizontal
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }
    }

    private IEnumerator EjecutarAtaque()
    {
        puedeAtacar = false;
        atacando = true;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); // Se frena en seco para atacar

        if (animator != null)
        {
            animator.SetTrigger("Atacar");
        }

        // Tiempo en el que el esqueleto se queda estático realizando el corte (ajustable)
        yield return new WaitForSeconds(0.5f);
        atacando = false;

        // Tiempo de espera antes de que pueda intentar lanzar otro espadazo
        yield return new WaitForSeconds(cooldownAtaque);
        puedeAtacar = true;
    }

    // --- REESCRITURA DE LA MUERTE TEMPORAL (CORREGIDO PARA EVITAR FLOTACIÓN) ---
    protected override void Morir()
    {
        // Forzar detención de cualquier ataque en curso de manera segura
        StopAllCoroutines();
        atacando = false;
        puedeAtacar = false;

        muerto = true;
        enMovimiento = false;
        golpe = false;

        // NOTA: NO lo volvemos Kinematic aquí. Dejamos que el Rigidbody siga en Dynamic
        // por una fracción de segundo para que la gravedad lo apoye correctamente sobre el suelo.
        if (rb != null) 
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); // Frenamos el avance horizontal
        }
        
        // Ignoramos colisiones físicas con el jugador de inmediato para avanzar sobre él
        if (jugador != null && miCollider != null)
        {
            Collider2D jugadorCollider = jugador.GetComponent<Collider2D>();
            if (jugadorCollider != null)
            {
                Physics2D.IgnoreCollision(miCollider, jugadorCollider, true);
            }
        }

        ActualizarAnimacionesBase();

        // Lanzamos la rutina encargada de esperar la caída antes de congelarlo
        StartCoroutine(RutinaResurreccion());
    }

    private IEnumerator RutinaResurreccion()
    {
        // --- PASO CLAVE ---
        // Esperamos 0.35 segundos. Este breve lapso permite que la animación de desarme corra
        // y que la gravedad lo asiente firmemente contra tus bloques del TilemapSuelo.
        yield return new WaitForSeconds(0.35f);

        // Ahora que ya está completamente aplastado en el piso, lo convertimos en estático (Kinematic)
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        // Restamos el tiempo que ya usamos de caída al tiempo de espera total en el suelo
        float tiempoRestante = Mathf.Max(0.1f, tiempoEnElSuelo - 0.35f);
        yield return new WaitForSeconds(tiempoRestante);

        reviviendo = true;
        muerto = false; // Desactiva el estado "Muerto" en el Animator para iniciar la transición

        // Regresamos el Rigidbody a Dynamic antes de reproducir la animación para que recupere sus físicas
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
        }

        if (animator != null)
        {
            animator.SetTrigger("Revivir"); 
        }

        // Espera de seguridad a que termine la animación de levantarse (ajusta según tus frames)
        yield return new WaitForSeconds(0.5f);

        // Restauramos las colisiones normales con el jugador
        if (jugador != null && miCollider != null)
        {
            Collider2D jugadorCollider = jugador.GetComponent<Collider2D>();
            if (jugadorCollider != null)
            {
                Physics2D.IgnoreCollision(miCollider, jugadorCollider, false);
            }
        }

        // Restauración completa de propiedades de combate
        vida = vidaMaxima; 
        
        recibiendoDanio = false;
        atacando = false;
        reviviendo = false;
        puedeAtacar = true;

        ActualizarAnimacionesBase();
    }

    // Visualización de rangos en el editor de Unity (pestaña Scene) al seleccionar al esqueleto
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioAtaque);
    }
}