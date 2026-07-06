using UnityEngine;

public class PlataformasMoviles : MonoBehaviour
{
    [Header("Configuración de Ruta")]
    [SerializeField] private Transform[] puntosMovimiento;
    [SerializeField] private float velocidad = 3f;

    private int siguientePlataforma = 1;
    private bool ordenPlataformas = true;

    private Rigidbody2D rb;
    private Vector2 posicionPrevia;
    private Vector2 velocidadActualPlataforma;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        posicionPrevia = rb.position;
    }

    void FixedUpdate()
    {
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
            collision.transform.SetParent(transform);
        }
    }

    // NUEVO: Fuerza al Rigidbody del jugador a acompañar el movimiento frame a frame
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Rigidbody2D jugadorRb = collision.GetComponent<Rigidbody2D>();
            if (jugadorRb != null)
            {
                // Calculamos el desplazamiento de la plataforma en este frame
                Vector2 movimientoPlataforma = velocidadActualPlataforma * Time.fixedDeltaTime;

                if (movimientoPlataforma.y > 0)
                {
                    // Si sube, dejamos que el collider sólido haga el trabajo
                    movimientoPlataforma.y = 0;
                }
                else if (movimientoPlataforma.y < -0.001f)
                {
                    // MEJORA: Si baja, le añadimos un extra hacia abajo (un "imán") 
                    // para obligar al jugador a mantenerse dentro del trigger verde.
                    movimientoPlataforma.y -= 0.05f;
                }

                // Aplicamos el movimiento corregido al jugador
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