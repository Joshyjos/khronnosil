using UnityEngine;
using UnityEngine.UI;

public class ToggleAnimado : MonoBehaviour
{
    [Header("Referencias UI")]
    public RectTransform knob;
    public Toggle toggle;
    
    [Header("Configuración de Movimiento")]
    public float offPosX = -25f;
    public float onPosX = 25f;

    void Start()
    {
        // 1. CARGAR PREFERENCIA: Si no existe, por defecto es 1 (Activado)
        int pref = PlayerPrefs.GetInt("Vibracion", 1);
        bool estaActivado = (pref == 1);

        // 2. APLICAR ESTADO: Sincroniza el Toggle y el Knob sin disparar el sonido/vibración de golpe
        toggle.isOn = estaActivado;
        ActualizarPosicion(estaActivado);

        // 3. ESCUCHAR CAMBIOS: Se suscribe después de cargar el estado inicial
        toggle.onValueChanged.AddListener(OnToggleChanged);
    }

    void OnToggleChanged(bool valor)
    {
        ActualizarPosicion(valor);
        
        // Guardar la elección del usuario inmediatamente
        PlayerPrefs.SetInt("Vibracion", valor ? 1 : 0);
        PlayerPrefs.Save();

        if (valor) 
        {
            Debug.Log("Vibración Activada");
            // Ejecuta la vibración nativa (solo funciona en dispositivos móviles)
            #if !UNITY_EDITOR
                Handheld.Vibrate();
            #endif
        } 
        else 
        {
            Debug.Log("Vibración Desactivada");
        }
    }

    void ActualizarPosicion(bool isOn)
    {
        // Si quieres que el movimiento sea instantáneo
        float targetX = isOn ? onPosX : offPosX;
        knob.anchoredPosition = new Vector2(targetX, 0);
        
        /* TIP: Si quieres que el círculo "deslice" suavemente, 
        podrías usar LeanTween o Corrutinas aquí.
        */
    }
}