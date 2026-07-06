using System.Collections;
using UnityEngine;

public class SceneFader : MonoBehaviour
{
    [Header("Referencias UI")]
    [SerializeField] private Animator maskAnimator;

    [Header("Configuración de Animación")]
    [SerializeField] private string nombreAnimacionFadeIn = "FadeIn_Circular";
    [SerializeField] private string nombreAnimacionFadeOut = "FadeOut_Circular";
    [SerializeField] private float duracionTransicion = 1f;

    private void Awake()
    {
        // IMPORTANTE: Esto asegura que las animaciones se reproduzcan 
        // aunque el Time.timeScale esté en 0 (juego pausado)
        if (maskAnimator != null)
        {
            maskAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
    }

    void Update()
{
    // Si presionas la tecla O, debería cerrarse el círculo (FadeOut)
    if (Input.GetKeyDown(KeyCode.O))
    {
        StartCoroutine(FadeOut());
    }
    // Si presionas la tecla P, debería abrirse (FadeIn)
    if (Input.GetKeyDown(KeyCode.P))
    {
        StartCoroutine(FadeIn());
    }
}

    // Corrutina para cerrar el círculo (Oscurecer la pantalla)
    public IEnumerator FadeOut()
    {
        if (maskAnimator == null) yield break;

        // Reproduce la animación de cierre desde el principio
        maskAnimator.Play(nombreAnimacionFadeOut, 0, 0f);

        // Esperamos a que termine usando tiempo real (ignora el Time.timeScale = 0)
        yield return new WaitForSecondsRealtime(duracionTransicion);
    }

    // Corrutina para abrir el círculo (Revelar la pantalla)
    public IEnumerator FadeIn()
    {
        if (maskAnimator == null) yield break;

        // Reproduce la animación de apertura desde el principio
        maskAnimator.Play(nombreAnimacionFadeIn, 0, 0f);

        // Esperamos a que termine usando tiempo real
        yield return new WaitForSecondsRealtime(duracionTransicion);
    }
}