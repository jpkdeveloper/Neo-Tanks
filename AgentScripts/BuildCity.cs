using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Deterministic city, 1000 m square: 1) hand-authored road map, 2) buildings fitted along the street frontage (3 rows deep).
// Run:  unity command script run --file AgentScripts/BuildCity.cs --entry BuildCity.All --timeout 280
public static class BuildCity
{
    const string RoadDir = "Assets/GameAssets/CityKitRoads/Models/FBX format/";
    const string BldDir = "Assets/GameAssets/JapaneseTown/LowPolyJapaneseTownBuildings/models/";
    const float Tile = 10f;
    const int N = 101;               // 101 x 101 cells of 10 m => 1010 m square (edge of arena at +-505)
    const float Origin = -500f;      // centre of cell (0,0)
    const int D = 25;                // district size in cells (road arterials every 25 cells)

    // Road piece connectivity at yaw 0, measured from the mesh asphalt (bits: N=+Z 1, E=+X 2, S=-Z 4, W=-X 8).
    const int StraightBase = 2 | 8, BendBase = 1 | 2, TBase = 1 | 2 | 8, EndBase = 8;
    const string BendPiece = "road_bend", EndPiece = "road_end", CulDeSacPiece = "road_endRound";

    static readonly bool[,] Road = new bool[N, N];
    static readonly bool[,] Reserved = new bool[N, N];   // parks / plazas: no buildings
    static readonly bool[,] Plaza = new bool[N, N];
    static readonly HashSet<(int, int)> CulDeSac = new HashSet<(int, int)>();

    static readonly Dictionary<string, Vector3> Sz = new Dictionary<string, Vector3>
    {
        {"tb_mansion_5f_01", new Vector3(21.05f,12.25f,18.6f)}, {"tb_mansion_10f_01", new Vector3(27.05f,12.25f,33.1f)},
        {"tb_tower_mansion_24f_01", new Vector3(24f,24f,82f)}, {"tb_danchi_5f_01", new Vector3(40.62f,9.96f,17.3f)},
        {"tb_danchi_4f_01", new Vector3(27.12f,9.96f,14.5f)}, {"tb_wooden_apartment_2f_01", new Vector3(12.35f,9f,7.9f)},
        {"tb_pencil_building_6f_01", new Vector3(5.09f,13.35f,22f)}, {"tb_tenant_building_7f_01", new Vector3(8.09f,17.24f,25.8f)},
        {"tb_office_building_8f_01", new Vector3(16.12f,15.85f,33f)}, {"tb_shop_house_3f_01", new Vector3(7f,11.2f,12.1f)},
        {"tb_kanban_shop_2f_01", new Vector3(6.98f,11.3f,8.2f)}, {"tb_warehouse_workshop_01", new Vector3(12.88f,17.2f,8.4f)},
        {"tb_parking_garage_3f_01", new Vector3(16f,32.3f,12f)}, {"tb_house_tile_2f_01", new Vector3(10.2f,9.18f,10.5f)},
        {"tb_house_modern_2f_01", new Vector3(7.62f,10.46f,7f)},
    };
    static readonly HashSet<string> HasVariants = new HashSet<string>
    {
        "tb_mansion_5f_01","tb_mansion_10f_01","tb_danchi_5f_01","tb_wooden_apartment_2f_01","tb_pencil_building_6f_01",
        "tb_tenant_building_7f_01","tb_office_building_8f_01","tb_shop_house_3f_01","tb_kanban_shop_2f_01","tb_house_tile_2f_01","tb_house_modern_2f_01"
    };

    static readonly string[] Downtown = { "tb_tower_mansion_24f_01", "tb_office_building_8f_01", "tb_mansion_10f_01", "tb_tenant_building_7f_01", "tb_pencil_building_6f_01", "tb_office_building_8f_01", "tb_tenant_building_7f_01", "tb_pencil_building_6f_01" };
    static readonly string[] MidRise = { "tb_mansion_5f_01", "tb_shop_house_3f_01", "tb_kanban_shop_2f_01", "tb_danchi_4f_01", "tb_tenant_building_7f_01", "tb_wooden_apartment_2f_01", "tb_mansion_5f_01", "tb_shop_house_3f_01", "tb_pencil_building_6f_01", "tb_kanban_shop_2f_01", "tb_danchi_5f_01" };
    static readonly string[] LowRise = { "tb_house_tile_2f_01", "tb_house_modern_2f_01", "tb_wooden_apartment_2f_01", "tb_house_tile_2f_01", "tb_house_modern_2f_01", "tb_shop_house_3f_01", "tb_kanban_shop_2f_01" };
    static readonly string[] Industrial = { "tb_warehouse_workshop_01", "tb_warehouse_workshop_01", "tb_parking_garage_3f_01", "tb_warehouse_workshop_01" };

    static float CX(int i) => Origin + i * Tile;

    // ---------------- road map ----------------
    static void H(int z, int x0, int x1) { for (int x = Mathf.Max(0, x0); x <= Mathf.Min(N - 1, x1); x++) Road[x, z] = true; }
    static void V(int x, int z0, int z1) { for (int z = Mathf.Max(0, z0); z <= Mathf.Min(N - 1, z1); z++) Road[x, z] = true; }

    static void Roundabout(int cx, int cz)
    {
        for (int x = cx - 1; x <= cx + 1; x++) for (int z = cz - 1; z <= cz + 1; z++) Road[x, z] = true;
        Road[cx, cz] = false; Reserved[cx, cz] = true; Plaza[cx, cz] = true;
    }

    static void Tooth(int x, int zFrom, int zTo)   // cul-de-sac street: runs from zFrom to zTo, rounded end at zTo
    {
        V(x, Mathf.Min(zFrom, zTo), Mathf.Max(zFrom, zTo));
        CulDeSac.Add((x, zTo));
    }

    // Irregular district bounds (arterials are NOT evenly spaced) -> districts of different sizes.
    static readonly int[] XB = { 0, 21, 50, 76, 100 };
    static readonly int[] ZB = { 0, 27, 50, 72, 100 };

    // Street pattern for one district [ox..ox+w] x [oz..oz+h]; line positions are fractions of the district size.
    static void Template(int t, int ox, int oz, int w, int h)
    {
        int X(float f) => ox + Mathf.RoundToInt(f * w);
        int Z(float f) => oz + Mathf.RoundToInt(f * h);
        int ex = ox + w, ez = oz + h;
        switch (t)
        {
            case 0: // three-way grid with offset cross streets
                V(X(.33f), oz, ez); V(X(.68f), oz, ez); H(Z(.5f), ox, ex); H(Z(.22f), ox, X(.68f)); H(Z(.8f), X(.33f), ex); break;
            case 1: // street with a jog (offset intersection) + side streets
                V(X(.3f), oz, Z(.5f)); H(Z(.5f), X(.3f), X(.42f)); V(X(.42f), Z(.5f), ez);
                V(X(.75f), oz, ez); H(Z(.25f), ox, X(.75f)); H(Z(.78f), X(.42f), ex); break;
            case 2: // staggered grid: offset cross streets + a roundabout
                V(X(.25f), oz, ez); V(X(.62f), oz, Z(.55f)); V(X(.8f), Z(.55f), ez); H(Z(.55f), X(.25f), X(.8f));
                H(Z(.2f), ox, X(.62f)); H(Z(.8f), X(.25f), ex); Roundabout(X(.62f), Z(.2f)); break;
            case 3: // loop road with spokes
                V(ox + 6, oz + 6, ez - 6); V(ex - 6, oz + 6, ez - 6); H(oz + 6, ox + 6, ex - 6); H(ez - 6, ox + 6, ex - 6);
                V(X(.5f), oz, oz + 6); V(X(.5f), ez - 6, ez); H(Z(.5f), ox, ox + 6); H(Z(.5f), ex - 6, ex);
                V(X(.5f), oz + 6, ez - 6); H(Z(.5f), ox + 6, ex - 6); Roundabout(X(.5f), Z(.5f)); break;
            case 4: // comb of cul-de-sacs off a collector street
                H(Z(.5f), ox, ex);
                foreach (var f in new[] { .2f, .4f, .6f, .8f }) Tooth(X(f), Z(.5f), Z(.88f));
                foreach (var f in new[] { .1f, .3f, .5f, .7f, .9f }) Tooth(X(f), Z(.5f), Z(.12f)); break;
            case 5: // tight downtown grid + roundabout
                V(X(.22f), oz, ez); V(X(.5f), oz, ez); V(X(.78f), oz, ez); H(Z(.22f), ox, ex); H(Z(.5f), ox, ex); H(Z(.78f), ox, ex);
                Roundabout(X(.5f), Z(.5f)); break;
            default: // roundabout hub: four spokes, an inner ring street and outer side streets
            {
                int cx = X(.5f), cz = Z(.5f);
                V(cx, oz, ez); H(cz, ox, ex);
                Roundabout(cx, cz);
                V(cx - 9, cz - 9, cz + 9); V(cx + 9, cz - 9, cz + 9); H(cz - 9, cx - 9, cx + 9); H(cz + 9, cx - 9, cx + 9);   // ring street
                V(X(.15f), oz, ez); V(X(.85f), oz, ez); H(Z(.15f), ox, ex); H(Z(.85f), ox, ex);
                break;
            }
        }
    }

    // template per district [dx, dz]  (central four are downtown: tight grid / radial)
    static readonly int[,] Pattern =
    {   //  dz=0 .. 3
        { 4, 2, 0, 3 },   // dx=0
        { 1, 5, 6, 2 },   // dx=1
        { 3, 6, 5, 0 },   // dx=2
        { 2, 3, 4, 1 },   // dx=3
    };

    static void DrawMap()
    {
        System.Array.Clear(Road, 0, Road.Length); System.Array.Clear(Reserved, 0, Reserved.Length); System.Array.Clear(Plaza, 0, Plaza.Length); CulDeSac.Clear();
        // ring road + irregularly spaced arterials
        H(0, 0, N - 1); H(N - 1, 0, N - 1); V(0, 0, N - 1); V(N - 1, 0, N - 1);
        for (int k = 1; k <= 3; k++) { V(XB[k], 0, N - 1); H(ZB[k], 0, N - 1); }
        for (int dx = 0; dx < 4; dx++) for (int dz = 0; dz < 4; dz++)
            Template(Pattern[dx, dz], XB[dx], ZB[dz], XB[dx + 1] - XB[dx], ZB[dz + 1] - ZB[dz]);
        // roundabouts at selected arterial crossings
        Roundabout(XB[2], ZB[2]); Roundabout(XB[1], ZB[1]); Roundabout(XB[3], ZB[3]); Roundabout(XB[1], ZB[3]); Roundabout(XB[3], ZB[1]);
        // prune stubby dead ends (intentional cul-de-sacs are kept)
        bool again = true;
        while (again)
        {
            again = false;
            for (int i = 1; i < N - 1; i++)
                for (int j = 1; j < N - 1; j++)
                {
                    if (!Road[i, j] || CulDeSac.Contains((i, j))) continue;
                    int nb = (R(i, j + 1) ? 1 : 0) + (R(i + 1, j) ? 1 : 0) + (R(i, j - 1) ? 1 : 0) + (R(i - 1, j) ? 1 : 0);
                    if (nb <= 1) { Road[i, j] = false; again = true; }
                }
        }
        // report road "blobs" (2x2 solid road squares look wrong)
        int blobs = 0;
        for (int i = 0; i < N - 1; i++) for (int j = 0; j < N - 1; j++)
            if (Road[i, j] && Road[i + 1, j] && Road[i, j + 1] && Road[i + 1, j + 1] && !Reserved[i, j]) blobs++;
        Debug.Log("2x2 road blobs: " + blobs);
    }

    public static int All()
    {
        DrawMap();
        var lu = GameObject.Find("__Lineup"); if (lu) Object.DestroyImmediate(lu);
        EditorSceneManager.SaveOpenScenes();   // avoid a modal "save changes?" dialog
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
        var old = GameObject.Find("City"); if (old) Object.DestroyImmediate(old);
        var city = new GameObject("City");
        var roads = new GameObject("Roads").transform; roads.SetParent(city.transform);
        var bld = new GameObject("Buildings").transform; bld.SetParent(city.transform);
        var deco = new GameObject("Decor").transform; deco.SetParent(city.transform);

        int nRoad = BuildRoads(roads), nBld = BuildBuildings(bld);
        BuildDecor(deco);

        var oldG = GameObject.Find("Ground"); if (oldG) Object.DestroyImmediate(oldG);
        var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.name = "Ground"; g.transform.SetParent(city.transform);
        g.transform.position = new Vector3(0, -0.03f, 0); g.transform.localScale = new Vector3(160, 1, 160);   // 1600 m: arena + spawn margin
        g.GetComponent<Renderer>().sharedMaterial = Mat("Assets/GameAssets/GroundMat.mat", new Color(0.36f, 0.38f, 0.34f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"City built: {nRoad} road tiles, {nBld} buildings");
        return nRoad * 100000 + nBld;
    }

    static Material Mat(string path, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.color = c; EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Inst(string path, Transform parent)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!a) { Debug.LogError("Missing asset " + path); return null; }
        return (GameObject)PrefabUtility.InstantiatePrefab(a, parent);
    }

    // ---------------- roads ----------------
    static bool R(int i, int j) => i >= 0 && j >= 0 && i < N && j < N && Road[i, j];
    static int Rot(int mask, int q) { for (int k = 0; k < q; k++) mask = ((mask << 1) & 15) | (mask >> 3); return mask; }
    static int Bits(int m) { int c = 0; while (m != 0) { c += m & 1; m >>= 1; } return c; }

    static int BuildRoads(Transform parent)
    {
        int n = 0;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                if (!Road[i, j]) continue;
                int m = (R(i, j + 1) ? 1 : 0) | (R(i + 1, j) ? 2 : 0) | (R(i, j - 1) ? 4 : 0) | (R(i - 1, j) ? 8 : 0);
                string piece; int baseMask;
                switch (Bits(m))
                {
                    case 4: piece = "road_crossroad"; baseMask = 15; break;
                    case 3: piece = "road_intersection"; baseMask = TBase; break;
                    case 2:
                        if (m == 5 || m == 10) { piece = "road_straight"; baseMask = StraightBase; }
                        else { piece = BendPiece; baseMask = BendBase; }
                        break;
                    case 1: piece = CulDeSac.Contains((i, j)) ? CulDeSacPiece : EndPiece; baseMask = EndBase; break;
                    default: continue;
                }
                int q = 0; for (; q < 4; q++) if (Rot(baseMask, q) == m) break;
                if (q == 4) { Debug.LogWarning($"No rotation for {piece} mask {m} at {i},{j}"); q = 0; }
                var go = Inst(RoadDir + piece + ".fbx", parent);
                if (!go) continue;
                go.name = $"{piece}_{i}_{j}";
                go.transform.SetPositionAndRotation(new Vector3(CX(i), 0, CX(j)), Quaternion.Euler(0, q * 90f, 0));
                go.transform.localScale = Vector3.one * Tile;
                n++;
            }
        return n;
    }

    // ---------------- buildings ----------------
    struct Rc { public float x0, x1, z0, z1; }
    static readonly List<Rc> Placed = new List<Rc>();
    static int counter;
    static readonly float[] Gaps = { 4f, 7f, 5f, 9f, 6f, 8f };
    static readonly float[] RowSetback = { 4f, 30f };        // street setback of the frontage row / one sparser interior row
    const float Margin = 5f;                                 // min walkway between buildings

    static bool Blocked(Rc r)
    {
        int i0 = Mathf.FloorToInt((r.x0 - (Origin - 5f)) / Tile), i1 = Mathf.FloorToInt((r.x1 - 0.01f - (Origin - 5f)) / Tile);
        int j0 = Mathf.FloorToInt((r.z0 - (Origin - 5f)) / Tile), j1 = Mathf.FloorToInt((r.z1 - 0.01f - (Origin - 5f)) / Tile);
        for (int i = i0; i <= i1; i++)
            for (int j = j0; j <= j1; j++)
                if (i < 0 || j < 0 || i >= N || j >= N || Road[i, j] || Reserved[i, j]) return true;
        foreach (var p in Placed)
            if (r.x0 < p.x1 + Margin && r.x1 > p.x0 - Margin && r.z0 < p.z1 + Margin && r.z1 > p.z0 - Margin) return true;
        return false;
    }

    static string[] ZoneFor(float x, float z)
    {
        if (x < -200f && z < -200f) return Industrial;
        float d = Mathf.Sqrt(x * x + z * z);
        if (d < 130f) return Downtown;
        if (d < 300f) return MidRise;
        return LowRise;
    }

    static int BuildBuildings(Transform parent)
    {
        Placed.Clear(); counter = 0;
        int n = 0;
        // facing: 0 = road on the south side (-Z), 1 = north (+Z), 2 = west (-X), 3 = east (+X)
        for (int row = 0; row < RowSetback.Length; row++)
            for (int face = 0; face < 4; face++)
            {
                bool alongX = face < 2;
                for (int line = 0; line < N; line++)
                {
                    int run0 = -1;
                    for (int k = 0; k <= N; k++)
                    {
                        int i = alongX ? k : line, j = alongX ? line : k;
                        bool front = k < N && !Road[i, j] && !Reserved[i, j] && FrontIsRoad(i, j, face);
                        if (front && run0 < 0) run0 = k;
                        if (!front && run0 >= 0) { n += Pack(parent, face, line, run0, k - 1, RowSetback[row]); run0 = -1; }
                    }
                }
            }
        return n;
    }

    static bool FrontIsRoad(int i, int j, int face)
    {
        switch (face) { case 0: return R(i, j - 1); case 1: return R(i, j + 1); case 2: return R(i - 1, j); default: return R(i + 1, j); }
    }

    static int Pack(Transform parent, int face, int line, int k0, int k1, float setback)
    {
        bool alongX = face < 2;
        float start = Origin + k0 * Tile - 5f + 2f, end = Origin + (k1 + 1) * Tile - 5f - 1f;
        float roadEdge = Origin + line * Tile + (face == 0 || face == 2 ? -5f : 5f);
        float dir = (face == 0 || face == 2) ? 1f : -1f;           // inward direction
        float edge = roadEdge + dir * setback;
        float cursor = start; int count = 0;
        while (cursor < end - 4f)
        {
            var zone = ZoneFor(alongX ? cursor : edge, alongX ? edge : cursor);
            string chosen = null; Rc rc = default; Vector3 s = default;
            for (int t = 0; t < zone.Length && chosen == null; t++)
            {
                var nm = zone[(counter + t) % zone.Length];
                var sz = Sz[nm];
                if (cursor + sz.x > end) continue;
                Rc r;
                switch (face)
                {
                    case 0: r = new Rc { x0 = cursor, x1 = cursor + sz.x, z0 = edge, z1 = edge + sz.y }; break;
                    case 1: r = new Rc { x0 = cursor, x1 = cursor + sz.x, z0 = edge - sz.y, z1 = edge }; break;
                    case 2: r = new Rc { x0 = edge, x1 = edge + sz.y, z0 = cursor, z1 = cursor + sz.x }; break;
                    default: r = new Rc { x0 = edge - sz.y, x1 = edge, z0 = cursor, z1 = cursor + sz.x }; break;
                }
                if (Blocked(r)) continue;
                chosen = nm; rc = r; s = sz;
            }
            if (chosen == null) { cursor += 4f; continue; }
            counter++;
            string variant = HasVariants.Contains(chosen) ? new[] { "", "_b", "_c" }[(counter / 2) % 3] : "";
            Place(parent, chosen + variant, s, rc, face);
            Placed.Add(rc);
            cursor += s.x + Gaps[counter % Gaps.Length] * (setback > 10f ? 3f : 1f); count++;   // interior row: much sparser
        }
        return count;
    }

    static void Place(Transform parent, string name, Vector3 s, Rc rc, int face)
    {
        var go = Inst(BldDir + name + ".fbx", parent);
        if (!go) return;
        go.name = name;
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("UCX_")) t.gameObject.SetActive(false);   // pack's collision hulls
        // Unity imports these FBX mirrored: yaw 0 -> footprint x[-W,0] z[-D,0], front faces +Z.
        float yaw = face == 0 ? 180f : face == 1 ? 0f : face == 2 ? 270f : 90f;
        var q = Quaternion.Euler(0, yaw, 0);
        var a = q * new Vector3(-s.x, 0, -s.y); var b = q * Vector3.zero;
        float minx = Mathf.Min(a.x, b.x), minz = Mathf.Min(a.z, b.z);
        go.transform.SetPositionAndRotation(new Vector3(rc.x0 - minx, 0, rc.z0 - minz), q);
        // keep the skyline low so the top-down camera can see the player: squash tall buildings vertically
        float sy = s.z > 30f ? 0.55f : s.z > 16f ? 0.75f : 1f;
        go.transform.localScale = new Vector3(1f, sy, 1f);
        var bb = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) bb.Encapsulate(r.bounds);
        var col = go.AddComponent<BoxCollider>();
        col.center = go.transform.InverseTransformPoint(bb.center);
        bool swap = face >= 2;
        var size = swap ? new Vector3(bb.size.z, bb.size.y, bb.size.x) : bb.size;
        col.size = new Vector3(size.x, size.y / sy, size.z);
        go.AddComponent<Destructible>().hp = 80f + s.z * sy * 6f;
    }

    // ---------------- parks, plazas ----------------
    static void BuildDecor(Transform parent)
    {
        var grass = Mat("Assets/GameAssets/GrassMat.mat", new Color(0.30f, 0.50f, 0.25f));
        var stone = Mat("Assets/GameAssets/PlazaMat.mat", new Color(0.62f, 0.60f, 0.56f));
        // merge each reserved cell into a quad row to keep the object count down
        for (int j = 0; j < N; j++)
        {
            int i = 0;
            while (i < N)
            {
                if (!Reserved[i, j]) { i++; continue; }
                bool pl = Plaza[i, j]; int i1 = i;
                while (i1 + 1 < N && Reserved[i1 + 1, j] && Plaza[i1 + 1, j] == pl) i1++;
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
                q.name = (pl ? "Plaza_" : "Park_") + i + "_" + j; q.transform.SetParent(parent);
                float w = (i1 - i + 1) * Tile;
                q.transform.position = new Vector3((CX(i) + CX(i1)) / 2f, 0.02f, CX(j)); q.transform.localScale = new Vector3(w, 0.08f, Tile);
                q.GetComponent<Renderer>().sharedMaterial = pl ? stone : grass;
                Object.DestroyImmediate(q.GetComponent<Collider>());
                i = i1 + 1;
            }
        }
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                if (!Plaza[i, j]) continue;
                var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                m.name = "Monument"; m.transform.SetParent(parent);
                m.transform.position = new Vector3(CX(i), 4f, CX(j)); m.transform.localScale = new Vector3(2.4f, 4f, 2.4f);
                m.GetComponent<Renderer>().sharedMaterial = stone;
                m.AddComponent<Destructible>().hp = 150f;
            }
    }
}
