using UnityEngine;
using TMPro;
using Supabase.Gotrue;
using System;
using System.Text.RegularExpressions;
using UnityEngine.UI;
using System.Collections;

public class MiCuentaRecoveryManager : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private MiCuentaPanelManager panelManager;

    [Header("Correo")]
    [SerializeField] private TMP_InputField inputCorreoRecuperacion;
    [SerializeField] private TMP_Text textoMensajeRecuperarCorreo;

    [Header("Código")]
    [SerializeField] private TMP_InputField inputCodigoRecuperacion;
    [SerializeField] private TMP_Text textoMensajeRecuperarCodigo;

    [Header("Nueva contraseña")]
    [SerializeField] private TMP_InputField inputNuevaPasswordRecuperacion;
    [SerializeField] private TMP_InputField inputConfirmarPasswordRecuperacion;
    [SerializeField] private TMP_Text textoMensajeRecuperarNuevaPassword;

    [Header("Placeholders originales")]
    [SerializeField] private string placeholderCorreoOriginal = "Correo electrónico";
    [SerializeField] private string placeholderCodigoOriginal = "Código de recuperación";
    [SerializeField] private string placeholderNuevaPasswordOriginal = "Nueva contraseña";
    [SerializeField] private string placeholderConfirmarPasswordOriginal = "Confirmar nueva contraseña";

    [Header("Validación")]
    [SerializeField] private int minimoCaracteresPassword = 8;

    [Header("Botón reenviar recuperación")]
    [SerializeField] private Button botonReenviarCodigoRecuperacion;
    [SerializeField] private TMP_Text textoBotonReenviarCodigoRecuperacion;
    [SerializeField] private float tiempoEsperaReenvio = 60f;

    private bool puedeReenviarCodigo = true;
    private Coroutine cooldownReenvioCoroutine;

    private static string correoPendienteGlobal = "";
    private static DateTime cooldownReenvioHastaUtc = DateTime.MinValue;

    private TMP_Text placeholderCorreo;
    private TMP_Text placeholderCodigo;
    private TMP_Text placeholderNuevaPassword;
    private TMP_Text placeholderConfirmarPassword;

    private string correoPendiente = "";

    private readonly Color colorNormal = new Color32(160, 160, 160, 255);
    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);

    private void Awake()
    {
        placeholderCorreo = inputCorreoRecuperacion != null ? inputCorreoRecuperacion.placeholder as TMP_Text : null;
        placeholderCodigo = inputCodigoRecuperacion != null ? inputCodigoRecuperacion.placeholder as TMP_Text : null;
        placeholderNuevaPassword = inputNuevaPasswordRecuperacion != null ? inputNuevaPasswordRecuperacion.placeholder as TMP_Text : null;
        placeholderConfirmarPassword = inputConfirmarPasswordRecuperacion != null ? inputConfirmarPasswordRecuperacion.placeholder as TMP_Text : null;
    }

    private async System.Threading.Tasks.Task<bool> CorreoTieneJugador(string correo)
    {
        var response = await SupabaseManager.Instance.Client.Rpc("correo_tiene_jugador", new
        {
            correo_input = correo
        });

        if (response == null || string.IsNullOrWhiteSpace(response.Content))
            return false;

        string texto = response.Content.Trim().Replace("\"", "").ToLower();

        return texto == "true";
    }

    private void Start()
    {
        RestaurarPlaceholders();

        if (inputCorreoRecuperacion != null)
            inputCorreoRecuperacion.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(inputCorreoRecuperacion, placeholderCorreo, placeholderCorreoOriginal));

        if (inputCodigoRecuperacion != null)
            inputCodigoRecuperacion.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(inputCodigoRecuperacion, placeholderCodigo, placeholderCodigoOriginal));

        if (inputNuevaPasswordRecuperacion != null)
            inputNuevaPasswordRecuperacion.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(inputNuevaPasswordRecuperacion, placeholderNuevaPassword, placeholderNuevaPasswordOriginal));

        if (inputConfirmarPasswordRecuperacion != null)
            inputConfirmarPasswordRecuperacion.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(inputConfirmarPasswordRecuperacion, placeholderConfirmarPassword, placeholderConfirmarPasswordOriginal));

        correoPendiente = correoPendienteGlobal;
        ActualizarCooldownVisible();
    }
   
    private void ActualizarCooldownVisible()
    {
        double segundosRestantes = (cooldownReenvioHastaUtc - DateTime.UtcNow).TotalSeconds;

        if (segundosRestantes > 0)
        {
            if (cooldownReenvioCoroutine != null)
                StopCoroutine(cooldownReenvioCoroutine);

            cooldownReenvioCoroutine = StartCoroutine(CooldownReenvioCoroutine((float)segundosRestantes));
        }
        else
        {
            puedeReenviarCodigo = true;
            ActualizarBotonReenviar(true, "Reenviar código");
        }
    }
    private int ObtenerSegundosEsperaDesdeError(Exception ex)
    {
        Match match = Regex.Match(ex.ToString(), @"after\s+(\d+)\s+seconds");

        if (match.Success && int.TryParse(match.Groups[1].Value, out int segundos))
            return segundos;

        return 0;
    }
    public async void EnviarCodigoRecuperacion()
    {
        RestaurarPlaceholders();
        LimpiarMensajes();

        string correo = inputCorreoRecuperacion != null ? inputCorreoRecuperacion.text.Trim().ToLower() : "";

        if (string.IsNullOrWhiteSpace(correo))
        {
            MostrarErrorEnCampo(inputCorreoRecuperacion, placeholderCorreo, "Ingresa tu correo");
            return;
        }

        if (!CorreoValido(correo))
        {
            MostrarErrorEnCampo(inputCorreoRecuperacion, placeholderCorreo, "Correo inválido");
            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje(textoMensajeRecuperarCorreo, "Supabase no está inicializado.", colorError);
            return;
        }

        try
        {
            MostrarMensaje(textoMensajeRecuperarCorreo, "Validando correo...", colorExito);

            bool correoExiste = await CorreoTieneJugador(correo);

            if (!correoExiste)
            {
                if (inputCorreoRecuperacion != null)
                    inputCorreoRecuperacion.SetTextWithoutNotify("");

                RestaurarPlaceholderManual(placeholderCorreo, placeholderCorreoOriginal);

                MostrarMensaje(textoMensajeRecuperarCorreo, "Si el correo está registrado, enviaremos un código.", colorExito);
                return;
            }

            MostrarMensaje(textoMensajeRecuperarCorreo, "Enviando código...", colorExito);

            await SupabaseManager.Instance.Client.Auth.ResetPasswordForEmail(correo);

            correoPendiente = correo;
            correoPendienteGlobal = correo;

            if (inputCodigoRecuperacion != null)
                inputCodigoRecuperacion.SetTextWithoutNotify("");

            MostrarMensaje(textoMensajeRecuperarCodigo, "Revisa tu correo e ingresa el código.", colorExito);

            if (panelManager != null)
                panelManager.MostrarRecuperarCodigo();
                IniciarCooldownReenvio();
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al enviar recuperación: " + ex);

            int segundosEspera = ObtenerSegundosEsperaDesdeError(ex);

            if (segundosEspera > 0)
            {
                correoPendiente = correo;
                correoPendienteGlobal = correo;

                cooldownReenvioHastaUtc = DateTime.UtcNow.AddSeconds(segundosEspera);

                if (panelManager != null)
                    panelManager.MostrarRecuperarCodigo();

                MostrarMensaje(textoMensajeRecuperarCodigo, "Espera antes de reenviar otro código.", colorError);
                ActualizarCooldownVisible();
                return;
            }

            MostrarMensaje(textoMensajeRecuperarCorreo, "No se pudo enviar el código.", colorError);
        }
    }

    public async void ReenviarCodigoRecuperacion()
    {
        if (!puedeReenviarCodigo)
            return;

        if (string.IsNullOrWhiteSpace(correoPendiente))
        {
            MostrarMensaje(textoMensajeRecuperarCodigo, "Primero ingresa tu correo.", colorError);

            if (panelManager != null)
                panelManager.MostrarRecuperarCorreo();

            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje(textoMensajeRecuperarCodigo, "Supabase no está inicializado.", colorError);
            return;
        }

        try
        {
            MostrarMensaje(textoMensajeRecuperarCodigo, "Reenviando código...", colorExito);

            await SupabaseManager.Instance.Client.Auth.ResetPasswordForEmail(correoPendiente);

            MostrarMensaje(textoMensajeRecuperarCodigo, "Código reenviado. Revisa tu correo.", colorExito);

            IniciarCooldownReenvio();
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al reenviar código: " + ex);
            MostrarMensaje(textoMensajeRecuperarCodigo, "No se pudo reenviar el código.", colorError);
        }
    }

    public async void VerificarCodigoRecuperacion()
    {
        RestaurarPlaceholders();

        string codigo = inputCodigoRecuperacion != null ? inputCodigoRecuperacion.text.Trim() : "";

        if (string.IsNullOrWhiteSpace(correoPendiente))
        {
            MostrarMensaje(textoMensajeRecuperarCodigo, "Primero ingresa tu correo.", colorError);

            if (panelManager != null)
                panelManager.MostrarRecuperarCorreo();

            return;
        }

        if (string.IsNullOrWhiteSpace(codigo))
        {
            MostrarErrorEnCampo(inputCodigoRecuperacion, placeholderCodigo, "Ingresa el código");
            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje(textoMensajeRecuperarCodigo, "Supabase no está inicializado.", colorError);
            return;
        }

        try
        {
            MostrarMensaje(textoMensajeRecuperarCodigo, "Verificando código...", colorExito);

            await SupabaseManager.Instance.Client.Auth.VerifyOTP(
                correoPendiente,
                codigo,
                Supabase.Gotrue.Constants.EmailOtpType.Recovery
            );

            if (inputNuevaPasswordRecuperacion != null)
                inputNuevaPasswordRecuperacion.SetTextWithoutNotify("");

            if (inputConfirmarPasswordRecuperacion != null)
                inputConfirmarPasswordRecuperacion.SetTextWithoutNotify("");

            if (panelManager != null)
                panelManager.MostrarRecuperarNuevaPassword();
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al verificar código: " + ex);
            MostrarErrorEnCampo(inputCodigoRecuperacion, placeholderCodigo, "Código inválido");
        }
    }

    public async void GuardarPasswordRecuperacion()
    {
        RestaurarPlaceholders();

        string nuevaPassword = inputNuevaPasswordRecuperacion != null ? inputNuevaPasswordRecuperacion.text : "";
        string confirmarPassword = inputConfirmarPasswordRecuperacion != null ? inputConfirmarPasswordRecuperacion.text : "";

        if (string.IsNullOrWhiteSpace(nuevaPassword))
        {
            MostrarErrorEnCampo(inputNuevaPasswordRecuperacion, placeholderNuevaPassword, "Ingresa nueva contraseña");
            return;
        }

        if (nuevaPassword.Length < minimoCaracteresPassword)
        {
            MostrarErrorEnCampo(inputNuevaPasswordRecuperacion, placeholderNuevaPassword, "Mínimo 8 caracteres");
            return;
        }

        if (string.IsNullOrWhiteSpace(confirmarPassword))
        {
            MostrarErrorEnCampo(inputConfirmarPasswordRecuperacion, placeholderConfirmarPassword, "Confirma contraseña");
            return;
        }

        if (nuevaPassword != confirmarPassword)
        {
            MostrarErrorEnCampo(inputNuevaPasswordRecuperacion, placeholderNuevaPassword, "No coinciden");
            MostrarErrorEnCampo(inputConfirmarPasswordRecuperacion, placeholderConfirmarPassword, "No coinciden");
            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje(textoMensajeRecuperarNuevaPassword, "Supabase no está inicializado.", colorError);
            return;
        }

        try
        {
            MostrarMensaje(textoMensajeRecuperarNuevaPassword, "Actualizando contraseña...", colorExito);

            var attrs = new UserAttributes
            {
                Password = nuevaPassword
            };

            await SupabaseManager.Instance.Client.Auth.Update(attrs);
            await SupabaseManager.Instance.Client.Auth.SignOut();

            LimpiarTodo();
            MostrarMensaje(textoMensajeRecuperarNuevaPassword, "", colorExito);

            if (panelManager != null)
                panelManager.MostrarLogin();
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al guardar contraseña recuperada: " + ex);
            MostrarMensaje(textoMensajeRecuperarNuevaPassword, "Contraseña ya utilizada.", colorError);
        }
    }

    public void CancelarRecuperacion()
    {
        LimpiarTodo();

        if (panelManager != null)
            panelManager.MostrarLogin();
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

    private void RestaurarPlaceholderCampo(TMP_InputField input, TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null || input == null)
            return; 

        placeholder.text = textoOriginal;
        placeholder.color = colorNormal;
    }

    private void RestaurarPlaceholders()
    {
        RestaurarPlaceholderManual(placeholderCorreo, placeholderCorreoOriginal);
        RestaurarPlaceholderManual(placeholderCodigo, placeholderCodigoOriginal);
        RestaurarPlaceholderManual(placeholderNuevaPassword, placeholderNuevaPasswordOriginal);
        RestaurarPlaceholderManual(placeholderConfirmarPassword, placeholderConfirmarPasswordOriginal);
    }

    private void RestaurarPlaceholderManual(TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null)
            return;

        placeholder.text = textoOriginal;
        placeholder.color = colorNormal;
    }

    private void MostrarMensaje(TMP_Text texto, string mensaje, Color color)
    {
        if (texto == null)
            return;

        texto.text = mensaje;
        texto.color = color;
    }

    private void LimpiarMensajes()
    {
        MostrarMensaje(textoMensajeRecuperarCorreo, "", colorExito);
        MostrarMensaje(textoMensajeRecuperarCodigo, "", colorExito);
        MostrarMensaje(textoMensajeRecuperarNuevaPassword, "", colorExito);
    }

    private void LimpiarTodo()
    {
        correoPendiente = "";

        if (inputCorreoRecuperacion != null)
            inputCorreoRecuperacion.SetTextWithoutNotify("");

        if (inputCodigoRecuperacion != null)
            inputCodigoRecuperacion.SetTextWithoutNotify("");

        if (inputNuevaPasswordRecuperacion != null)
            inputNuevaPasswordRecuperacion.SetTextWithoutNotify("");

        if (inputConfirmarPasswordRecuperacion != null)
            inputConfirmarPasswordRecuperacion.SetTextWithoutNotify("");

        LimpiarMensajes();
        RestaurarPlaceholders();
    }
    private void IniciarCooldownReenvio()
    {
        cooldownReenvioHastaUtc = DateTime.UtcNow.AddSeconds(tiempoEsperaReenvio);
        puedeReenviarCodigo = false;

        if (cooldownReenvioCoroutine != null)
            StopCoroutine(cooldownReenvioCoroutine);

        cooldownReenvioCoroutine = StartCoroutine(CooldownReenvioCoroutine(tiempoEsperaReenvio));
    }

    private IEnumerator CooldownReenvioCoroutine(float segundos)
    {
        float tiempoRestante = Mathf.Max(0f, segundos);

        while (tiempoRestante > 0)
        {
            ActualizarBotonReenviar(false, "Reenviar código (" + Mathf.CeilToInt(tiempoRestante) + "s)");
            yield return new WaitForSeconds(1f);
            tiempoRestante = (float)(cooldownReenvioHastaUtc - DateTime.UtcNow).TotalSeconds;
        }

        puedeReenviarCodigo = true;
        ActualizarBotonReenviar(true, "Reenviar código");
    }

    private void ActualizarBotonReenviar(bool interactuable, string texto)
    {
        if (botonReenviarCodigoRecuperacion != null)
            botonReenviarCodigoRecuperacion.interactable = interactuable;

        if (textoBotonReenviarCodigoRecuperacion != null)
            textoBotonReenviarCodigoRecuperacion.text = texto;
    }
    public void LimpiarRecuperacionVisual()
    {
        if (inputCorreoRecuperacion != null)
            inputCorreoRecuperacion.SetTextWithoutNotify("");

        if (inputCodigoRecuperacion != null)
            inputCodigoRecuperacion.SetTextWithoutNotify("");

        if (inputNuevaPasswordRecuperacion != null)
            inputNuevaPasswordRecuperacion.SetTextWithoutNotify("");

        if (inputConfirmarPasswordRecuperacion != null)
            inputConfirmarPasswordRecuperacion.SetTextWithoutNotify("");

        LimpiarMensajes();
        RestaurarPlaceholders();
    }
}