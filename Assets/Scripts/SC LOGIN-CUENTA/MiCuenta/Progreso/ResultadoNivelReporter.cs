using UnityEngine;

public class ResultadoNivelReporter : MonoBehaviour
{
    [Header("Nivel")]
    [SerializeField] private long idNivel = 1;

    [Header("Datos de prueba")]
    [SerializeField] private int puntajePrueba = 100;
    [SerializeField] private int tiempoPrueba = 60;
    [SerializeField] private bool completadoPrueba = true;
    [SerializeField] private int jefesEliminadosPrueba = 0;
    [SerializeField] private int monedasRecolectadasPrueba = 0;
    [SerializeField] private int enemigosEliminadosPrueba = 0;
    [SerializeField] private int vidasRestantesPrueba = 0;

    public async void GuardarResultadoNivel(
        int puntaje,
        int tiempo,
        bool completado,
        int jefesEliminados,
        int monedasRecolectadas,
        int enemigosEliminados,
        int vidasRestantes
    )
    {
        if (ProgresoNivelService.Instance == null)
        {
            Debug.LogError("No existe ProgresoNivelService en la escena.");
            return;
        }

        bool guardado = await ProgresoNivelService.Instance.GuardarResultadoNivel(
            idNivel,
            puntaje,
            tiempo,
            completado,
            jefesEliminados,
            monedasRecolectadas,
            enemigosEliminados,
            vidasRestantes
        );

        if (guardado)
            Debug.Log("Resultado del nivel enviado al sistema de progreso.");
        else
            Debug.LogWarning("No se pudo guardar el resultado del nivel.");
    }

    public void GuardarResultadoDePrueba()
    {
        GuardarResultadoNivel(
            puntajePrueba,
            tiempoPrueba,
            completadoPrueba,
            jefesEliminadosPrueba,
            monedasRecolectadasPrueba,
            enemigosEliminadosPrueba,
            vidasRestantesPrueba
        );
    }
}