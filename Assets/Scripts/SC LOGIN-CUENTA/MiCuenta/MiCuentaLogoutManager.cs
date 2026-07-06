using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;

public class MiCuentaLogoutManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TMP_Text textoMensajeCuenta;
    [SerializeField] private SceneLoadManager sceneLoadManager;

    [Header("Escenas")]
    [SerializeField] private string nombreEscenaMenu = "Escena_MenuPrincipal";

    private readonly Color colorError = new Color32(255, 80, 80, 255);

    public async void CerrarSesion()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            MostrarError("Supabase no está inicializado.");
            return;
        }

        try
        {
            await SupabaseManager.Instance.Client.Auth.SignOut();

            RegistroUsuario.CorreoPendiente = "";
            RegistroUsuario.NicknamePendiente = "";

            if (sceneLoadManager != null)
            {
                sceneLoadManager.CargarEscena(nombreEscenaMenu);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(nombreEscenaMenu);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al cerrar sesión: " + ex);
            MostrarError("Error al cerrar sesión.");
        }
    }

    private void MostrarError(string mensaje)
    {
        if (textoMensajeCuenta == null)
            return;

        textoMensajeCuenta.text = mensaje;
        textoMensajeCuenta.color = colorError;
    }
}