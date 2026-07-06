using UnityEngine;
using TMPro;
using Supabase.Gotrue;
using System;

public class MiCuentaPasswordManager : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private MiCuentaPanelManager panelManager;

    [Header("Inputs")]
    [SerializeField] private TMP_InputField inputNuevaPassword;
    [SerializeField] private TMP_InputField inputConfirmarNuevaPassword;

    [Header("Mensajes")]
    [SerializeField] private TMP_Text textoMensajeCambiarPassword;

    [Header("Placeholders originales")]
    [SerializeField] private string placeholderNuevaPasswordOriginal = "Nueva contraseña";
    [SerializeField] private string placeholderConfirmarPasswordOriginal = "Confirmar nueva contraseña";

    [Header("Validación")]
    [SerializeField] private int minimoCaracteresPassword = 8;

    private TMP_Text placeholderNuevaPassword;
    private TMP_Text placeholderConfirmarPassword;

    private readonly Color colorNormal = new Color32(160, 160, 160, 255);
    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);

    private void Awake()
    {
        placeholderNuevaPassword = inputNuevaPassword != null ? inputNuevaPassword.placeholder as TMP_Text : null;
        placeholderConfirmarPassword = inputConfirmarNuevaPassword != null ? inputConfirmarNuevaPassword.placeholder as TMP_Text : null;
    }

    private void Start()
    {
        RestaurarPlaceholders();

        if (textoMensajeCambiarPassword != null)
            textoMensajeCambiarPassword.text = "";

        if (inputNuevaPassword != null)
        {
            inputNuevaPassword.onValueChanged.AddListener(_ =>
            {
                RestaurarPlaceholderCampo(inputNuevaPassword, placeholderNuevaPassword, placeholderNuevaPasswordOriginal);
                LimpiarMensajeCambiarPassword();
            });
        }

        if (inputConfirmarNuevaPassword != null)
        {
            inputConfirmarNuevaPassword.onValueChanged.AddListener(_ =>
            {
                RestaurarPlaceholderCampo(inputConfirmarNuevaPassword, placeholderConfirmarPassword, placeholderConfirmarPasswordOriginal);
                LimpiarMensajeCambiarPassword();
            });
        }
    }
    private void LimpiarMensajeCambiarPassword()
    {
        if (textoMensajeCambiarPassword != null)
            textoMensajeCambiarPassword.text = "";
    }

    public async void CambiarPassword()
    {
        RestaurarPlaceholders();

        if (textoMensajeCambiarPassword != null)
            textoMensajeCambiarPassword.text = "";

        string nuevaPassword = inputNuevaPassword != null ? inputNuevaPassword.text : "";
        string confirmarPassword = inputConfirmarNuevaPassword != null ? inputConfirmarNuevaPassword.text : "";

        if (string.IsNullOrWhiteSpace(nuevaPassword))
        {
            MostrarErrorEnCampo(inputNuevaPassword, placeholderNuevaPassword, "Ingresa nueva contraseña");
            return;
        }

        if (nuevaPassword.Length < minimoCaracteresPassword)
        {
            MostrarErrorEnCampo(inputNuevaPassword, placeholderNuevaPassword, "Mínimo 8 caracteres");
            return;
        }

        if (string.IsNullOrWhiteSpace(confirmarPassword))
        {
            MostrarErrorEnCampo(inputConfirmarNuevaPassword, placeholderConfirmarPassword, "Confirma contraseña");
            return;
        }

        if (nuevaPassword != confirmarPassword)
        {
            MostrarErrorEnCampo(inputNuevaPassword, placeholderNuevaPassword, "No coinciden");
            MostrarErrorEnCampo(inputConfirmarNuevaPassword, placeholderConfirmarPassword, "No coinciden");
            return;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarMensaje("Supabase no está inicializado.", colorError);
            return;
        }

        if (SupabaseManager.Instance.Client.Auth.CurrentSession == null)
        {
            MostrarMensaje("No hay sesión activa.", colorError);
            return;
        }

        try
        {
            MostrarMensaje("Actualizando contraseña...", colorExito);

            var attrs = new UserAttributes
            {
                Password = nuevaPassword
            };


            await SupabaseManager.Instance.Client.Auth.Update(attrs);

            LimpiarCampos();
            RestaurarPlaceholders();
            MostrarMensaje("Contraseña actualizada correctamente.", colorExito);

            StartCoroutine(VolverACuentaDespuesDeExito());
        }
        catch (Exception ex)
        {
            string error = ex.ToString().ToLower();

            if (error.Contains("same_password"))
            {
                MostrarMensaje("Usa una contraseña diferente.", colorError);
                return;
            }

            Debug.LogError("Error al cambiar contraseña: " + ex);
            MostrarMensaje("No se pudo actualizar la contraseña.", colorError);
        }
    }
    private System.Collections.IEnumerator VolverACuentaDespuesDeExito()
    {
        yield return new WaitForSeconds(1.5f);

        if (textoMensajeCambiarPassword != null)
            textoMensajeCambiarPassword.text = "";

        if (panelManager != null)
            panelManager.MostrarCuenta();
    }

    public void CancelarCambiarPassword()
    {
        LimpiarCampos();
        RestaurarPlaceholders();

        if (textoMensajeCambiarPassword != null)
            textoMensajeCambiarPassword.text = "";

        if (panelManager != null)
            panelManager.MostrarCuenta();
    }

    private void MostrarErrorEnCampo(TMP_InputField input, TMP_Text placeholder, string mensaje)
    {
        if (input != null)
            input.SetTextWithoutNotify("");

        if (placeholder != null)
        {
            placeholder.text = mensaje;
            placeholder.color = colorError;
            placeholder.fontStyle = FontStyles.Italic;
        }

        if (input != null)
        {
            input.ActivateInputField();
            input.Select();
        }
    }

    private void LimpiarCampos()
    {
        if (inputNuevaPassword != null)
            inputNuevaPassword.SetTextWithoutNotify("");

        if (inputConfirmarNuevaPassword != null)
            inputConfirmarNuevaPassword.SetTextWithoutNotify("");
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
        RestaurarPlaceholderManual(placeholderNuevaPassword, placeholderNuevaPasswordOriginal);
        RestaurarPlaceholderManual(placeholderConfirmarPassword, placeholderConfirmarPasswordOriginal);
    }

    private void RestaurarPlaceholderManual(TMP_Text placeholder, string textoOriginal)
    {
        if (placeholder == null)
            return;

        placeholder.text = textoOriginal;
        placeholder.color = colorNormal;
        placeholder.fontStyle = FontStyles.Italic;
    }

    private void MostrarMensaje(string mensaje, Color color)
    {
        if (textoMensajeCambiarPassword == null)
            return;

        textoMensajeCambiarPassword.text = mensaje;
        textoMensajeCambiarPassword.color = color;
    }
    public void LimpiarCambiarPasswordVisual()
    {
        LimpiarCampos();
        RestaurarPlaceholders();

        if (textoMensajeCambiarPassword != null)
            textoMensajeCambiarPassword.text = "";
    }
}