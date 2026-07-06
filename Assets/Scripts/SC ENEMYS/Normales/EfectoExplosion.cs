using UnityEngine;

public class EfectoExplosion : MonoBehaviour
{
    [Header("Configuración de Tiempo")]
    [Tooltip("Cuánto tiempo durará el Prefab en la escena antes de borrarse solo (ajústalo a la duración de tu animación).")]
    public float tiempoDeVida = 0.5f;

    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();

        // Si tienes una animación por defecto en el Animator, se reproducirá sola al nacer.
        // Aquí programamos su destrucción automática para no dejar basura en la jerarquía.
        Destroy(gameObject, tiempoDeVida);
    }
}