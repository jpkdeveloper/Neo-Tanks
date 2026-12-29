using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Silhouette-through-walls (URP Render Objects + stencil), health-bar material, spawner schedule.
// unity command script run --file AgentScripts/SetupRender.cs --entry SetupRender.All
public static class SetupRender
{
    static Material Mat(string path, string shader, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find(shader);
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static RenderObjects Feature(string name, int layerMask, Material mat, int pass)
    {
        var f = ScriptableObject.CreateInstance<RenderObjects>();
        f.name = name;
        f.settings.passTag = name;
        f.settings.Event = UnityEngine.Rendering.Universal.RenderPassEvent.AfterRenderingOpaques;
        f.settings.filterSettings.RenderQueueType = RenderQueueType.Opaque;
        f.settings.filterSettings.LayerMask = layerMask;
        f.settings.filterSettings.PassNames = new string[0];
        f.settings.overrideMaterial = mat;
        f.settings.overrideMaterialPassIndex = pass;
        f.settings.overrideDepthState = false;
        return f;
    }

    public static string All()
    {
        System.IO.Directory.CreateDirectory("Assets/GameAssets/Materials");
        const string shaderSil = "NeoTanks/Silhouette";
        if (!Shader.Find(shaderSil) || !Shader.Find("NeoTanks/HudBar")) return "shaders not compiled yet";

        var silPlayer = Mat("Assets/GameAssets/Materials/SilPlayer.mat", shaderSil, new Color(0.55f, 1f, 0.35f, 0.9f));
        var silEnemy = Mat("Assets/GameAssets/Materials/SilEnemy.mat", shaderSil, new Color(1f, 0.45f, 0.2f, 0.9f));
        var hud = Mat("Assets/GameAssets/Materials/HudBar.mat", "NeoTanks/HudBar", Color.white);

        var lib = AssetDatabase.LoadAssetAtPath<FxLibrary>("Assets/Resources/FxLibrary.asset");
        lib.hudBar = hud; EditorUtility.SetDirty(lib);

        int both = (1 << ArenaBounds.PlayerLayer) | (1 << ArenaBounds.EnemyLayer);
        var log = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            bool inPackage = path.StartsWith("Packages/");
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            // remove any earlier copies
            foreach (var old in data.rendererFeatures.Where(x => x && x.name.StartsWith("NeoTanks")).ToList())
            {
                data.rendererFeatures.Remove(old); Object.DestroyImmediate(old, true);
            }
            data.rendererFeatures.RemoveAll(x => x == null);
            if (inPackage) { AssetDatabase.SaveAssetIfDirty(data); log.Add(path + " cleaned (package asset left untouched)"); continue; }
            var feats = new[]
            {
                Feature("NeoTanks_Mark", both, silPlayer, 0),
                Feature("NeoTanks_SilPlayer", 1 << ArenaBounds.PlayerLayer, silPlayer, 1),
                Feature("NeoTanks_SilEnemy", 1 << ArenaBounds.EnemyLayer, silEnemy, 1),
            };
            foreach (var f in feats) { AssetDatabase.AddObjectToAsset(f, data); data.rendererFeatures.Add(f); }
            data.SetDirty();
            EditorUtility.SetDirty(data);
            log.Add(path + " features=" + data.rendererFeatures.Count);
        }
        AssetDatabase.SaveAssets();

        // scene: spawner schedule, clean the camera
        EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
        var cam = Camera.main;
        int missing = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(cam.gameObject);
        var sp = Object.FindFirstObjectByType<EnemySpawner>();
        EnemySpawner.Entry E(string n, float unlock, float w) => new EnemySpawner.Entry { prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{n}.prefab"), unlockAt = unlock, weight = w };
        sp.entries = new[]
        {
            E("Enemy_Truck", 0, 0.6f), E("Enemy_LightTank", 0, 1.5f), E("Enemy_MRAP", 30, 0.6f),
            E("Enemy_APC", 70, 1f), E("Enemy_IFV", 110, 1f), E("Enemy_MBT", 160, 1.2f), E("Enemy_SPG", 260, 0.7f),
        };
        EditorUtility.SetDirty(sp);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return string.Join("; ", log) + $"; missingScriptsRemoved={missing}; spawnerEntries={sp.entries.Length}";
    }
}
