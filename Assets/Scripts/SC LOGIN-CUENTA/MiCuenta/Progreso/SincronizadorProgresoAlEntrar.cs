using UnityEngine;
using System.Collections;

public class SincronizadorProgresoAlEntrar : MonoBehaviour
{
    [SerializeField] private float esperaInicial = 1f;

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(esperaInicial);

        if (ProgresoNivelService.Instance == null)
        {
            Debug.LogWarning("No se encontró ProgresoNivelService para sincronizar al entrar.");
            yield break;
        }

        ProgresoNivelService.Instance.IntentarSincronizarPendientes();
    }
}