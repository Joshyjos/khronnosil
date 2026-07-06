using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerProjectile : MonoBehaviour
{
    [Header("Configuración Básica")]
    public float velocidad = 12f;
    public int danio = 1;
    public float tiempoVida = 3f;

    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        // Asegura que no queden proyectiles infinitos flotando por el mapa
        Destroy(gameObject, tiempoVida);

        // Al nacer, toma su propia escala X para saber hacia dónde arrancar
        float direccionX = transform.localScale.x;

        if (rb != null)
        {
            // Aplicamos velocidad usando el nuevo estándar 'linearVelocity'
            rb.linearVelocity = new Vector2(direccionX * velocidad, 0f);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 1. Detectar colisión con el propio Jugador
        if (collision.CompareTag("Player"))
        {
            return; // No hace nada y sale del método, permitiendo que la flecha lo atraviese
        }

        // 2. DETECTAR IMPACTO CON ENTIDADES ENEMIGAS (Cualquiera que herede de EnemyBase)
        if (collision.CompareTag("Enemigo") || collision.CompareTag("Enemy"))
        {
            // Buscamos directamente la raíz de todos tus enemigos
            EnemyBase enemigo = collision.GetComponent<EnemyBase>();
            
            if (enemigo != null)
            {
                Debug.Log($"Impacto directo contra entidad enemiga: {collision.name}");
                
                // Le mandamos la posición de la flecha (para el knockback) y la cantidad de daño
                enemigo.RecibeDanio(transform.position, danio);
                
                // Destruimos la flecha tras el impacto exitoso
                Destroy(gameObject);
                return;
            }
        }

        // 3. DETECTAR COLISIÓN CON EL ENTORNO (Suelo / Paredes / Obstáculos)
        int capaImpactada = 1 << collision.gameObject.layer;
        if ((capaImpactada & LayerMask.GetMask("Suelo")) != 0 || (capaImpactada & LayerMask.GetMask("Obstaculo")) != 0)
        {
            Debug.Log("Flecha impactó contra la arquitectura del nivel.");
            Destroy(gameObject);
        }
    }
}