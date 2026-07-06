using UnityEngine;

public class PlataformaActivadoraP : MonoBehaviour
{
    [Header("Configuración de Ruta")]
    [SerializeField] private Transform[] puntosMovimiento;
    [SerializeField] private float velocidad = 3f;

    [Header("Variante: Activación")]
    [SerializeField] private bool activadaAutomaticamente = false; // Si es true, se mueve sola desde el inicio. Si es false, espera al jugador.

    private int siguientePlataforma = 1;
    private bool ordenPlataformas = true;
    
    private Rigidbody2D rb;
    private Vector2 posicionPrevia;
    private Vector2 velocidadActualPlataforma;
    private bool haSidoActivada = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        posicionPrevia = rb.position;

        // Si en el inspector marcamos que inicie activa, cambiamos el estado de una vez
        if (activadaAutomaticamente)
        {
            haSidoActivada = true;
        }
    }

    void FixedUpdate()
    {
        // Si no ha sido activada por el jugador, no hace nada del movimiento
        if (!haSidoActivada) return;

        if (puntosMovimiento == null || puntosMovimiento.Length < 2) return;

        // 1. Control de dirección (Límites)
        if (ordenPlataformas && siguientePlataforma + 1 >= puntosMovimiento.Length)
        {
            ordenPlataformas = false;
        }
        else if (!ordenPlataformas && siguientePlataforma <= 0)
        {
            ordenPlataformas = true;
        }

        // 2. Calcular la siguiente posición objetivo
        Vector2 objetivo = puntosMovimiento[siguientePlataforma].position;
        
        Vector2 nuevaPosicion = Vector2.MoveTowards(rb.position, objetivo, velocidad * Time.fixedDeltaTime);
        rb.MovePosition(nuevaPosicion);

        // Calcular la velocidad real de la plataforma en este frame para el arrastre del jugador
        velocidadActualPlataforma = (nuevaPosicion - posicionPrevia) / Time.fixedDeltaTime;
        posicionPrevia = nuevaPosicion;

        // 3. Comprobar si ya llegó al punto actual para pasar al siguiente
        if (Vector2.Distance(rb.position, objetivo) < 0.05f)
        {
            if (ordenPlataformas)
                siguientePlataforma++;
            else
                siguientePlataforma--;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // NUEVO: En el momento en que el jugador pisa el trigger por primera vez, la plataforma se enciende para siempre
            if (!haSidoActivada)
            {
                haSidoActivada = true;
            }
            
            collision.transform.SetParent(transform);
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        // Solo arrastra al jugador si la plataforma ya se está moviendo activamente
        if (!haSidoActivada) return;

        if (collision.CompareTag("Player"))
        {
            Rigidbody2D jugadorRb = collision.GetComponent<Rigidbody2D>();
            if (jugadorRb != null)
            {
                Vector2 movimientoPlataforma = velocidadActualPlataforma * Time.fixedDeltaTime;

                if (movimientoPlataforma.y > 0)
                {
                    movimientoPlataforma.y = 0;
                }
                else if (movimientoPlataforma.y < -0.001f)
                {
                    movimientoPlataforma.y -= 0.05f;
                }

                jugadorRb.position += movimientoPlataforma;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            collision.transform.SetParent(null);
        }
    }
}