using UnityEngine;

// Shot a few times -> shakes, then sinks into the ground as rubble and disappears.
public class Destructible : MonoBehaviour
{
    public float hp = 100f;
    public float sinkDepth = 0f;      // 0 = auto (building height)
    public float sinkTime = 2.5f;
    public bool sinking { get; private set; }

    float max, shake, sinkT, startY, depth, dustTimer;
    Bounds footprint;
    Vector3 basePos;
    Collider[] cols;

    // used by NavGrid: the solid footprint while standing, and an event when it stops being solid
    public static event System.Action<Destructible> Collapsed;
    public Bounds ColliderBounds { get; private set; }
    public bool HasColliders { get; private set; }

    void Awake()
    {
        max = hp; basePos = transform.position; cols = GetComponentsInChildren<Collider>();
        foreach (var c in cols)
        {
            if (!c) continue;
            if (!HasColliders) { ColliderBounds = c.bounds; HasColliders = true; }
            else { var b = ColliderBounds; b.Encapsulate(c.bounds); ColliderBounds = b; }
        }
    }

    public void Damage(float amt, Vector3 hitPoint)
    {
        if (sinking) return;
        hp -= amt;
        shake = 0.25f;
        Boom.Spawn(hitPoint, 1.2f);
        if (hp <= 0f) Collapse();
    }

    void Collapse()
    {
        sinking = true;
        foreach (var c in cols) if (c) c.enabled = false;   // tanks can drive over the rubble
        Collapsed?.Invoke(this);                              // open the footprint in the path grid
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        footprint = b;
        depth = sinkDepth > 0 ? sinkDepth : b.size.y + 0.5f;
        startY = basePos.y;
        for (int i = 0; i < 6; i++)
            Boom.Spawn(b.center + new Vector3(Random.Range(-b.extents.x, b.extents.x), Random.Range(0f, b.extents.y), Random.Range(-b.extents.z, b.extents.z)), Random.Range(3f, 6f));
    }

    void Update()
    {
        if (sinking)
        {
            sinkT += Time.deltaTime;
            dustTimer -= Time.deltaTime;
            if (dustTimer <= 0f)
            {
                dustTimer = 0.12f;
                var e = footprint.extents;
                Fx.Dust(new Vector3(footprint.center.x + Random.Range(-e.x, e.x), 1f, footprint.center.z + Random.Range(-e.z, e.z)), Mathf.Clamp(Mathf.Max(e.x, e.z), 4f, 10f));
            }
            float k = Mathf.Clamp01(sinkT / sinkTime);
            var p = basePos;
            p.y = startY - depth * k * k;
            p += new Vector3(Mathf.Sin(Time.time * 60f), 0, Mathf.Cos(Time.time * 47f)) * 0.15f * (1f - k);
            transform.position = p;
            transform.rotation = Quaternion.Euler(Mathf.Sin(sinkT * 3f) * 2f * (1f - k), transform.eulerAngles.y, 0);
            if (k >= 1f) Destroy(gameObject);
            return;
        }
        if (shake > 0)
        {
            shake -= Time.deltaTime;
            transform.position = basePos + Random.insideUnitSphere * 0.12f;
        }
        else transform.position = basePos;
    }
}
