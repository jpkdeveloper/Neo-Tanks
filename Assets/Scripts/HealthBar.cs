using UnityEngine;

// Floating health bar: appears when its owner is damaged, fades out a few seconds later. Drawn on top of buildings.
[RequireComponent(typeof(Health))]
public class HealthBar : MonoBehaviour
{
    public Color fill = new Color(0.9f, 0.25f, 0.15f);
    public float width = 4f, height = 0.45f, showFor = 3f, heightAbove = 1.2f;

    Health health; Transform root, bg, bar;
    MeshRenderer bgR, barR; MaterialPropertyBlock mpb;
    static Mesh quad;
    static readonly int Col = Shader.PropertyToID("_BaseColor");
    float topY;

    void Start()
    {
        health = GetComponent<Health>();
        var lib = Resources.Load<FxLibrary>("FxLibrary");
        if (!lib || !lib.hudBar) { enabled = false; return; }
        if (!quad) quad = MakeQuad();
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        topY = b.max.y - transform.position.y + heightAbove;
        width = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 0.9f, 2.5f, 6f);

        root = new GameObject("HealthBar").transform;     // not parented: stays upright above the tank
        bg = Make("bg", lib.hudBar, out bgR); bar = Make("fill", lib.hudBar, out barR);
        mpb = new MaterialPropertyBlock();
        root.gameObject.SetActive(false);
    }

    Transform Make(string n, Material m, out MeshRenderer r)
    {
        var go = new GameObject(n); go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = quad;
        r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return go.transform;
    }

    static Mesh MakeQuad()
    {
        var m = new Mesh();
        m.vertices = new[] { new Vector3(0, -.5f, 0), new Vector3(1, -.5f, 0), new Vector3(0, .5f, 0), new Vector3(1, .5f, 0) };   // anchored at the left edge
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 }; m.RecalculateBounds(); m.RecalculateNormals();
        return m;
    }

    void LateUpdate()
    {
        if (!root) return;
        bool show = !health.IsDead && Time.time - health.LastHurtTime < showFor && health.current < health.max;
        if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        if (!show) return;
        var cam = Camera.main; if (!cam) return;
        root.position = transform.position + Vector3.up * topY;
        root.rotation = cam.transform.rotation;
        float f = Mathf.Clamp01(health.current / health.max);
        float fade = Mathf.Clamp01((showFor - (Time.time - health.LastHurtTime)) / 0.6f);
        bg.localPosition = new Vector3(-width / 2f - 0.08f, 0, 0.01f); bg.localScale = new Vector3(width + 0.16f, height + 0.16f, 1);
        bar.localPosition = new Vector3(-width / 2f, 0, 0); bar.localScale = new Vector3(Mathf.Max(0.001f, width * f), height, 1);
        mpb.SetColor(Col, new Color(0.05f, 0.05f, 0.05f, 0.75f * fade)); bgR.SetPropertyBlock(mpb);
        mpb.SetColor(Col, new Color(fill.r, fill.g, fill.b, fade)); barR.SetPropertyBlock(mpb);
    }

    void OnDestroy() { if (root) Destroy(root.gameObject); }
}
