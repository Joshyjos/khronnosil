using UnityEngine;

public class EnemyRangedTrapper : EnemyBase
{
    // Enumerador para controlar la Máquina de Estados Finitos (FSM)
    public enum EstadoTrampero { Patrulla, Distanciamiento, Ataque }

    [Header("Configuración del Trampero")]
    [SerializeField] private EstadoTrampero estadoActual = EstadoTrampero.Patrulla;
    [SerializeField] private LayerMask capaJugador;
    [SerializeField] private float radioDeteccion = 7f;
    [SerializeField] private float rangoEscape = 3f;
    [SerializeField] private float cooldownAtaque = 2f;

    [Header("Referencias de Ataque")]
    [SerializeField] private GameObject prefabProyectilOTrampa;
    [SerializeField] private Transform spawnPoint;

    [Header("Configuración de Patrulla")]
    [SerializeField] private float tiempoCambioDireccion = 3f;

    [Header("Detección de Entorno (Evitar Caídas y Paredes)")]
    [SerializeField] private LayerMask capaObstaculosYSuelo; // Asigna aquí tu capa de plataformas/obstáculos
    [SerializeField] private float distanciaRayoPared = 0.5f;
    [SerializeField] private float distanciaRayoVacio = 1.0f;
    [SerializeField] private Transform detectorFrontal; // Un objeto vacío al frente o usar el spawnPoint

    // Variables internas de control
    private Transform jugador;
    private float cronometroAtaque;
    private float cronometroPatrulla;
    private int direccionPatrulla = 1; // 1 = Derecha, -1 = Izquierda

    protected override void Start()
    {
        base.Start();
        cronometroAtaque = cooldownAtaque;
        cronometroPatrulla = tiempoCambioDireccion;

        // Si olvidaste asignar un detector frontal en el inspector, usamos el spawnPoint como respaldo
        if (detectorFrontal == null && spawnPoint != null)
        {
            detectorFrontal = spawnPoint;
        }
    }

    protected override void Update()
    {
        if (muerto) return;

        BuscarJugador();
        DeterminarEstado();
        ControlarCooldownAtaque();

        base.Update();
    }

    private void FixedUpdate()
    {
        if (muerto || recibiendoDanio) return;

        // Comprobamos colisiones con el entorno antes de movernos
        VerificarEntorno();

        switch (estadoActual)
        {
            case EstadoTrampero.Patrulla:
                EjecutarPatrulla();
                break;

            case EstadoTrampero.Distanciamiento:
                EjecutarDistanciamiento();
                break;

            case EstadoTrampero.Ataque:
                EjecutarEstadoAtaque();
                break;
        }
    }

    #region LÓGICA DE DETECCIÓN Y ESTADOS (FSM)

    private void BuscarJugador()
    {
        Collider2D colJugador = Physics2D.OverlapCircle(transform.position, radioDeteccion, capaJugador);

        if (colJugador != null)
        {
            jugador = colJugador.transform;
        }
        else
        {
            jugador = null;
        }
    }

    private void DeterminarEstado()
    {
        if (jugador == null)
        {
            estadoActual = EstadoTrampero.Patrulla;
            return;
        }

        float distanciaAlJugador = Vector2.Distance(transform.position, jugador.position);

        if (distanciaAlJugador <= rangoEscape)
        {
            estadoActual = EstadoTrampero.Distanciamiento;
        }
        else if (distanciaAlJugador <= radioDeteccion)
        {
            estadoActual = EstadoTrampero.Ataque;
        }
    }

    private void ControlarCooldownAtaque()
    {
        if (cronometroAtaque > 0)
        {
            cronometroAtaque -= Time.deltaTime;
        }
    }

    private void VerificarEntorno()
    {
        if (detectorFrontal == null) return;

        // Definimos la dirección del vector de avance según hacia dónde está mirando el sprite actualmente
        Vector2 direccionMirado = mirandoDerecha ? Vector2.right : Vector2.left;

        // 1. Detección de Paredes/Obstáculos
        RaycastHit2D hitPared = Physics2D.Raycast(detectorFrontal.position, direccionMirado, distanciaRayoPared, capaObstaculosYSuelo);

        // 2. Detección de Abismos/Vacío (Apunta hacia abajo desde la posición frontal)
        RaycastHit2D hitVacio = Physics2D.Raycast(detectorFrontal.position, Vector2.down, distanciaRayoVacio, capaObstaculosYSuelo);

        // Si choca con una pared O el rayo del suelo no toca nada (vacio)
        if (hitPared.collider != null || hitVacio.collider == null)
        {
            if (estadoActual == EstadoTrampero.Patrulla)
            {
                // En patrulla invertimos la dirección de inmediato
                direccionPatrulla *= -1;
                cronometroPatrulla = tiempoCambioDireccion; // Reseteamos el temporizador para que no se trabe
                Girar();
            }
            else if (estadoActual == EstadoTrampero.Distanciamiento)
            {
                // Si está huyendo y choca con una pared o fin de plataforma, se ve obligado a detenerse 
                // para no caerse o quedarse corriendo estático contra un muro.
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                enMovimiento = false;
            }
        }
    }

    #endregion

    #region COMPORTAMIENTOS FÍSICOS

    private void EjecutarPatrulla()
    {
        enMovimiento = true;

        cronometroPatrulla -= Time.fixedDeltaTime;
        if (cronometroPatrulla <= 0)
        {
            direccionPatrulla *= -1;
            cronometroPatrulla = tiempoCambioDireccion;
        }

        if (direccionPatrulla > 0 && !mirandoDerecha) Girar();
        else if (direccionPatrulla < 0 && mirandoDerecha) Girar();

        rb.linearVelocity = new Vector2(direccionPatrulla * velocidad, rb.linearVelocity.y);
    }

    private void EjecutarDistanciamiento()
    {
        // Si el método VerificarEntorno detuvo al enemigo al arrinconarse, evitamos aplicar velocidad
        if (rb.linearVelocity.x == 0 && !enMovimiento) return;

        enMovimiento = true;

        float direccionHuida = Mathf.Sign(transform.position.x - jugador.position.x);

        if (direccionHuida > 0 && !mirandoDerecha) Girar();
        else if (direccionHuida < 0 && mirandoDerecha) Girar();

        rb.linearVelocity = new Vector2(direccionHuida * (velocidad * 1.2f), rb.linearVelocity.y);
    }

    private void EjecutarEstadoAtaque()
    {
        enMovimiento = false;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

        GirarObjetivo(jugador.position);

        if (cronometroAtaque <= 0)
        {
            DispararOTrampa();
        }
    }

    private void DispararOTrampa()
    {
        cronometroAtaque = cooldownAtaque;

        // 1. Solo le avisamos al Animator que inicie la animación de ataque
        if (animator != null)
        {
            // Por seguridad, limpiamos el trigger antes de activarlo para evitar colas
            animator.ResetTrigger("Atacar");
            animator.SetTrigger("Atacar");
        }
    }

    /// <summary>
    /// ESTE MÉTODO SE LLAMARÁ EXCLUSIVAMENTE DESDE EL EVENTO DE LA ANIMACIÓN DE ATAQUE
    /// </summary>
    public void RealizarLanzamientoFisico()
    {
        // Si el enemigo fue herido o murió en medio de la animación, cancelamos el disparo
        if (muerto || recibiendoDanio || jugador == null) return;

        if (prefabProyectilOTrampa != null && spawnPoint != null)
        {
            GameObject proyectilInstanciado = Instantiate(prefabProyectilOTrampa, spawnPoint.position, spawnPoint.rotation);

            ProjectileParabole scriptProyectil = proyectilInstanciado.GetComponent<ProjectileParabole>();

            if (scriptProyectil != null)
            {
                scriptProyectil.Lanzar(jugador.position);
            }
        }
    }

    #endregion

    public override void RecibeDanio(Vector2 posicionAtacante, int cantDanio)
    {
        base.RecibeDanio(posicionAtacante, cantDanio);

        if (!muerto && jugador != null)
        {
            GirarObjetivo(posicionAtacante);
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Mantener rangos de la FSM
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoEscape);

        // Dibujar Raycasts de entorno en el Editor para depuración
        if (detectorFrontal != null)
        {
            Vector2 dirVisual = mirandoDerecha ? Vector2.right : Vector2.left;

            // Línea de pared (Azul cyan)
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(detectorFrontal.position, (Vector2)detectorFrontal.position + dirVisual * distanciaRayoPared);

            // Línea de vacío (Verde lima)
            Gizmos.color = Color.green;
            Gizmos.DrawLine(detectorFrontal.position, (Vector2)detectorFrontal.position + Vector2.down * distanciaRayoVacio);
        }
    }
}