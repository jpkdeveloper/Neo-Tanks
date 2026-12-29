using System.Collections.Generic;
using UnityEngine;

// A gear dropped by a destroyed enemy. Bursts out, then is sucked into the player's tank when close.
public class GearPickup : MonoBehaviour
{
    public static readonly List<GearPickup> All = new List<GearPickup>();
    static Mesh gearMesh;

    Vector3 vel; float age, spinSpeed, bobPhase;
    const float Lifetime = 40f;

    public static void Drop(Vector3 pos, int count)
    {
        var lib = Resources.Load<FxLibrary>("FxLibrary");
        if (!lib || !lib.gear) return;
        if (!gearMesh) gearMesh = BuildMesh();
        count = Mathf.Min(count, Mathf.Max(0, 200 - All.Count));
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Gear");
            go.transform.position = pos + Vector3.up * 1.2f;
            go.transform.localScale = Vector3.one * 1.9f;
            go.AddComponent<MeshFilter>().sharedMesh = gearMesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = lib.gear;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = go.AddComponent<GearPickup>();
            float a = Random.value * Mathf.PI * 2f, s = Random.Range(2.5f, 6f);
            g.vel = new Vector3(Mathf.Cos(a) * s, Random.Range(3f, 6f), Mathf.Sin(a) * s);
            g.spinSpeed = Random.Range(180f, 360f) * (Random.value < .5f ? -1 : 1);
            g.bobPhase = Random.value * 6.28f;
        }
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        age += Time.deltaTime;
        transform.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
        var p = PlayerTank.Instance;
        bool dead = !p || p.Health.IsDead;
        float dist = dead ? 999f : Vector3.Distance(transform.position, p.transform.position + Vector3.up);

        if (!dead && (dist < p.magnet || pulled))
        {
            pulled = true;
            // accelerate towards the tank, faster the closer it gets
            Vector3 to = (p.transform.position + Vector3.up * 1.2f) - transform.position;
            float speed = 14f + 40f * (1f - Mathf.Clamp01(dist / Mathf.Max(1f, p.magnet)));
            transform.position += to.normalized * speed * Time.deltaTime;
            if (dist < 2.2f) { GameManager.Instance.AddGears(1); Destroy(gameObject); }
            return;
        }

        // pop out, fall, settle and bob just above the ground
        vel.y -= 22f * Time.deltaTime;
        var pos = transform.position + vel * Time.deltaTime;
        float rest = 0.9f + Mathf.Sin(Time.time * 3f + bobPhase) * 0.12f;
        if (pos.y < rest) { pos.y = rest; vel.y = Mathf.Abs(vel.y) * 0.35f; vel.x *= 0.7f; vel.z *= 0.7f; if (vel.y < 1f) vel.y = 0; }
        transform.position = pos;
        if (age > Lifetime) Destroy(gameObject);
    }

    bool pulled;

    // A real cog: toothed outline, flat faces, centre hole. Built as flat-shaded quads.
    static Mesh BuildMesh()
    {
        const int teeth = 10;
        const float rootR = 0.36f, outerR = 0.52f, holeR = 0.16f, half = 0.09f;
        int P = teeth * 4;
        var prof = new Vector2[P]; var ang = new float[P];
        float step = Mathf.PI * 2f / teeth;
        float[] offs = { 0.00f, 0.10f, 0.42f, 0.52f };   // root, outer, outer, root  (fraction of the tooth pitch)
        float[] rad = { rootR, outerR, outerR, rootR };
        for (int t = 0; t < teeth; t++)
            for (int k = 0; k < 4; k++)
            {
                float a = t * step + offs[k] * step;
                ang[t * 4 + k] = a; prof[t * 4 + k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad[k];
            }
        var verts = new List<Vector3>(); var tris = new List<int>(); var norms = new List<Vector3>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, want) < 0) { var t1 = b; b = d; d = t1; n = -n; }   // fix winding to face `want`
            int i0 = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int i = 0; i < 4; i++) norms.Add(n);
            tris.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
        }
        Vector3 P3(Vector2 v, float y) => new Vector3(v.x, y, v.y);
        for (int k = 0; k < P; k++)
        {
            int n = (k + 1) % P;
            Vector2 h0 = new Vector2(Mathf.Cos(ang[k]), Mathf.Sin(ang[k])) * holeR, h1 = new Vector2(Mathf.Cos(ang[n]), Mathf.Sin(ang[n])) * holeR;
            // faces
            Quad(P3(h0, half), P3(h1, half), P3(prof[n], half), P3(prof[k], half), Vector3.up);
            Quad(P3(h0, -half), P3(h1, -half), P3(prof[n], -half), P3(prof[k], -half), Vector3.down);
            // outer wall (tooth flanks and tips)
            var mid = (prof[k] + prof[n]) * 0.5f;
            Quad(P3(prof[k], half), P3(prof[n], half), P3(prof[n], -half), P3(prof[k], -half), P3(mid, 0).normalized);
            // hole wall faces the centre
            var hm = (h0 + h1) * 0.5f;
            Quad(P3(h0, half), P3(h1, half), P3(h1, -half), P3(h0, -half), -P3(hm, 0).normalized);
        }
        var m = new Mesh { name = "Gear" };
        m.SetVertices(verts); m.SetNormals(norms); m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }
}
