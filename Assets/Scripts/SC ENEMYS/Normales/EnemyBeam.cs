using UnityEngine;

public class EnemyBeam : MonoBehaviour
{
    public float velocidadCaida = 12f;
    public int danio = 1;
    
    private Rigidbody2D rb;
    private Animator anim;
    private bool haImpactado = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        
        if (rb != null)
        {
            rb.gravityScale = 0f;
            // Cae en línea recta hacia abajo
            rb.linearVelocity = Vector2.down * velocidadCaida; 
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (haImpactado) return;

        // Si toca el suelo o las plataformas
        if (collision.CompareTag("Ground") || collision.gameObject.layer == LayerMask.NameToLayer("Suelo"))
        {
            DetenerYExplotar();
        }
        // Si toca directamente al jugador antes de tocar el suelo
        else if (collision.CompareTag("Player"))
        {
            PlayerController player = collision.GetComponent<PlayerController>();
            if (player != null)
            {
                player.RecibirDanio(transform.position, danio);
            }
            DetenerYExplotar();
        }
    }

    private void DetenerYExplotar()
    {
        haImpactado = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (anim != null)
        {
            // Cambia la animación del rayo a la de la explosión que está en tus sprites
            anim.SetTrigger("Explotar"); 
        }
        else
        {
            // Si no tienes animación aún, se destruye de inmediato
            Destroy(gameObject);
        }
    }

    // Este método lo llamarás a través de un "Animation Event" al final de la animación de la explosión
    public void DestruirProyectil()
    {
        Destroy(gameObject);
    }
}