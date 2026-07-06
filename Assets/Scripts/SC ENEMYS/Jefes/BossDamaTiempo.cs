using UnityEngine;
using System.Collections;

public class BossDamaTiempo : EnemyBase
{
    public enum EstadoJefe { Persiguiendo, ExecutandoExplosion, DisparandoLaser, Muerto }
    [Header("Efecto de Flash (Daño)")]
    public Color colorFlash = Color.white; // El color del destello (puedes cambiarlo a rojo si prefieres)
    public float duracionFlash = 0.12f;     // Qué tan rápido parpadea en segundos

    private SpriteRenderer miSpriteRenderer;
    private Material materialOriginal;
    private Material materialFlash;

    [Header("Monitoreo de Estado")]
    public EstadoJefe estadoActual = EstadoJefe.Persiguiendo;

    [Header("Tiempos de Ataque (Cooldowns)")]
    public float cooldownExplosion = 5f;
    public float cooldownLaser = 8f;

    [Header("Configuración: Explosión Temporal")]
    public float radioExplosionJefe = 3.5f;
    public int danioExplosionJefe = 3;
    public GameObject prefabEfectoExplosion;
    public LayerMask capaJugador;

    [Header("Configuración: Rayo del Portal")]
    public float tiempoCargaLaser = 1f;
    public float duracionLaser = 1.5f;
    public int danioLaser = 1;
    public float frecuenciaDanioLaser = 0.2f;
    public LayerMask capaMurosYJugador;

    [Header("Componentes del Láser")]
    public LineRenderer lineRendererLaser;
    public Transform puntoDisparoPortal;

    private Transform transformJugador;
    private float cronometroExplosion;
    private float cronometroLaser;
    private float cronometroDanioLaser;

    protected override void Start()
    {
        base.Start(); // Inicializa tu base regular
        
        miSpriteRenderer = GetComponent<SpriteRenderer>();
        if (miSpriteRenderer != null)
        {
            materialOriginal = miSpriteRenderer.material;
            
            // CAMBIO: Usamos el shader GUI nativo de Unity. 
            // Este shader pinta el sprite con un color sólido ignorando sus texturas internas.
            materialFlash = new Material(Shader.Find("GUI/Text Shader"));
        }

        // Tu lógica original de cronómetros y jugador...
        if (rb != null) rb.gravityScale = 0f;
        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (jugador != null) transformJugador = jugador.transform;
        if (lineRendererLaser != null) lineRendererLaser.enabled = false;
        cronometroExplosion = cooldownExplosion - 2f;
        cronometroLaser = cooldownLaser - 4f;
    }

    protected override void Update()
    {
        if (muerto) return; // Si heredó 'muerto' como true, detenemos todo

        ManejarCronometros();

        switch (estadoActual)
        {
            case EstadoJefe.Persiguiendo:
                ManejarPersecucionFlotante();
                EvaluarAtaques();
                break;

            case EstadoJefe.ExecutandoExplosion:
            case EstadoJefe.DisparandoLaser:
                if (rb != null) rb.linearVelocity = Vector2.zero;
                break;
        }
    }

    private void ManejarCronometros()
    {
        if (estadoActual == EstadoJefe.Persiguiendo)
        {
            cronometroExplosion += Time.deltaTime;
            cronometroLaser += Time.deltaTime;
        }
    }

    private void ManejarPersecucionFlotante()
    {
        if (transformJugador == null) return;

        // Vuelo libre usando vectores normalizados (X e Y)
        Vector2 direccion = (transformJugador.position - transform.position).normalized;

        enMovimiento = true;
        if (rb != null)
        {
            rb.linearVelocity = direccion * velocidad; // Utiliza 'velocidad' heredada de EnemyBase
        }

        // Usamos el método nativo GirarObjetivo de EnemyBase para voltear el sprite
        GirarObjetivo(transformJugador.position);

        // Actualizamos las animaciones base heredadas
        ActualizarAnimacionesBase();
    }

    private void EvaluarAtaques()
    {
        if (cronometroLaser >= cooldownLaser)
        {
            StartCoroutine(SecuenciaLaser());
        }
        // Añadimos la comprobación de distancia física para la explosión
        else if (cronometroExplosion >= cooldownExplosion && transformJugador != null)
        {
            // Calculamos la distancia real entre la jefa y tu personaje
            float distanciaAlJugador = Vector2.Distance(transform.position, transformJugador.position);

            // Solo si estás dentro de su radio de peligro (o un valor cercano que tú elijas), se activa
            if (distanciaAlJugador <= radioExplosionJefe)
            {
                StartCoroutine(SecuenciaExplosion());
            }
        }
    }
    // SOBREESCRITURA TOTAL: Modificamos el método nativo para interceptar el daño
    // SOBREESCRITURA DE DAÑO: Filtramos para que el golpe final no ensucie la muerte
public override void RecibeDanio(Vector2 posicionAtacante, int cantDanio)
{
    if (recibiendoDanio || muerto) return;

    // VALIDACIÓN CRÍTICA: Calculamos el estado de su vida antes de aplicar los efectos
    bool esElGolpeFinal = (vida - cantDanio) <= 0;

    // SI NO ES EL GOLPE FINAL: Aplicamos el comportamiento normal de recibir daño
    if (!esElGolpeFinal)
    {
        // Activamos el destello visual del flash solo si va a seguir viva
        if (miSpriteRenderer != null && gameObject.activeInHierarchy)
        {
            StartCoroutine(SecuenciaFlashDaño());
        }

        vida -= cantDanio;
        recibiendoDanio = true;
        golpe = true;

        AplicarKnockback(posicionAtacante);
        StartCoroutine(EsperarFinRebote());
        StartCoroutine(DesactivarGolpe());
    }
    // SI SÍ ES EL GOLPE FINAL: Saltamos directo a la muerte limpia sin ruidos visuales
    else
    {
        vida = 0; // Aseguramos que baje a cero
        Morir();  // Llama directamente a tu secuencia limpia de animación y físicas
    }
}

    private IEnumerator SecuenciaFlashDaño()
    {
        // 1. Cambiamos al material de texto GUI que fuerza el color plano
        miSpriteRenderer.material = materialFlash;
        
        // 2. Le asignamos tu color del inspector (Blanco o Rojo)
        miSpriteRenderer.color = colorFlash;

        // Esperamos el parpadeo
        yield return new WaitForSeconds(duracionFlash);

        // 3. Restauramos por completo el material y color original
        miSpriteRenderer.material = materialOriginal;
        miSpriteRenderer.color = Color.white; 
    }

    protected override void Morir()
    {
        // Detiene ataques en curso
        StopAllCoroutines();

        estadoActual = EstadoJefe.Muerto;
        muerto = true;
        enMovimiento = false;
        golpe = false;

        if (lineRendererLaser != null) lineRendererLaser.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic; // Evita la advertencia de obsolescencia
        }

        // Activamos tus parámetros en el Animator
        if (animator != null)
        {
            animator.SetBool("Muerto", true);
            animator.SetTrigger("Muerte"); // Por si usas un trigger extra para su animación final
        }

        if (miCollider != null) miCollider.enabled = false;

        // Si usas el evento animado EliminarCuerpo() de la base, puedes quitar este Destroy
        Destroy(gameObject, 2.0f);
    }

    // --- ATAQUE 1: EXPLOSIÓN TEMPORAL EN ÁREA ---
    private IEnumerator SecuenciaExplosion()
    {
        estadoActual = EstadoJefe.ExecutandoExplosion;

        if (animator != null) animator.SetTrigger("AtaqueExplosion");

        yield return new WaitForSeconds(0.8f);

        if (prefabEfectoExplosion != null)
        {
            Instantiate(prefabEfectoExplosion, transform.position, Quaternion.identity);
        }

        Collider2D jugadorDetectado = Physics2D.OverlapCircle(transform.position, radioExplosionJefe, capaJugador);
        if (jugadorDetectado != null)
        {
            PlayerController player = jugadorDetectado.GetComponent<PlayerController>();
            if (player != null) player.RecibirDanio(transform.position, danioExplosionJefe);
        }

        cronometroExplosion = 0f;
        estadoActual = EstadoJefe.Persiguiendo;
    }

    // --- ATAQUE 2: PORTAL MÍSTICO Y RAYO GIGANTE ---
    private IEnumerator SecuenciaLaser()
    {
        estadoActual = EstadoJefe.DisparandoLaser;

        if (animator != null) animator.SetTrigger("AtaquePortal");

        yield return new WaitForSeconds(tiempoCargaLaser);

        if (lineRendererLaser != null) lineRendererLaser.enabled = true;
        cronometroDanioLaser = 0f;

        float tiempoPasado = 0f;
        while (tiempoPasado < duracionLaser)
        {
            ActualizarYCalcularLaser();
            tiempoPasado += Time.deltaTime;
            yield return null;
        }

        if (lineRendererLaser != null) lineRendererLaser.enabled = false;

        cronometroLaser = 0f;
        estadoActual = EstadoJefe.Persiguiendo;
    }

    private void ActualizarYCalcularLaser()
{
    if (puntoDisparoPortal == null || lineRendererLaser == null) return;

    Vector2 direccionLaser = mirandoDerecha ? Vector2.right : Vector2.left;
    
    // 1. DEFINIR EL TAMAÑO DE LA CAJA DE DAÑO
    // En base a tu imagen image_2f5906.png, el grosor promedio de tu curva ronda entre 1 y 2 unidades.
    // Ajusta este valor en Y para que cubra la altura visual de tu láser.
    Vector2 tamanoCaja = new Vector2(0.5f, 1.8f); 

    // 2. LANZAR EL BOXCAST (Una caja física que avanza en línea recta)
    RaycastHit2D hit = Physics2D.BoxCast(
        puntoDisparoPortal.position,   // Origen
        tamanoCaja,                    // Tamaño (Ancho de prueba, Alto del láser)
        0f,                            // Ángulo de inclinación (0 porque es totalmente horizontal)
        direccionLaser,                // Dirección (Derecha o Izquierda)
        50f,                           // Distancia máxima
        capaMurosYJugador              // Filtro de capas
    );

    Vector3 puntoFinalRayo;

    if (hit.collider != null)
    {
        puntoFinalRayo = hit.point;

        if (hit.collider.CompareTag("Player"))
        {
            cronometroDanioLaser += Time.deltaTime;
            if (cronometroDanioLaser >= frecuenciaDanioLaser)
            {
                PlayerController player = hit.collider.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.RecibirDanio(transform.position, danioLaser);
                }
                cronometroDanioLaser = 0f; 
            }
        }
    }
    else
    {
        puntoFinalRayo = (Vector2)puntoDisparoPortal.position + (direccionLaser * 30f);
    }

    // El LineRenderer se sigue dibujando al centro de forma limpia
    lineRendererLaser.SetPosition(0, puntoDisparoPortal.position);
    lineRendererLaser.SetPosition(1, puntoFinalRayo);
}

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, radioExplosionJefe);
    }
}