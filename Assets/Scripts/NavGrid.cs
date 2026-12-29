using UnityEngine;

// Flow-field pathfinding for the enemy tanks.
//  * A fine grid over the whole arena marks building footprints (padded by the tank radius) as blocked.
//  * Collapsed buildings are removed from the grid, so rubble opens new routes.
//  * Around the player, a small window is filled with "walking distance to the player" (Dijkstra, 8-neighbour).
//  * Enemies with a clear line to the player drive straight at it; otherwise they roll downhill along the field.
public class NavGrid : MonoBehaviour
{
    public static NavGrid Instance;

    public const float Cell = 1.5f;        // metres per cell
    public float inflate = 1.4f;           // pad building footprints by roughly the tank's half-width
    const int R = 60;                      // window radius in cells (~90 m)
    const int W = R * 2 + 1;
    public float recomputeEvery = 0.4f;

    int N; float origin;                   // grid origin (world, min corner)
    byte[] block;
    readonly float[] dist = new float[W * W];
    int wx0, wz0;                          // global cell of the window's min corner
    bool fieldValid; float timer;
    Vector3 playerPos;

    // binary heap
    int[] hCell = new int[W * W * 4]; float[] hKey = new float[W * W * 4]; int hSize;

    void Awake() { Instance = this; }

    void Start()
    {
        float half = ArenaBounds.Half + 10f;
        origin = -half; N = Mathf.CeilToInt(half * 2f / Cell);
        block = new byte[N * N];
        foreach (var d in FindObjectsByType<Destructible>(FindObjectsSortMode.None))
            if (d.HasColliders) Stamp(d.ColliderBounds, +1);
        Destructible.Collapsed += OnCollapsed;
    }

    void OnDestroy() { Destructible.Collapsed -= OnCollapsed; if (Instance == this) Instance = null; }

    void OnCollapsed(Destructible d) { if (d.HasColliders) { Stamp(d.ColliderBounds, -1); fieldValid = false; timer = 0f; } }

    void Stamp(Bounds b, int delta)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - inflate - origin) / Cell)), x1 = Mathf.Min(N - 1, Mathf.FloorToInt((b.max.x + inflate - origin) / Cell));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - inflate - origin) / Cell)), z1 = Mathf.Min(N - 1, Mathf.FloorToInt((b.max.z + inflate - origin) / Cell));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int i = x + z * N; int v = block[i] + delta;
                block[i] = (byte)Mathf.Clamp(v, 0, 255);
            }
    }

    int CellX(float wx) => Mathf.FloorToInt((wx - origin) / Cell);
    bool Blocked(int gx, int gz) => gx >= 0 && gz >= 0 && gx < N && gz < N && block[gx + gz * N] > 0;
    public bool BlockedAt(Vector3 p) => Blocked(CellX(p.x), CellX(p.z));

    void Update()
    {
        var p = PlayerTank.Instance;
        if (!p || p.Health.IsDead) return;
        playerPos = p.transform.position;
        timer -= Time.deltaTime;
        if (timer <= 0f) { timer = recomputeEvery; Compute(); }
    }

    // ---------- field ----------
    void Push(int cell, float key)
    {
        int i = hSize++; hCell[i] = cell; hKey[i] = key;
        while (i > 0) { int p = (i - 1) >> 1; if (hKey[p] <= hKey[i]) break; Swap(i, p); i = p; }
    }
    void Swap(int a, int b) { var c = hCell[a]; hCell[a] = hCell[b]; hCell[b] = c; var k = hKey[a]; hKey[a] = hKey[b]; hKey[b] = k; }
    int Pop(out float key)
    {
        int top = hCell[0]; key = hKey[0]; hSize--;
        if (hSize > 0)
        {
            hCell[0] = hCell[hSize]; hKey[0] = hKey[hSize];
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < hSize && hKey[l] < hKey[m]) m = l;
                if (r < hSize && hKey[r] < hKey[m]) m = r;
                if (m == i) break; Swap(i, m); i = m;
            }
        }
        return top;
    }

    static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

    void Compute()
    {
        int pcx = CellX(playerPos.x), pcz = CellX(playerPos.z);
        wx0 = pcx - R; wz0 = pcz - R;
        for (int i = 0; i < dist.Length; i++) dist[i] = float.PositiveInfinity;

        // start at the player's cell, or the nearest free cell if the tank is standing in a padded footprint
        int sx = pcx, sz = pcz;
        if (Blocked(sx, sz))
        {
            bool found = false;
            for (int rad = 1; rad <= 6 && !found; rad++)
                for (int dz = -rad; dz <= rad && !found; dz++)
                    for (int dx = -rad; dx <= rad && !found; dx++)
                        if (!Blocked(pcx + dx, pcz + dz)) { sx = pcx + dx; sz = pcz + dz; found = true; }
            if (!found) { fieldValid = false; return; }
        }
        hSize = 0;
        int start = (sx - wx0) + (sz - wz0) * W;
        dist[start] = 0f; Push(start, 0f);
        while (hSize > 0)
        {
            int c = Pop(out float d);
            if (d > dist[c]) continue;
            int cx = c % W, cz = c / W;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + DX[k], nz = cz + DZ[k];
                if (nx < 0 || nz < 0 || nx >= W || nz >= W) continue;
                if (Blocked(wx0 + nx, wz0 + nz)) continue;
                bool diag = k >= 4;
                if (diag && (Blocked(wx0 + cx + DX[k], wz0 + cz) || Blocked(wx0 + cx, wz0 + cz + DZ[k]))) continue;   // no corner cutting
                float nd = d + (diag ? 1.414f : 1f);
                int n = nx + nz * W;
                if (nd < dist[n]) { dist[n] = nd; if (hSize < hCell.Length - 1) Push(n, nd); }
            }
        }
        fieldValid = true;
    }

    // clear straight line between two points (sampled on the grid)?
    public bool LineClear(Vector3 a, Vector3 b)
    {
        float dx = b.x - a.x, dz = b.z - a.z; float len = Mathf.Sqrt(dx * dx + dz * dz);
        int steps = Mathf.Max(1, Mathf.CeilToInt(len / (Cell * 0.6f)));
        for (int i = 1; i < steps; i++)
        {
            float t = i / (float)steps;
            if (Blocked(CellX(a.x + dx * t), CellX(a.z + dz * t))) return false;
        }
        return true;
    }

    // Direction (flat, normalised) an enemy at `pos` should drive in. False = no field here, use direct steering.
    public bool TryGetDirection(Vector3 pos, out Vector3 dir)
    {
        dir = Vector3.zero;
        if (!fieldValid) return false;
        var to = playerPos - pos; to.y = 0;
        if (to.sqrMagnitude < 4f) return false;
        if (to.sqrMagnitude < 90f * 90f && LineClear(pos, playerPos)) { dir = to.normalized; return true; }

        int gx = CellX(pos.x), gz = CellX(pos.z);
        int lx = gx - wx0, lz = gz - wz0;
        if (lx < 1 || lz < 1 || lx >= W - 1 || lz >= W - 1) return false;       // outside the window
        int cur = lx + lz * W;
        if (float.IsInfinity(dist[cur]))
        {
            // standing in a padded footprint / unreachable: step to the best finite neighbour
            float bd = float.PositiveInfinity; int bn = -1;
            for (int k = 0; k < 8; k++) { int n = (lx + DX[k]) + (lz + DZ[k]) * W; if (dist[n] < bd) { bd = dist[n]; bn = n; } }
            if (bn < 0) return false; cur = bn;
        }
        // roll downhill a few cells so movement is smooth, not grid-aligned
        for (int step = 0; step < 4; step++)
        {
            float best = dist[cur]; int bestN = -1;
            int cx = cur % W, cz = cur / W;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + DX[k], nz = cz + DZ[k];
                if (nx < 0 || nz < 0 || nx >= W || nz >= W) continue;
                float dn = dist[nx + nz * W];
                if (dn < best) { best = dn; bestN = nx + nz * W; }
            }
            if (bestN < 0) break; cur = bestN;
        }
        var target = new Vector3(origin + (wx0 + cur % W + 0.5f) * Cell, pos.y, origin + (wz0 + cur / W + 0.5f) * Cell);
        var d2 = target - pos; d2.y = 0;
        if (d2.sqrMagnitude < 0.01f) return false;
        dir = d2.normalized; return true;
    }
}
