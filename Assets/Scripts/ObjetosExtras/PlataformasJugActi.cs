using UnityEngine;

public class PlataformasJugActi : MonoBehaviour
{
    [Header("Configuración de Ruta")]
    [SerializeField] private Transform[] puntosMovimiento;
    [SerializeField] private float velocidad = 3f;

    private int siguientePlataforma = 1;
    private bool ordenPlataformas = true;
    
    private Rigidbody2D rb;
    private Vector2 posicionPrevia;
    private Vector2 velocidadActualPlataforma;
    
    // Interruptor para saber si el jugador está encima o no
    private bool jugadorEncima = false;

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
        // VARIACIÓN CLAVE: Si el jugador NO está encima, la plataforma se detiene inmediatamente
        if (!jugadorEncima)
        {
            // Ponemos la velocidad a cero para que el script del jugador sepa que no hay arrastre
            velocidadActualPlataforma = Vector2.zero;
            posicionPrevia = rb.position; // Actualizamos para evitar tirones al reanudar
            return;
        }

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
            // El jugador se subió, activamos el movimiento
            jugadorEncima = true;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // Por seguridad, si por algún motivo se perdió el Enter, aseguramos que esté activo
            jugadorEncima = true;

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
                    movimientoPlataforma.y -= 0.05f; // Mantiene el efecto imán al bajar
                }

                jugadorRb.position += movimientoPlataforma;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            // El jugador saltó o se bajó de la plataforma, por lo que se congela
            jugadorEncima = false;
        }
    }
}