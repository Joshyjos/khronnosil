using UnityEngine;
using TMPro;
using System.Collections;
using System.Threading.Tasks;

public class MiCuentaSessionDetector : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private MiCuentaPanelManager panelManager;
    [SerializeField] private MiCuentaDataManager dataManager;
    [SerializeField] private TMP_Text textoCargando;

    [Header("Configuración")]
    [SerializeField] private float tiempoMaximoEsperaSupabase = 5f;

    private IEnumerator Start()
    {


        if (panelManager == null)
            panelManager = GetComponent<MiCuentaPanelManager>();

        if (panelManager != null)
            panelManager.MostrarCargando();

        if (textoCargando != null)
            textoCargando.text = "Revisando sesión...";

        float tiempoEsperado = 0f;

        while (
            (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
            && tiempoEsperado < tiempoMaximoEsperaSupabase
        )
        {
            tiempoEsperado += Time.deltaTime;
            yield return null;
        }

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            Debug.LogError("SupabaseManager no está disponible en Mi_Cuenta.");

            if (textoCargando != null)
                textoCargando.text = "No se pudo conectar con Supabase.";

            yield break;
        }

        var client = SupabaseManager.Instance.Client;
        var session = client.Auth.CurrentSession;

        if (session != null)
        {
            Debug.Log("Sesión activa detectada. Verificando jugador...");

            if (dataManager == null)
            {
                Debug.LogError("MiCuentaDataManager no está asignado.");
                panelManager.MostrarLogin();
                yield break;
            }

            bool jugadorExiste = false;

            Task<bool> verificarJugadorTask = dataManager.ExisteJugadorActualAsync();

            while (!verificarJugadorTask.IsCompleted)
                yield return null;

            if (verificarJugadorTask.IsFaulted)
            {
                Debug.LogError("Error al verificar jugador: " + verificarJugadorTask.Exception);
                jugadorExiste = false;
            }
            else
            {
                jugadorExiste = verificarJugadorTask.Result;
            }

            if (!jugadorExiste)
            {
                Debug.LogWarning("Hay sesión local, pero el jugador ya no existe. Cerrando sesión local.");

                var signOutTask = client.Auth.SignOut();

                while (!signOutTask.IsCompleted)
                    yield return null;

                RegistroUsuario.CorreoPendiente = "";
                RegistroUsuario.NicknamePendiente = "";

                if (EstadoJugadorLocal.InvitadoActivo)
                    panelManager.MostrarInvitado();
                else
                    panelManager.MostrarLogin();
                yield break;
            }

            yield return dataManager.CargarDatosCuentaAsync().AsIEnumerator();

            panelManager.MostrarCuenta();
        }
        else
        {
            Debug.Log("No hay sesión activa.");

            bool invitadoActivo = EstadoJugadorLocal.InvitadoActivo;


            if (invitadoActivo)
                panelManager.MostrarInvitado();
            else
                panelManager.MostrarLogin();
        }
    }
}