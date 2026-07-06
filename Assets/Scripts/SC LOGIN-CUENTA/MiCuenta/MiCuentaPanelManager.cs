using UnityEngine;

public class MiCuentaPanelManager : MonoBehaviour
{
    [Header("Paneles principales")]
    [SerializeField] private GameObject panelCargando;
    [SerializeField] private GameObject panelLogin;
    [SerializeField] private GameObject panelCuenta;
    [SerializeField] private GameObject panelInvitado;
    [SerializeField] private GameObject panelConfirmarBorrarCuenta;
    [SerializeField] private GameObject panelCodigoBorrarCuenta;
    [SerializeField] private GameObject panelCambiarPassword;
    [SerializeField] private GameObject panelRecuperarCorreo;
    [SerializeField] private GameObject panelRecuperarCodigo;
    [SerializeField] private GameObject panelRecuperarNuevaPassword;
    [SerializeField] private GameObject panelMensajeGeneral;
    [SerializeField] private MiCuentaLoginManager loginManager;
    [SerializeField] private MiCuentaRecoveryManager recoveryManager;
    [SerializeField] private MiCuentaPasswordManager passwordManager;

    private void Start()
    {
        MostrarCargando();
    }

    public void MostrarCargando()
    {
        MostrarSolo(panelCargando);
    }

    public void MostrarLogin()
    {
        if (loginManager != null)
            loginManager.LimpiarLogin();

        MostrarSolo(panelLogin);
    }
    public void VolverDesdeLogin()
    {
        if (EstadoJugadorLocal.InvitadoActivo)
        {
            MostrarInvitado();
        }
        else
        {
            MainMenuManager menuManager = FindFirstObjectByType<MainMenuManager>();

            if (menuManager != null)
                menuManager.OnPlayClickScene("EscMenPrinc");
            else
                Debug.LogError("No se encontró MainMenuManager para volver al menú.");
        }
    }

    public void MostrarCuenta()
    {
        MostrarSolo(panelCuenta);
    }
    public void MostrarInvitado()
    {
        MostrarSolo(panelInvitado);
    }

    public void MostrarConfirmarBorrarCuenta()
    {
        MostrarSolo(panelConfirmarBorrarCuenta);
    }

    public void MostrarCodigoBorrarCuenta()
    {
        MostrarSolo(panelCodigoBorrarCuenta);
    }

    public void MostrarCambiarPassword()
    {
        MostrarSolo(panelCambiarPassword);
    }

    public void MostrarRecuperarCorreo()
    {
        if (recoveryManager != null)
            recoveryManager.LimpiarRecuperacionVisual();

        MostrarSolo(panelRecuperarCorreo);
    }

    public void MostrarRecuperarCodigo()
    {
        MostrarSolo(panelRecuperarCodigo);
    }

    public void MostrarRecuperarNuevaPassword()
    {
        MostrarSolo(panelRecuperarNuevaPassword);
    }

    private void MostrarSolo(GameObject panelActivo)
    {
        GameObject[] paneles =
        {
            panelCargando,
            panelLogin,
            panelCuenta,
            panelInvitado,
            panelConfirmarBorrarCuenta,
            panelCodigoBorrarCuenta,
            panelCambiarPassword,
            panelRecuperarCorreo,
            panelRecuperarCodigo,
            panelRecuperarNuevaPassword,
            panelMensajeGeneral
        };

        foreach (GameObject panel in paneles)
        {
            if (panel != null)
                panel.SetActive(panel == panelActivo);
        }
    }
}