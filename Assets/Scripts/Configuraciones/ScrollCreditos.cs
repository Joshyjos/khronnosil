using UnityEngine;

public class ScrollCreditos : MonoBehaviour
{
    [SerializeField] float velocidad = 40f;
    [SerializeField] float puntoFinalY = 1500f; // Ajusta según el largo de tu texto
    
    RectTransform rectTransform;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    void Update()
    {
        // Mueve el texto hacia arriba
        if (rectTransform.localPosition.y < puntoFinalY)
        {
            rectTransform.anchoredPosition += Vector2.up * velocidad * Time.deltaTime;
        }
    }
}