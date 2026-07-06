using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class GameIntro : MonoBehaviour
{
    [Header("UI Elements")]
    public RectTransform introContainer; // Arrastra aquí el objeto PADRE
    public Image introImage;             // Arrastra aquí la IMAGEN (Hijo)
    public Image overlayPanel;

    [Header("Sprites")]
    public Sprite spriteListo;
    public Sprite spritePreparado;
    public Sprite spriteVamos;

    [Header("Settings")]
    public float fadeDuration = 1.0f;
    public float escalaVamos = 1.5f;

    [Header("Player Reference")]
    public PlayerController playerMovement;
    public CameraController camaraControl;
    public Image flashImage;

    private Animator imageAnimator;

    void Start()
    {
        imageAnimator = introImage.GetComponent<Animator>();
        overlayPanel.canvasRenderer.SetAlpha(1.0f);
        introImage.canvasRenderer.SetAlpha(1.0f);

        StartCoroutine(StartSequence());
    }

    IEnumerator StartSequence()
    {
        playerMovement.enabled = false;

        // 1. LISTO (Escala normal del contenedor)
        introContainer.localScale = Vector3.one;
        introImage.sprite = spriteListo;
        if (imageAnimator != null) imageAnimator.SetTrigger("PopTrigger");
        yield return new WaitForSeconds(1f);

        // 2. PREPARADO (Escala normal del contenedor)
        introImage.sprite = spritePreparado;
        if (imageAnimator != null) imageAnimator.SetTrigger("PopTrigger");
        yield return new WaitForSeconds(1f);

      
        if (imageAnimator != null) imageAnimator.SetTrigger("PopTrigger");

        introContainer.localScale = new Vector3(escalaVamos, escalaVamos, escalaVamos);
        introImage.sprite = spriteVamos;
        if (imageAnimator != null) imageAnimator.SetTrigger("PopTrigger");

        if (camaraControl != null)
        {

            camaraControl.SacudirCamara(0.2f, 0.3f);
        }
        if (flashImage != null)
        {
            flashImage.canvasRenderer.SetAlpha(0.6f); // Aparece instantáneamente (no al 100% para no cegar)
            flashImage.CrossFadeAlpha(0, 0.2f, false); // Desaparece muy rápido
        }

        playerMovement.enabled = true;

        overlayPanel.CrossFadeAlpha(0, fadeDuration, false);
        introImage.CrossFadeAlpha(0, fadeDuration, false);

        yield return new WaitForSeconds(fadeDuration);
        gameObject.SetActive(false);
    }
}