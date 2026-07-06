using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class SelectorNivelesManager : MonoBehaviour
{
    [Header("Nodos del selector")]
    [SerializeField] private SelectorNivelNodo[] nodos;

    [Header("Configuracion de Datos")]
    [SerializeField] private bool desbloquearPrimerNivelSiNoHaySesion = true;

    [Header("Navegación y Seguimiento")]
    [SerializeField] private Transform camaraPrincipal;       
    [SerializeField] private Transform objetivoPlayer; // Arrastra tu GameObject 'player' aquí
    [SerializeField] private float velocidadCamara = 6f;       
    [SerializeField] public float distanciaEntreMundos = 26.1f; 
    [SerializeField] private int totalSecciones = 4;          

    [Header("Límites de la Cámara")]
    [SerializeField] private float minX = 0f;          // Límite izquierdo (Mundo 1)
    [SerializeField] private float maxX = 78.3f;       // Límite derecho (Mundo 4 -> 26.1 * 3)

    private int seccionActual = 0;

    private async void Start()
    {
        if (camaraPrincipal == null && Camera.main != null)
            camaraPrincipal = Camera.main.transform;

        // Si no se asignó en el inspector, buscamos al jugador automáticamente
        if (objetivoPlayer == null)
        {
            GameObject jugador = GameObject.FindWithTag("Player");
            if (jugador != null) objetivoPlayer = jugador.transform;
        }

        // Carga los datos y posiciona la cámara inicialmente según el progreso de Supabase
        await CargarEstadosNiveles();
    }

    private void Update()
    {
        // La cámara sigue de manera orgánica la posición X del personaje principal
        if (camaraPrincipal != null && objetivoPlayer != null)
        {
            // Limitamos el destino para que la cámara no muestre zonas vacías fuera del mapa
            float destinoX = Mathf.Clamp(objetivoPlayer.position.x, minX, maxX);
            
            // Interpolación suave únicamente en el eje X
            float nuevoX = Mathf.Lerp(camaraPrincipal.position.x, destinoX, Time.deltaTime * velocidadCamara);
            camaraPrincipal.position = new Vector3(nuevoX, camaraPrincipal.position.y, camaraPrincipal.position.z);
        }
    }

    private void EnfocarUltimoMundoDesbloqueado(List<NivelSelectorData> niveles)
    {
        long maxMundo = 1;
        foreach (var nivel in niveles)
        {
            if (nivel.desbloqueado && nivel.id_mundo > maxMundo)
            {
                maxMundo = nivel.id_mundo;
            }
        }

        seccionActual = Mathf.Clamp((int)maxMundo - 1, 0, totalSecciones - 1);
        float destinoX = seccionActual * distanciaEntreMundos;
        
        // Teletransportación instantánea inicial del personaje y la cámara al cargar datos
        if (objetivoPlayer != null)
        {
            objetivoPlayer.position = new Vector3(destinoX, objetivoPlayer.position.y, objetivoPlayer.position.z);
        }

        if (camaraPrincipal != null)
        {
            camaraPrincipal.position = new Vector3(destinoX, camaraPrincipal.position.y, camaraPrincipal.position.z);
        }
        
        Debug.Log($"Enfoque inicial completado. Ubicado en Mundo index: {seccionActual} (X: {destinoX})");
    }

    #region Lógica de Supabase (Preservada)
    [Serializable]
    private class NivelSelectorData
    {
        public long id_nivel;
        public long id_mundo;
        public string nombre_nivel;
        public string nombre_mundo;
        public bool desbloqueado;
        public bool completado;
        public int mejor_puntaje;
        public string ultimo_jugado_en;
    }

    [Serializable]
    private class NivelSelectorDataList
    {
        public List<NivelSelectorData> items;
    }

    public async Task CargarEstadosNiveles()
    {
        if (nodos == null || nodos.Length == 0)
            nodos = FindObjectsByType<SelectorNivelNodo>(FindObjectsSortMode.None);

        BloquearTodosLosNiveles();

        if (SupabaseManager.Instance == null || SupabaseManager.Instance.Client == null)
        {
            Debug.LogWarning("Supabase no esta disponible. Solo se desbloqueara el primer nivel.");
            DesbloquearPrimerNivelLocal();
            return;
        }

        var client = SupabaseManager.Instance.Client;
        if (client.Auth.CurrentSession == null)
        {
            Debug.LogWarning("No hay sesion activa. Solo se desbloqueara el primer nivel.");
            DesbloquearPrimerNivelLocal();
            return;
        }

        try
        {
            var response = await client.Rpc("obtener_niveles_selector", new Dictionary<string, object>());
            if (response == null || string.IsNullOrWhiteSpace(response.Content))
            {
                Debug.LogWarning("No se recibio informacion de niveles.");
                DesbloquearPrimerNivelLocal();
                return;
            }

            string json = "{\"items\":" + response.Content.Trim() + "}";
            NivelSelectorDataList datos = JsonUtility.FromJson<NivelSelectorDataList>(json);

            if (datos == null || datos.items == null)
            {
                Debug.LogWarning("No se pudo leer la informacion del selector.");
                DesbloquearPrimerNivelLocal();
                return;
            }

            AplicarEstados(datos.items);
            EnfocarUltimoMundoDesbloqueado(datos.items);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al cargar estados del selector: " + ex.Message);
            DesbloquearPrimerNivelLocal();
        }
    }

    private void AplicarEstados(List<NivelSelectorData> niveles)
    {
        foreach (SelectorNivelNodo nodo in nodos)
        {
            if (nodo == null) continue;
            bool desbloqueado = false;
            foreach (NivelSelectorData nivel in niveles)
            {
                if (nivel.id_nivel == nodo.IdNivel)
                {
                    desbloqueado = nivel.desbloqueado;
                    break;
                }
            }
            nodo.AplicarEstado(desbloqueado);
        }
    }

    private void BloquearTodosLosNiveles()
    {
        foreach (SelectorNivelNodo nodo in nodos)
        {
            if (nodo != null) nodo.AplicarEstado(false);
        }
    }

    private void DesbloquearPrimerNivelLocal()
    {
        if (!desbloquearPrimerNivelSiNoHaySesion) return;
        foreach (SelectorNivelNodo nodo in nodos)
        {
            if (nodo == null) continue;
            nodo.AplicarEstado(nodo.IdNivel == 1);
        }
        
        float destinoX = seccionActual * distanciaEntreMundos;
        if (objetivoPlayer != null)
            objetivoPlayer.position = new Vector3(destinoX, objetivoPlayer.position.y, objetivoPlayer.position.z);

        if (camaraPrincipal != null)
            camaraPrincipal.position = new Vector3(destinoX, camaraPrincipal.position.y, camaraPrincipal.position.z);
    }
    #endregion
}