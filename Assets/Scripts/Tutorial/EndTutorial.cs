using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class EndTutorial : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private float autoWalkSpeed = 5f;
    [SerializeField] private float duration = 2.5f;
    
    [Header("UI Canvas (Estilo Cuphead)")]
    [SerializeField] private GameObject metaCanvasPrefab; 
    [SerializeField] private Sprite spriteBravo;
    
    private GameObject activeCanvas;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            GetComponent<Collider2D>().enabled = false;
            PlayerPrefs.SetInt("HasJugadoTutorial", 1);
            PlayerPrefs.Save();

            StartCoroutine(FinalizarNivel(collision.gameObject));
        }
    }

    private IEnumerator FinalizarNivel(GameObject playerObj)
    {
        // 1. Instanciar y configurar la UI automáticamente
        activeCanvas = Instantiate(metaCanvasPrefab);
        
        // BUSCAR COMPONENTES DENTRO DEL PREFAB INSTANCIADO
        Image img = activeCanvas.GetComponentInChildren<Image>();
        Animator anim = activeCanvas.GetComponentInChildren<Animator>();

        if (img != null) img.sprite = spriteBravo;
        if (anim != null) anim.SetTrigger("PopTrigger"); // Disparamos la animación aquí
        
        // 2. Control del jugador
        PlayerController playerController = playerObj.GetComponent<PlayerController>();
        Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
        
        playerController.enabled = false;
        playerController.animator.SetFloat("movimiento", 1f);
        playerController.animator.SetBool("enSuelo", true);
        playerObj.transform.localScale = new Vector3(1, 1, 1); 
        
        rb.linearVelocity = new Vector2(autoWalkSpeed, rb.linearVelocity.y);

        // 3. Esperar y limpiar
        yield return new WaitForSeconds(duration);

        if (activeCanvas != null) Destroy(activeCanvas);

        if (SceneLoadManager.Instance != null)
        {
            SceneLoadManager.Instance.CargarEscena("Selector2");
        }
    }
}