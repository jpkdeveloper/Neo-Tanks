using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Imports the particle textures, builds URP particle materials and the Resources/FxLibrary asset.
// unity command script run --file AgentScripts/ImportFx.cs --entry ImportFx.All
public static class ImportFx
{
    const string Dir = "Assets/GameAssets/Particles/";

    static Material[] Make(string folder, bool additive)
    {
        var list = new List<Material>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir + folder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = !additive;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 512;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            string mp = $"{Dir}Materials/{folder}_{System.IO.Path.GetFileNameWithoutExtension(path)}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1);                       // transparent
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_Cull", 0);                          // two-sided
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            if (additive)
            {
                m.SetFloat("_Blend", 2);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_BlendOp", (float)BlendOp.Add);
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                m.SetFloat("_Blend", 0);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            EditorUtility.SetDirty(m);
            list.Add(m);
        }
        return list.ToArray();
    }

    public static string All()
    {
        System.IO.Directory.CreateDirectory(Dir + "Materials");
        System.IO.Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();
        var lib = AssetDatabase.LoadAssetAtPath<FxLibrary>("Assets/Resources/FxLibrary.asset");
        if (!lib) { lib = ScriptableObject.CreateInstance<FxLibrary>(); AssetDatabase.CreateAsset(lib, "Assets/Resources/FxLibrary.asset"); }
        lib.explosions = Make("Explosions", true);     // opaque black backgrounds -> additive
        lib.fire = Make("Fire", true);
        lib.smoke = Make("Smoke", false);
        lib.flashes = Make("Flash", true);
        lib.sparks = Make("Sparks", true);
        lib.debris = Make("Debris", false);
        // untextured additive material for shell heads / trails
        string tp = Dir + "Materials/ShellTrail.mat";
        var tm = AssetDatabase.LoadAssetAtPath<Material>(tp);
        if (!tm) { tm = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(tm, tp); }
        tm.SetColor("_BaseColor", Color.white);
        tm.SetFloat("_Surface", 1); tm.SetFloat("_Blend", 0); tm.SetFloat("_ZWrite", 0); tm.SetFloat("_Cull", 0);
        tm.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); tm.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        tm.SetOverrideTag("RenderType", "Transparent"); tm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        tm.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(tm);
        lib.trail = tm;

        // red-hot iron cannonball
        string bp = Dir + "Materials/CannonBall.mat";
        var bm = AssetDatabase.LoadAssetAtPath<Material>(bp);
        if (!bm) { bm = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(bm, bp); }
        bm.SetColor("_BaseColor", new Color(0.1f, 0.1f, 0.11f)); bm.SetFloat("_Metallic", 0.85f); bm.SetFloat("_Smoothness", 0.6f);
        bm.EnableKeyword("_EMISSION"); bm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        bm.SetColor("_EmissionColor", new Color(1.6f, 0.4f, 0.05f));
        EditorUtility.SetDirty(bm); lib.ball = bm;

        // gold gear pickup
        string gp = Dir + "Materials/Gear.mat";
        var gm = AssetDatabase.LoadAssetAtPath<Material>(gp);
        if (!gm) { gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(gm, gp); }
        gm.SetColor("_BaseColor", new Color(1f, 0.82f, 0.08f)); gm.SetFloat("_Metallic", 0.25f); gm.SetFloat("_Smoothness", 0.55f);
        gm.EnableKeyword("_EMISSION"); gm.SetColor("_EmissionColor", new Color(0.9f, 0.55f, 0.02f));
        EditorUtility.SetDirty(gm); lib.gear = gm;
        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        return $"explosions={lib.explosions.Length} fire={lib.fire.Length} smoke={lib.smoke.Length} flashes={lib.flashes.Length} sparks={lib.sparks.Length} debris={lib.debris.Length}";
    }
}
