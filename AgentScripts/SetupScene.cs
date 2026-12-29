using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Creates Main.unity (if missing) and adds the gameplay objects. Order to rebuild the whole scene:
//   SetupScene.Create -> BuildCity.All -> SetupScene.All -> SetupRender.All -> BuildUI.All
public static class SetupScene
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static GameObject Prefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{n}.prefab");
    static void Remove(string n) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); }

    public static string Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };   // GameManager.Restart reloads by build index
        return "created " + ScenePath;
    }

    // neutral, softer lighting (the default new-scene sky tints everything blue)
    // add the path grid to an existing scene's Arena object
    public static string AddNav()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var arena = GameObject.Find("Arena");
        if (!arena.GetComponent<NavGrid>()) arena.AddComponent<NavGrid>();
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        return "NavGrid on " + arena.name;
    }

    public static string Lighting()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.51f, 0.52f);
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0.3f;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                l.color = new Color(1f, 0.96f, 0.9f); l.intensity = 0.92f;
                l.shadows = LightShadows.Soft; l.shadowStrength = 0.7f;
                l.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            }
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        return "lighting set";
    }

    public static string All()
    {
        EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (var n in new[] { "PlayerTank", "GameManager", "Arena", "Spawner" }) Remove(n);

        // camera
        var cam = Camera.main;
        if (!cam) { var cg = new GameObject("Main Camera") { tag = "MainCamera" }; cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
        if (!cam.GetComponent<CameraFollow>()) cam.gameObject.AddComponent<CameraFollow>();
        cam.transform.position = new Vector3(0, 60, -70); cam.transform.rotation = Quaternion.Euler(65, 0, 0);

        // player: south of the central roundabout, facing north along the main avenue
        var player = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("PlayerTank"));
        player.name = "PlayerTank";
        player.transform.position = new Vector3(0, 0.05f, -40f);
        player.transform.rotation = Quaternion.identity;

        new GameObject("GameManager").AddComponent<GameManager>();
        { var arena = new GameObject("Arena"); arena.AddComponent<ArenaBounds>(); arena.AddComponent<NavGrid>(); }
        new GameObject("Spawner").AddComponent<EnemySpawner>();   // enemy schedule is filled in by SetupRender.All

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "scene ready; camera=" + cam.name;
    }
}
