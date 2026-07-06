using UnityEngine;

public class ParallaxMovement : MonoBehaviour
{
    public enum ParallaxDirection { Horizontal, Vertical }
    
    [Header("Configuración de Dirección")]
    public ParallaxDirection direction = ParallaxDirection.Horizontal;

    [Range(0.01f, 1f)]
    public float parallaxSpeed = 0.1f;

    private Transform cam;
    private Vector3 camStartPos;
    
    private Material[] mat;
    private float[] backSpeed;
    private GameObject[] backgrounds;

    void Start()
    {
        cam = Camera.main.transform;
        camStartPos = cam.position;

        int backCount = transform.childCount;
        mat = new Material[backCount];
        backSpeed = new float[backCount];
        backgrounds = new GameObject[backCount];

        float farthestBack = 0.1f; 

        // Primer pase: Registrar fondos y encontrar la Z máxima
        for (int i = 0; i < backCount; i++)
        {
            backgrounds[i] = transform.GetChild(i).gameObject;
            Renderer rend = backgrounds[i].GetComponent<Renderer>();
            
            if (rend != null)
            {
                // Usamos rend.material (crea una instancia única para que no se interfieran)
                mat[i] = rend.material;
            }
            
            float distanceZ = Mathf.Abs(backgrounds[i].transform.localPosition.z);
            if (distanceZ > farthestBack)
            {
                farthestBack = distanceZ;
            }
        }

        // Segundo pase: Calcular velocidades correctas
        for (int i = 0; i < backCount; i++)
        {
            float distanceZ = Mathf.Abs(backgrounds[i].transform.localPosition.z);
            
            if (farthestBack > 0.1f)
            {
                // CORRECCIÓN: A mayor Z, menor velocidad. 
                // La capa más lejana tendrá velocidad cercana a 0 (casi estática).
                // La capa más cercana (Z cerca de 0) tendrá velocidad cercana a 1.
                backSpeed[i] = 1f - (distanceZ / farthestBack);
            }
            else
            {
                // Si todos están en Z = 0, se aplica el escalonado inverso
                backSpeed[i] = (float)(backCount - i) / backCount;
            }
        }
    }

    private void LateUpdate()
    {
        Vector3 targetPosition = transform.position;

        if (direction == ParallaxDirection.Horizontal)
        {
            float distanceX = cam.position.x - camStartPos.x;
            
            // El contenedor sigue a la cámara
            targetPosition.x = cam.position.x;
            transform.position = targetPosition;

            for (int i = 0; i < backgrounds.Length; i++)
            {
                if (mat[i] == null) continue;

                // Aplicamos el desfase corregido
                float offset = distanceX * (backSpeed[i] * parallaxSpeed);
                mat[i].mainTextureOffset = new Vector2(offset, 0);
            }
        }
        else
        {
            float distanceY = cam.position.y - camStartPos.y;
            
            // El contenedor sigue a la cámara
            targetPosition.y = cam.position.y;
            transform.position = targetPosition;

            for (int i = 0; i < backgrounds.Length; i++)
            {
                if (mat[i] == null) continue;

                float offset = distanceY * (backSpeed[i] * parallaxSpeed);
                mat[i].mainTextureOffset = new Vector2(0, offset);
            }
        }
    }
}