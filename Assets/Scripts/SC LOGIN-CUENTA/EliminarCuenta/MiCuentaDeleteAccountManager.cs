using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using System.Collections;
using System.Collections.Generic;

public class MiCuentaDeleteAccountManager : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private MiCuentaPanelManager panelManager;

    [Header("Código")]
    [SerializeField] private TMP_InputField inputCodigoBorrarCuenta;
    [SerializeField] private TMP_Text textoMensajeCodigoBorrar;

    [Header("Botón reenviar")]
    [SerializeField] private Button botonReenviarCodigoBorrar;
    [SerializeField] private TMP_Text textoBotonReenviarCodigoBorrar;
    [SerializeField] private float tiempoEsperaReenvio = 60f;

    [Header("Carga de escena")]
    [SerializeField] private SceneLoadManager sceneLoadManager;
    [SerializeField] private string nombreEscenaMenu = "EscMenPrinc";

    [Header("Placeholder original")]
    [SerializeField] private string placeholderCodigoOriginal = "Código de confirmación";

    private TMP_Text placeholderCodigo;
    private bool puedeReenviar = true;
    private Coroutine cooldownCoroutine;

    private readonly Color colorNormal = new Color32(160, 160, 160, 255);
    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);

    [Serializable]
    private class SimpleResponse
    {
        public string status;
        public string error;
        public int seconds_remaining;
    }

    private void Awake()
    {
        placeholderCodigo = inputCodigoBorrarCuenta != null ? inputCodigoBorrarCuenta.placeholder as TMP_Text : null;
    }

    private void Start()
    {
        RestaurarPlaceholderCodigo();
        ActualizarBotonReenviar(true, "Reenviar código");

        if (inputCodigoBorrarCuenta != null)
            inputCodigoBorrarCuenta.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo());
    }

    public async void SolicitarCodigoBorrado()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje("Supabase no está inicializado.", colorError);
            return;
        }

        var client = SupabaseManager.Instance.Client;
        var session = client.Auth.CurrentSession;

        if (session == null)
        {
            MostrarMensaje("No hay sesión activa.", colorError);
            return;
        }

        try
        {
            MostrarMensaje("Enviando código...", colorExito);

            var options = new Supabase.Functions.Client.InvokeFunctionOptions
            {
                Headers = new Dictionary<string, string>
                {
                    { "Authorization", "Bearer " + session.AccessToken }
                },
                Body = new Dictionary<string, object>()
            };

            string response = await client.Functions.Invoke("request-delete-account-code", null, options);
            SimpleResponse resultado = JsonUtility.FromJson<SimpleResponse>(response);

            if (resultado == null)
                throw new Exception("Respuesta inválida del servidor.");

            if (resultado.status == "sent")
            {
                if (inputCodigoBorrarCuenta != null)
                    inputCodigoBorrarCuenta.SetTextWithoutNotify("");

                RestaurarPlaceholderCodigo();

                if (panelManager != null)
                    panelManager.MostrarCodigoBorrarCuenta();

                MostrarMensaje("Código enviado. Revisa tu correo.", colorExito);
                IniciarCooldown(tiempoEsperaReenvio);
                return;
            }

            if (resultado.status == "wait")
            {
                if (panelManager != null)
                    panelManager.MostrarCodigoBorrarCuenta();

                MostrarMensaje("Espera antes de reenviar otro código.", colorError);
                IniciarCooldown(resultado.seconds_remaining);
                return;
            }

            throw new Exception(resultado.error);
        }
        catch (Exception ex)
        {
            string error = ex.ToString();

            if (error.Contains("\"status\":\"wait\""))
            {
                if (panelManager != null)
                    panelManager.MostrarCodigoBorrarCuenta();

                MostrarMensaje("Espera antes de reenviar otro código.", colorError);
                IniciarCooldown(tiempoEsperaReenvio);
                return;
            }

            Debug.LogError("Error al solicitar código de borrado: " + ex);
            MostrarMensaje("No se pudo enviar el código.", colorError);
        }
    }

    public void ReenviarCodigoBorrado()
    {
        if (!puedeReenviar)
            return;

        SolicitarCodigoBorrado();
    }

    public async void ConfirmarBorradoCuenta()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje("Supabase no está inicializado.", colorError);
            return;
        }

        string codigo = inputCodigoBorrarCuenta != null ? inputCodigoBorrarCuenta.text.Trim() : "";

        if (string.IsNullOrWhiteSpace(codigo))
        {
            MostrarErrorEnCampo("Ingresa el código");
            return;
        }

        if (codigo.Length != 6)
        {
            MostrarErrorEnCampo("Código de 6 dígitos");
            return;
        }

        var client = SupabaseManager.Instance.Client;
        var session = client.Auth.CurrentSession;

        if (session == null)
        {
            MostrarMensaje("No hay sesión activa.", colorError);
            return;
        }

        try
        {
            MostrarMensaje("Eliminando cuenta...", colorExito);

            var options = new Supabase.Functions.Client.InvokeFunctionOptions
            {
                Headers = new Dictionary<string, string>
                {
                    { "Authorization", "Bearer " + session.AccessToken }
                },
                Body = new Dictionary<string, object>
                {
                    { "codigo", codigo }
                }
            };

            string response = await client.Functions.Invoke("confirm-delete-account", null, options);
            SimpleResponse resultado = JsonUtility.FromJson<SimpleResponse>(response);

            if (resultado == null || resultado.status != "deleted")
                throw new Exception(resultado != null ? resultado.error : "No se pudo borrar la cuenta.");

            try
            {
                await client.Auth.SignOut();
            }
            catch
            {
                // La cuenta ya fue eliminada. Solo limpiamos el estado local.
            }

            RegistroUsuario.CorreoPendiente = "";
            RegistroUsuario.NicknamePendiente = "";

            if (sceneLoadManager != null)
                sceneLoadManager.CargarEscena(nombreEscenaMenu);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(nombreEscenaMenu);
        }
       catch (Exception ex)
        {
            Debug.LogError("Error al borrar cuenta: " + ex);

            if (panelManager != null)
                panelManager.MostrarCodigoBorrarCuenta();

            MostrarErrorEnCampo("Código incorrecto");
        }
    }

    public void CancelarCodigoBorrado()
    {
        if (inputCodigoBorrarCuenta != null)
            inputCodigoBorrarCuenta.SetTextWithoutNotify("");

        RestaurarPlaceholderCodigo();

        if (panelManager != null)
            panelManager.MostrarCuenta();
    }

    private void IniciarCooldown(float segundos)
    {
        puedeReenviar = false;

        if (cooldownCoroutine != null)
            StopCoroutine(cooldownCoroutine);

        cooldownCoroutine = StartCoroutine(CooldownCoroutine(segundos));
    }

    private IEnumerator CooldownCoroutine(float segundos)
    {
        float tiempoRestante = Mathf.Max(1f, segundos);

        while (tiempoRestante > 0)
        {
            ActualizarBotonReenviar(false, "Reenviar código (" + Mathf.CeilToInt(tiempoRestante) + "s)");
            yield return new WaitForSeconds(1f);
            tiempoRestante -= 1f;
        }

        puedeReenviar = true;
        ActualizarBotonReenviar(true, "Reenviar código");
    }

    private void ActualizarBotonReenviar(bool interactuable, string texto)
    {
        if (botonReenviarCodigoBorrar != null)
            botonReenviarCodigoBorrar.interactable = interactuable;

        if (textoBotonReenviarCodigoBorrar != null)
            textoBotonReenviarCodigoBorrar.text = texto;
    }

    private void MostrarErrorEnCampo(string mensaje)
    {
        if (inputCodigoBorrarCuenta != null)
            inputCodigoBorrarCuenta.SetTextWithoutNotify("");

        if (placeholderCodigo != null)
        {
            placeholderCodigo.text = mensaje;
            placeholderCodigo.color = colorError;
        }

        if (inputCodigoBorrarCuenta != null)
        {
            inputCodigoBorrarCuenta.ActivateInputField();
            inputCodigoBorrarCuenta.Select();
        }
    }

    private void RestaurarPlaceholderCampo()
    {
        if (placeholderCodigo == null || inputCodigoBorrarCuenta == null)
            return;

        if (string.IsNullOrEmpty(inputCodigoBorrarCuenta.text))
            RestaurarPlaceholderCodigo();
    }

    private void RestaurarPlaceholderCodigo()
    {
        if (placeholderCodigo == null)
            return;

        placeholderCodigo.text = placeholderCodigoOriginal;
        placeholderCodigo.color = colorNormal;
    }

    private void MostrarMensaje(string mensaje, Color color)
    {
        if (textoMensajeCodigoBorrar == null)
            return;

        textoMensajeCodigoBorrar.text = mensaje;
        textoMensajeCodigoBorrar.color = color;
    }
}