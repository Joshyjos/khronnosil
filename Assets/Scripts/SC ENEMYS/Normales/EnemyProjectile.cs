using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))] // Asegura que tenga RB2D
public class EnemyProjectile : MonoBehaviour
{
    [Header("Configuración Básica")]
    public float velocidad = 5f;
    public int danio = 1;
    public float tiempoVida = 4f; 

    private Vector2 direccionDisparo;
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        Destroy(gameObject, tiempoVida);
    }

    // El enemigo llama a esta función
    public void InicializarProyectil(Vector2 direccion)
    {
        direccionDisparo = direccion.normalized;
        
        // --- AQUÍ ESTÁ LA CORRECCIÓN ---

        // 1. Detectar si va a la izquierda y aplicar escala invertida
        if (direccionDisparo.x < 0)
        {
            // Invertimos la escala en X para que mire a la izquierda (reflejo horizontal)
            // Esto asume que tu sprite original mira a la DERECHA.
            transform.localScale = new Vector3(-1f, 1f, 1f);
        }
        else
        {
            // Por seguridad, aseguramos que la escala sea normal si va a la derecha
            transform.localScale = Vector3.one; 
        }

        // 2. Calcular la rotación (mantenemos esto para los ángulos en Y)
        float angulo = Mathf.Atan2(direccionDisparo.y, direccionDisparo.x) * Mathf.Rad2Deg;

        // **IMPORTANTE**: Para que la escala negativa no afecte la rotación de forma extraña,
        // necesitamos ajustar el ángulo calculado si hemos invertido la escala.
        // Si invertimos la escala en X, Atan2 nos dará ángulos de 180 a 360 (izq),
        // pero necesitamos que la rotación se calcule como si mirara a la derecha.
        
        // Ajuste: si invertimos en X, recalculamos el ángulo como si fuera el reflejo
        if (transform.localScale.x < 0) {
            angulo = Mathf.Atan2(-direccionDisparo.y, -direccionDisparo.x) * Mathf.Rad2Deg;
        }

        // Aplicamos la rotación en el eje Z (el eje que gira en 2D)
        transform.rotation = Quaternion.Euler(0f, 0f, angulo);

        // 3. APLICAR VELOCIDAD FÍSICA
        if (rb != null)
        {
            rb.linearVelocity = direccionDisparo * velocidad;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerController player = collision.GetComponent<PlayerController>();
            if (player != null)
            {
                player.RecibirDanio(transform.position, danio);
            }
            Destroy(gameObject); 
        }
        else if (collision.CompareTag("Suelo"))
        {
            Destroy(gameObject);
        }
    }
}