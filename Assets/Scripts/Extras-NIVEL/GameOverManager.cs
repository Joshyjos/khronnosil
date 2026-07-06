using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;

    [Header("UI Componentes")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI GameOverText;
    public Button restartButton;
    public Button quitButton;

    private bool GameOverActive = false;

    [Header("Audio")]
    public AudioSource gameOverAudioSource;

    void Awake()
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

    void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        // Asignamos los listeners asegurando que no se dupliquen llamadas
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartGame);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(QuitGame);
        }

        if (gameOverAudioSource != null)
            gameOverAudioSource.ignoreListenerPause = true;
    }

    void Update()
    {
        // --- CORRECCIÓN CRÍTICA ---
        // Ahora el teclado solo responde si la pantalla de Game Over está activa
        if (GameOverActive)
        {
            if (Input.GetKeyDown(KeyCode.R))
                RestartGame();

            if (Input.GetKeyDown(KeyCode.Q))
                QuitGame();
        }
    }

    public void GameOver()
    {
        if (GameOverActive) return;
        GameOverActive = true;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            Time.timeScale = 0f; // Pausa el juego físico y mecánicas
        }

        if (GameOverText != null)
            GameOverText.text = "¡Game Over!";

        StartCoroutine(PlayMusicAfterDelay());
    }

    IEnumerator PlayMusicAfterDelay()
    {
        // Se mantiene Realtime porque el Time.timeScale está en 0
        yield return new WaitForSecondsRealtime(2.3f);
        if (gameOverAudioSource != null && GameOverActive)
        {
            gameOverAudioSource.Play();
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f; // Devuelve el tiempo a la normalidad

        // Si tu GameManager no es persistente (no tiene DontDestroyOnLoad), 
        // al recargar la escena las vidas volverán a 4 automáticamente.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f; // Devuelve el tiempo a la normalidad antes de cargar
        SceneManager.LoadScene("EscMenPrinc");
    }
}