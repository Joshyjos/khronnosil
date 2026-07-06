using UnityEngine;

public class EnemyPatrullaje : EnemyBase
{
    [Header("Configuración de Suelo (Automático)")]
    public float distanciaSuelo = 0.5f;
    public float avanceDeteccionX = 0.3f; // Qué tan adelante del cuerpo detecta el vacío
    public LayerMask layerSuelo;

    [Header("Configuración de Pared (Por Objeto)")]
    public Transform wallDetection; // <--- Recuperamos tu objeto hijo para la pared
    public float distanciaPared = 0.3f;
    public LayerMask layerObstaculos;

    protected override void Start()
    {
        base.Start();

        if (animator == null)
            Debug.LogWarning($"Animator no asignado en el GameObject: {gameObject.name}");

        if (wallDetection == null)
            Debug.LogError($"¡Falta asignar el WallDetection en el Inspector de {gameObject.name}!");
    }

    protected override void Update()
    {
        if (muerto) return;

        if (!recibiendoDanio)
        {
            float direccion = mirandoDerecha ? 1f : -1f;
            rb.linearVelocity = new Vector2(direccion * velocidad, rb.linearVelocity.y);
            enMovimiento = true;

            // 1. CALCULAR PUNTO DE ORIGEN DEL SUELO DESDE EL CUERPO (Intacto)
            Vector2 puntoSuelo = new Vector2(transform.position.x + (direccion * avanceDeteccionX), transform.position.y - 0.4f);

            // 2. DETECCIÓN DE VACÍO (Intacto)
            RaycastHit2D sueloDetectado = Physics2D.Raycast(puntoSuelo, Vector2.down, distanciaSuelo, layerSuelo);
            if (sueloDetectado.collider == null)
            {
                Girar();
                return; // Detiene el frame actual para estabilizar el giro
            }

            // 3. DETECCIÓN DE PAREDES (Usando el objeto hijo WallDetection)
            if (wallDetection != null)
            {
                Vector2 direccionRaycast = mirandoDerecha ? Vector2.right : Vector2.left;
                RaycastHit2D obstaculoDetectado = Physics2D.Raycast(wallDetection.position, direccionRaycast, distanciaPared, layerObstaculos);
                if (obstaculoDetectado.collider != null)
                {
                    Girar();
                    return; // Detiene el frame actual para estabilizar el giro
                }
            }
        }
        else
        {
            enMovimiento = false;
        }

        base.Update();
    }

    // Sobreescribimos Girar para aplicar el "Freno de mano" instantáneo (Intacto)
    public override void Girar()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero; // Mata la inercia antes de caer
        base.Girar();
        
        float direccion = mirandoDerecha ? 1f : -1f;
        rb.linearVelocity = new Vector2(direccion * velocidad, rb.linearVelocity.y);
    }

    // Dibujamos las líneas en tiempo real
    void OnDrawGizmosSelected()
    {
        float direccion = mirandoDerecha ? 1f : -1f;
        Vector3 puntoSuelo = new Vector3(transform.position.x + (direccion * avanceDeteccionX), transform.position.y - 0.4f, 0);

        // Gizmo del suelo (Intacto)
        Gizmos.color = Color.green;
        Gizmos.DrawLine(puntoSuelo, puntoSuelo + Vector3.down * distanciaSuelo);

        // Gizmo de la pared (Actualizado para usar wallDetection)
        if (wallDetection != null)
        {
            Gizmos.color = Color.red;
            Vector3 dirPared = mirandoDerecha ? Vector3.right : Vector3.left;
            Gizmos.DrawLine(wallDetection.position, wallDetection.position + dirPared * distanciaPared);
        }
    }

//Todos los enemigos
}