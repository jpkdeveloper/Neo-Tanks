using System.Collections.Generic;
using UnityEngine;

// Lightweight pooled billboard-sprite effects built from the particle textures.
public static class Fx
{
    static FxLibrary lib;
    static Mesh quad;
    static Transform root;
    static readonly Stack<FxSprite> pool = new Stack<FxSprite>();
    public static int Active;
    const int MaxActive = 700;

    static bool Ready()
    {
        if (!lib) lib = Resources.Load<FxLibrary>("FxLibrary");
        if (!lib) return false;
        if (!quad) quad = MakeQuad();
        if (!root) root = new GameObject("__Fx").transform;
        return true;
    }

    static Mesh MakeQuad()
    {
        var m = new Mesh { name = "FxQuad" };
        m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateBounds(); m.RecalculateNormals();
        return m;
    }

    public static Material BallMaterial { get { return Ready() ? lib.ball : null; } }
    public static Material TrailMaterial { get { return Ready() ? lib.trail : null; } }

    static Material Pick(Material[] a) => a != null && a.Length > 0 ? a[Random.Range(0, a.Length)] : null;

    public static FxSprite Sprite(Material mat, Vector3 pos, float size0, float size1, float life, Color tint, Vector3 vel, float gravity = 0f, float spin = 0f, bool axisAligned = false, Vector3? axis = null, float fadeStart = 0.35f)
    {
        if (!mat || Active >= MaxActive) return null;
        FxSprite s = pool.Count > 0 ? pool.Pop() : FxSprite.Create(quad, root);
        s.Begin(mat, pos, size0, size1, life, tint, vel, gravity, spin, axisAligned, axis ?? Vector3.up, fadeStart);
        Active++;
        return s;
    }

    public static void Release(FxSprite s) { pool.Push(s); Active--; }

    // ---- public effects ----
    public static void Explosion(Vector3 pos, float size)
    {
        if (!Ready()) return;
        var hot = new Color(1f, 0.85f, 0.6f, 1f);
        Sprite(Pick(lib.explosions), pos, size * 0.5f, size * 2.4f, 0.55f, hot, Vector3.zero, 0, Random.Range(-40f, 40f), fadeStart: 0.25f);
        Sprite(Pick(lib.fire), pos + Vector3.up * size * 0.15f, size * 0.4f, size * 1.7f, 0.5f, new Color(1f, 0.6f, 0.25f, 1f), Vector3.up * size * 0.6f, 0, Random.Range(-60f, 60f), fadeStart: 0.2f);
        if (size > 1.2f) Sprite(Pick(lib.sparks), pos, size * 0.8f, size * 3.2f, 0.28f, new Color(1f, 0.9f, 0.6f, 1f), Vector3.zero, 0, 0, fadeStart: 0.1f);
        int puffs = Mathf.Clamp(Mathf.RoundToInt(1 + size * 0.9f), 1, 7);
        for (int i = 0; i < puffs; i++)
        {
            var off = new Vector3(Random.Range(-1f, 1f), Random.Range(0f, 0.6f), Random.Range(-1f, 1f)) * size * 0.35f;
            float g = Random.Range(0.12f, 0.3f);
            Sprite(Pick(lib.smoke), pos + off, size * 0.5f, size * Random.Range(1.4f, 2.4f), Random.Range(1.3f, 2.4f), new Color(g, g, g, 0.8f),
                   new Vector3(Random.Range(-.6f, .6f), Random.Range(1.2f, 3f), Random.Range(-.6f, .6f)), 0, Random.Range(-25f, 25f), fadeStart: 0.1f);
        }
        if (size > 1.5f)
            for (int i = 0; i < 3; i++)
                Sprite(Pick(lib.debris), pos, size * 0.35f, size * 0.3f, 0.9f, new Color(0.25f, 0.22f, 0.2f, 1f),
                       new Vector3(Random.Range(-6f, 6f), Random.Range(5f, 10f), Random.Range(-6f, 6f)), -22f, Random.Range(-500f, 500f), fadeStart: 0.5f);
    }

    public static void Muzzle(Vector3 pos, Vector3 dir, float size)
    {
        if (!Ready()) return;
        // flash textures point "up" with their base at the bottom edge: centre the quad half a length ahead of the barrel tip
        Sprite(Pick(lib.flashes), pos + dir * size * 0.55f, size, size * 1.25f, 0.07f, new Color(1f, 0.8f, 0.45f, 1f), Vector3.zero, 0, 0, true, dir, 0.3f);
        Sprite(Pick(lib.fire), pos + dir * size * 0.3f, size * 0.5f, size * 1.1f, 0.12f, new Color(1f, 0.7f, 0.3f, 1f), dir * 3f, 0, 0, false, null, 0.2f);
        float g = 0.5f;
        Sprite(Pick(lib.smoke), pos + dir * size * 0.5f, size * 0.4f, size * 1.4f, 0.8f, new Color(g, g, g, 0.35f), dir * 2f + Vector3.up * 0.8f, 0, Random.Range(-20f, 20f), fadeStart: 0.05f);
    }

    // Fiery-meteor flame around / behind a cannonball. Call every ~0.03 s while the shell flies.
    public static void ShellFlame(Vector3 pos, Vector3 dir, float scale, bool full, int tick)
    {
        if (!Ready()) return;
        // glow halo hugging the ball
        Sprite(Pick(lib.fire), pos, scale * 2.6f, scale * 2.1f, 0.06f, new Color(1f, 0.62f, 0.2f, 1f), Vector3.zero, 0, Random.Range(-90f, 90f), fadeStart: 0.2f);
        // flame tongue streaming back, shrinking
        Sprite(Pick(lib.fire), pos - dir * scale * 0.5f, scale * 1.7f, scale * 0.35f, 0.3f, new Color(1f, 0.45f, 0.1f, 1f), -dir * 5f + Random.insideUnitSphere * 0.8f, 0, Random.Range(-120f, 120f), fadeStart: 0.15f);
        if (!full) return;
        // white-hot core streak
        Sprite(Pick(lib.fire), pos - dir * scale * 0.2f, scale * 1.0f, scale * 0.25f, 0.16f, new Color(1f, 0.95f, 0.75f, 1f), -dir * 2f, 0, 0, fadeStart: 0.1f);
        if (tick % 2 == 0)
        {   // smoke wake
            float g = Random.Range(0.2f, 0.32f);
            Sprite(Pick(lib.smoke), pos - dir * scale * 0.8f, scale * 0.9f, scale * 2.6f, 0.9f, new Color(g, g, g, 0.4f), -dir * 1f + Vector3.up * 0.8f + Random.insideUnitSphere * 0.5f, 0, Random.Range(-30f, 30f), fadeStart: 0.1f);
        }
        if (tick % 3 == 0)
        {   // embers thrown off the ball
            var v = -dir * Random.Range(3f, 7f) + Random.insideUnitSphere * 3f;
            Sprite(Pick(lib.sparks), pos, scale * 0.7f, scale * 0.25f, 0.4f, new Color(1f, 0.7f, 0.25f, 1f), v, -4f, 0, fadeStart: 0.3f);
        }
    }

    // Building collapse dust: call repeatedly while a building sinks.
    public static void Dust(Vector3 pos, float size)
    {
        if (!Ready()) return;
        float g = Random.Range(0.45f, 0.6f);
        Sprite(Pick(lib.smoke), pos, size * 0.5f, size * Random.Range(1.3f, 2f), Random.Range(1.8f, 3f), new Color(g, g * 0.95f, g * 0.88f, 0.75f),
               new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.8f, 2.2f), Random.Range(-1.5f, 1.5f)), 0, Random.Range(-15f, 15f), fadeStart: 0.1f);
    }
}

public class FxSprite : MonoBehaviour
{
    MeshRenderer mr; MaterialPropertyBlock mpb;
    float age, life, s0, s1, spin, rot, gravity, fadeStart;
    Vector3 vel, axis; Color tint; bool axisAligned;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static Camera cam;

    public static FxSprite Create(Mesh quad, Transform parent)
    {
        var go = new GameObject("fx");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = quad;
        var r = go.AddComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        var s = go.AddComponent<FxSprite>();
        s.mr = r; s.mpb = new MaterialPropertyBlock();
        return s;
    }

    public void Begin(Material mat, Vector3 pos, float size0, float size1, float lifeTime, Color col, Vector3 velocity, float grav, float spinDeg, bool axisAl, Vector3 ax, float fade)
    {
        mr.sharedMaterial = mat;
        transform.position = pos; age = 0; life = lifeTime; s0 = size0; s1 = size1; tint = col; vel = velocity; gravity = grav;
        spin = spinDeg; rot = Random.Range(0f, 360f); axisAligned = axisAl; axis = ax.normalized; fadeStart = fade;
        gameObject.SetActive(true);
        Apply(0f);
    }

    void Apply(float k)
    {
        float a = k < fadeStart ? 1f : 1f - (k - fadeStart) / (1f - fadeStart);
        var c = tint; c.a = tint.a * Mathf.Clamp01(a);
        // additive materials ignore alpha for brightness, so scale rgb too
        c.r *= Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(a)) ; c.g *= Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(a)); c.b *= Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(a));
        mpb.SetColor(BaseColor, c);
        mr.SetPropertyBlock(mpb);
        transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, 1f - (1f - k) * (1f - k));
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        float k = age / life;
        if (k >= 1f) { gameObject.SetActive(false); Fx.Release(this); return; }
        vel.y += gravity * Time.deltaTime;
        transform.position += vel * Time.deltaTime;
        vel *= 1f - Mathf.Min(1f, 1.2f * Time.deltaTime);
        if (!cam) cam = Camera.main;
        rot += spin * Time.deltaTime;
        if (cam)
        {
            if (axisAligned) transform.rotation = Quaternion.LookRotation(cam.transform.forward, axis);
            else transform.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, rot);
        }
        Apply(k);
        if (axisAligned) transform.position += axis * 0f;
    }
}
