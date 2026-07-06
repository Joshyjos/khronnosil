using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;
public class AutoScenCharger : MonoBehaviour
{
    [Header("Configuración de Tiempo")]
    [Tooltip("Tiempo que dura tu clip (Negro a Transparente)")]
    public float tiempoDeFade = 1.0f; 
    [Tooltip("Tiempo que el logo de Khronnosil se queda quieto")]
    public float tiempoDeEsperaVisible = 2.0f; 

    [Header("Referencias de UI")]
    public Animator fadeAnimator; 
    public Image fadeImage; 

    [Header("Configuración de Escena")]
    public string nombreEscenaSiguiente = "Escena_MenuPrincipal";

    private void Start()
    {
        // Forzamos que la imagen empiece en Negro (Alpha 1) 
        // para que la animación de "Aparición" tenga sentido.
        var color = fadeImage.color;
        color.a = 1;
        fadeImage.color = color;
        
        StartCoroutine(SecuenciaDeCambioDeEscena());
    }

    private IEnumerator SecuenciaDeCambioDeEscena()
    {
        // 1. El clip "Aparicion" (Speed 1) corre solo al empezar. 
        // Esperamos a que termine de aclararse.
        yield return new WaitForSeconds(tiempoDeFade);

        // 2. El logo se queda estático para los testers.
        yield return new WaitForSeconds(tiempoDeEsperaVisible);

        // 3. Activamos el Trigger para pasar al estado "Desaparicion" (Speed -1).
        if (fadeAnimator != null)
        {
            // Asegúrate de que el Trigger en el Animator se llame exactamente así:
            fadeAnimator.SetTrigger("IniciarSalida");
        }
        else
        {
            Debug.LogError("¡Falta el Animator en el Inspector!");
        }

        // 4. Esperamos a que la reversa termine (se ponga negro otra vez)
        yield return new WaitForSeconds(tiempoDeFade);

        // 5. Cargamos la escena del Menú
        SceneManager.LoadScene(nombreEscenaSiguiente);
    }
}