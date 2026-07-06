using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

public class ProgresoNivelService : MonoBehaviour
{
    public static ProgresoNivelService Instance { get; private set; }

    [SerializeField] private bool sincronizarAutomaticamente = true;
    [SerializeField] private float intervaloSincronizacion = 15f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (sincronizarAutomaticamente)
            StartCoroutine(SincronizarPendientesPeriodicamente());
    }

    public async Task<bool> GuardarResultadoNivel(
        long idNivel,
        int puntaje,
        int tiempo,
        bool completado,
        int jefesEliminados = 0,
        int monedasRecolectadas = 0,
        int enemigosEliminados = 0,
        int vidasRestantes = 0
    )
    {
        if (idNivel <= 0)
        {
            Debug.LogError("No se pudo guardar progreso: idNivel inválido.");
            return false;
        }

        if (
            puntaje < 0 ||
            tiempo < 0 ||
            jefesEliminados < 0 ||
            monedasRecolectadas < 0 ||
            enemigosEliminados < 0 ||
            vidasRestantes < 0
        )
        {
            Debug.LogError("No se pudo guardar progreso: valores negativos no permitidos.");
            return false;
        }

        ResultadoNivelPendiente resultado = new ResultadoNivelPendiente
        {
            clientResultId = Guid.NewGuid().ToString(),
            idNivel = idNivel,
            puntaje = puntaje,
            tiempo = tiempo,
            completado = completado,
            jefesEliminados = jefesEliminados,
            monedasRecolectadas = monedasRecolectadas,
            enemigosEliminados = enemigosEliminados,
            vidasRestantes = vidasRestantes,
            esInvitado = EstadoJugadorLocal.InvitadoActivo && !HaySesionActiva(),
            creadoEn = DateTime.UtcNow.ToString("o")
        };

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            GuardarPendiente(resultado, "Supabase no está inicializado.");
            return true;
        }

        if (SupabaseManager.Instance.Client.Auth.CurrentSession == null)
        {
            GuardarPendiente(resultado, "No hay sesión activa.");
            return true;
        }

        try
        {
            bool guardadoOnline = await EnviarResultadoASupabase(resultado);

            if (!guardadoOnline)
                GuardarPendiente(resultado, "No se pudo guardar online.");

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al guardar progreso online:");
            Debug.LogError(ex.ToString());

            GuardarPendiente(resultado, "Error al conectar con Supabase.");
            return true;
        }
    }

    private async Task<bool> EnviarResultadoASupabase(ResultadoNivelPendiente resultado)
    {
        var parametros = new Dictionary<string, object>
        {
            { "p_client_result_id", resultado.clientResultId },
            { "p_id_nivel", resultado.idNivel },
            { "p_puntaje", resultado.puntaje },
            { "p_tiempo", resultado.tiempo },
            { "p_completado", resultado.completado },
            { "p_jefes_eliminados", resultado.jefesEliminados },
            { "p_monedas_recolectadas", resultado.monedasRecolectadas },
            { "p_enemigos_eliminados", resultado.enemigosEliminados },
            { "p_vidas_restantes", resultado.vidasRestantes }
        };

        var response = await SupabaseManager.Instance.Client.Rpc(
            "guardar_resultado_nivel",
            parametros
        );

        Debug.Log("Progreso guardado online:");
        Debug.Log(response.Content);

        return true;
    }

    private void GuardarPendiente(ResultadoNivelPendiente resultado, string motivo)
    {
        ProgresoPendienteStore.Agregar(resultado);

        Debug.LogWarning("Progreso guardado localmente para sincronizar después. Motivo: " + motivo);
    }

    public async Task SincronizarPendientes()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            Debug.LogWarning("No se pueden sincronizar pendientes: Supabase no está inicializado.");
            return;
        }

        if (SupabaseManager.Instance.Client.Auth.CurrentSession == null)
        {
            Debug.LogWarning("No se pueden sincronizar pendientes: no hay sesión activa.");
            return;
        }

        List<ResultadoNivelPendiente> pendientes = ProgresoPendienteStore.ObtenerSinInvitado();

        if (pendientes == null || pendientes.Count == 0)
        {
            Debug.Log("No hay progresos pendientes por sincronizar.");
            return;
        }

        Debug.Log("Sincronizando progresos pendientes: " + pendientes.Count);

        foreach (ResultadoNivelPendiente pendiente in pendientes)
        {
            try
            {
                bool guardado = await EnviarResultadoASupabase(pendiente);

                if (guardado)
                {
                    ProgresoPendienteStore.Eliminar(pendiente.clientResultId);
                    Debug.Log("Progreso pendiente sincronizado: " + pendiente.clientResultId);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("No se pudo sincronizar pendiente: " + pendiente.clientResultId);
                Debug.LogWarning(ex.ToString());
            }
        }
    }

    public async void IntentarSincronizarPendientes()
    {
        await SincronizarPendientes();
    }

    public async Task<bool> SincronizarProgresoInvitado()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            Debug.LogWarning("No se puede sincronizar invitado: servicio no disponible.");
            return false;
        }

        if (SupabaseManager.Instance.Client.Auth.CurrentSession == null)
        {
            Debug.LogWarning("No se puede sincronizar invitado: no hay sesion activa.");
            return false;
        }

        List<ResultadoNivelPendiente> pendientes = ProgresoPendienteStore.ObtenerInvitado();

        if (pendientes == null || pendientes.Count == 0)
            return true;

        foreach (ResultadoNivelPendiente pendiente in pendientes)
        {
            try
            {
                bool guardado = await EnviarResultadoASupabase(pendiente);

                if (guardado)
                    ProgresoPendienteStore.Eliminar(pendiente.clientResultId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("No se pudo sincronizar progreso de invitado: " + pendiente.clientResultId);
                Debug.LogWarning(ex.ToString());
                return false;
            }
        }

        return true;
    }

    public void DescartarProgresoInvitado()
    {
        ProgresoPendienteStore.EliminarInvitado();
    }

    public async Task<bool> CuentaTieneProgresoOnline()
    {
        if (!HaySesionActiva())
            return false;

        try
        {
            var response = await SupabaseManager.Instance.Client.Rpc("obtener_progreso_mis_niveles", new Dictionary<string, object>());
            return response != null &&
                !string.IsNullOrWhiteSpace(response.Content) &&
                response.Content.Trim() != "[]";
        }
        catch (Exception ex)
        {
            Debug.LogWarning("No se pudo revisar progreso online: " + ex.Message);
            return true;
        }
    }

    public async Task<string> ObtenerResumenCuentaOnline()
    {
        if (!HaySesionActiva())
            return "No hay sesion activa.";

        try
        {
            string contenido = await ObtenerDatosCuentaOnlineJson();

            if (string.IsNullOrWhiteSpace(contenido))
                return "No se pudo leer el progreso de la cuenta.";

            return "Progreso guardado en la cuenta\n" + contenido;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("No se pudo obtener resumen de cuenta: " + ex.Message);
            return "No se pudo cargar el resumen de la cuenta.";
        }
    }

    public async Task<string> ObtenerDatosCuentaOnlineJson()
    {
        if (!HaySesionActiva())
            return "";

        var response = await SupabaseManager.Instance.Client.Rpc("obtener_datos_mi_cuenta", new Dictionary<string, object>());

        if (response == null || string.IsNullOrWhiteSpace(response.Content))
            return "";

        return response.Content.Trim();
    }

    public async Task<string> ObtenerProgresoCuentaOnlineJson()
    {
        if (!HaySesionActiva())
            return "";

        var response = await SupabaseManager.Instance.Client.Rpc("obtener_progreso_mis_niveles", new Dictionary<string, object>());

        if (response == null || string.IsNullOrWhiteSpace(response.Content))
            return "";

        return response.Content.Trim();
    }

    private bool HaySesionActiva()
    {
        return SupabaseManager.Instance != null &&
            SupabaseManager.Instance.Client != null &&
            SupabaseManager.Instance.Client.Auth.CurrentSession != null;
    }

    private IEnumerator SincronizarPendientesPeriodicamente()
    {
        WaitForSeconds espera = new WaitForSeconds(Mathf.Max(5f, intervaloSincronizacion));

        while (true)
        {
            yield return espera;

            if (ProgresoPendienteStore.ObtenerSinInvitado().Count == 0)
                continue;

            if (Application.internetReachability == NetworkReachability.NotReachable)
                continue;

            if (SupabaseManager.Instance == null ||
                SupabaseManager.Instance.Client == null ||
                SupabaseManager.Instance.Client.Auth.CurrentSession == null)
                continue;

            IntentarSincronizarPendientes();
        }
    }
}
