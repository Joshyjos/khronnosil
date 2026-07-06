using System.Collections;
using UnityEngine;

public class PortalTeleport : MonoBehaviour
{
    [Header("Configuración del Destino")]
    [SerializeField] private Transform destino; 

    [Header("Referencias externas")]
    [SerializeField] private SceneFader fader; 

    [Header("Configuración del Jugador")]
    [SerializeField] private string tagJugador = "Player";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag(tagJugador) && fader != null)
        {
            StartCoroutine(SecuenciaTeletransporte(collision));
        }
    }

    private IEnumerator SecuenciaTeletransporte(Collider2D jugador)
    {
        // --- PASO 1: Congelar el mundo entero ---
        Time.timeScale = 0f; 

        // --- PASO 2: Iniciar el oscurecimiento ---
        yield return StartCoroutine(fader.FadeOut());

        // --- PASO 3: Teletransportar en la seguridad del apagón ---
        jugador.transform.position = destino.position;
        
        Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero; 
        }

        // CAMBIO: Usamos Realtime porque el tiempo normal del juego está detenido
        yield return new WaitForSecondsRealtime(0.2f);

        // --- PASO 4: Iniciar el aclarado ---
        yield return StartCoroutine(fader.FadeIn());

        // --- PASO 5: Despausar el mundo ---
        // Volvemos el tiempo a la normalidad justo cuando el jugador ya puede ver todo limpio
        Time.timeScale = 1f; 
    }
}