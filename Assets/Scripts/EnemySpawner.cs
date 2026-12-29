using System;
using UnityEngine;

// Enemies appear just outside the screen, in a ring around the player. Difficulty ramps with time:
// slow start, then more frequent / bigger waves, tougher, harder-hitting enemies and new enemy types.
public class EnemySpawner : MonoBehaviour
{
    [Serializable] public class Entry { public GameObject prefab; public float unlockAt; public float weight = 1f; }

    public Entry[] entries;
    public float ringMin = 40f, ringMax = 55f;

    [Header("Ramp (seconds)")]
    public float gracePeriod = 12f;           // nothing spawns for the first moments
    public float startInterval = 6.5f;        // seconds between spawn waves at the start...
    public float minInterval = 0.6f;          // ...falling to this
    public float intervalDecay = 0.9935f;     // per second
    public int startCap = 8, maxCap = 60;     // simultaneous enemies
    public float capPerSecond = 1f / 12f;

    public float elapsed;
    float timer;

    // difficulty curves applied to every enemy at spawn time
    public float HealthMult => 1f + elapsed / 200f;                       // 3x at ~6.5 min
    public float DamageMult => Mathf.Min(2.5f, 1f + elapsed / 400f);
    public float SpeedMult => Mathf.Min(1.35f, 1f + elapsed / 1200f);
    public int Cap => Mathf.Min(maxCap, startCap + (int)(elapsed * capPerSecond));

    void Update()
    {
        var p = PlayerTank.Instance;
        if (!p || p.Health.IsDead || entries == null || entries.Length == 0) return;
        elapsed += Time.deltaTime;
        if (elapsed < gracePeriod) return;
        timer -= Time.deltaTime;
        if (timer > 0 || EnemyTank.All.Count >= Cap) return;
        timer = Mathf.Max(minInterval, startInterval * Mathf.Pow(intervalDecay, elapsed));
        int batch = 1 + (int)(elapsed / 150f);
        for (int i = 0; i < batch && EnemyTank.All.Count < Cap; i++) TrySpawn(p.transform.position);
    }

    GameObject Pick()
    {
        float total = 0;
        foreach (var e in entries) if (e.prefab && elapsed >= e.unlockAt) total += e.weight;
        if (total <= 0) return null;
        float r = UnityEngine.Random.value * total;
        foreach (var e in entries)
        {
            if (!e.prefab || elapsed < e.unlockAt) continue;
            r -= e.weight; if (r <= 0) return e.prefab;
        }
        return entries[0].prefab;
    }

    void TrySpawn(Vector3 center)
    {
        var prefab = Pick(); if (!prefab) return;
        for (int tries = 0; tries < 10; tries++)
        {
            float a = UnityEngine.Random.value * Mathf.PI * 2f, r = UnityEngine.Random.Range(ringMin, ringMax);
            var pos = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r;
            pos.y = 0.1f;   // no clamp: enemies may spawn outside the arena and drive in
            // free space check: sphere floats above the ground collider so only buildings / other tanks / props count
            if (Physics.CheckSphere(pos + Vector3.up * 3.6f, 2.6f, ~ArenaBounds.WallMask, QueryTriggerInteraction.Ignore)) continue;
            var e = Instantiate(prefab, pos, Quaternion.identity);
            var eh = e.GetComponent<Health>();
            eh.max *= HealthMult; eh.current = eh.max;
            var et = e.GetComponent<EnemyTank>();
            if (et) { et.damage *= DamageMult; et.moveSpeed *= SpeedMult; }
            return;
        }
    }
}
