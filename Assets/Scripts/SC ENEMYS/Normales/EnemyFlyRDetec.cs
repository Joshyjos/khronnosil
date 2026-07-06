using UnityEngine;

public class EnemyFlyRDetec : EnemyBase
{
    [Header("Configuración de Vuelo")]
    public float radiobusqueda = 5f;
    public float distanciaMax = 10f;
    public GameObject prefabProyectil;
    public float tiempoEntreDisparos = 2f;
    public LayerMask capaJugador;

    private Transform transformJugador;
    private Vector3 posicionInicial;
    private float cronometroDisparo;

    public enum EstadoEnemyFly { Patrulla, Persecucion, Volviendo }
    public EstadoEnemyFly estadoActual;

    protected override void Start()
    {
        base.Start();
        posicionInicial = transform.position;
        estadoActual = EstadoEnemyFly.Patrulla;
    }

    protected override void Update()
    {
        if (muerto) return;

        switch (estadoActual)
        {
            case EstadoEnemyFly.Patrulla: Patrullar(); break;
            case EstadoEnemyFly.Persecucion: Perseguir(); break;
            case EstadoEnemyFly.Volviendo: Volver(); break;
        }

        base.Update();
    }

    private void Patrullar()
    {
        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radiobusqueda, capaJugador);

        if (!recibiendoDanio)
        {
            if (Vector2.Distance(transform.position, posicionInicial) > 0.1f)
            {
                Vector2 direccion = (posicionInicial - transform.position).normalized;
                MoverEnemigo(direccion);
                enMovimiento = true;

                // REPARADO: Gira usando la dirección real del movimiento en X
                AjustarGiroPorDireccion(direccion.x);
            }
            else
            {
                enMovimiento = false;
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }

        if (jugadorDetectado) { transformJugador = jugadorDetectado.transform; estadoActual = EstadoEnemyFly.Persecucion; }
    }

    private void Perseguir()
    {
        if (transformJugador == null) { IrAEstadoVolver(); return; }
        Vector2 direccion = (transformJugador.position - transform.position).normalized;

        if (!recibiendoDanio)
        {
            MoverEnemigo(direccion);
            enMovimiento = true;

            // REPARADO: Gira usando la dirección real del movimiento en X
            AjustarGiroPorDireccion(direccion.x);

            cronometroDisparo += Time.deltaTime;
            if (cronometroDisparo >= tiempoEntreDisparos) { DispararProyectil(direccion); cronometroDisparo = 0f; }
        }

        if (Vector2.Distance(transform.position, transformJugador.position) > distanciaMax || Vector2.Distance(transform.position, posicionInicial) > distanciaMax) IrAEstadoVolver();
    }

    private void Volver()
    {
        Vector2 direccion = (posicionInicial - transform.position).normalized;

        if (!recibiendoDanio)
        {
            MoverEnemigo(direccion);
            enMovimiento = true;

            // REPARADO: Gira usando la dirección real del movimiento en X
            AjustarGiroPorDireccion(direccion.x);
        }

        if (Vector2.Distance(transform.position, posicionInicial) < 0.1f) estadoActual = EstadoEnemyFly.Patrulla;
    }

    private void MoverEnemigo(Vector2 direccion)
    {
        if (rb != null) rb.MovePosition(rb.position + direccion * velocidad * Time.deltaTime);
    }

    private void IrAEstadoVolver()
    {
        estadoActual = EstadoEnemyFly.Volviendo;
        transformJugador = null;
        enMovimiento = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void DispararProyectil(Vector2 direccionHaciaJugador)
    {
        if (muerto || recibiendoDanio) return;
        GameObject proyectilNuevo = Instantiate(prefabProyectil, transform.position, Quaternion.identity);
        Vector3 escalaProyectil = proyectilNuevo.transform.localScale;
        escalaProyectil.x = mirandoDerecha ? Mathf.Abs(escalaProyectil.x) : -Mathf.Abs(escalaProyectil.x);
        proyectilNuevo.transform.localScale = escalaProyectil;

        EnemyProjectile scriptProyectil = proyectilNuevo.GetComponent<EnemyProjectile>();
        if (scriptProyectil != null) scriptProyectil.InicializarProyectil(direccionHaciaJugador);
    }

    /// <summary>
    /// Repara el comportamiento de volteo del sprite basándose estrictamente 
    /// en la fuerza/dirección horizontal del vector de movimiento.
    /// </summary>
    private void AjustarGiroPorDireccion(float direccionX)
    {
        // Si el movimiento es hacia la derecha pero el sprite por defecto requiere inversión
        if (direccionX > 0.01f && mirandoDerecha) Girar();

        // Si el movimiento es hacia la izquierda
        else if (direccionX < -0.01f && !mirandoDerecha) Girar();
    }

    // POLIMORFISMO: Reescribimos el comportamiento de muerte sólo para el volador
    protected override void Morir()
    {
        base.Morir(); // Activa bools y animaciones base del padre
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 2f; // Cae al suelo por gravedad
            float direccionCaida = mirandoDerecha ? -1f : 1f;
            rb.linearVelocity = new Vector2(direccionCaida * 2f, 3f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radiobusqueda);
    }
}