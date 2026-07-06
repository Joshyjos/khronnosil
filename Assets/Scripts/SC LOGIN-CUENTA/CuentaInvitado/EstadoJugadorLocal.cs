using UnityEngine;

public static class EstadoJugadorLocal
{
    private const string Key = "JugadorInvitadoActivo";

    public static bool InvitadoActivo
    {
        get { return PlayerPrefs.GetInt(Key, 0) == 1; }
        private set
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void ActivarInvitado()
    {
        InvitadoActivo = true;
    }

    public static void DesactivarInvitado()
    {
        InvitadoActivo = false;
    }
}
