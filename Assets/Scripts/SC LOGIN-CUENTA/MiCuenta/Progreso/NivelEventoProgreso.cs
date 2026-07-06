using UnityEngine;

public class NivelEventoProgreso : MonoBehaviour
{
    public void RegistrarMoneda()
    {
        if (NivelRuntimeManager.Instance == null)
        {
            Debug.LogWarning("No existe NivelRuntimeManager en la escena.");
            return;
        }

        NivelRuntimeManager.Instance.RegistrarMoneda();
    }

    public void RegistrarEnemigoEliminado()
    {
        if (NivelRuntimeManager.Instance == null)
        {
            Debug.LogWarning("No existe NivelRuntimeManager en la escena.");
            return;
        }

        NivelRuntimeManager.Instance.RegistrarEnemigoEliminado();
    }

    public void RegistrarEnemigo()
    {
        RegistrarEnemigoEliminado();
    }

    public void RegistrarJefeEliminado()
    {
        if (NivelRuntimeManager.Instance == null)
        {
            Debug.LogWarning("No existe NivelRuntimeManager en la escena.");
            return;
        }

        NivelRuntimeManager.Instance.RegistrarJefeEliminado();
    }

    public void RegistrarJefe()
    {
        RegistrarJefeEliminado();
    }

    public void RegistrarVidaPerdida()
    {
        if (NivelRuntimeManager.Instance == null)
        {
            Debug.LogWarning("No existe NivelRuntimeManager en la escena.");
            return;
        }

        NivelRuntimeManager.Instance.RegistrarVidaPerdida();
    }

    public void PerderVida()
    {
        RegistrarVidaPerdida();
    }

    public void CompletarNivel()
    {
        if (NivelRuntimeManager.Instance == null)
        {
            Debug.LogWarning("No existe NivelRuntimeManager en la escena.");
            return;
        }

        NivelRuntimeManager.Instance.CompletarNivel();
    }

    public void PerderNivel()
    {
        if (NivelRuntimeManager.Instance == null)
        {
            Debug.LogWarning("No existe NivelRuntimeManager en la escena.");
            return;
        }

        NivelRuntimeManager.Instance.PerderNivel();
    }
}
