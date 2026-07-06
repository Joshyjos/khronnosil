using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NivelProgressSceneSetup
{
    private const string CanvasPrefabPath = "Assets/Prefabs/UI/Canvas_NivelUI.prefab";
    private const string DeadZonePrefabPath = "Assets/Prefabs/C\u00e1mara y agregados/DeadZone.prefab";

    private static readonly Dictionary<string, long> NivelIdsPorEscena = new Dictionary<string, long>
    {
        { "Assets/Scenes/ESC EGIPTO/1-1.unity", 1 },
        { "Assets/Scenes/ESC EGIPTO/1-2.unity", 2 },
        { "Assets/Scenes/ESC EGIPTO/1-3.unity", 3 },
        { "Assets/Scenes/ESC FABRICA/2-1.unity", 4 },
        { "Assets/Scenes/ESC FABRICA/2-2.unity", 5 },
        { "Assets/Scenes/ESC FABRICA/2-3.unity", 6 },
        { "Assets/Scenes/ESC FUTURO/3-1.unity", 7 },
        { "Assets/Scenes/ESC FUTURO/3-2.unity", 8 },
        { "Assets/Scenes/ESC FUTURO/3-3.unity", 9 },
    };

    [MenuItem("Khronnosil/Niveles/Preparar escena actual")]
    public static void PrepararEscenaActual()
    {
        Scene escena = SceneManager.GetActiveScene();

        if (!NivelIdsPorEscena.TryGetValue(escena.path, out long idNivel))
        {
            EditorUtility.DisplayDialog(
                "Escena no registrada",
                "No encontre un Id Nivel para esta escena. Agregala en NivelProgressSceneSetup.cs o preparala manualmente.",
                "OK"
            );
            return;
        }

        PrepararEscena(idNivel);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("Escena preparada: " + escena.path + " | Id Nivel: " + idNivel);
    }

    [MenuItem("Khronnosil/Niveles/Preparar escenas de progreso existentes")]
    public static void PrepararEscenasDeProgresoExistentes()
    {
        foreach (KeyValuePair<string, long> par in NivelIdsPorEscena)
        {
            SceneAsset escenaAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(par.Key);
            if (escenaAsset == null)
            {
                Debug.LogWarning("Escena no encontrada, se omite: " + par.Key);
                continue;
            }

            Scene escena = EditorSceneManager.OpenScene(par.Key, OpenSceneMode.Single);
            PrepararEscena(par.Value);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);

            Debug.Log("Escena preparada: " + par.Key + " | Id Nivel: " + par.Value);
        }
    }

    private static void PrepararEscena(long idNivel)
    {
        ResultadoNivelUI resultadoNivelUI = ObtenerOCrearCanvasResultado();
        NivelRuntimeManager runtimeManager = ObtenerOCrearComponente<NivelRuntimeManager>("NivelRuntimeManager");
        NivelEventoProgreso eventosNivel = ObtenerOCrearComponente<NivelEventoProgreso>("NivelEventoProgreso");

        AsignarReferencia(runtimeManager, "idNivel", idNivel);
        AsignarReferencia(runtimeManager, "resultadoNivelUI", resultadoNivelUI);

        MetaNivel metaNivel = ObtenerOCrearMetaNivel();
        AsignarReferencia(metaNivel, "eventosNivel", eventosNivel);

        foreach (DeadZone deadZone in Object.FindObjectsByType<DeadZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            AsignarReferencia(deadZone, "eventosNivel", eventosNivel);

        if (Object.FindFirstObjectByType<DeadZone>(FindObjectsInactive.Include) == null)
        {
            DeadZone deadZone = InstanciarDeadZonePrefab();
            if (deadZone != null)
                AsignarReferencia(deadZone, "eventosNivel", eventosNivel);
        }
    }

    private static ResultadoNivelUI ObtenerOCrearCanvasResultado()
    {
        ResultadoNivelUI resultadoNivelUI = BuscarResultadoNivelUIEnEscena();
        if (resultadoNivelUI != null)
            return resultadoNivelUI;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("No se encontro el prefab: " + CanvasPrefabPath);
            return null;
        }

        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instancia.name = "Canvas_NivelUI";
        return BuscarResultadoNivelUI(instancia);
    }

    private static ResultadoNivelUI BuscarResultadoNivelUIEnEscena()
    {
        ResultadoNivelUI respaldo = null;

        foreach (ResultadoNivelUI resultado in Object.FindObjectsByType<ResultadoNivelUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (respaldo == null)
                respaldo = resultado;

            if (TieneReferencia(resultado, "panelResultado"))
                return resultado;
        }

        return respaldo;
    }

    private static ResultadoNivelUI BuscarResultadoNivelUI(GameObject raiz)
    {
        ResultadoNivelUI respaldo = null;

        foreach (ResultadoNivelUI resultado in raiz.GetComponentsInChildren<ResultadoNivelUI>(true))
        {
            if (respaldo == null)
                respaldo = resultado;

            if (TieneReferencia(resultado, "panelResultado"))
                return resultado;
        }

        return respaldo;
    }

    private static T ObtenerOCrearComponente<T>(string nombreObjeto) where T : Component
    {
        T componente = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (componente != null)
            return componente;

        GameObject objeto = new GameObject(nombreObjeto);
        return objeto.AddComponent<T>();
    }

    private static MetaNivel ObtenerOCrearMetaNivel()
    {
        MetaNivel metaNivel = Object.FindFirstObjectByType<MetaNivel>(FindObjectsInactive.Include);
        if (metaNivel != null)
            return metaNivel;

        GameObject meta = new GameObject("Meta_Nivel");
        BoxCollider2D trigger = meta.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(2f, 3f);

        Debug.LogWarning("Se creo Meta_Nivel en (0,0). Muevela al final real del nivel.");
        return meta.AddComponent<MetaNivel>();
    }

    private static DeadZone InstanciarDeadZonePrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DeadZonePrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("No se encontro DeadZone prefab. Crea la zona de muerte manualmente.");
            return null;
        }

        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instancia.name = "DeadZone";
        Debug.LogWarning("Se creo DeadZone con la posicion del prefab. Ajustala al fondo real del nivel.");
        return instancia.GetComponent<DeadZone>();
    }

    private static void AsignarReferencia(Object objetivo, string propiedad, Object referencia)
    {
        if (objetivo == null)
            return;

        SerializedObject serializado = new SerializedObject(objetivo);
        SerializedProperty campo = serializado.FindProperty(propiedad);

        if (campo == null)
        {
            Debug.LogWarning("No se encontro la propiedad " + propiedad + " en " + objetivo.name);
            return;
        }

        campo.objectReferenceValue = referencia;
        serializado.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AsignarReferencia(Object objetivo, string propiedad, long valor)
    {
        if (objetivo == null)
            return;

        SerializedObject serializado = new SerializedObject(objetivo);
        SerializedProperty campo = serializado.FindProperty(propiedad);

        if (campo == null)
        {
            Debug.LogWarning("No se encontro la propiedad " + propiedad + " en " + objetivo.name);
            return;
        }

        campo.longValue = valor;
        serializado.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool TieneReferencia(Object objetivo, string propiedad)
    {
        SerializedObject serializado = new SerializedObject(objetivo);
        SerializedProperty campo = serializado.FindProperty(propiedad);
        return campo != null && campo.objectReferenceValue != null;
    }
}
