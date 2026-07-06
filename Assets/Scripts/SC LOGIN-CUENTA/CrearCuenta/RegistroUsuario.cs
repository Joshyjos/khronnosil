using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;
using System.Collections;
using System.Collections.Generic;

public class RegistroUsuario : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private TMP_InputField correoInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_InputField confirmarPasswordInput;

    [Header("Mensajes generales")]
    [SerializeField] private TMP_Text mensajeTexto; // erroresregistros

    [Header("Placeholders originales")]
    [SerializeField] private string nicknamePlaceholderOriginal = "Nickname";
    [SerializeField] private string correoPlaceholderOriginal = "Correo electrónico";
    [SerializeField] private string passwordPlaceholderOriginal = "Contraseña";
    [SerializeField] private string confirmarPasswordPlaceholderOriginal = "Confirmar contraseña";

    [Header("Validación nickname en tiempo real")]
    [SerializeField] private float tiempoEsperaNickname = 0.5f;
    [SerializeField] private int minimoCaracteresNickname = 1;

    public static string CorreoPendiente;
    public static string NicknamePendiente;

    private TMP_Text nicknamePlaceholder;
    private TMP_Text correoPlaceholder;
    private TMP_Text passwordPlaceholder;
    private TMP_Text confirmarPasswordPlaceholder;

    private readonly Color colorNormal = new Color32(160, 160, 160, 255);
    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);

    private Coroutine rutinaValidacionNickname;
    private bool nicknameDisponible = true;

    [System.Serializable]
    private class SignupOrResendResponse
    {
        public string status;
        public string error;
    }

    private void Awake()
    {
        nicknamePlaceholder = nicknameInput != null ? nicknameInput.placeholder as TMP_Text : null;
        correoPlaceholder = correoInput != null ? correoInput.placeholder as TMP_Text : null;
        passwordPlaceholder = passwordInput != null ? passwordInput.placeholder as TMP_Text : null;
        confirmarPasswordPlaceholder = confirmarPasswordInput != null ? confirmarPasswordInput.placeholder as TMP_Text : null;
    }

    private void Start()
    {
        RestaurarTodosLosPlaceholders();

        if (mensajeTexto != null)
            mensajeTexto.text = "";

        if (nicknameInput != null)
            nicknameInput.onValueChanged.AddListener(OnNicknameChanged);

        if (correoInput != null)
            correoInput.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(correoInput, correoPlaceholder, correoPlaceholderOriginal));

        if (passwordInput != null)
            passwordInput.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(passwordInput, passwordPlaceholder, passwordPlaceholderOriginal));

        if (confirmarPasswordInput != null)
            confirmarPasswordInput.onValueChanged.AddListener(_ => RestaurarPlaceholderCampo(confirmarPasswordInput, confirmarPasswordPlaceholder, confirmarPasswordPlaceholderOriginal));
    }

    private void OnNicknameChanged(string valor)
    {
        RestaurarPlaceholderCampo(nicknameInput, nicknamePlaceholder, nicknamePlaceholderOriginal);
        nicknameDisponible = true;

        if (mensajeTexto != null)
            mensajeTexto.text = "";

        if (rutinaValidacionNickname != null)
            StopCoroutine(rutinaValidacionNickname);

        if (string.IsNullOrWhiteSpace(valor))
            return;

        string nicknameLimpio = valor.Trim();

        if (nicknameLimpio.Length < minimoCaracteresNickname)
{
    nicknameDisponible = false;

    if (mensajeTexto != null)
    {
        mensajeTexto.text = $"El nickname debe tener mínimo {minimoCaracteresNickname} carácter.";
        mensajeTexto.color = colorError;
    }

    return;
}


        rutinaValidacionNickname = StartCoroutine(ValidarNicknameConEspera(nicknameLimpio));
    }

    private IEnumerator ValidarNicknameConEspera(string nickname)
    {
        yield return new WaitForSeconds(tiempoEsperaNickname);
        yield return ValidarNicknameTiempoRealCoroutine(nickname);
    }

    private IEnumerator ValidarNicknameTiempoRealCoroutine(string nickname)
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            Debug.LogError("SupabaseManager o Client es null.");
            yield break;
        }

        string correoActual = correoInput != null ? correoInput.text.Trim().ToLower() : "";

        var task = ObtenerEstadoNicknameParaRegistro(correoActual, nickname);

        while (!task.IsCompleted)
            yield return null;

        if (task.IsFaulted)
        {
            Debug.LogError(task.Exception);
            yield break;
        }

        string estadoNickname = task.Result;

        if (nicknameInput == null || nicknameInput.text.Trim().ToLower() != nickname.ToLower())
            yield break;

        if (estadoNickname == "same_pending")
        {
            nicknameDisponible = true;

            if (mensajeTexto != null)
            {
                mensajeTexto.text = "Registro pendiente. Puedes continuar.";
                mensajeTexto.color = colorExito;
            }

            yield break;
        }

        if (estadoNickname == "in_use")
        {
            nicknameDisponible = false;

            if (mensajeTexto != null)
            {
                mensajeTexto.text = "Nickname en uso";
                mensajeTexto.color = colorError;
            }

            yield break;
        }

        nicknameDisponible = true;

        if (mensajeTexto != null)
        {
            mensajeTexto.text = "Nickname disponible";
            mensajeTexto.color = colorExito;
        }
    }

    public async void RegistrarCuenta()
{
    RestaurarTodosLosPlaceholders();

    if (mensajeTexto != null)
        mensajeTexto.text = "";

    string nickname = nicknameInput != null ? nicknameInput.text.Trim() : "";
    string correo = correoInput != null ? correoInput.text.Trim().ToLower() : "";
    string password = passwordInput != null ? passwordInput.text : "";
    string confirmarPassword = confirmarPasswordInput != null ? confirmarPasswordInput.text : "";

    TMP_InputField primerCampoConError = null;
    bool hayError = false;

    if (string.IsNullOrWhiteSpace(nickname))
    {
        MostrarErrorEnCampo(nicknameInput, nicknamePlaceholder, "Ingresa un nickname");
        primerCampoConError = nicknameInput;
        hayError = true;
    }
    else if (nickname.Length < minimoCaracteresNickname)
    {
        MostrarErrorEnCampo(nicknameInput, nicknamePlaceholder, $"Mínimo {minimoCaracteresNickname} carácter");
        primerCampoConError = nicknameInput;
        hayError = true;
    }

    if (string.IsNullOrWhiteSpace(correo))
    {
        MostrarErrorEnCampo(correoInput, correoPlaceholder, "Ingresa tu correo");

        if (primerCampoConError == null)
            primerCampoConError = correoInput;

        hayError = true;
    }
    else if (!CorreoValido(correo))
    {
        MostrarErrorEnCampo(correoInput, correoPlaceholder, "Correo inválido");

        if (primerCampoConError == null)
            primerCampoConError = correoInput;

        hayError = true;
    }

    if (string.IsNullOrWhiteSpace(password))
    {
        MostrarErrorEnCampo(passwordInput, passwordPlaceholder, "Ingresa una contraseña");

        if (primerCampoConError == null)
            primerCampoConError = passwordInput;

        hayError = true;
    }
    else if (password.Length < 8)
    {
        MostrarErrorEnCampo(passwordInput, passwordPlaceholder, "Mínimo 8 caracteres");

        if (primerCampoConError == null)
            primerCampoConError = passwordInput;

        hayError = true;
    }

    if (string.IsNullOrWhiteSpace(confirmarPassword))
    {
        MostrarErrorEnCampo(confirmarPasswordInput, confirmarPasswordPlaceholder, "Confirma la contraseña");

        if (primerCampoConError == null)
            primerCampoConError = confirmarPasswordInput;

        hayError = true;
    }
    else if (!string.IsNullOrWhiteSpace(password) && password.Length >= 8 && password != confirmarPassword)
    {
        MostrarErrorEnCampo(passwordInput, passwordPlaceholder, "No coinciden");
        MostrarErrorEnCampo(confirmarPasswordInput, confirmarPasswordPlaceholder, "No coinciden");

        if (primerCampoConError == null)
            primerCampoConError = passwordInput;

        hayError = true;
    }

    if (hayError)
    {
        if (mensajeTexto != null)
        {
            mensajeTexto.text = "Corrige los campos marcados.";
            mensajeTexto.color = colorError;
        }

        EnfocarCampo(primerCampoConError);
        return;
    }

    if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
    {
        Debug.LogError("SupabaseManager o Client es null.");
        return;
    }

    var client = SupabaseManager.Instance.Client;

    // La Edge Function es la autoridad final para confirmar si puede crear,
    // reenviar o cambiar el nickname pendiente.

    try
    {
        var payload = new Dictionary<string, object>
        {
            { "email", correo },
            { "password", password },
            { "nickname", nickname }
        };

        var options = new Supabase.Functions.Client.InvokeFunctionOptions
        {
            Body = payload
        };

        string response = await client.Functions.Invoke("signup-or-resend", null, options);

        if (string.IsNullOrWhiteSpace(response))
        {
            Debug.LogError("La función no devolvió respuesta.");
            return;
        }

        Debug.Log("Respuesta Edge Function: " + response);

        var resultado = JsonUtility.FromJson<SignupOrResendResponse>(response);

        if (resultado == null)
        {
            Debug.LogError("No se pudo interpretar la respuesta del servidor.");
            return;
        }

        switch (resultado.status)
        {
            case "created":
            case "resent":
                CorreoPendiente = correo;
                NicknamePendiente = nickname;

                LimpiarCamposCorreoYPasswords();
                RestaurarTodosLosPlaceholders();

                if (AuthPanelManager.Instance != null)
                    AuthPanelManager.Instance.MostrarVerificacion();
                break;

            case "confirmed":
                LimpiarCamposCorreoYPasswords();
                RestaurarTodosLosPlaceholders();
                MostrarErrorEnCampo(correoInput, correoPlaceholder, "Ya registrado");
                break;

            case "error":
                ProcesarErrorServidor(resultado.error, correo);
                break;

            default:
                Debug.LogError("Respuesta desconocida del servidor.");
                break;
        }
    }
    catch (System.Exception ex)
    {
        string error = ex.ToString().ToLower();

        if (error.Contains("for security purposes") || error.Contains("only request this after"))
        {
            CorreoPendiente = correo;
            NicknamePendiente = nickname;

            if (mensajeTexto != null)
            {
                mensajeTexto.text = "Espera un momento antes de reenviar otro código.";
                mensajeTexto.color = colorError;
            }

            if (AuthPanelManager.Instance != null)
                AuthPanelManager.Instance.MostrarVerificacion();

            return;
        }

        if (error.Contains("nickname_in_use"))
        {
            ProcesarErrorServidor("nickname_in_use", correo);
            return;
        }

        if (error.Contains("registro pendiente con otro nickname") ||
            error.Contains("este correo ya tiene un registro pendiente con otro nickname"))
        {
            MostrarErrorEnCampo(correoInput, correoPlaceholder, "Correo con registro pendiente");

            if (mensajeTexto != null)
            {
                mensajeTexto.text = "Este correo ya tiene otro nickname pendiente.";
                mensajeTexto.color = colorError;
            }

            return;
        }

        Debug.LogError("ERROR COMPLETO REGISTRO:");
        Debug.LogError(ex.ToString());
    }
}

    private void ProcesarErrorServidor(string errorServidor, string correo)
    {
        string error = (errorServidor ?? "").ToLower();
        if (error.Contains("for security purposes") || error.Contains("only request this after"))
        {
            if (mensajeTexto != null)
            {
                mensajeTexto.text = "Espera un momento antes de reenviar otro código.";
                mensajeTexto.color = colorError;
            }

            CorreoPendiente = correo;

            if (AuthPanelManager.Instance != null)
                AuthPanelManager.Instance.MostrarVerificacion();

            return;
        }
        if (error.Contains("nickname_in_use"))
            {
                if (mensajeTexto != null)
                {
                    mensajeTexto.text = "Nickname en uso";
                    mensajeTexto.color = colorError;
                }

                if (nicknameInput != null)
                    nicknameInput.SetTextWithoutNotify("");

                if (nicknamePlaceholder != null)
                {
                    nicknamePlaceholder.text = "Nickname en uso";
                    nicknamePlaceholder.color = colorError;
                }

                if (nicknameInput != null)
                {
                    nicknameInput.ActivateInputField();
                    nicknameInput.Select();
                }

                return;
            }

        if (error.Contains("already registered") || error.Contains("user already registered"))
        {
            CorreoPendiente = correo;

            if (AuthPanelManager.Instance != null)
                AuthPanelManager.Instance.MostrarVerificacion();

            return;
        }

        if (error.Contains("invalid email"))
        {
            MostrarErrorEnCampo(correoInput, correoPlaceholder, "Correo inválido");
            return;
        }

        if (error.Contains("password"))
        {
            if (passwordInput != null)
                passwordInput.text = "";

            if (confirmarPasswordInput != null)
                confirmarPasswordInput.text = "";

            MostrarErrorEnCampo(passwordInput, passwordPlaceholder, "Contraseña inválida");
            MostrarErrorEnCampo(confirmarPasswordInput, confirmarPasswordPlaceholder, "Contraseña inválida");
            return;
        }

        Debug.LogError("Error del servidor: " + errorServidor);
    }
    private async System.Threading.Tasks.Task<string> ObtenerEstadoNicknameParaRegistro(string correo, string nickname)
    {
        var client = SupabaseManager.Instance.Client;

        var response = await client.Rpc("estado_nickname_para_registro", new
        {
            p_email = correo,
            p_nickname = nickname
        });

        if (response == null || string.IsNullOrWhiteSpace(response.Content))
        {
            Debug.LogWarning("estado_nickname_para_registro no devolvió contenido.");
            return "available";
        }

        string texto = response.Content.Trim().Replace("\"", "");

        Debug.Log("Respuesta estado_nickname_para_registro CONTENT: " + texto);

        return texto;
    }

    private bool CorreoValido(string correo)
    {
        return Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }

    private void LimpiarCamposCorreoYPasswords()
    {
        if (correoInput != null)
            correoInput.text = "";

        if (passwordInput != null)
            passwordInput.text = "";

        if (confirmarPasswordInput != null)
            confirmarPasswordInput.text = "";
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
}
private void EnfocarCampo(TMP_InputField input)
{
    if (input == null)
        return;

    input.ActivateInputField();
    input.Select();
}


    private void RestaurarPlaceholderCampo(TMP_InputField input, TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null || input == null)
            return;

        if (string.IsNullOrEmpty(input.text))
        {
            placeholder.text = textoOriginal;
            placeholder.color = colorNormal;
        }
    }

    private void RestaurarTodosLosPlaceholders()
    {
        RestaurarPlaceholderManual(nicknamePlaceholder, nicknamePlaceholderOriginal);
        RestaurarPlaceholderManual(correoPlaceholder, correoPlaceholderOriginal);
        RestaurarPlaceholderManual(passwordPlaceholder, passwordPlaceholderOriginal);
        RestaurarPlaceholderManual(confirmarPasswordPlaceholder, confirmarPasswordPlaceholderOriginal);
    }

    private void RestaurarPlaceholderManual(TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null)
            return;

        placeholder.text = textoOriginal;
        placeholder.color = colorNormal;
    }
}