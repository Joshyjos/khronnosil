using UnityEngine;
using System.Threading.Tasks;

public class NivelRuntimeManager : MonoBehaviour
{
    public static NivelRuntimeManager Instance { get; private set; }

    [Header("Nivel")]
    [SerializeField] private long idNivel = 1;

    [Header("Reglas de puntaje")]
    [SerializeField] private int puntosPorMoneda = 50;
    [SerializeField] private int puntosPorEnemigo = 100;
    [SerializeField] private int puntosPorJefe = 500;
    [SerializeField] private int puntosPorVidaRestante = 200;
    [SerializeField] private int puntosPorCompletar = 1000;
    [SerializeField] private int penalizacionPorSegundo = 1;

    [Header("Estado del jugador")]
    [SerializeField] private int vidasIniciales = 3;
    [Header("UI de resultado")]
    [SerializeField] private ResultadoNivelUI resultadoNivelUI;

    private int monedasRecolectadas;
    private int enemigosEliminados;
    private int jefesEliminados;
    private int vidasRestantes;
    private float tiempoInicio;
    private bool nivelFinalizado;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        ReiniciarContadores();
    }

    public void ReiniciarContadores()
    {
        monedasRecolectadas = 0;
        enemigosEliminados = 0;
        jefesEliminados = 0;
        vidasRestantes = vidasIniciales;
        tiempoInicio = Time.time;
        nivelFinalizado = false;
    }

    public void RegistrarMoneda()
    {
        if (nivelFinalizado)
            return;

        monedasRecolectadas++;
    }

    public void RegistrarEnemigoEliminado()
    {
        if (nivelFinalizado)
            return;

        enemigosEliminados++;
    }

    public void RegistrarEnemigo()
    {
        RegistrarEnemigoEliminado();
    }

    public void RegistrarJefeEliminado()
    {
        if (nivelFinalizado)
            return;

        jefesEliminados++;
    }

    public void RegistrarJefe()
    {
        RegistrarJefeEliminado();
    }

    public void RegistrarVidaPerdida()
    {
        if (nivelFinalizado)
            return;

        vidasRestantes = Mathf.Max(vidasRestantes - 1, 0);
    }

    public void PerderVida()
    {
        RegistrarVidaPerdida();
    }

    public async void CompletarNivel()
    {
        await FinalizarNivel(true);
    }

    public async void PerderNivel()
    {
        await FinalizarNivel(false);
    }

    private async Task FinalizarNivel(bool completado)
    {
        if (nivelFinalizado)
            return;

        nivelFinalizado = true;

        int tiempoSegundos = Mathf.Max(0, Mathf.RoundToInt(Time.time - tiempoInicio));
        int puntajeFinal = CalcularPuntajeFinal(tiempoSegundos, completado);

        bool guardado = false;

        if (ProgresoNivelService.Instance == null)
        {
            Debug.LogError("No existe ProgresoNivelService. No se pudo guardar el resultado.");
        }
        else
        {
            guardado = await ProgresoNivelService.Instance.GuardarResultadoNivel(
                idNivel,
                puntajeFinal,
                tiempoSegundos,
                completado,
                jefesEliminados,
                monedasRecolectadas,
                enemigosEliminados,
                vidasRestantes
            );
        }

        if (guardado)
        {
            Debug.Log("Nivel finalizado y resultado guardado.");
            Debug.Log("Puntaje: " + puntajeFinal);
            Debug.Log("Tiempo: " + tiempoSegundos);
        }
        else
        {
            Debug.LogWarning("El nivel terminó, pero no se pudo guardar el resultado online.");
        }

        if (resultadoNivelUI != null)
        {
            resultadoNivelUI.MostrarResultado(
                completado,
                puntajeFinal,
                tiempoSegundos,
                monedasRecolectadas,
                enemigosEliminados,
                jefesEliminados,
                vidasRestantes,
                guardado
            );
        }
    }

    private int CalcularPuntajeFinal(int tiempoSegundos, bool completado)
    {
        if (!completado)
        return 0;
        
        int puntaje = 0;

        puntaje += monedasRecolectadas * puntosPorMoneda;
        puntaje += enemigosEliminados * puntosPorEnemigo;
        puntaje += jefesEliminados * puntosPorJefe;
        puntaje += vidasRestantes * puntosPorVidaRestante;

        if (completado)
            puntaje += puntosPorCompletar;

        puntaje -= tiempoSegundos * penalizacionPorSegundo;

        return Mathf.Max(puntaje, 0);
    }
}
