using UnityEngine;

public class DeadZone : MonoBehaviour
{
    [SerializeField] private NivelEventoProgreso eventosNivel;

    private void Awake()
    {
        if (eventosNivel == null)
            eventosNivel = FindFirstObjectByType<NivelEventoProgreso>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Detectamos si lo que cayó en la zona de muerte es el jugador
        if (collision.CompareTag("Player"))
        {
            if (eventosNivel != null)
            {
                eventosNivel.PerderNivel();
                return;
            }

            PlayerController jugador = collision.GetComponent<PlayerController>();
            
            if (jugador != null)
            {
                // Opción A: Le quitas todas las vidas de golpe para activar su muerte normal
                // (Suponiendo que maxVidas sea, por ejemplo, 3)
                jugador.RecibirDanio(transform.position, 99); 
            }
            else
            {
                // Opción B (Respaldo): Si por algo el script del jugador no responde,
                // forzamos el Game Over directo desde el manager
                if (GameOverManager.Instance != null)
                {
                    GameOverManager.Instance.GameOver();
                }
            }
        }
    }
}
