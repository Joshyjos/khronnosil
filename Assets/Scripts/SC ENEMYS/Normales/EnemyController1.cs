using UnityEngine;

public class EnemyController1 : EnemyBase
{
    [Header("Configuración de Persecución")]
    public float distanciaDeteccion = 5f;
    public Transform player;

    private Vector2 movimiento;

    protected override void Start()
    {
        base.Start(); // Inicialización base

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    protected override void Update()
    {
        if (muerto || recibiendoDanio || player == null)
        {
            movimiento = Vector2.zero;
            enMovimiento = false;
            base.Update();
            return;
        }

        float distancia = Vector2.Distance(transform.position, player.position);

        if (distancia < distanciaDeteccion)
        {
            float dirX = player.position.x - transform.position.x;
            movimiento = new Vector2(Mathf.Sign(dirX), 0);
            enMovimiento = true;

            // Voltear hacia el jugador usando el método unificado del padre
            GirarObjetivo(player.position);
        }
        else
        {
            movimiento = Vector2.zero;
            enMovimiento = false;
        }

        base.Update(); // Sincroniza los booleanos con las animaciones de la base
    }

    private void FixedUpdate()
    {
        // Solo aplica velocidad si el script no está bloqueado por daño o muerte
        if (!muerto && !recibiendoDanio && movimiento != Vector2.zero)
        {
            rb.linearVelocity = new Vector2(movimiento.x * velocidad, rb.linearVelocity.y);
        }
        else if (!recibiendoDanio)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }
    }

    protected override void Morir()
    {
        base.Morir();
        rb.bodyType = RigidbodyType2D.Static;
        if (miCollider != null) miCollider.enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, distanciaDeteccion);
    }
}