using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Sprite import settings + TextMeshPro font assets for the HUD.
// unity command script run --file AgentScripts/ImportUI.cs --entry ImportUI.All
public static class ImportUI
{
    const string Dir = "Assets/GameAssets/UI/";

    static void Sprite(string path, Vector4? border = null, int maxSize = 1024)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!ti) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.maxTextureSize = maxSize;
        ti.filterMode = FilterMode.Bilinear; ti.textureCompression = TextureImporterCompression.Uncompressed;
        var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteBorder = border ?? Vector4.zero;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
    }

    static TMP_FontAsset Font(string ttf, string outName)
    {
        string outPath = Dir + "Fonts/" + outName + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
        if (existing) return existing;
        System.IO.Directory.CreateDirectory(Dir + "Fonts");
        var font = AssetDatabase.LoadAssetAtPath<Font>(Dir + "FromPackage/" + ttf);
        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = outName;
        AssetDatabase.CreateAsset(fa, outPath);
        fa.material.name = outName + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
        foreach (var t in fa.atlasTextures) { t.name = outName + " Atlas"; AssetDatabase.AddObjectToAsset(t, fa); }
        // bake the printable ASCII range so nothing has to be generated at runtime
        var sb = new StringBuilder(); for (char c = ' '; c <= '~'; c++) sb.Append(c);
        fa.TryAddCharacters(sb.ToString(), out _);
        EditorUtility.SetDirty(fa);
        return fa;
    }

    public static string All()
    {
        string g = Dir + "GameUI/";
        foreach (var n in new[] { "bar_fill_shape", "bar_octagon_segments", "bar_hatched", "bar_frame", "bar_back", "bar_segments", "bar_fill", "corner_brackets", "panel_octagon_bar", "bar_hatch_frame" })
            Sprite(g + n + ".png");
        Sprite(g + "panel_square.png", new Vector4(70, 70, 70, 70));     // 9-sliced: stats panel stretches without distorting its border
        foreach (var n in new[] { "panel_card_a", "panel_card_b", "panel_card_c", "panel_card_d" }) Sprite(g + n + ".png");
        Sprite(g + "button_a.png"); Sprite(g + "button_b.png");
        Sprite(g + "banner.png", null, 2048);
        foreach (var f in System.IO.Directory.GetFiles(Dir + "FromPackage", "*.png")) Sprite(f.Replace('\\', '/'));
        var a = Font("Open_24_Display_St.ttf", "Open24 SDF");
        var b = Font("saxmono.ttf", "SaxMono SDF");
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return $"sprites ok; fonts: {a.name} ({a.characterTable.Count} chars), {b.name} ({b.characterTable.Count} chars)";
    }
}
