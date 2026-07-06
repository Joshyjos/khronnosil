using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PausarJuego : MonoBehaviour
{
    public GameObject menuPausa;
    public static bool juegoPausado = false;

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (juegoPausado)
            {
                Reanudar();
            }
            else
            {
                Pausar();
            }
        }
    }

    public void Reanudar()
    {
        menuPausa.SetActive(false);
        Time.timeScale = 1;
        juegoPausado = false;
    }

    public void Pausar()
    {
        menuPausa.SetActive(true);
        Time.timeScale = 0;
        juegoPausado = true;
    }

    public static void SetPause(bool estado)
    {
        if (estado)
        {
            Time.timeScale = 0;
            juegoPausado = true;
        }
        else
        {
            Time.timeScale = 1;
            juegoPausado = false;
        }
    }

    // --- NUEVA FUNCIÓN PARA REINICIAR ---
    public void ReiniciarNivel()
    {
        // Restablecemos el tiempo y el estado antes de cargar
        Time.timeScale = 1;
        juegoPausado = false;

        // Obtenemos el nombre de la escena activa y la volvemos a cargar
        string escenaActual = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(escenaActual);
    }
    public void irAlMenu()
    {
        Reanudar();
        SceneManager.LoadScene("Scenes/ESC PRINCIPALES/Selector2");
    }

    public void irAlSelector()
    {
        Reanudar();
        SceneManager.LoadScene("Scenes/ESC PRINCIPALES/Selector2");
    }
}