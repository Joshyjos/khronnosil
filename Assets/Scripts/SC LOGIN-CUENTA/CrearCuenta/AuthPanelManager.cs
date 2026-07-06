using UnityEngine;

public class AuthPanelManager : MonoBehaviour
{
    public static AuthPanelManager Instance;

    [Header("Paneles")]
    [SerializeField] private GameObject panelRegistro;
    [SerializeField] private GameObject panelVerificacion;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        MostrarRegistro();
    }

    public void MostrarRegistro()
    {
        if (panelRegistro != null)
            panelRegistro.SetActive(true);

        if (panelVerificacion != null)
            panelVerificacion.SetActive(false);
    }

    public void MostrarVerificacion()
    {
        if (panelRegistro != null)
            panelRegistro.SetActive(false);

        if (panelVerificacion != null)
            panelVerificacion.SetActive(true);
    }
}