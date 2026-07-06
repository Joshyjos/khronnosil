    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine.SceneManagement;
    using UnityEngine;

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public HUD hud;
        
        public int PuntosTotales{ get; private set; }

        private int vidas = 4;

        private void Awake()
        {   
            if(Instance == null)
            {
            Instance = this;
            }
            else
            {
                Debug.Log("Mas de un GameManager en escena");
            }
        }

        public void SumarPuntos(int puntosASumar)
        {
            PuntosTotales += puntosASumar;
            hud.ActualizarPuntos(PuntosTotales);
        }

        public void PerderVida() {
            vidas -= 1;

            // Primero actualizamos el HUD para apagar el último corazón visual
            hud.DesactivarVida(vidas);

            if(vidas <= 0) // Usamos <= por seguridad
            {
                // --- CONEXIÓN CON TU GAMEOVERMANAGER ---
                // En vez de cargar la escena 7, ejecutamos tu panel de Game Over
                if (GameOverManager.Instance != null)
                {
                    GameOverManager.Instance.GameOver();
                }
                else
                {
                    Debug.LogWarning("¡Falta el GameOverManager en la escena actual!");
                }
                return; // Salimos de la función para que no intente ejecutar código extra
            }
        }

        public bool RecuperarVida() {
            if (vidas == 4)
            {
                return false;
            }

            hud.ActivarVida(vidas);
            vidas += 1;
            return true;
        }
    }