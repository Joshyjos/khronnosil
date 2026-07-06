using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class EnemyBase : MonoBehaviour
{
    [Header("Atributos Base")]
    public int vida = 3;
    public float velocidad = 3f;
    public float fuerzaRebote = 5f;
    public float cantidadPuntajeNorm;
    public float cantidadPuntajeFin;

    [Header("Referencias de Audio")]
    public AudioClip golpeClip;
    public AudioClip seguirClip;
    public AudioClip muerteClip;

    // Variables de estado protegidas (los hijos pueden verlas y usarlas)
    protected bool mirandoDerecha = true;
    protected bool recibiendoDanio;
    protected bool muerto;
    protected bool enMovimiento;
    protected bool golpe;

    protected Rigidbody2D rb;
    protected Animator animator;
    protected Collider2D miCollider;

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        miCollider = GetComponent<Collider2D>();

        // Tu estándar continuo para colisiones físicas limpias
        if (rb != null) rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    protected virtual void Update()
    {
        if (muerto) return;
        ActualizarAnimacionesBase();
    }

    protected virtual void ActualizarAnimacionesBase()
    {
        if (animator != null)
        {
            animator.SetBool("EnMovimiento", enMovimiento && !muerto);
            animator.SetBool("Muerto", muerto);
            animator.SetBool("Golpe", golpe);
        }
    }

    // Método virtual de daño: los hijos pueden usarlo o reescribirlo si es necesario
    public virtual void RecibeDanio(Vector2 posicionAtacante, int cantDanio)
    {
        if (recibiendoDanio || muerto) return;

        vida -= cantDanio;
        recibiendoDanio = true;
        golpe = true;

        if (vida <= 0)
        {
            Morir();
        }
        else
        {
            AplicarKnockback(posicionAtacante);
            StartCoroutine(EsperarFinRebote());
            StartCoroutine(DesactivarGolpe());
        }
    }

    // El empuje base en X y un pequeño levantamiento en Y
    protected virtual void AplicarKnockback(Vector2 posicionAtacante)
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            float ladoEmpuje = Mathf.Sign(transform.position.x - posicionAtacante.x);
            Vector2 rebote = new Vector2(ladoEmpuje * fuerzaRebote, fuerzaRebote * 0.4f);
            rb.linearVelocity = rebote;
        }
    }

    // --- ACTUALIZACIÓN GLOBAL DE LA MUERTE EN LA CLASE PADRE ---
    protected virtual void Morir()
    {
        muerto = true;
        enMovimiento = false;
        golpe = false;

        // Mantenemos la caída vertical por gravedad, pero anulamos el desplazamiento horizontal instantáneamente
        if (rb != null) 
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        // --- DOBLE CANDADO: IGNORAR AL JUGADOR PERO MANTENER EL SUELO ---
        // Buscamos al jugador para apagar las colisiones entre él y este cadáver de forma inmediata
        GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
        if (jugadorObj != null && miCollider != null)
        {
            Collider2D jugadorCollider = jugadorObj.GetComponent<Collider2D>();
            if (jugadorCollider != null)
            {
                Physics2D.IgnoreCollision(miCollider, jugadorCollider, true);
            }
        }

        ActualizarAnimacionesBase();

        // Lanzamos la rutina interna para congelar el Rigidbody una vez toque el piso de forma estable
        StartCoroutine(RutinaCongelacionMuerte());
    }

    // Corrutina automatizada para fijar los cuerpos y blindar el Tilemap
    private IEnumerator RutinaCongelacionMuerte()
    {
        // Dejamos 0.35 segundos para que la animación de muerte actúe y el cuerpo impacte físicamente el piso
        yield return new WaitForSeconds(0.35f);

        // Si el objeto sigue activo y en estado de muerte, lo convertimos a Kinematic para anular la gravedad
        if (rb != null && muerto)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    protected IEnumerator EsperarFinRebote()
    {
        yield return new WaitForSeconds(0.2f);
        recibiendoDanio = false;
    }

    protected IEnumerator DesactivarGolpe()
    {
        yield return new WaitForSeconds(0.4f);
        golpe = false;
    }

    // Detección unificada de la Espada y las Flechas del jugador
    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (muerto) return;

        if (collision.CompareTag("Sword") || collision.CompareTag("Proyectil"))
        {
            RecibeDanio(collision.transform.position, 1);
        }
    }

    // Detección unificada para golpear al jugador al hacer contacto físico
    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        // CONTROL ABSOLUTO: Si ya está muerto, se corta de raíz cualquier intento de hacer daño
        if (muerto) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController playerScript = collision.gameObject.GetComponent<PlayerController>();

            if (playerScript != null)
            {
                // El jugador ahora se encarga de gestionar todo el daño de manera centralizada
                playerScript.RecibirDanio(transform.position, 1);
            }
        }
    }

    public void GirarObjetivo(Vector3 objetivo)
    {
        if (objetivo.x > transform.position.x && !mirandoDerecha) Girar();
        else if (objetivo.x < transform.position.x && mirandoDerecha) Girar();
    }

    public virtual void Girar()
    {
        mirandoDerecha = !mirandoDerecha;
        Vector3 escala = transform.localScale;
        escala.x *= -1;
        transform.localScale = escala;
    }

    // Tu evento de animación para limpiar memoria
    public void EliminarCuerpo()
    {
        Destroy(gameObject);
    }
}