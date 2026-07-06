using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform objetivo;
    public float velocidadCamara = 0.125f;
    public Vector3 desplazamiento;

    public Vector2 minValores;
    public Vector2 maxValores;

    // --- Variables para el Bloqueo de Jefe ---
    private bool estaBloqueadaEnJefe = false;
    private Vector2 limitesOriginalesMin;
    private Vector2 limitesOriginalesMax;

    // --- Variables para el Shake ---
    private Vector3 shakeOffset = Vector3.zero;

    private void LateUpdate()
    {
        // 1. Calculamos la posición deseada
        Vector3 posicionDeseada = objetivo.position + desplazamiento;

        // 2. Aplicamos el Clamp
        float xLimitado = Mathf.Clamp(posicionDeseada.x, minValores.x, maxValores.x);
        float yLimitado = Mathf.Clamp(posicionDeseada.y, minValores.y, maxValores.y);

        // 3. Sumamos el shakeOffset a la posición limitada
        Vector3 posicionLimitada = new Vector3(xLimitado, yLimitado, posicionDeseada.z) + shakeOffset;

        // 4. Suavizamos
        Vector3 posicionSuavizada = Vector3.Lerp(transform.position, posicionLimitada, velocidadCamara);

        transform.position = posicionSuavizada;
    }

    // --- NUEVAS FUNCIONES PARA EL JEFE ---

    /// <summary>
    /// Delimita la cámara dentro de un rango específico para la arena del jefe.
    /// </summary>
    public void BloquearEnAreaJefe(Vector2 nuevosMinimos, Vector2 nuevosMaximos)
    {
        if (!estaBloqueadaEnJefe)
        {
            // Guardamos los límites actuales del nivel para no perderlos
            limitesOriginalesMin = minValores;
            limitesOriginalesMax = maxValores;
            estaBloqueadaEnJefe = true;
        }

        // Forzamos a que el rango del Clamp sea el recuadro de la arena del jefe
        minValores = nuevosMinimos;
        maxValores = nuevosMaximos;
    }

    /// <summary>
    /// Devuelve la cámara a su comportamiento normal de seguimiento en el nivel.
    /// </summary>
    public void DesbloquearCamara()
    {
        if (estaBloqueadaEnJefe)
        {
            // Restauramos los límites originales del nivel
            minValores = limitesOriginalesMin;
            maxValores = limitesOriginalesMax;
            estaBloqueadaEnJefe = false;
        }
    }

    // --- Función para el Shake de la Intro/Habilidades ---
    public void SacudirCamara(float duracion, float magnitud)
    {
        StartCoroutine(Shake(duracion, magnitud));
    }

    private IEnumerator Shake(float duracion, float magnitud)
    {
        float tiempoTranscurrido = 0f;

        while (tiempoTranscurrido < duracion)
        {
            float x = Random.Range(-1f, 1f) * magnitud;
            float y = Random.Range(-1f, 1f) * magnitud;

            shakeOffset = new Vector3(x, y, 0);

            tiempoTranscurrido += Time.deltaTime;
            yield return null;
        }

        shakeOffset = Vector3.zero;
    }
}