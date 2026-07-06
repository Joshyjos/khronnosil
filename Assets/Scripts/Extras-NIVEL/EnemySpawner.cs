using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Prefabs de Enemigos")]
    public GameObject[] enemyPrefabs;

    [Header("Configuración de Tiempo")]
    public float spawnInterval = 3f;
    public float startDelay = 1f;

    [Header("Límites del Spawner")]
    public bool isSpawning = true; // <--- FORZADO A TRUE POR DEFECTO
    public int maxEnemies = 50;

    private List<GameObject> spawnedEnemies = new List<GameObject>();

    // FORZAMOS A QUE INICIE EN CUANTO EL OBJETO EXISTA EN LA ESCENA
    // Comenta o borra esto para que no inicien solos:
    /*
    private void OnEnable() 
    {
        isSpawning = true;
        StartCoroutine(SpawnRoutine());
    }

    private void Start()
    {
        StopAllCoroutines();
        StartCoroutine(SpawnRoutine());
    }
    */
    public void StartSpawning()
    {
        isSpawning = true;
        StopAllCoroutines();
        StartCoroutine(SpawnRoutine());
    }

    public void StopSpawning()
    {
        isSpawning = false;
        StopAllCoroutines();
    }

    private IEnumerator SpawnRoutine()
    {
        yield return new WaitForSeconds(startDelay);

        while (isSpawning)
        {
            spawnedEnemies.RemoveAll(item => item == null);

            if (spawnedEnemies.Count < maxEnemies)
            {
                SpawnEnemy();
            }

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void SpawnEnemy()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0) return;

        int randomIndex = Random.Range(0, enemyPrefabs.Length);
        GameObject prefabToSpawn = enemyPrefabs[randomIndex];

        if (prefabToSpawn != null)
        {
            // Forzamos la Z a 0 para que no se pierdan en el eje de la cámara
            Vector3 spawnPosition = new Vector3(transform.position.x, transform.position.y, 0f);
            GameObject newEnemy = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
            spawnedEnemies.Add(newEnemy);
        }
    }
}