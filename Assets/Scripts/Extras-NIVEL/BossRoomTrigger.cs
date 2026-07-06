using System.Collections; // Necesario para usar Corrutinas (IEnumerator)
using UnityEngine;

public class BossRoomTrigger : MonoBehaviour
{
    public CameraController camaraControlador;

    [Header("Límites de la Arena del Jefe")]
    [Tooltip("El punto límite inferior-izquierdo que alcanzará la cámara.")]
    public Vector2 minValoresJefe;
    [Tooltip("El punto límite superior-derecho que alcanzará la cámara.")]
    public Vector2 maxValoresJefe;

    [Header("Configuración de Audio")]
    public AudioSource audioSourceNivel; // El AudioSource que está sonando actualmente en el nivel
    public AudioClip musicaJefe;         // El nuevo archivo de música para el jefe

    [Header("Spawners del Jefe")]
    [Tooltip("Arrastra aquí todos los spawners de la arena del jefe.")]
    public EnemySpawner[] spawnersJefe;  // Array para guardar tus spawners

    [Header("Bloqueo de Escape")]
    [Tooltip("El objeto con el colisionador sólido que bloqueará el paso (pared invisible o puerta).")]
    public GameObject paredBloqueo;     // Objeto de la pared sólida
    [Tooltip("Tiempo en segundos que tardará la pared en activarse tras entrar el jugador.")]
    public float tiempoRetrasoPared = 3.0f; // <--- NUEVO: Variable para ajustar el tiempo

    private void Start()
    {
        // Nos aseguramos de que la pared esté apagada al iniciar el nivel para poder entrar
        if (paredBloqueo != null)
        {
            paredBloqueo.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // 1. Bloqueamos la cámara dentro del recuadro asignado inmediatamente
            if (camaraControlador != null)
            {
                camaraControlador.BloquearEnAreaJefe(minValoresJefe, maxValoresJefe);
            }

            // 2. Cambiamos la música inmediatamente para crear tensión
            CambiarMusicaA_Jefe();

            // 3. Activar los spawners de enemigos inmediatamente
            ActivarSpawners();

            // 4. Iniciar el proceso de bloqueo con retraso
            if (paredBloqueo != null)
            {
                StartCoroutine(ActivarParedConRetraso()); // <--- NUEVO: Llamada a la corrutina
            }

            // Desactivamos el trigger para que no se repita todo el proceso mientras el jugador camina
            GetComponent<Collider2D>().enabled = false;
        }
    }

    private void CambiarMusicaA_Jefe()
    {
        if (audioSourceNivel != null && musicaJefe != null)
        {
            // Detenemos la música actual del nivel
            audioSourceNivel.Stop();

            // Asignamos la nueva canción del jefe al mismo AudioSource
            audioSourceNivel.clip = musicaJefe;

            // Nos aseguramos de que esté en Loop
            audioSourceNivel.loop = true;

            // ¡Que empiece el combate!
            audioSourceNivel.Play();
        }
    }

    // Método para encender todos los spawners agregados en la lista del Inspector
    private void ActivarSpawners()
    {
        // 1. Intenta activarlos desde la lista del Inspector
        if (spawnersJefe != null && spawnersJefe.Length > 0)
        {
            foreach (EnemySpawner spawner in spawnersJefe)
            {
                if (spawner != null) spawner.StartSpawning();
            }
        }

        // 2. ¡Doble seguridad! Si la lista falló, los busca y los activa a la fuerza
        EnemySpawner[] todosLosSpawners = FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None);
        foreach (EnemySpawner spawner in todosLosSpawners)
        {
            spawner.StartSpawning();
        }
    }

    // <--- NUEVO: Corrutina que espera y luego activa la pared
    private IEnumerator ActivarParedConRetraso()
    {
        // El script se "pausa" aquí durante los segundos indicados
        yield return new WaitForSeconds(tiempoRetrasoPared);

        // Pasado el tiempo, activamos el muro sólido
        if (paredBloqueo != null)
        {
            paredBloqueo.SetActive(true);
        }
    }
}