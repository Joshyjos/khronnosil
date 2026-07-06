using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine.UI;

public class MiCuentaLoginManager : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private MiCuentaPanelManager panelManager;
    [SerializeField] private MiCuentaDataManager dataManager;

    [Header("Inputs")]
    [SerializeField] private TMP_InputField inputCorreoONickname;
    [SerializeField] private TMP_InputField inputPassword;

    [Header("Mensajes")]
    [SerializeField] private TMP_Text textoMensajeLogin;

    [Header("Comparacion de progreso")]
    [SerializeField] private GameObject panelComparacionProgreso;
    [SerializeField] private TMP_Text textoComparacionProgreso;

    [Header("Placeholders originales")]
    [SerializeField] private string placeholderCorreoONicknameOriginal = "Correo electrónico o nickname";
    [SerializeField] private string placeholderPasswordOriginal = "Contraseña";

    private TMP_Text placeholderCorreoONickname;
    private TMP_Text placeholderPassword;
    private bool conflictoProgresoPendiente;
    private string textoComparacionActual = "";
    private DecisionProgresoPendiente decisionPendiente = DecisionProgresoPendiente.Ninguna;
    private Transform contentComparacion;
    private Transform tablaComparacion;

    private readonly Color colorNormal = new Color32(160, 160, 160, 255);
    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);
    private const string TextoDescripcionComparacion = "Compara tu progreso de invitado con el progreso guardado en tu cuenta antes de decidir.";

    private enum DecisionProgresoPendiente
    {
        Ninguna,
        Invitado,
        Cuenta
    }

#pragma warning disable 0649
    [Serializable]
    private class LoginNicknameResponse
    {
        public string status;
        public string error;
        public string access_token;
        public string refresh_token;
    }

    [Serializable]
    private class DatosMiCuentaComparacion
    {
        public string nickname;
        public string ultimo_nivel_jugado;
        public int puntos_totales;
        public string updated_at;
        public string created_at;
        public string last_update;
        public string last_sync;
        public string ultima_actualizacion;
    }

    [Serializable]
    private class ProgresoNivelCuentaItem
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
    private class ProgresoNivelCuentaLista
    {
        public List<ProgresoNivelCuentaItem> items;
    }
#pragma warning restore 0649

    private class ResumenProgreso
    {
        public bool tieneDatos;
        public string nickname;
        public int nivelesCompletados;
        public long nivelMasAvanzado;
        public string ultimoNivelJugado;
        public int puntosTotales;
        public int tiempoJugado;
        public string ultimaActualizacionLocal;
        public string ultimaActualizacionBaseDatos;
        public string mundoDesbloqueado;
        public int intentosRegistrados;
    }

    private void Awake()
    {
        placeholderCorreoONickname = inputCorreoONickname != null ? inputCorreoONickname.placeholder as TMP_Text : null;
        placeholderPassword = inputPassword != null ? inputPassword.placeholder as TMP_Text : null;
    }

    private void Start()
    {
        RestaurarPlaceholders();
        ConfigurarModalComparacion();

        if (textoMensajeLogin != null)
            textoMensajeLogin.text = "";

        if (inputCorreoONickname != null)
            inputCorreoONickname.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(inputCorreoONickname, placeholderCorreoONickname, placeholderCorreoONicknameOriginal));

        if (inputPassword != null)
            inputPassword.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(inputPassword, placeholderPassword, placeholderPasswordOriginal));
    }

    public async void IniciarSesion()
    {
        RestaurarPlaceholders();

        if (textoMensajeLogin != null)
            textoMensajeLogin.text = "";

        string correoONickname = inputCorreoONickname != null ? inputCorreoONickname.text.Trim().ToLower() : "";
        string password = inputPassword != null ? inputPassword.text : "";

        if (string.IsNullOrWhiteSpace(correoONickname))
        {
            MostrarErrorEnCampo(inputCorreoONickname, placeholderCorreoONickname, "Ingresa correo o nickname");
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            MostrarErrorEnCampo(inputPassword, placeholderPassword, "Ingresa tu contraseña");
            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje("Supabase no está inicializado.", colorError);
            return;
        }

        try
        {
            MostrarMensaje("Iniciando sesión...", colorExito);

            if (CorreoValido(correoONickname))
            {
                await IniciarSesionConCorreo(correoONickname, password);
            }
            else
            {
                await IniciarSesionConNickname(correoONickname, password);
            }

            LimpiarCampo(inputPassword);
            RestaurarPlaceholders();

            bool hayProgresoInvitado = ProgresoPendienteStore.TieneProgresoInvitado();

            if (ProgresoNivelService.Instance != null)
            {
                MostrarMensaje("Sincronizando progreso...", colorExito);
                await ProgresoNivelService.Instance.SincronizarPendientes();

                if (hayProgresoInvitado)
                    await ResolverProgresoInvitadoDespuesDeLogin();
            }
            else
            {
                Debug.LogWarning("No se encontró ProgresoNivelService para sincronizar pendientes.");
            }

            EstadoJugadorLocal.DesactivarInvitado();

            if (panelManager != null)
                panelManager.MostrarCuenta();

            if (dataManager != null)
                await dataManager.CargarDatosCuentaAsync();

            if (!conflictoProgresoPendiente)
                MostrarMensaje("", colorExito);
        }
        catch
        {
            Debug.LogWarning("Intento de inicio de sesión fallido.");

            LimpiarCampo(inputPassword);
            MostrarErrorEnCampo(inputCorreoONickname, placeholderCorreoONickname, "Correo/nickname o contraseña incorrectos");
            MostrarErrorEnCampo(inputPassword, placeholderPassword, "Correo/nickname o contraseña incorrectos");
            MostrarMensaje("", colorError);
        }
    }

    private async Task IniciarSesionConCorreo(string correo, string password)
    {
        var client = SupabaseManager.Instance.Client;

        try
        {
            await client.Auth.SignInWithPassword(correo, password);
        }
        catch
        {
            await client.Auth.SignIn(correo, password);
        }
    }

    private async Task IniciarSesionConNickname(string nickname, string password)
    {
        var client = SupabaseManager.Instance.Client;

        var options = new Supabase.Functions.Client.InvokeFunctionOptions
        {
            Body = new Dictionary<string, object>
            {
                { "identifier", nickname },
                { "password", password }
            }
        };

        string response = await client.Functions.Invoke("login-with-nickname", null, options);

        if (string.IsNullOrWhiteSpace(response))
            throw new Exception("La función no devolvió respuesta.");

        LoginNicknameResponse resultado = JsonUtility.FromJson<LoginNicknameResponse>(response);

        if (resultado == null || resultado.status != "ok")
            throw new Exception(resultado != null ? resultado.error : "Credenciales inválidas.");

        await client.Auth.SetSession(resultado.access_token, resultado.refresh_token, true);
    }

    private bool CorreoValido(string correo)
    {
        return Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }

    private void MostrarErrorEnCampo(TMP_InputField input, TMP_Text placeholder, string mensaje)
    {
        if (input != null)
            input.SetTextWithoutNotify("");

        if (placeholder != null)
        {
            placeholder.text = mensaje;
            placeholder.color = colorError;
        }

        if (input != null)
        {
            input.ActivateInputField();
            input.Select();
        }
    }

    private void LimpiarCampo(TMP_InputField input)
    {
        if (input != null)
            input.SetTextWithoutNotify("");
    }

    private void RestaurarPlaceholderCampo(TMP_InputField input, TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null || input == null)
            return;

        placeholder.text = textoOriginal;
        placeholder.color = colorNormal;
    }

    private void RestaurarPlaceholders()
    {
        RestaurarPlaceholderManual(placeholderCorreoONickname, placeholderCorreoONicknameOriginal);
        RestaurarPlaceholderManual(placeholderPassword, placeholderPasswordOriginal);
    }

    private void RestaurarPlaceholderManual(TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null)
            return;

        placeholder.text = textoOriginal;
        placeholder.color = colorNormal;
    }

    private void MostrarMensaje(string mensaje, Color color)
    {
        if (textoMensajeLogin == null)
            return;

        textoMensajeLogin.text = mensaje;
        textoMensajeLogin.color = color;
    }
    public void LimpiarLogin()
    {
        LimpiarCampo(inputCorreoONickname);
        LimpiarCampo(inputPassword);
        RestaurarPlaceholders();
        MostrarMensaje("", colorExito);
        conflictoProgresoPendiente = false;
        decisionPendiente = DecisionProgresoPendiente.Ninguna;
        RestaurarTextosBotonesComparacion();

        if (panelComparacionProgreso != null)
            panelComparacionProgreso.SetActive(false);
    }

    private async Task ResolverProgresoInvitadoDespuesDeLogin()
    {
        if (ProgresoNivelService.Instance == null)
            return;

        bool cuentaTieneProgreso = await ProgresoNivelService.Instance.CuentaTieneProgresoOnline();

        if (!cuentaTieneProgreso)
        {
            await ProgresoNivelService.Instance.SincronizarProgresoInvitado();
            conflictoProgresoPendiente = false;
            return;
        }

        conflictoProgresoPendiente = true;

        ResumenProgreso resumenInvitado = ConstruirResumenInvitado();
        ResumenProgreso resumenCuenta = await ConstruirResumenCuentaOnline();
        textoComparacionActual = TextoDescripcionComparacion;
        decisionPendiente = DecisionProgresoPendiente.Ninguna;

        if (textoComparacionProgreso != null)
            textoComparacionProgreso.text = textoComparacionActual;

        RenderizarTablaComparacion(resumenInvitado, resumenCuenta);
        RestaurarTextosBotonesComparacion();

        if (panelComparacionProgreso != null)
        {
            panelComparacionProgreso.SetActive(true);
            MostrarMensaje("Elige que progreso deseas conservar.", colorExito);
        }
        else
        {
            MostrarMensaje("Tu cuenta ya tiene progreso. No se transfirio el progreso de invitado automaticamente.", colorError);
        }
    }

    public async void ConservarProgresoInvitado()
    {
        if (decisionPendiente == DecisionProgresoPendiente.Cuenta)
        {
            RestaurarComparacionDespuesDeConfirmacion();
            return;
        }

        if (decisionPendiente != DecisionProgresoPendiente.Invitado)
        {
            MostrarConfirmacionDecision(DecisionProgresoPendiente.Invitado);
            return;
        }

        if (ProgresoNivelService.Instance == null)
            return;

        decisionPendiente = DecisionProgresoPendiente.Ninguna;
        MostrarMensaje("Transfiriendo progreso de invitado...", colorExito);
        bool sincronizado = await ProgresoNivelService.Instance.SincronizarProgresoInvitado();

        if (sincronizado)
        {
            if (panelComparacionProgreso != null)
                panelComparacionProgreso.SetActive(false);

            if (dataManager != null)
                await dataManager.CargarDatosCuentaAsync();

            MostrarMensaje("Progreso de invitado transferido.", colorExito);
            conflictoProgresoPendiente = false;
        }
        else
        {
            RestaurarComparacionDespuesDeConfirmacion();
            MostrarMensaje("Error de conexion. Revisa tu internet e intenta nuevamente.", colorError);
        }
    }

    public void ConservarProgresoCuenta()
    {
        if (decisionPendiente == DecisionProgresoPendiente.Invitado)
        {
            RestaurarComparacionDespuesDeConfirmacion();
            return;
        }

        if (decisionPendiente != DecisionProgresoPendiente.Cuenta)
        {
            MostrarConfirmacionDecision(DecisionProgresoPendiente.Cuenta);
            return;
        }

        if (ProgresoNivelService.Instance != null)
            ProgresoNivelService.Instance.DescartarProgresoInvitado();

        decisionPendiente = DecisionProgresoPendiente.Ninguna;

        if (panelComparacionProgreso != null)
            panelComparacionProgreso.SetActive(false);

        conflictoProgresoPendiente = false;
        MostrarMensaje("Se conservo el progreso de la cuenta.", colorExito);
    }

    private void ConfigurarModalComparacion()
    {
        if (panelComparacionProgreso == null)
            return;

        Transform raiz = panelComparacionProgreso.transform;
        Transform fondo = BuscarHijoRecursivo(raiz, "Fondo_Oscuro");
        Transform caja = BuscarHijoRecursivo(raiz, "Caja_Comparacion");
        Transform titulo = BuscarHijoRecursivo(raiz, "Texto_Titulo");
        Transform scroll = BuscarHijoRecursivo(raiz, "Scroll_Comparacion");
        contentComparacion = scroll != null ? BuscarHijoRecursivo(scroll, "Content") : null;

        if (fondo != null)
        {
            fondo.SetAsFirstSibling();
        }

        if (caja != null)
        {
            caja.SetAsLastSibling();
        }

        if (titulo != null)
        {
            TMP_Text textoTitulo = titulo.GetComponent<TMP_Text>();
            if (textoTitulo != null)
                textoTitulo.text = "Elige que progreso conservar";
        }

        if (scroll != null)
        {
            ScrollRect scrollRect = scroll.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
            }
            Transform scrollbarHorizontal = BuscarHijoRecursivo(scroll, "Scrollbar Horizontal");
            if (scrollbarHorizontal != null)
                scrollbarHorizontal.gameObject.SetActive(false);
        }

        if (textoComparacionProgreso != null)
        {
            textoComparacionProgreso.textWrappingMode = TextWrappingModes.Normal;
            textoComparacionProgreso.richText = true;
        }

        ConfigurarContentComparacion();

        ConfigurarBotonComparacion("Button_ConservarInvitado", "Usar progreso de invitado");
        ConfigurarBotonComparacion("Button_ConservarCuenta", "Conservar progreso de mi cuenta");
    }

    private void ConfigurarBotonComparacion(string nombreBoton, string texto)
    {
        Transform boton = BuscarHijoRecursivo(panelComparacionProgreso.transform, nombreBoton);
        if (boton == null)
            return;

        TMP_Text textoBoton = boton.GetComponentInChildren<TMP_Text>(true);
        if (textoBoton != null)
            textoBoton.text = texto;
    }

    private void ConfigurarContentComparacion()
    {
        if (contentComparacion == null)
            return;

        VerticalLayoutGroup layoutContent = ObtenerOAgregarComponente<VerticalLayoutGroup>(contentComparacion.gameObject);
        layoutContent.childControlWidth = true;
        layoutContent.childControlHeight = true;
        layoutContent.childForceExpandWidth = true;
        layoutContent.childForceExpandHeight = false;

        ContentSizeFitter fitter = ObtenerOAgregarComponente<ContentSizeFitter>(contentComparacion.gameObject);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        tablaComparacion = contentComparacion.Find("Tabla_Comparacion");
        if (tablaComparacion == null)
        {
            GameObject tabla = new GameObject("Tabla_Comparacion", typeof(RectTransform));
            tabla.transform.SetParent(contentComparacion, false);
            tablaComparacion = tabla.transform;
        }

        tablaComparacion.SetAsLastSibling();

        VerticalLayoutGroup layoutTabla = ObtenerOAgregarComponente<VerticalLayoutGroup>(tablaComparacion.gameObject);
        layoutTabla.childControlWidth = true;
        layoutTabla.childControlHeight = true;
        layoutTabla.childForceExpandWidth = true;
        layoutTabla.childForceExpandHeight = false;

        ObtenerOAgregarComponente<LayoutElement>(tablaComparacion.gameObject).flexibleWidth = 1f;
    }

    private void RenderizarTablaComparacion(ResumenProgreso invitado, ResumenProgreso cuenta)
    {
        ConfigurarContentComparacion();

        if (tablaComparacion == null)
            return;

        for (int i = tablaComparacion.childCount - 1; i >= 0; i--)
            Destroy(tablaComparacion.GetChild(i).gameObject);

        CrearFilaComparacion("Header", "Metrica", "Progreso de invitado", "Progreso de mi cuenta");
        CrearFilaComparacion("Nickname", "Nickname", invitado.nickname, cuenta.nickname);
        CrearFilaComparacion("NivelesCompletados", "Niveles completados", invitado.nivelesCompletados.ToString(), cuenta.nivelesCompletados.ToString());
        CrearFilaComparacion("NivelMasAvanzado", "Nivel mas avanzado", TextoNivelMasAvanzado(invitado.nivelMasAvanzado, cuenta.nivelMasAvanzado), TextoNivelMasAvanzado(cuenta.nivelMasAvanzado, invitado.nivelMasAvanzado));
        CrearFilaComparacion("UltimoNivelJugado", "Ultimo nivel jugado", invitado.ultimoNivelJugado, cuenta.ultimoNivelJugado);
        CrearFilaComparacion("PuntosTotales", "Puntos totales", invitado.puntosTotales.ToString(), cuenta.puntosTotales.ToString());
        CrearFilaComparacion("TiempoJugado", "Tiempo jugado", FormatearTiempo(invitado.tiempoJugado), FormatearTiempo(cuenta.tiempoJugado));
        CrearFilaComparacion("UltimaActualizacionLocal", "Ultima actualizacion local", invitado.ultimaActualizacionLocal, "No aplica");
        CrearFilaComparacion("UltimaActualizacionBD", "Ultima actualizacion BD", "No aplica", cuenta.ultimaActualizacionBaseDatos);
        CrearFilaComparacion("MundoDesbloqueado", "Mundo desbloqueado", invitado.mundoDesbloqueado, cuenta.mundoDesbloqueado);
        CrearFilaComparacion("IntentosGuardados", "Intentos guardados", invitado.intentosRegistrados.ToString(), cuenta.intentosRegistrados.ToString());

        string recomendacion = ObtenerTextoRecencia(invitado.ultimaActualizacionLocal, cuenta.ultimaActualizacionBaseDatos);
        if (!string.IsNullOrWhiteSpace(recomendacion))
            CrearFilaComparacion("Nota", "Nota", recomendacion.Replace("<b>", "").Replace("</b>", ""), "");

        tablaComparacion.gameObject.SetActive(true);
    }

    private void CrearFilaComparacion(string nombre, string metrica, string invitado, string cuenta)
    {
        GameObject fila = new GameObject("Fila_" + nombre, typeof(RectTransform));
        fila.transform.SetParent(tablaComparacion, false);

        HorizontalLayoutGroup layoutFila = fila.AddComponent<HorizontalLayoutGroup>();
        layoutFila.childControlWidth = true;
        layoutFila.childControlHeight = true;
        layoutFila.childForceExpandWidth = false;
        layoutFila.childForceExpandHeight = true;

        CrearCeldaComparacion(fila.transform, "Metrica", metrica, 0.95f, TextAlignmentOptions.MidlineLeft);
        CrearCeldaComparacion(fila.transform, "Invitado", invitado, 1.05f, TextAlignmentOptions.Center);
        CrearCeldaComparacion(fila.transform, "Cuenta", cuenta, 1.15f, TextAlignmentOptions.Center);
    }

    private void CrearCeldaComparacion(Transform padre, string nombre, string texto, float flexibleWidth, TextAlignmentOptions alineacion)
    {
        GameObject celda = new GameObject("Texto_" + nombre, typeof(RectTransform));
        celda.transform.SetParent(padre, false);

        LayoutElement layout = celda.AddComponent<LayoutElement>();
        layout.flexibleWidth = flexibleWidth;
        layout.minWidth = 0f;

        TextMeshProUGUI textoCelda = celda.AddComponent<TextMeshProUGUI>();
        textoCelda.text = EscaparTextoTMP(ValorODefecto(texto, "No disponible"));
        textoCelda.alignment = alineacion;
        textoCelda.textWrappingMode = TextWrappingModes.Normal;
        textoCelda.overflowMode = TextOverflowModes.Ellipsis;
        textoCelda.richText = true;
    }

    private async Task<ResumenProgreso> ConstruirResumenCuentaOnline()
    {
        ResumenProgreso resumen = new ResumenProgreso
        {
            nickname = "Sin informacion",
            ultimoNivelJugado = "Sin informacion",
            mundoDesbloqueado = "No disponible",
            ultimaActualizacionBaseDatos = "Sin informacion"
        };

        if (ProgresoNivelService.Instance == null)
            return resumen;

        try
        {
            string datosJson = await ProgresoNivelService.Instance.ObtenerDatosCuentaOnlineJson();
            string progresoJson = await ProgresoNivelService.Instance.ObtenerProgresoCuentaOnlineJson();

            DatosMiCuentaComparacion datosCuenta = string.IsNullOrWhiteSpace(datosJson)
                ? null
                : JsonUtility.FromJson<DatosMiCuentaComparacion>(datosJson);

            ProgresoNivelCuentaLista progreso = ParsearProgresoCuenta(progresoJson);
            List<ProgresoNivelCuentaItem> items = progreso != null && progreso.items != null
                ? progreso.items
                : new List<ProgresoNivelCuentaItem>();

            resumen.tieneDatos = datosCuenta != null || items.Count > 0;
            resumen.nickname = datosCuenta != null ? ValorODefecto(datosCuenta.nickname) : "Sin informacion";
            resumen.ultimoNivelJugado = datosCuenta != null ? ValorODefecto(datosCuenta.ultimo_nivel_jugado) : "Sin informacion";
            resumen.puntosTotales = datosCuenta != null ? datosCuenta.puntos_totales : 0;
            resumen.intentosRegistrados = items.Count;
            bool sumarPuntajesPorNivel = datosCuenta == null || datosCuenta.puntos_totales <= 0;

            string fechaMasReciente = ObtenerPrimeraFechaValida(
                datosCuenta != null ? datosCuenta.updated_at : "",
                datosCuenta != null ? datosCuenta.last_update : "",
                datosCuenta != null ? datosCuenta.last_sync : "",
                datosCuenta != null ? datosCuenta.ultima_actualizacion : "",
                datosCuenta != null ? datosCuenta.created_at : ""
            );

            foreach (ProgresoNivelCuentaItem item in items)
            {
                if (item == null)
                    continue;

                if (item.completado)
                    resumen.nivelesCompletados++;

                if (item.id_nivel > resumen.nivelMasAvanzado)
                    resumen.nivelMasAvanzado = item.id_nivel;

                resumen.tiempoJugado += Mathf.Max(0, item.tiempo_nivel);

                if (sumarPuntajesPorNivel)
                    resumen.puntosTotales += Mathf.Max(0, item.puntaje_nivel);

                if (FechaEsMasReciente(item.ultimo_jugado_en, fechaMasReciente))
                {
                    fechaMasReciente = item.ultimo_jugado_en;

                    if (string.IsNullOrWhiteSpace(datosCuenta != null ? datosCuenta.ultimo_nivel_jugado : ""))
                        resumen.ultimoNivelJugado = ValorODefecto(item.nombre_nivel, item.id_nivel > 0 ? item.id_nivel.ToString() : "Sin informacion");
                }

                if (!string.IsNullOrWhiteSpace(item.nombre_mundo))
                    resumen.mundoDesbloqueado = item.nombre_mundo;
            }

            resumen.ultimaActualizacionBaseDatos = ValorODefecto(FormatearFecha(fechaMasReciente), "Sin informacion");
        }
        catch (Exception ex)
        {
            Debug.LogWarning("No se pudo construir la comparacion de cuenta: " + ex.Message);
        }

        return resumen;
    }

    private ResumenProgreso ConstruirResumenInvitado()
    {
        List<ResultadoNivelPendiente> resultados = ProgresoPendienteStore.ObtenerInvitado();

        ResumenProgreso resumen = new ResumenProgreso
        {
            tieneDatos = resultados != null && resultados.Count > 0,
            nickname = "Invitado",
            ultimoNivelJugado = "Sin informacion",
            mundoDesbloqueado = "No disponible",
            ultimaActualizacionLocal = "Sin informacion",
            ultimaActualizacionBaseDatos = "No aplica",
            intentosRegistrados = resultados != null ? resultados.Count : 0
        };

        if (resultados == null)
            return resumen;

        string fechaMasReciente = "";

        foreach (ResultadoNivelPendiente resultado in resultados)
        {
            if (resultado == null)
                continue;

            resumen.puntosTotales += Mathf.Max(0, resultado.puntaje);
            resumen.tiempoJugado += Mathf.Max(0, resultado.tiempo);

            if (resultado.completado)
                resumen.nivelesCompletados++;

            if (resultado.idNivel > resumen.nivelMasAvanzado)
                resumen.nivelMasAvanzado = resultado.idNivel;

            if (FechaEsMasReciente(resultado.creadoEn, fechaMasReciente))
            {
                fechaMasReciente = resultado.creadoEn;
                resumen.ultimoNivelJugado = resultado.idNivel > 0 ? resultado.idNivel.ToString() : "Sin informacion";
            }
        }

        resumen.ultimaActualizacionLocal = ValorODefecto(FormatearFecha(fechaMasReciente), "Sin informacion");
        return resumen;
    }

    private string TextoNivelMasAvanzado(long nivel, long otroNivel)
    {
        string texto = nivel > 0 ? nivel.ToString() : "Sin informacion";

        if (nivel > 0 && nivel > otroNivel)
            texto += " (Mas avanzado)";

        return texto;
    }

    private string ObtenerTextoRecencia(string fechaInvitado, string fechaCuenta)
    {
        if (!IntentarParsearFechaMostrada(fechaInvitado, out DateTime local) ||
            !IntentarParsearFechaMostrada(fechaCuenta, out DateTime cuenta))
        {
            return "";
        }

        if (local > cuenta)
            return "<b>Nota:</b> el progreso de invitado parece ser mas reciente.";

        if (cuenta > local)
            return "<b>Nota:</b> el progreso de la cuenta parece ser mas reciente.";

        return "";
    }

    private void MostrarConfirmacionDecision(DecisionProgresoPendiente decision)
    {
        decisionPendiente = decision;

        if (tablaComparacion != null)
            tablaComparacion.gameObject.SetActive(false);

        if (textoComparacionProgreso != null)
        {
            if (decision == DecisionProgresoPendiente.Invitado)
            {
                textoComparacionProgreso.text =
                    "<b>Confirmar decision</b>\n\n" +
                    "Seguro que quieres usar el progreso de invitado? Esto actualizara el progreso de tu cuenta.";
                SetTextoBotonComparacion("Button_ConservarInvitado", "Si, usar invitado");
                SetTextoBotonComparacion("Button_ConservarCuenta", "Cancelar");
            }
            else
            {
                textoComparacionProgreso.text =
                    "<b>Confirmar decision</b>\n\n" +
                    "Seguro que quieres conservar el progreso de tu cuenta? El progreso local de invitado no se transferira.";
                SetTextoBotonComparacion("Button_ConservarInvitado", "Cancelar");
                SetTextoBotonComparacion("Button_ConservarCuenta", "Si, conservar cuenta");
            }
        }
    }

    private void RestaurarComparacionDespuesDeConfirmacion()
    {
        decisionPendiente = DecisionProgresoPendiente.Ninguna;

        if (textoComparacionProgreso != null)
        {
            textoComparacionProgreso.text = textoComparacionActual;
        }

        if (tablaComparacion != null)
            tablaComparacion.gameObject.SetActive(true);

        RestaurarTextosBotonesComparacion();
    }

    private void RestaurarTextosBotonesComparacion()
    {
        SetTextoBotonComparacion("Button_ConservarInvitado", "Usar progreso de invitado");
        SetTextoBotonComparacion("Button_ConservarCuenta", "Conservar progreso de mi cuenta");
    }

    private void SetTextoBotonComparacion(string nombreBoton, string texto)
    {
        if (panelComparacionProgreso == null)
            return;

        Transform boton = BuscarHijoRecursivo(panelComparacionProgreso.transform, nombreBoton);
        if (boton == null)
            return;

        TMP_Text textoBoton = boton.GetComponentInChildren<TMP_Text>(true);
        if (textoBoton != null)
            textoBoton.text = texto;
    }

    private ProgresoNivelCuentaLista ParsearProgresoCuenta(string progresoJson)
    {
        if (string.IsNullOrWhiteSpace(progresoJson) || progresoJson.Trim() == "[]")
            return new ProgresoNivelCuentaLista { items = new List<ProgresoNivelCuentaItem>() };

        string json = progresoJson.Trim();
        if (json.StartsWith("[", StringComparison.Ordinal))
            json = "{\"items\":" + json + "}";

        ProgresoNivelCuentaLista lista = JsonUtility.FromJson<ProgresoNivelCuentaLista>(json);

        if (lista == null)
            lista = new ProgresoNivelCuentaLista();

        if (lista.items == null)
            lista.items = new List<ProgresoNivelCuentaItem>();

        return lista;
    }

    private string ObtenerPrimeraFechaValida(params string[] fechas)
    {
        if (fechas == null)
            return "";

        foreach (string fecha in fechas)
        {
            if (!string.IsNullOrWhiteSpace(fecha))
                return fecha;
        }

        return "";
    }

    private bool FechaEsMasReciente(string candidata, string actual)
    {
        if (string.IsNullOrWhiteSpace(candidata))
            return false;

        if (string.IsNullOrWhiteSpace(actual))
            return true;

        if (IntentarParsearFecha(candidata, out DateTime fechaCandidata) &&
            IntentarParsearFecha(actual, out DateTime fechaActual))
            return fechaCandidata > fechaActual;

        return string.CompareOrdinal(candidata, actual) > 0;
    }

    private string FormatearFecha(string fecha)
    {
        if (string.IsNullOrWhiteSpace(fecha))
            return "";

        if (!IntentarParsearFecha(fecha, out DateTime valor))
            return fecha;

        return valor.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    private bool IntentarParsearFecha(string fecha, out DateTime valor)
    {
        return DateTime.TryParse(
            fecha,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out valor
        );
    }

    private bool IntentarParsearFechaMostrada(string fecha, out DateTime valor)
    {
        return DateTime.TryParseExact(
            fecha,
            "dd/MM/yyyy HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out valor
        );
    }

    private string FormatearTiempo(int segundos)
    {
        segundos = Mathf.Max(0, segundos);

        int horas = segundos / 3600;
        int minutos = (segundos % 3600) / 60;
        int segundosRestantes = segundos % 60;

        if (horas > 0)
            return horas + "h " + minutos + "m";

        if (minutos > 0)
            return minutos + "m " + segundosRestantes + "s";

        return segundosRestantes + "s";
    }

    private string ValorODefecto(string valor, string defecto = "Sin informacion")
    {
        return string.IsNullOrWhiteSpace(valor) ? defecto : valor;
    }

    private string EscaparTextoTMP(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return "Sin informacion";

        return valor.Replace("<", "(").Replace(">", ")");
    }

    private Transform BuscarHijoRecursivo(Transform raiz, string nombre)
    {
        if (raiz == null || string.IsNullOrWhiteSpace(nombre))
            return null;

        if (raiz.name == nombre)
            return raiz;

        for (int i = 0; i < raiz.childCount; i++)
        {
            Transform encontrado = BuscarHijoRecursivo(raiz.GetChild(i), nombre);
            if (encontrado != null)
                return encontrado;
        }

        return null;
    }

    private T ObtenerOAgregarComponente<T>(GameObject objeto) where T : Component
    {
        T componente = objeto.GetComponent<T>();

        if (componente == null)
            componente = objeto.AddComponent<T>();

        return componente;
    }
}
