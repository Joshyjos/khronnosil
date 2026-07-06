using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Estadísticas de Vida")]
    public int maxVidas = 3;
    private int vidasActuales;

    [Header("Movimiento")]
    public float velocidad = 5f;
    private float inputX = 0f;
    private float velocidadOriginal; // Guarda la base del jugador para efectos de estado

    [Header("Salto")]
    public float fuerzaSalto = 12f;
    public float fuerzaRebote = 10f; // Esta ya la tienes
    public int maxSaltos = 2;
    private int saltosDisponibles;

    [Header("Ajustes de Knockback (Inspector)")]
    [Tooltip("Multiplicador de la fuerza horizontal del rebote")]
    public float multiplicadorHorizontal = 1.5f;
    [Tooltip("Multiplicador de la fuerza vertical del rebote")]
    public float multiplicadorVertical = 0.8f;
    [Tooltip("Tiempo en segundos que el jugador pierde el control al ser golpeado")]
    public float tiempoPerdidaControl = 0.4f;

    [Header("Detección de Suelo")]
    public float longitudRaycast = 0.2f;
    public LayerMask capaSuelo;
    private bool enSuelo;

    [Header("Dash")]
    public float dashForce = 20f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1f;
    private bool candash = true;
    private bool indashing;
    private Coroutine dashCoroutine;

    [Header("Ataque a Distancia (Pistola / Arco)")]
    public GameObject prefabFlecha;
    public Transform puntoDisparo;
    private bool disparando;

    [Header("Estados")]
    private bool atacando;
    private bool muerto;
    private bool recibeDanio;
    private float gravedadOriginal;
    private bool estaRalentizado = false; // Control de Paradoja Temporal
    private Coroutine ralentizacionCoroutine;
    [Header("Feedback de Estados Alterados")]
    [SerializeField] private Color colorRalentizado = new Color(0f, 0.6f, 1f, 1f); // Azul cian brillante
    private SpriteRenderer playerSpriteRenderer;
    private Color colorOriginalPlayer;

    [Header("Componentes")]
    private Rigidbody2D rb;
    public Animator animator;
    public TrailRenderer tr;

    private EntradasMovimiento entradasMovimiento;
    public AudioClip SonidoSalto;
    public AudioClip SonidoEspeda;
    public AudioClip SonidoDash;
    public AudioClip SonidoArco;

    private void Awake()
    {
        entradasMovimiento = new EntradasMovimiento();
        rb = GetComponent<Rigidbody2D>();
        gravedadOriginal = rb.gravityScale;
        velocidadOriginal = velocidad; // Respaldamos el valor inicial de diseño

        // --- NUEVO: Obtener el SpriteRenderer y respaldar su color base ---
        playerSpriteRenderer = GetComponent<SpriteRenderer>();
        if (playerSpriteRenderer != null)
        {
            colorOriginalPlayer = playerSpriteRenderer.color;
        }
    }

    private void OnEnable() => entradasMovimiento.Enable();
    private void OnDisable() => entradasMovimiento.Disable();

    void Start()
    {
        vidasActuales = maxVidas;
        saltosDisponibles = maxSaltos;
        if (tr != null) tr.emitting = false;

        // Suscripción a eventos del Input System
        entradasMovimiento.Movimiento.Salto.performed += Saltar;
        entradasMovimiento.Movimiento.Ataque.performed += Atacando;
        entradasMovimiento.Movimiento.Dash.performed += IniciarDash;
        entradasMovimiento.Movimiento.Pistola.performed += IntentarDisparo;
    }

    private void IniciarDash(InputAction.CallbackContext contexto)
    {
        if (candash && !muerto && !recibeDanio && !disparando)
        {
            if (dashCoroutine != null) StopCoroutine(dashCoroutine);
            dashCoroutine = StartCoroutine(Dash());
            AudioManager.Instance.ReproducirSonido(SonidoDash);
        }
    }

    void Update()
    {
        if (muerto || indashing) return;

        inputX = entradasMovimiento.Movimiento.Horizontal.ReadValue<float>();

        if (!this.enabled || animator == null) return;
        DetectarSuelo();
        ActualizarAnimator();
        GirarPersonaje();
    }

    private void FixedUpdate()
    {
        if (!muerto && !indashing)
        {
            // SI ESTÁ RECIBIENDO DAÑO, NO TOCAMOS LAS FÍSICAS (Dejamos que rebote libremente)
            if (recibeDanio) return;

            if (disparando && enSuelo)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            else
            {
                // Movimiento normal del jugador
                rb.linearVelocity = new Vector2(inputX * velocidad, rb.linearVelocity.y);
            }
        }
    }

    private void Saltar(InputAction.CallbackContext contexto)
    {
        if (muerto || recibeDanio) return;

        if (indashing)
        {
            InterrumpirDash();
        }

        if (saltosDisponibles > 0)
        {
            saltosDisponibles--;
            rb.linearVelocity = new Vector2(inputX * velocidad, 0f);
            rb.AddForce(Vector2.up * fuerzaSalto, ForceMode2D.Impulse);
            AudioManager.Instance.ReproducirSonido(SonidoSalto);
        }
    }

    private void InterrumpirDash()
    {
        if (dashCoroutine != null) StopCoroutine(dashCoroutine);
        indashing = false;
        candash = true;
        rb.gravityScale = gravedadOriginal;
        if (tr != null) tr.emitting = false;
    }

    private IEnumerator Dash()
    {
        candash = false;
        indashing = true;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(transform.localScale.x * dashForce, 0f);

        if (tr != null) tr.emitting = true;
        yield return new WaitForSeconds(dashDuration);

        if (indashing)
        {
            rb.gravityScale = gravedadOriginal;
            indashing = false;
            if (tr != null) tr.emitting = false;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.5f, 0f);
        }

        yield return new WaitForSeconds(dashCooldown);
        candash = true;
    }

    private void DetectarSuelo()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, longitudRaycast, capaSuelo);
        enSuelo = hit.collider != null;

        if (enSuelo && rb.linearVelocity.y <= 0.1f)
        {
            saltosDisponibles = maxSaltos;
        }
    }

    private void ActualizarAnimator()
    {
        if (animator == null) return;
        animator.SetFloat("movimiento", Mathf.Abs(inputX));
        animator.SetBool("enSuelo", enSuelo);
        animator.SetBool("Atacando", atacando);
        animator.SetBool("Disparando", disparando);
        animator.SetBool("Muerto", muerto);
        animator.SetFloat("velocidadY", rb.linearVelocity.y);
        animator.SetBool("RecibiendoDanio", recibeDanio);
        animator.SetBool("Dash", indashing);

        // Enviamos el estado de ralentización al Animator por si necesitas agregar efectos visuales en el futuro
        animator.SetBool("Ralentizado", estaRalentizado);
    }

    private void GirarPersonaje()
    {
        if (disparando || atacando) return;

        if (inputX < 0) transform.localScale = new Vector3(-1, 1, 1);
        else if (inputX > 0) transform.localScale = new Vector3(1, 1, 1);
    }

    public void Atacando(InputAction.CallbackContext contexto)
    {
        if (!muerto && !indashing && !recibeDanio && !disparando && !atacando)
        {
            atacando = true;
            if (!enSuelo) rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
            AudioManager.Instance.ReproducirSonido(SonidoEspeda);
        }
    }

    public void DesactivaAtaque() => atacando = false;

    private void IntentarDisparo(InputAction.CallbackContext contexto)
    {
        if (muerto || indashing || recibeDanio || atacando || disparando) return;

        StartCoroutine(SecuenciaDisparo());
        AudioManager.Instance.ReproducirSonido(SonidoArco);
    }

    private IEnumerator SecuenciaDisparo()
    {
        disparando = true;

        if (!enSuelo) rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.3f, rb.linearVelocity.y);

        if (prefabFlecha != null && puntoDisparo != null)
        {
            GameObject flechaEfectiva = Instantiate(prefabFlecha, puntoDisparo.position, Quaternion.identity);
            flechaEfectiva.transform.localScale = new Vector3(transform.localScale.x, 1, 1);
        }

        yield return new WaitForSeconds(0.35f);

        DesactivarDisparo();
    }

    public void DesactivarDisparo() => disparando = false;

    // --- NUEVO: MÉTODO DE INTERFAZ COINCIDENTE PARA EL REBOBINADOR TEMPORAL ---
    /// <summary>
    /// Ralentiza al jugador alterando su velocidad base de movimiento horizontal.
    /// </summary>
    /// <param name="duracion">Tiempo en segundos.</param>
    /// <param name="factor">Multiplicador de la velocidad base (ej. 0.5f reduce al 50%).</param>
    public void AplicarRalentizacion(float duracion, float factor)
    {
        if (muerto) return;

        // Si ya hay un debuff corriendo, lo cancelamos limpiamente para reiniciar el temporizador
        if (ralentizacionCoroutine != null)
        {
            StopCoroutine(ralentizacionCoroutine);
        }

        ralentizacionCoroutine = StartCoroutine(CoroutineEfectoRalentizar(duracion, factor));
    }

    private IEnumerator CoroutineEfectoRalentizar(float duracion, float factor)
    {
        estaRalentizado = true;

        // 1. Aplicar ralentización física
        velocidad = velocidadOriginal * factor;

        // 2. Aplicar feedback visual (Tinte azul de la paradoja)
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.color = colorRalentizado;
        }

        // Esperar los 2 segundos (o lo que mande el enemigo)
        yield return new WaitForSeconds(duracion);

        // 3. Restaurar estado base físico
        velocidad = velocidadOriginal;
        estaRalentizado = false;

        // 4. Restaurar color original (Solo si no está muerto o recibiendo daño)
        if (playerSpriteRenderer != null && !muerto && !recibeDanio)
        {
            playerSpriteRenderer.color = colorOriginalPlayer;
        }
    }

    public void RecibirDanio(Vector2 posicionAtacante, int cantidadDanio)
    {
        if (recibeDanio || muerto) return;

        recibeDanio = true;

        if (indashing) InterrumpirDash();
        disparando = false;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.PerderVida();
        }

        // --- REBOTE AJUSTABLE DESDE EL INSPECTOR ---
        float direccionX = Mathf.Sign(transform.position.x - posicionAtacante.x);
        rb.linearVelocity = Vector2.zero;

        // Usamos las nuevas variables exponenciales
        float fuerzaHorizontal = fuerzaRebote * multiplicadorHorizontal;
        float fuerzaVertical = fuerzaRebote * multiplicadorVertical;

        rb.AddForce(new Vector2(direccionX * fuerzaHorizontal, fuerzaVertical), ForceMode2D.Impulse);

        // El tiempo que dura el "bloqueo" en FixedUpdate ahora depende del Inspector
        Invoke(nameof(DesactivarDanio), tiempoPerdidaControl);
    }
    private void Morir()
    {
        if (muerto) return;
        muerto = true;

        // Detener corrutinas de estado alterado si estaba activo al morir
        if (ralentizacionCoroutine != null) StopCoroutine(ralentizacionCoroutine);
        velocidad = velocidadOriginal;

        // --- NUEVO: Asegurar que el sprite recupere su color base al quedar estático ---
        if (playerSpriteRenderer != null) playerSpriteRenderer.color = colorOriginalPlayer;

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;

        if (animator != null) animator.SetBool("Muerto", true);

        StartCoroutine(SecuenciaMuerte());
    }

    private IEnumerator SecuenciaMuerte()
    {
        yield return new WaitForSeconds(1.5f);
        if (GameOverManager.Instance != null)
        {
            GameOverManager.Instance.GameOver();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Si ya estamos heridos o el escudo está activo, ignoramos el choque
        if (recibeDanio || muerto) return;

        if (collision.gameObject.CompareTag("Enemigo"))
        {
            RecibirDanio(collision.transform.position, 1);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Si ya estamos heridos o el escudo está activo, ignoramos el proyectil
        if (recibeDanio || muerto) return;

        if (collision.CompareTag("ProyectilEnemigo"))
        {
            RecibirDanio(collision.transform.position, 1);
            Destroy(collision.gameObject); // Destruye la bala de inmediato
        }
    }
    public void DesactivarDanio() => recibeDanio = false;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * longitudRaycast);
    }
}