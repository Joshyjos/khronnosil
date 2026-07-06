using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class LevelEndController : MonoBehaviour
{
    [Header("Configuración de Caminata")]
    [SerializeField] private float autoWalkSpeed = 5f;
    [SerializeField] private float timeUntilLoad = 3f;

    [Header("Secuencia UI (Estilo Cuphead)")]
    [SerializeField] private GameObject uiContainer; // Objeto padre que contiene el Canvas/Image
    [SerializeField] private Image displayImage;     // La imagen que cambia
    [SerializeField] private Sprite spriteBravo;
    [SerializeField] private Sprite spriteSiguiente;
    [SerializeField] private Animator uiAnimator;

    private bool isEnding = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && !isEnding)
        {
            isEnding = true;
            StartCoroutine(EndLevelSequence(collision.GetComponent<PlayerController>()));
        }
    }

    private IEnumerator EndLevelSequence(PlayerController player)
    {
        // 1. Tomar control del personaje
        player.enabled = false;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        
        // Forzar animación de caminar
        player.animator.SetFloat("movimiento", 1f);
        player.animator.SetBool("enSuelo", true);
        player.transform.localScale = new Vector3(1, 1, 1); // Mirando a la derecha

        // Iniciar movimiento
        rb.linearVelocity = new Vector2(autoWalkSpeed, rb.linearVelocity.y);

        // 2. Activar UI y mostrar "BRAVO!!!"
        uiContainer.SetActive(true);
        displayImage.sprite = spriteBravo;
        if (uiAnimator != null) uiAnimator.SetTrigger("PopTrigger");

        // 3. Esperar un momento
        yield return new WaitForSeconds(1.5f);

        // 4. Cambiar a "Siguiente Nivel"
        displayImage.sprite = spriteSiguiente;
        if (uiAnimator != null) uiAnimator.SetTrigger("PopTrigger");

        // 5. Esperar a que el jugador salga de pantalla y luego cargar
        yield return new WaitForSeconds(timeUntilLoad - 1.5f);

        SceneLoadManager.Instance.CargarEscena("Selector2");
    }
}