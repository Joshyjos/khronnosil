using UnityEngine;
using TMPro;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;

public class VerificarCodigo : MonoBehaviour
{
    [Header("Verificación")]
    [SerializeField] private TMP_InputField codigoInput;
    [SerializeField] private TMP_Text mensajeTexto;

    [Header("Botón reenviar")]
    [SerializeField] private Button botonReenviarCodigo;
    [SerializeField] private TMP_Text textoBotonReenviar;
    [SerializeField] private Image fondoBotonReenviar;
    [SerializeField] private float tiempoEsperaReenvio = 60f;

    [Header("Colores botón reenviar")]
    [SerializeField] private Color colorBotonActivo = new Color32(60, 140, 255, 255);
    [SerializeField] private Color colorBotonBloqueado = new Color32(120, 120, 120, 255);
    [SerializeField] private Color colorTextoActivo = new Color32(255, 255, 255, 255);
    [SerializeField] private Color colorTextoBloqueado = new Color32(220, 220, 220, 255);
    
    [Header("Redirección después de verificar")]
    [SerializeField] private bool redirigirAlVerificar = true;
    [SerializeField] private string escenaLogin = "Mi_Cuenta";
    [SerializeField] private float tiempoAntesDeRedirigir = 1.5f;
    private bool puedeReenviar = true;
    private Coroutine cooldownCoroutine;

    [System.Serializable]
    private class ResendBody
    {
        public string type;
        public string email;
    }

    private void Start()
    {
        ActualizarBotonReenviar(true, "Reenviar código");
    }

    public async void VerificarCuenta()
    {
        if (codigoInput == null)
        {
            Debug.LogError("codigoInput no está asignado.");
            return;
        }

        if (mensajeTexto == null)
        {
            Debug.LogError("mensajeTexto no está asignado.");
            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            mensajeTexto.text = "Supabase no está inicializado.";
            Debug.LogError("SupabaseManager o Client es null.");
            return;
        }

        string correo = RegistroUsuario.CorreoPendiente;
        string codigo = codigoInput.text.Trim();

        if (string.IsNullOrWhiteSpace(correo))
        {
            mensajeTexto.text = "No hay un correo pendiente de verificación.";
            return;
        }

        if (string.IsNullOrWhiteSpace(codigo))
        {
            mensajeTexto.text = "Ingresa el código.";
            return;
        }

        try
        {
            mensajeTexto.text = "Verificando código...";

            var client = SupabaseManager.Instance.Client;

            await client.Auth.VerifyOTP(
                correo,
                codigo,
                Supabase.Gotrue.Constants.EmailOtpType.Signup
            );

            var user = client.Auth.CurrentUser;

            if (user == null)
            {
                mensajeTexto.text = "No se pudo obtener el usuario autenticado.";
                Debug.LogError("CurrentUser es null después de VerifyOTP.");
                return;
            }

            Debug.Log("Usuario verificado: " + user.Id);

            if (ProgresoNivelService.Instance != null)
            {
                mensajeTexto.text = "Sincronizando progreso...";
                await ProgresoNivelService.Instance.SincronizarPendientes();

                if (ProgresoPendienteStore.TieneProgresoInvitado())
                    await ProgresoNivelService.Instance.SincronizarProgresoInvitado();
            }
            else
            {
                Debug.LogWarning("No se encontró ProgresoNivelService para sincronizar pendientes.");
            }

            await client.Auth.SignOut();

            RegistroUsuario.CorreoPendiente = "";
            RegistroUsuario.NicknamePendiente = "";

            EstadoJugadorLocal.DesactivarInvitado();

            mensajeTexto.text = "Cuenta verificada correctamente. Ahora inicia sesión.";

            if (redirigirAlVerificar)
                StartCoroutine(RedirigirDespuesDeVerificar());
            
        }
        catch (System.Exception ex)
        {
            mensajeTexto.text = "Error al verificar: " + ex.Message;
            Debug.LogError(ex);
        }
    }

    public void ReenviarCodigo()
    {
        if (!puedeReenviar)
        {
            mensajeTexto.text = "Espera un momento antes de reenviar otro código.";
            return;
        }

        StartCoroutine(ReenviarCodigoCoroutine());
    }

    private IEnumerator ReenviarCodigoCoroutine()
    {
        if (mensajeTexto == null)
        {
            Debug.LogError("mensajeTexto no está asignado.");
            yield break;
        }

        if (SupabaseManager.Instance == null)
        {
            mensajeTexto.text = "Supabase no está inicializado.";
            yield break;
        }

        string correo = RegistroUsuario.CorreoPendiente;

        if (string.IsNullOrWhiteSpace(correo))
        {
            mensajeTexto.text = "No hay un correo pendiente para reenviar.";
            yield break;
        }

        puedeReenviar = false;
        ActualizarBotonReenviar(false, "Reenviando...");
        mensajeTexto.text = "Reenviando código...";

        string url = SupabaseManager.Instance.SupabaseUrl + "/auth/v1/resend";

        ResendBody body = new ResendBody
        {
            type = "signup",
            email = correo
        };

        string json = JsonUtility.ToJson(body);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("apikey", SupabaseManager.Instance.SupabaseKey);
            request.SetRequestHeader("Authorization", "Bearer " + SupabaseManager.Instance.SupabaseKey);

            yield return request.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
            bool error = request.result != UnityWebRequest.Result.Success;
#else
            bool error = request.isNetworkError || request.isHttpError;
#endif

            if (error)
            {
                string response = request.downloadHandler != null ? request.downloadHandler.text : "";
                Debug.LogError("Error al reenviar código: " + request.error + " | " + response);

                if (request.responseCode == 429)
                {
                    mensajeTexto.text = "Espera un momento antes de reenviar otro código.";

                    if (cooldownCoroutine != null)
                        StopCoroutine(cooldownCoroutine);

                    cooldownCoroutine = StartCoroutine(CooldownReenvio());
                }
                else
                {
                    mensajeTexto.text = "Error al reenviar el código.";

                    puedeReenviar = true;
                    ActualizarBotonReenviar(true, "Reenviar código");
                }
            }
            else
            {
                mensajeTexto.text = "Código reenviado. Revisa tu correo.";

                if (SupabaseManager.Instance != null && SupabaseManager.Instance.Client != null)
                {
                    var client = SupabaseManager.Instance.Client;

                    if (client.Auth.CurrentSession != null)
                        _ = client.Auth.SignOut();
                }

                if (cooldownCoroutine != null)
                    StopCoroutine(cooldownCoroutine);

                cooldownCoroutine = StartCoroutine(CooldownReenvio());
            }
        }
    }

    private IEnumerator CooldownReenvio()
    {
        float tiempoRestante = tiempoEsperaReenvio;

        while (tiempoRestante > 0)
        {
            ActualizarBotonReenviar(false, $"Reenviar código ({Mathf.CeilToInt(tiempoRestante)}s)");
            yield return new WaitForSeconds(1f);
            tiempoRestante -= 1f;
        }

        puedeReenviar = true;
        ActualizarBotonReenviar(true, "Reenviar código");
    }

    private void ActualizarBotonReenviar(bool interactuable, string texto)
    {
        if (botonReenviarCodigo != null)
            botonReenviarCodigo.interactable = interactuable;

        if (textoBotonReenviar != null)
        {
            textoBotonReenviar.text = texto;
            textoBotonReenviar.color = interactuable ? colorTextoActivo : colorTextoBloqueado;
        }

        if (fondoBotonReenviar != null)
        {
            fondoBotonReenviar.color = interactuable ? colorBotonActivo : colorBotonBloqueado;
        }
    }
    private IEnumerator RedirigirDespuesDeVerificar()
    {
        yield return new WaitForSeconds(tiempoAntesDeRedirigir);

        SceneLoadManager loader = FindFirstObjectByType<SceneLoadManager>();

        if (loader != null)
        {
            loader.CargarEscena(escenaLogin);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(escenaLogin);
        }
    }
}
