using UnityEngine;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

public class RankingManager : MonoBehaviour
{
    private enum TipoRanking
    {
        Puntos,
        Jefes,
        Tiempo
    }

    [SerializeField] private TMP_Text textoHeaderPuntos;
    [SerializeField] private TMP_Text textoHeaderJefes;
    [SerializeField] private GameObject layoutRanking;
    [SerializeField] private GameObject panelInfoPersonal;
    [SerializeField] private TMP_Text textoResumenInfoPersonal;
    [SerializeField] private Transform contentInfoPersonal;
    [SerializeField] private TMP_Text textoInfoPersonalPlantilla;
    [SerializeField] private TMP_Text textoHeaderValorPrincipal;
    [SerializeField] private TMP_Text textoHeaderValorSecundario;

    [Header("UI")]
    [SerializeField] private GameObject panelCargando;
    [SerializeField] private GameObject panelRanking;
    [SerializeField] private TMP_Text textoMensajeRanking;
    [SerializeField] private Transform contentRanking;
    [SerializeField] private RankingItemUI itemRankingPrefab;

    [Header("Configuracion")]
    [SerializeField] private int limiteRanking = 100;
    [SerializeField] private string escenaLogin = "Mi_Cuenta";
    [SerializeField] private float tiempoMaximoEsperaSupabase = 5f;
    [SerializeField] private bool actualizarAutomaticamente = true;
    [SerializeField] private float intervaloActualizacion = 10f;

    private TipoRanking tipoRankingActual = TipoRanking.Puntos;
    private Coroutine rutinaActualizacion;
    private bool redirigiendoLogin;

    private const string RankingCachePrefix = "ranking_cache_";
    private const string ProgresoPersonalCachePrefix = "ranking_progreso_personal_cache_";

    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);

#pragma warning disable 0649
    [Serializable]
    private class RankingItemData
    {
        public int posicion;
        public string nickname;
        public int puntaje_total;
        public int jefes_eliminados;
        public int tiempo_jugado;
    }

    [Serializable]
    private class RankingItemDataList
    {
        public List<RankingItemData> items;
    }

    [Serializable]
    private class ProgresoNivelData
    {
        public long id_nivel;
        public string nombre_mundo;
        public string nombre_nivel;
        public bool completado;
        public int puntaje_nivel;
        public int tiempo_nivel;
        public string ultimo_jugado_en;
    }

    [Serializable]
    private class ProgresoNivelDataList
    {
        public List<ProgresoNivelData> items;
    }
#pragma warning restore 0649

    private void Start()
    {
        StartCoroutine(IniciarRankingProtegido());
    }

    private IEnumerator IniciarRankingProtegido()
    {
        MostrarCargando();

        float tiempoEsperado = 0f;

        while (
            (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
            && tiempoEsperado < tiempoMaximoEsperaSupabase
        )
        {
            tiempoEsperado += Time.deltaTime;
            yield return null;
        }

        if (!HaySesionActiva())
        {
            RedirigirALogin();
            yield break;
        }

        _ = CargarRanking();

        if (actualizarAutomaticamente && rutinaActualizacion == null)
            rutinaActualizacion = StartCoroutine(ActualizarRankingPeriodicamente());
    }

    private IEnumerator ActualizarRankingPeriodicamente()
    {
        WaitForSeconds espera = new WaitForSeconds(Mathf.Max(3f, intervaloActualizacion));

        while (true)
        {
            yield return espera;

            if (!HaySesionActiva())
            {
                RedirigirALogin();
                yield break;
            }

            if (Application.internetReachability != NetworkReachability.NotReachable)
                _ = CargarRanking(false);
        }
    }

    public async Task CargarRanking(bool mostrarCargando = true)
    {
        if (mostrarCargando)
            MostrarCargando();

        ActualizarHeaders();

        if (!HaySesionActiva())
        {
            RedirigirALogin();
            return;
        }

        string nombreFuncion = ObtenerNombreFuncionRanking();

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            if (!CargarRankingDesdeCache(nombreFuncion))
                MostrarError("No hay conexion a internet.");

            return;
        }

        try
        {
            var response = await SupabaseManager.Instance.Client.Rpc(nombreFuncion, new Dictionary<string, object>
            {
                { "limite", limiteRanking }
            });

            if (response == null || string.IsNullOrWhiteSpace(response.Content))
            {
                if (!CargarRankingDesdeCache(nombreFuncion))
                    MostrarError("No se pudo cargar el ranking.");

                return;
            }

            string contenido = response.Content.Trim();
            GuardarCache(ObtenerRankingCacheKey(nombreFuncion), contenido);
            RenderizarRankingDesdeContenido(contenido, false);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al cargar ranking: " + ex);

            if (!CargarRankingDesdeCache(nombreFuncion))
                MostrarError("No se pudo cargar el ranking.");
        }
    }

    private bool RenderizarRankingDesdeContenido(string contenido, bool desdeCache)
    {
        if (string.IsNullOrWhiteSpace(contenido))
            return false;

        LimpiarRanking();

        string json = "{\"items\":" + contenido.Trim() + "}";
        RankingItemDataList datos = JsonUtility.FromJson<RankingItemDataList>(json);

        if (datos == null || datos.items == null || datos.items.Count == 0)
        {
            MostrarRanking();
            MostrarMensaje("Todavia no hay jugadores en el ranking.", colorError);
            return true;
        }

        foreach (RankingItemData item in datos.items)
        {
            RankingItemUI fila = Instantiate(itemRankingPrefab, contentRanking);
            fila.gameObject.SetActive(true);
            fila.Configurar(item.posicion, item.nickname, ObtenerValorPrincipal(item), ObtenerValorSecundario(item));
        }

        MostrarRanking();
        MostrarMensaje(desdeCache ? "Mostrando ultima informacion guardada." : "", colorExito);
        return true;
    }

    private bool CargarRankingDesdeCache(string nombreFuncion)
    {
        string contenido = PlayerPrefs.GetString(ObtenerRankingCacheKey(nombreFuncion), "");
        return RenderizarRankingDesdeContenido(contenido, true);
    }

    private void LimpiarRanking()
    {
        if (contentRanking == null || itemRankingPrefab == null)
            return;

        for (int i = contentRanking.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contentRanking.GetChild(i);

            if (hijo != itemRankingPrefab.transform)
                Destroy(hijo.gameObject);
        }
    }

    private void MostrarCargando()
    {
        if (panelCargando != null)
            panelCargando.SetActive(true);

        if (panelRanking != null)
            panelRanking.SetActive(false);
    }

    private void ActualizarHeaders()
    {
        if (textoHeaderValorPrincipal == null || textoHeaderValorSecundario == null)
            return;

        switch (tipoRankingActual)
        {
            case TipoRanking.Jefes:
                textoHeaderValorPrincipal.text = "Jefes";
                textoHeaderValorSecundario.text = "Puntos";
                break;

            case TipoRanking.Tiempo:
                textoHeaderValorPrincipal.text = "Tiempo";
                textoHeaderValorSecundario.text = "Puntos";
                break;

            default:
                textoHeaderValorPrincipal.text = "Puntos";
                textoHeaderValorSecundario.text = "Jefes";
                break;
        }
    }

    private void MostrarRanking()
    {
        if (panelCargando != null)
            panelCargando.SetActive(false);

        if (panelRanking != null)
            panelRanking.SetActive(true);

        MostrarVistaRanking();
    }

    private void MostrarVistaRanking()
    {
        if (layoutRanking != null)
            layoutRanking.SetActive(true);

        if (panelInfoPersonal != null)
            panelInfoPersonal.SetActive(false);
    }

    private void MostrarVistaInfoPersonal()
    {
        if (layoutRanking != null)
            layoutRanking.SetActive(false);

        if (panelInfoPersonal != null)
            panelInfoPersonal.SetActive(true);
    }

    private void MostrarError(string mensaje)
    {
        MostrarRanking();
        MostrarMensaje(mensaje, colorError);
    }

    private void MostrarMensaje(string mensaje, Color color)
    {
        if (textoMensajeRanking == null)
            return;

        textoMensajeRanking.text = mensaje;
        textoMensajeRanking.color = color;
    }

    public void MostrarRankingPorPuntos()
    {
        tipoRankingActual = TipoRanking.Puntos;
        _ = CargarRanking();
    }

    public void MostrarRankingPorJefes()
    {
        tipoRankingActual = TipoRanking.Jefes;
        _ = CargarRanking();
    }

    public void MostrarRankingPorTiempo()
    {
        tipoRankingActual = TipoRanking.Tiempo;
        _ = CargarRanking();
    }

    public async void MostrarInformacionPersonal()
    {
        MostrarVistaInfoPersonal();
        LimpiarInfoPersonal();
        MostrarResumenInfoPersonal("Cargando progreso personal...");

        if (!HaySesionActiva())
        {
            RedirigirALogin();
            return;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            if (!CargarInfoPersonalDesdeCache())
                MostrarResumenInfoPersonal("Mostrando ultima informacion guardada.");

            return;
        }

        try
        {
            var response = await SupabaseManager.Instance.Client.Rpc("obtener_progreso_mis_niveles", new Dictionary<string, object>());

            if (response == null || string.IsNullOrWhiteSpace(response.Content))
            {
                if (!CargarInfoPersonalDesdeCache())
                    MostrarResumenInfoPersonal("No se recibio progreso.");

                return;
            }

            string contenido = response.Content.Trim();
            GuardarCache(ObtenerProgresoPersonalCacheKey(), contenido);
            RenderizarInfoPersonalDesdeContenido(contenido, false);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al cargar informacion personal: " + ex);

            if (!CargarInfoPersonalDesdeCache())
                MostrarResumenInfoPersonal("No se pudo cargar tu progreso personal.");
        }
    }

    private bool RenderizarInfoPersonalDesdeContenido(string contenido, bool desdeCache)
    {
        if (string.IsNullOrWhiteSpace(contenido))
            return false;

        LimpiarInfoPersonal();

        string json = "{\"items\":" + contenido.Trim() + "}";
        ProgresoNivelDataList datos = JsonUtility.FromJson<ProgresoNivelDataList>(json);

        if (datos == null || datos.items == null || datos.items.Count == 0)
        {
            MostrarResumenInfoPersonal(desdeCache ? "Mostrando ultima informacion guardada." : "Todavia no tienes niveles jugados.");
            return true;
        }

        MostrarResumenInfoPersonal((desdeCache ? "Mostrando ultima informacion guardada. " : "") + "Niveles jugados: " + datos.items.Count);

        foreach (ProgresoNivelData item in datos.items)
        {
            TMP_Text fila = Instantiate(textoInfoPersonalPlantilla, contentInfoPersonal);
            fila.gameObject.SetActive(true);

            string completadoTexto = item.completado ? "Si" : "No";
            string ultimoIntento = string.IsNullOrWhiteSpace(item.ultimo_jugado_en)
                ? "Sin fecha"
                : item.ultimo_jugado_en;

            fila.text =
                "Mundo: " + item.nombre_mundo +
                " | Nivel: " + item.nombre_nivel +
                " | Puntaje: " + item.puntaje_nivel +
                " | Tiempo: " + item.tiempo_nivel + "s" +
                " | Completado: " + completadoTexto +
                " | Ultimo intento: " + ultimoIntento;
        }

        return true;
    }

    private bool CargarInfoPersonalDesdeCache()
    {
        string contenido = PlayerPrefs.GetString(ObtenerProgresoPersonalCacheKey(), "");
        return RenderizarInfoPersonalDesdeContenido(contenido, true);
    }

    public void VolverARanking()
    {
        if (panelInfoPersonal != null)
            panelInfoPersonal.SetActive(false);

        if (panelCargando != null)
            panelCargando.SetActive(false);

        if (panelRanking != null)
            panelRanking.SetActive(true);

        _ = CargarRanking();
    }

    private string ObtenerNombreFuncionRanking()
    {
        switch (tipoRankingActual)
        {
            case TipoRanking.Jefes:
                return "obtener_ranking_jefes";

            case TipoRanking.Tiempo:
                return "obtener_ranking_tiempo";

            case TipoRanking.Puntos:
            default:
                return "obtener_ranking_puntos";
        }
    }

    private string FormatearTiempo(int segundos)
    {
        int horas = segundos / 3600;
        int minutos = (segundos % 3600) / 60;
        int segundosRestantes = segundos % 60;

        if (horas > 0)
            return horas + "h " + minutos + "m";

        if (minutos > 0)
            return minutos + "m " + segundosRestantes + "s";

        return segundosRestantes + "s";
    }

    private string ObtenerValorPrincipal(RankingItemData item)
    {
        switch (tipoRankingActual)
        {
            case TipoRanking.Jefes:
                return item.jefes_eliminados + " jefes";

            case TipoRanking.Tiempo:
                return FormatearTiempo(item.tiempo_jugado);

            case TipoRanking.Puntos:
            default:
                return item.puntaje_total + " pts";
        }
    }

    private string ObtenerValorSecundario(RankingItemData item)
    {
        switch (tipoRankingActual)
        {
            case TipoRanking.Jefes:
                return item.puntaje_total + " pts";

            case TipoRanking.Tiempo:
                return item.puntaje_total + " pts";

            case TipoRanking.Puntos:
            default:
                return item.jefes_eliminados + " jefes";
        }
    }

    private void LimpiarInfoPersonal()
    {
        if (contentInfoPersonal == null || textoInfoPersonalPlantilla == null)
            return;

        for (int i = contentInfoPersonal.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contentInfoPersonal.GetChild(i);

            if (hijo != textoInfoPersonalPlantilla.transform)
                Destroy(hijo.gameObject);
        }
    }

    private bool HaySesionActiva()
    {
        return SupabaseManager.Instance != null &&
            SupabaseManager.Instance.Client != null &&
            SupabaseManager.Instance.Client.Auth.CurrentSession != null;
    }

    private void RedirigirALogin()
    {
        if (redirigiendoLogin)
            return;

        redirigiendoLogin = true;
        SceneManager.LoadScene(escenaLogin);
    }

    private string ObtenerRankingCacheKey(string nombreFuncion)
    {
        return RankingCachePrefix + ObtenerSufijoUsuario() + "_" + nombreFuncion;
    }

    private string ObtenerProgresoPersonalCacheKey()
    {
        return ProgresoPersonalCachePrefix + ObtenerSufijoUsuario();
    }

    private string ObtenerSufijoUsuario()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
            return "sin_usuario";

        string id = SupabaseManager.Instance.Client.Auth.CurrentUser != null
            ? SupabaseManager.Instance.Client.Auth.CurrentUser.Id
            : "";

        return string.IsNullOrWhiteSpace(id) ? "sin_usuario" : id;
    }

    private void GuardarCache(string key, string contenido)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(contenido))
            return;

        PlayerPrefs.SetString(key, contenido);
        PlayerPrefs.Save();
    }

    private void MostrarResumenInfoPersonal(string mensaje)
    {
        if (textoResumenInfoPersonal != null)
            textoResumenInfoPersonal.text = mensaje;
    }
}
