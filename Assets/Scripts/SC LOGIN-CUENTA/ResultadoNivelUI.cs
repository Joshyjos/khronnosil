using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class ResultadoNivelUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject panelResultado;

    [Header("Textos")]
    [SerializeField] private TMP_Text textoTitulo;
    [SerializeField] private TMP_Text textoPuntaje;
    [SerializeField] private TMP_Text textoTiempo;
    [SerializeField] private TMP_Text textoMonedas;
    [SerializeField] private TMP_Text textoEnemigos;
    [SerializeField] private TMP_Text textoJefes;
    [SerializeField] private TMP_Text textoVidas;
    [SerializeField] private TMP_Text textoMensajeGuardado;

    private void Awake()
    {
        OcultarResultado();
    }

    public void MostrarResultado(
        bool completado,
        int puntaje,
        int tiempo,
        int monedas,
        int enemigos,
        int jefes,
        int vidasRestantes,
        bool guardadoCorrectamente
    )
    {
        if (panelResultado != null)
            panelResultado.SetActive(true);

        if (textoTitulo != null)
            textoTitulo.text = completado ? "Nivel completado" : "Nivel perdido";

        if (textoPuntaje != null)
            textoPuntaje.text = "Puntaje: " + puntaje;

        if (textoTiempo != null)
            textoTiempo.text = "Tiempo: " + FormatearTiempo(tiempo);

        if (textoMonedas != null)
            textoMonedas.text = "Monedas: " + monedas;

        if (textoEnemigos != null)
            textoEnemigos.text = "Enemigos: " + enemigos;

        if (textoJefes != null)
            textoJefes.text = "Jefes: " + jefes;

        if (textoVidas != null)
            textoVidas.text = "Vidas restantes: " + vidasRestantes;

        if (textoMensajeGuardado != null)
        {
            textoMensajeGuardado.text = guardadoCorrectamente
                ? "Progreso guardado."
                : "Progreso guardado localmente.";
        }
    }

    public void OcultarResultado()
    {
        if (panelResultado != null)
            panelResultado.SetActive(false);
    }

    private string FormatearTiempo(int segundos)
    {
        int minutos = segundos / 60;
        int restoSegundos = segundos % 60;

        if (minutos <= 0)
            return restoSegundos + "s";

        return minutos + "m " + restoSegundos + "s";
    }
    public void ReintentarNivel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VolverAlMenu()
    {
        SceneManager.LoadScene("Selector2");
    }

    public void IrAlSiguienteNivel(string nombreEscenaSiguiente)
    {
        if (string.IsNullOrWhiteSpace(nombreEscenaSiguiente))
            return;

        SceneManager.LoadScene(nombreEscenaSiguiente);
    }

}
