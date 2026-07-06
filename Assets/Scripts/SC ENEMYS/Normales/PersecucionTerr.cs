using UnityEngine;

public class PersecucionTerr : EnemyBase
{
    [Header("Configuración de Movimiento")]
    public float distanciaDeteccion = 5f;

    [Header("Referencias")]
    public Transform player;
    private Vector2 movimiento;

    protected override void Start()
    {
        base.Start(); // Inicializa rb, animator, miCollider

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    protected override void Update()
    {
        // Si está muerto o recibiendo daño, no procesa movimiento
        if (muerto || recibiendoDanio || player == null)
        {
            DetenerEnemigo();
            base.Update();
            return;
        }

        float distancia = Vector2.Distance(transform.position, player.position);

        if (distancia < distanciaDeteccion)
        {
            PerseguirJugador();
        }
        else
        {
            DetenerEnemigo();
        }

        base.Update(); // Sincroniza automáticamente "EnMovimiento", "Muerto" y "Golpe"
    }

    private void PerseguirJugador()
    {
        float dirX = player.position.x - transform.position.x;
        movimiento = new Vector2(Mathf.Sign(dirX), 0);
        enMovimiento = true;

        // Usa el método centralizado de giro compartiendo la lógica matemática del padre
        GirarHaciaDireccion(movimiento.x);
    }

    private void DetenerEnemigo()
    {
        movimiento = Vector2.zero;
        enMovimiento = false; 
    }

    private void FixedUpdate()
    {
        if (!muerto && !recibiendoDanio && enMovimiento)
        {
            rb.linearVelocity = new Vector2(movimiento.x * velocidad, rb.linearVelocity.y);
        }
        else if (!recibiendoDanio) 
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }
    }

    private void GirarHaciaDireccion(float xDir)
    {
        if (xDir > 0 && !mirandoDerecha) Girar();
        else if (xDir < 0 && mirandoDerecha) Girar();
    }

    protected override void Morir()
    {
        base.Morir();
        rb.bodyType = RigidbodyType2D.Static;
        if (miCollider != null) miCollider.enabled = false;
        Debug.Log($"{gameObject.name} derrotado por completo mediante clase Base.");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, distanciaDeteccion);
    }
}