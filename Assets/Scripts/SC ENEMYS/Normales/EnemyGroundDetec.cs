using UnityEngine;

public class EnemyGroundDetec : EnemyBase
{
    [Header("Configuración de Patrulla/Persecución")]
    public float radioBusqueda = 5f;
    public float distanciaMax = 10f;
    public LayerMask capaJugador;

    private Transform transformJugador;
    private Vector3 posicionInicial;
    private bool sonidoPerseguirReproducido = false;

    public enum EstadoEnemyGround { Patrulla, Persecucion, Volviendo }
    public EstadoEnemyGround estadoActual;

    protected override void Start()
    {
        base.Start(); // Ejecuta todo el Start del padre (busca rb, animator, etc.)
        posicionInicial = transform.position;
        estadoActual = EstadoEnemyGround.Patrulla;
    }

    protected override void Update()
    {
        if (muerto) return;

        switch (estadoActual)
        {
            case EstadoEnemyGround.Patrulla: Patrullar(); break;
            case EstadoEnemyGround.Persecucion: Perseguir(); break;
            case EstadoEnemyGround.Volviendo: Volver(); break;
        }

        base.Update(); // Ejecuta la actualización de animaciones del padre
    }

    private void Patrullar()
    {
        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioBusqueda, capaJugador);

        if (!recibiendoDanio)
        {
            float distanciaAlOrigenX = Mathf.Abs(posicionInicial.x - transform.position.x);

            if (distanciaAlOrigenX > 0.1f)
            {
                float direccionX = Mathf.Sign(posicionInicial.x - transform.position.x);
                MoverEnemigo(direccionX);
                enMovimiento = true;

                // CONTROL DE GIRO REPARADO: Gira en base a la dirección del movimiento actual
                AjustarGiroPorVelocidad(direccionX);
            }
            else
            {
                FrenarEnemigo();
            }
        }

        if (jugadorDetectado)
        {
            transformJugador = jugadorDetectado.transform;
            estadoActual = EstadoEnemyGround.Persecucion;
        }
    }

    private void Perseguir()
    {
        if (transformJugador == null) { IrAEstadoVolver(); return; }

        if (!recibiendoDanio)
        {
            float direccionX = Mathf.Sign(transformJugador.position.x - transform.position.x);
            MoverEnemigo(direccionX);
            enMovimiento = true;

            // CONTROL DE GIRO REPARADO: Gira en base a la dirección del movimiento actual
            AjustarGiroPorVelocidad(direccionX);
        }

        float distanciaAJugador = Vector2.Distance(transform.position, transformJugador.position);
        float distanciaAOrigen = Vector2.Distance(transform.position, posicionInicial);

        if (distanciaAJugador > distanciaMax || distanciaAOrigen > distanciaMax) IrAEstadoVolver();
    }

    private void Volver()
    {
        float direccionX = Mathf.Sign(posicionInicial.x - transform.position.x);

        if (!recibiendoDanio)
        {
            float distanciaAlOrigenX = Mathf.Abs(posicionInicial.x - transform.position.x);

            if (distanciaAlOrigenX > 0.1f)
            {
                MoverEnemigo(direccionX);
                enMovimiento = true;

                // CONTROL DE GIRO REPARADO: Gira en base a la dirección del movimiento actual
                AjustarGiroPorVelocidad(direccionX);
            }
            else
            {
                estadoActual = EstadoEnemyGround.Patrulla;
                FrenarEnemigo();
            }
        }
    }

    private void MoverEnemigo(float direccionX)
    {
        if (rb != null) rb.linearVelocity = new Vector2(direccionX * velocidad, rb.linearVelocity.y);
    }

    private void FrenarEnemigo()
    {
        enMovimiento = false;
        if (rb != null) rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    private void IrAEstadoVolver()
    {
        estadoActual = EstadoEnemyGround.Volviendo;
        transformJugador = null;
        FrenarEnemigo();
    }

    /// <summary>
    /// Evalúa la dirección del movimiento actual para asegurar que el sprite
    /// mire exactamente hacia donde camina sin invertirse.
    /// </summary>
    private void AjustarGiroPorVelocidad(float direccionX)
    {
        // Si va a la derecha (positivo) y antes pensaba que miraba a la derecha -> Ahora GIRA (aplica escala negativa)
        if (direccionX > 0 && mirandoDerecha) Girar();

        // Si va a la izquierda (negativo) y antes pensaba que NO miraba a la derecha -> GIRA
        else if (direccionX < 0 && !mirandoDerecha) Girar();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioBusqueda);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, distanciaMax);
    }
}