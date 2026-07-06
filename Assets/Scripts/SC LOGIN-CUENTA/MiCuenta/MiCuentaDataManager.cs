using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class MiCuentaDataManager : MonoBehaviour
{
    [Header("Textos de cuenta")]
    [SerializeField] private TMP_Text textoNickname;
    [SerializeField] private TMP_Text textoUltimoNivel;
    [SerializeField] private TMP_Text textoPuntosTotales;
    [SerializeField] private TMP_Text textoMensajeCuenta;

    private const string DatosCuentaCachePrefix = "mi_cuenta_datos_cache_";

    private readonly Color colorError = new Color32(255, 80, 80, 255);
    private readonly Color colorExito = new Color32(80, 200, 120, 255);

#pragma warning disable 0649
    [Serializable]
    private class DatosMiCuenta
    {
        public string nickname;
        public string ultimo_nivel_jugado;
        public int puntos_totales;
    }
#pragma warning restore 0649

    public async Task<bool> ExisteJugadorActualAsync()
    {
        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
            return false;

        var client = SupabaseManager.Instance.Client;
        var user = client.Auth.CurrentUser;

        if (user == null || string.IsNullOrWhiteSpace(user.Id))
            return false;

        try
        {
            var response = await client
                .From<JugadorModel>()
                .Where(jugador => jugador.id_jugador == user.Id)
                .Get();

            return response != null &&
                response.Models != null &&
                response.Models.Count > 0;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("No se pudo verificar si el jugador existe. Se conserva la sesion local: " + ex.Message);
            return true;
        }
    }

    public async void CargarDatosCuenta()
    {
        await CargarDatosCuentaAsync();
    }

    public async Task CargarDatosCuentaAsync()
    {
        MostrarMensaje("Cargando datos...", colorExito);

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            if (!CargarDatosDesdeCache())
                MostrarError("Supabase no esta inicializado.");

            return;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            if (!CargarDatosDesdeCache())
                MostrarMensaje("Mostrando ultima informacion guardada.", colorError);

            return;
        }

        try
        {
            var response = await SupabaseManager.Instance.Client.Rpc("obtener_datos_mi_cuenta", new Dictionary<string, object>());

            if (response == null || string.IsNullOrWhiteSpace(response.Content))
            {
                if (!CargarDatosDesdeCache())
                    MostrarError("No se recibieron datos de la cuenta.");

                return;
            }

            string contenido = response.Content.Trim();
            DatosMiCuenta datos = JsonUtility.FromJson<DatosMiCuenta>(contenido);

            if (datos == null)
            {
                if (!CargarDatosDesdeCache())
                    MostrarError("No se pudieron leer los datos de la cuenta.");

                return;
            }

            GuardarCache(contenido);
            MostrarDatos(datos);
            MostrarMensaje("", colorExito);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al cargar datos de cuenta: " + ex);

            if (!CargarDatosDesdeCache())
                MostrarError("No se pudo cargar la informacion de la cuenta.");
        }
    }

    private void MostrarDatos(DatosMiCuenta datos)
    {
        if (datos == null)
            return;

        if (textoNickname != null)
            textoNickname.text = "" + datos.nickname;

        if (textoUltimoNivel != null)
            textoUltimoNivel.text = "Ultimo nivel jugado: " + datos.ultimo_nivel_jugado;

        if (textoPuntosTotales != null)
            textoPuntosTotales.text = "Puntos totales: " + datos.puntos_totales;
    }

    private bool CargarDatosDesdeCache()
    {
        string contenido = PlayerPrefs.GetString(ObtenerCacheKey(), "");

        if (string.IsNullOrWhiteSpace(contenido))
            return false;

        DatosMiCuenta datos = JsonUtility.FromJson<DatosMiCuenta>(contenido);

        if (datos == null)
            return false;

        MostrarDatos(datos);
        MostrarMensaje("Mostrando ultima informacion guardada.", colorExito);
        return true;
    }

    private void GuardarCache(string contenido)
    {
        if (string.IsNullOrWhiteSpace(contenido))
            return;

        PlayerPrefs.SetString(ObtenerCacheKey(), contenido);
        PlayerPrefs.Save();
    }

    private string ObtenerCacheKey()
    {
        string id = "";

        if (SupabaseManager.Instance != null &&
            SupabaseManager.Instance.Client != null &&
            SupabaseManager.Instance.Client.Auth.CurrentUser != null)
        {
            id = SupabaseManager.Instance.Client.Auth.CurrentUser.Id;
        }

        return DatosCuentaCachePrefix + (string.IsNullOrWhiteSpace(id) ? "sin_usuario" : id);
    }

    private void MostrarError(string mensaje)
    {
        MostrarMensaje(mensaje, colorError);
    }

    private void MostrarMensaje(string mensaje, Color color)
    {
        if (textoMensajeCuenta == null)
            return;

        textoMensajeCuenta.text = mensaje;
        textoMensajeCuenta.color = color;
    }
}
