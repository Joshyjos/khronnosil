using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ProjectileParabole : MonoBehaviour
{
    [Header("Configuración Física")]
    [SerializeField] private float fuerzaLanzamiento = 8f;
    [SerializeField] private Vector2 direccionAdicionalY = new Vector2(0f, 3f); // Ayuda a dar el efecto parabólico

    [Header("Configuración de Daño")]
    [SerializeField] private int danio = 1;
    [SerializeField] private float tiempoDeVida = 5f; // Auto-destrucción si falla y cae al vacío

    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        
        // Forzamos que el Collider sea Trigger para que no empuje físicamente al jugador, sino que lo atraviese y lo dañe
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        // Se destruye automáticamente tras unos segundos para optimizar memoria
        Destroy(gameObject, tiempoDeVida);
    }

    /// <summary>
    /// Método público que llamará el EnemyRangedTrapper al instanciar este objeto.
    /// </summary>
    public void Lanzar(Vector3 posicionObjetivo)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();

        // 1. Calcular dirección horizontal hacia el jugador
        float direccionX = Mathf.Sign(posicionObjetivo.x - transform.position.x);

        // 2. Crear el vector de fuerza (Combinación de empuje horizontal + arco vertical)
        Vector2 vectorFuerza = new Vector2(direccionX * fuerzaLanzamiento, direccionAdicionalY.y);

        // 3. Aplicar la fuerza usando Impulse (ideal para proyectiles y balas)
        rb.AddForce(vectorFuerza, ForceMode2D.Impulse);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Si choca con el jugador, busca su script de control y le aplica daño
        if (collision.CompareTag("Player"))
        {
            PlayerController jugador = collision.GetComponent<PlayerController>();
            if (jugador != null)
            {
                // Pasamos la posición del proyectil para calcular hacia dónde sale empujado el jugador
                jugador.RecibirDanio(new Vector2(transform.position.x, 0), danio);
            }

            Destroy(gameObject); // Destruir el proyectil tras impactar al jugador
            return;
        }

        // Si choca contra el suelo (puedes usar capas o un tag como "Ground") se destruye o se convierte en trampa
        if (collision.CompareTag("Ground"))
        {
            // Opción A: Es un proyectil normal, se destruye al tocar el suelo
            Destroy(gameObject);

            // Opción B: Si querías que actúe como trampa en el suelo, aquí desactivarías el Rigidbody, 
            // detendrías su movimiento y cambiarías su animación a "Activada" en lugar de destruirlo.
        }
    }
}
