using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Lists assets under Assets/GameAssets and Assets/Prefabs that nothing uses:
//   used = dependency of the scene / Resources / settings / scripts-folder assets, or named in the generator scripts.
public static class FindUnused
{
    static string Norm(string p) { return p.Replace(Path.DirectorySeparatorChar, '/'); }

    public static string Run(string reportPath)
    {
        // text of the scripts that decide which assets get used
        var code = new StringBuilder();
        foreach (var f in Directory.GetFiles("Assets/Scripts", "*.cs")) code.Append(File.ReadAllText(f));
        foreach (var n in new[] { "BuildCity", "BuildTanks", "BuildUI", "SetupScene", "SetupRender" }) code.Append(File.ReadAllText("AgentScripts/" + n + ".cs"));
        string codeText = code.ToString();

        // roots that are always live
        var roots = new List<string> { "Assets/Scenes/Main.unity" };
        foreach (var g in AssetDatabase.FindAssets("", new[] { "Assets/Resources", "Assets/Settings", "Assets/Shaders", "Assets/Scripts" })) roots.Add(AssetDatabase.GUIDToAssetPath(g));
        foreach (var f in Directory.GetFiles("ProjectSettings", "*.asset")) roots.Add(Norm(f));
        var used = new HashSet<string>(AssetDatabase.GetDependencies(roots.Where(r => !AssetDatabase.IsValidFolder(r)).ToArray(), true));

        // candidates
        var cands = new List<string>();
        foreach (var g in AssetDatabase.FindAssets("", new[] { "Assets/GameAssets", "Assets/Prefabs" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (AssetDatabase.IsValidFolder(p)) continue;
            string ext = Path.GetExtension(p).ToLower();
            if (ext == ".zip" || ext == ".unitypackage") continue;     // source archives: handled separately
            cands.Add(p);
        }

        // named in generator code -> live, plus everything they depend on
        var named = new List<string>();
        foreach (var p in cands)
        {
            string key = Path.GetFileNameWithoutExtension(p);
            string baseKey = key.EndsWith("_b") || key.EndsWith("_c") ? key.Substring(0, key.Length - 2) : key;
            string ext = Path.GetExtension(p).ToLower();
            bool model = ext == ".fbx" || ext == ".blend" || ext == ".png" || ext == ".ttf" || ext == ".prefab";
            if (model && (codeText.Contains("\"" + key) || codeText.Contains(key + ".") || codeText.Contains(baseKey))) named.Add(p);
        }
        foreach (var d in AssetDatabase.GetDependencies(named.ToArray(), true)) used.Add(d);
        foreach (var p in named) used.Add(p);

        var unused = cands.Where(p => !used.Contains(p)).OrderBy(p => p).ToList();
        long total = 0; var sb = new StringBuilder();
        var byFolder = new Dictionary<string, KeyValuePair<int, long>>();
        foreach (var p in unused)
        {
            long sz = new FileInfo(p).Length; total += sz;
            string[] parts = p.Split('/'); string folder = string.Join("/", parts.Take(Mathf.Min(parts.Length - 1, 4)).ToArray());
            KeyValuePair<int, long> v; byFolder.TryGetValue(folder, out v);
            byFolder[folder] = new KeyValuePair<int, long>(v.Key + 1, v.Value + sz);
            sb.AppendLine(sz + "\t" + p);
        }
        File.WriteAllText(reportPath, sb.ToString());
        var summary = new StringBuilder("candidates=" + cands.Count + " used=" + (cands.Count - unused.Count) + " UNUSED=" + unused.Count + " (" + (total / 1048576f).ToString("F1") + " MB)\n");
        foreach (var kv in byFolder.OrderByDescending(k => k.Value.Value))
            summary.AppendLine((kv.Value.Value / 1048576f).ToString("F1").PadLeft(7) + " MB  " + kv.Value.Key.ToString().PadLeft(4) + " files  " + kv.Key);
        return summary.ToString();
    }
}
