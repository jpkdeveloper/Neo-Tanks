using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Builds the player + enemy vehicle prefabs from the Vanilla+ .blend models.
// Run:  unity command script run --file AgentScripts/BuildTanks.cs --entry BuildTanks.All
public static class BuildTanks
{
    const string Root = "Assets/GameAssets/Vanilla+/";
    const string Out = "Assets/Prefabs/";
    const float ModelScale = 0.6f;

    static readonly Color Green = new Color(0.27f, 0.36f, 0.20f);
    static readonly Color Tan = new Color(0.74f, 0.63f, 0.43f);

    class Def
    {
        public string name, blend;
        public string[] show;       // substrings (lowercase) of part names to keep (wheels/tracks are always kept)
        public string[] turret;     // substrings of parts that rotate with the turret
        public float hp, speed, turn, fireRate, damage;
        public bool player;
    }

    static readonly Def[] Defs =
    {
        new Def { name = "PlayerTank", blend = "MBT_Blue/MBT_Blue", show = new[] { "_hull", "_turret", "_gun", "mgturret" }, turret = new[] { "turret", "_gun" }, player = true, hp = 200 },
        new Def { name = "Enemy_MBT", blend = "MBT_Red/MBT_Red", show = new[] { "_hull", "_turret", "_gun", "rws" }, turret = new[] { "turret", "_gun", "rws" }, hp = 90, speed = 5f, turn = 80, fireRate = 0.35f, damage = 12 },
        new Def { name = "Enemy_LightTank", blend = "Lighttank_Red/lighttank_red", show = new[] { "lighttank_red" }, turret = new string[0], hp = 50, speed = 7.5f, turn = 110, fireRate = 0.5f, damage = 8 },
        new Def { name = "Enemy_APC", blend = "APC_Red/APC_Red", show = new[] { "hull", "turret" }, turret = new[] { "turret" }, hp = 70, speed = 6f, turn = 90, fireRate = 0.7f, damage = 6 },
        new Def { name = "Enemy_IFV", blend = "IFV_Red/ifv_red", show = new[] { "ifv_red", "turret", "gun", "atgm" }, turret = new[] { "turret", "gun", "atgm" }, hp = 70, speed = 6.5f, turn = 90, fireRate = 0.8f, damage = 6 },
        new Def { name = "Enemy_SPG", blend = "SPG_Red/spg_red", show = new[] { "hull", "turret" }, turret = new[] { "turret" }, hp = 60, speed = 4f, turn = 60, fireRate = 0.25f, damage = 18 },
        new Def { name = "Enemy_Truck", blend = "Truck_Red/truck_red", show = new[] { "truck_red", "glass_door", "glass_windshield" }, turret = new string[0], hp = 40, speed = 8f, turn = 90, fireRate = 0.0001f, damage = 0 },
        new Def { name = "Enemy_MRAP", blend = "MRAP_Red/mrap_red", show = new[] { "mrap_red", "cupola" }, turret = new string[0], hp = 55, speed = 7.5f, turn = 100, fireRate = 0.0001f, damage = 0 },
    };

    static bool Bad(string n) { n = n.ToLower(); return n.Contains("collider") || n.Contains("wreck") || n.Contains("spaa") || n.Contains("static") || n.Contains("broken") || n.StartsWith("bone") || n.Contains("armature"); }
    static bool Any(string n, string[] subs) { n = n.ToLower(); foreach (var s in subs) if (n.Contains(s)) return true; return false; }

    static readonly Dictionary<string, Material> TintCache = new Dictionary<string, Material>();

    static Material Tinted(Material src, Color c, string tag)
    {
        // many source materials share names across models ("Material.001"): key by the source asset's GUID
        string key = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src)).Substring(0, 8) + "_" + src.name.Replace(' ', '_') + "_" + tag;
        if (TintCache.TryGetValue(key, out var m) && m) return m;
        string path = $"{Out}Materials/{key}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing) { existing.SetColor("_BaseColor", c); TintCache[key] = existing; return existing; }
        var n = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        n.SetColor("_BaseColor", c); n.SetFloat("_Smoothness", 0.25f); n.SetFloat("_Metallic", 0f);
        System.IO.Directory.CreateDirectory("Assets/Prefabs/Materials");
        AssetDatabase.CreateAsset(n, path);
        TintCache[key] = n;
        return n;
    }

    public static string All()
    {
        System.IO.Directory.CreateDirectory("Assets/Prefabs/Materials");
        TintCache.Clear();
        var sb = new StringBuilder();
        foreach (var d in Defs)
        {
            try { sb.AppendLine(Build(d)); }
            catch (System.Exception e) { sb.AppendLine($"{d.name}: FAILED {e.Message}\n{e.StackTrace}"); }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    static string Build(Def d)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}{d.blend}.blend");
        if (!src) return d.name + ": missing model";
        var root = new GameObject(d.name);
        var model = (GameObject)Object.Instantiate(src, root.transform);
        model.name = "Model";
        model.transform.localScale = Vector3.one * ModelScale;

        // 1) keep only the wanted parts
        string pre = src.name.ToLower();
        var kept = new List<Renderer>();
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLower();
            bool wheel = n.Contains("wheel") || n.Contains("track") || n.Contains("tread");
            bool keep = !Bad(r.name) && (wheel || Any(n, d.show));
            r.gameObject.SetActive(keep);
            if (keep) kept.Add(r);
        }
        foreach (var t in model.GetComponentsInChildren<Transform>(true))   // bones / armatures
            if (t.name.ToLower().Contains("armature")) t.gameObject.SetActive(false);

        // 2) ground the model and measure it
        Bounds B(IEnumerable<Renderer> rs) { var e = rs.ToList(); var b = e[0].bounds; foreach (var r in e) b.Encapsulate(r.bounds); return b; }
        var bb = B(kept);
        model.transform.localPosition = new Vector3(-bb.center.x, -bb.min.y, -bb.center.z);
        bb = B(kept);

        // 3) tint: body = player green / enemy tan
        var tint = d.player ? Green : Tan;
        string tag = d.player ? "green" : "tan";
        foreach (var r in kept)
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i]) continue;
                var m = ms[i];
                string mn = m.name.ToLower();
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.gray;
                bool detail = mn.Contains("light") || mn.Contains("glass") || mn.Contains("reflector") || mn.Contains("mirror") || mn.Contains("tire") || mn.Contains("track") || mn.Contains("tread") || mn.Contains("metal");
                bool body = mn.StartsWith("primary") || mn.Contains("camo") || mn.StartsWith("body");
                bool team = mn.StartsWith("teamcolor");
                // enemy models are untextured flat colours: light-grey / white / red parts are the hull paint
                bool paint = !d.player && !detail && ((c.r > 0.6f && c.g > 0.6f && c.b > 0.6f) || (c.r > 0.55f && c.g < 0.3f && c.b < 0.15f));
                if (body || paint) ms[i] = Tinted(m, tint, tag);
                else if (team) ms[i] = Tinted(m, tint * 0.7f, tag);
                else if (m.shader.name != "Universal Render Pipeline/Lit") ms[i] = Tinted(m, c, "urp");   // Standard etc. would render magenta in URP
            }
            r.sharedMaterials = ms;
        }

        // 4) turret pivot
        var vis = root.AddComponent<TankVisual>();
        vis.hull = model.transform;
        var turretParts = kept.Where(r => d.turret.Length > 0 && Any(r.name, d.turret)).Select(r => r.transform).ToList();
        var pivot = new GameObject("TurretPivot").transform;
        pivot.SetParent(root.transform, false);
        Renderer mainTurret = kept.FirstOrDefault(r => r.name.ToLower().EndsWith("turret") && !r.name.ToLower().Contains("mg") && !r.name.ToLower().Contains("rws")) ?? kept.FirstOrDefault(r => r.name.ToLower().Contains("turret"));
        pivot.position = mainTurret ? new Vector3(mainTurret.bounds.center.x, mainTurret.bounds.center.y, mainTurret.bounds.center.z) : bb.center;
        pivot.rotation = Quaternion.identity;
        foreach (var t in turretParts) t.SetParent(pivot, true);
        vis.turret = pivot;

        // 5) muzzle = tip of the barrel (or front of the hull)
        var barrel = turretParts.Select(t => t.GetComponent<Renderer>()).Where(r => r).OrderByDescending(r => r.name.ToLower().Contains("barrel") ? 2 : r.name.ToLower().Contains("gun") ? 1 : 0).ThenByDescending(r => r.bounds.size.z).FirstOrDefault();
        var muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(pivot, true);
        muzzle.position = barrel ? new Vector3(barrel.bounds.center.x, barrel.bounds.center.y, barrel.bounds.max.z + 0.1f)
                                 : new Vector3(bb.center.x, bb.min.y + bb.size.y * 0.6f, bb.max.z);
        vis.muzzle = muzzle;

        // 6) physics + gameplay components
        var rb = root.AddComponent<Rigidbody>();
        rb.mass = d.player ? 40f : 20f; rb.useGravity = false; rb.linearDamping = 0f; rb.angularDamping = 5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0, bb.size.y * 0.5f, 0) + new Vector3(0, 0, 0);
        col.size = new Vector3(bb.size.x * 0.95f, bb.size.y, bb.size.z * 0.95f);
        var hp = root.AddComponent<Health>(); hp.max = d.hp; hp.current = d.hp;
        if (d.player) { root.tag = "Player"; root.AddComponent<PlayerTank>(); }
        else
        {
            var e = root.AddComponent<EnemyTank>();
            e.moveSpeed = d.speed; e.turnSpeed = d.turn; e.fireRate = d.fireRate; e.damage = d.damage;
            e.standoff = d.name == "Enemy_SPG" ? 25f : d.damage == 0 ? 0f : 12f;     // unarmed vehicles ram
            e.ramDamage = d.damage == 0 ? 20f : 10f;
        }

        var path = $"{Out}{d.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return $"{d.name}: ok size={bb.size.x:F1}x{bb.size.y:F1}x{bb.size.z:F1} parts={kept.Count} turretParts={turretParts.Count} barrel={(barrel ? barrel.name : "none")}";
    }
}
