using UnityEngine;
using TMPro;

public class RankingItemUI : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private TMP_Text textoPosicion;
    [SerializeField] private TMP_Text textoNickname;
    [SerializeField] private TMP_Text textoPuntos;
    [SerializeField] private TMP_Text textoJefes;

    public void Configurar(int posicion, string nickname, string valorPrincipal, string valorSecundario)
    {
        if (textoPosicion != null)
            textoPosicion.text = posicion.ToString();

        if (textoNickname != null)
            textoNickname.text = nickname;

        if (textoPuntos != null)
            textoPuntos.text = valorPrincipal;

        if (textoJefes != null)
            textoJefes.text = valorSecundario;
    }
}