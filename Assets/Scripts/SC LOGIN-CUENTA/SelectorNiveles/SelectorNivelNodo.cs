using UnityEngine;

[RequireComponent(typeof(MapaNodo))]
public class SelectorNivelNodo : MonoBehaviour
{
    [Header("Datos del nivel")]
    [SerializeField] private long idNivel;
    [SerializeField] private string nombreEscena;

    private MapaNodo mapaNodo;

    public long IdNivel => idNivel;

    private void Awake()
    {
        mapaNodo = GetComponent<MapaNodo>();

        if (mapaNodo != null && !string.IsNullOrWhiteSpace(nombreEscena))
            mapaNodo.nombreEscena = nombreEscena;
    }

    public void AplicarEstado(bool desbloqueado)
    {
        if (mapaNodo == null)
            mapaNodo = GetComponent<MapaNodo>();

        if (mapaNodo == null)
        {
            Debug.LogError("Este nodo no tiene MapaNodo.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(nombreEscena))
            mapaNodo.nombreEscena = nombreEscena;

        mapaNodo.estaBloqueado = !desbloqueado;
        mapaNodo.ActualizarAspecto();
    }
}