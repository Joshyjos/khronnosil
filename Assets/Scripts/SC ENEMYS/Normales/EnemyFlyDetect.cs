using UnityEngine;

public class EnemyFlyDetect : EnemyBase
{
    [Header("Configuración de Vuelo")]
    public float radioBusqueda = 6f;
    public float distanciaMax = 12f;
    public LayerMask capaJugador;

    private Transform transformJugador;
    private Vector3 posicionInicial;

    public enum EstadoEnemyFlying { Patrulla, Persecucion, Volviendo }
    public EstadoEnemyFlying estadoActual;

    protected override void Start()
    {
        base.Start(); // Busca rb, animator, etc.
        posicionInicial = transform.position;
        estadoActual = EstadoEnemyFlying.Patrulla;

        // CONFIGURACIÓN CLAVE: Para que vuele, no debe afectarle la gravedad
        if (rb != null)
        {
            rb.gravityScale = 0f; 
        }
    }

    protected override void Update()
    {
        if (muerto) return;

        switch (estadoActual)
        {
            case EstadoEnemyFlying.Patrulla: Patrullar(); break;
            case EstadoEnemyFlying.Persecucion: Perseguir(); break;
            case EstadoEnemyFlying.Volviendo: Volver(); break;
        }

        base.Update(); // Actualiza animaciones base
    }

    private void Patrullar()
    {
        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioBusqueda, capaJugador);

        if (!recibiendoDanio)
        {
            float distanciaAlOrigen = Vector2.Distance(posicionInicial, transform.position);

            if (distanciaAlOrigen > 0.1f)
            {
                // Calcula dirección hacia el punto inicial en ambos ejes (X e Y)
                Vector2 direccion = (posicionInicial - transform.position).normalized;
                MoverEnemigo(direccion);
                enMovimiento = true;
                AjustarGiroPorVelocidad(direccion.x);
            }
            else
            {
                FrenarEnemigo();
            }
        }

        if (jugadorDetectado)
        {
            transformJugador = jugadorDetectado.transform;
            estadoActual = EstadoEnemyFlying.Persecucion;
        }
    }

    private void Perseguir()
    {
        if (transformJugador == null) { IrAEstadoVolver(); return; }

        if (!recibiendoDanio)
        {
            // Persecución fluida en 360 grados hacia el jugador
            Vector2 direccion = (transformJugador.position - transform.position).normalized;
            MoverEnemigo(direccion);
            enMovimiento = true;
            AjustarGiroPorVelocidad(direccion.x);
        }

        float distanciaAJugador = Vector2.Distance(transform.position, transformJugador.position);
        float distanciaAOrigen = Vector2.Distance(transform.position, posicionInicial);

        if (distanciaAJugador > distanciaMax || distanciaAOrigen > distanciaMax) IrAEstadoVolver();
    }

    private void Volver()
    {
        if (!recibiendoDanio)
        {
            float distanciaAlOrigen = Vector2.Distance(posicionInicial, transform.position);

            if (distanciaAlOrigen > 0.1f)
            {
                Vector2 direccion = (posicionInicial - transform.position).normalized;
                MoverEnemigo(direccion);
                enMovimiento = true;
                AjustarGiroPorVelocidad(direccion.x);
            }
            else
            {
                estadoActual = EstadoEnemyFlying.Patrulla;
                FrenarEnemigo();
            }
        }
    }

    private void MoverEnemigo(Vector2 direccion)
    {
        // Multiplica el vector dirección normalizado por la velocidad en ambos ejes
        if (rb != null) rb.linearVelocity = direccion * velocidad;
    }

    private void FrenarEnemigo()
    {
        enMovimiento = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void IrAEstadoVolver()
    {
        estadoActual = EstadoEnemyFlying.Volviendo;
        transformJugador = null;
        FrenarEnemigo();
    }

    private void AjustarGiroPorVelocidad(float direccionX)
    {
        // CASO 1: El murciélago se mueve a la DERECHA (direccionX > 0)
        // pero el sprite está actualmente mirando a la IZQUIERDA (!mirandoDerecha)
        if (direccionX > 0 && !mirandoDerecha) 
        {
            Girar(); // Gira el sprite para que mire a la DERECHA
        }

        // CASO 2: El murciélago se mueve a la IZQUIERDA (direccionX < 0)
        // pero el sprite está actualmente mirando a la DERECHA (mirandoDerecha)
        else if (direccionX < 0 && mirandoDerecha) 
        {
            Girar(); // Gira el sprite para que mire a la IZQUIERDA
        }
    }

    // Nota: El método AplicarKnockback() heredado de EnemyBase funcionará 
    // perfectamente aquí, dándole un empuje realista al recibir daño antes de reanudar el vuelo.

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioBusqueda);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, distanciaMax);
    }
}