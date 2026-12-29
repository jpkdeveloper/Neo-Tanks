using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Health), typeof(TankVisual))]
public class EnemyTank : MonoBehaviour
{
    public static readonly List<EnemyTank> All = new List<EnemyTank>();
    public float moveSpeed = 5f, turnSpeed = 90f, fireRate = 0.5f, damage = 8f, ramDamage = 10f, standoff = 12f, sightRange = 35f;

    Rigidbody rb; TankVisual vis; Knockback kb; float cooldown;
    public Health Health { get; private set; }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); vis = GetComponent<TankVisual>(); Health = GetComponent<Health>();
        foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ArenaBounds.EnemyLayer;   // for the see-through silhouette
        kb = gameObject.AddComponent<Knockback>(); kb.turret = vis.turret;
        gameObject.AddComponent<HealthBar>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;
        cooldown = Random.Range(0.5f, 2f);
        Health.Died += _ =>
        {
            Boom.Spawn(transform.position + Vector3.up, 3.5f);
            var pl = PlayerTank.Instance;
            float hpMax = Health.max;
            int drop = hpMax < 30f ? 1 : hpMax < 70f ? 2 : hpMax < 120f ? 3 : 4;
            if (damage <= 0f) drop += 2;                       // unarmed supply vehicles pay out extra
            if (pl) drop = Mathf.Max(1, Mathf.RoundToInt(drop * pl.gearMult));
            GearPickup.Drop(transform.position, drop);
            if (GameManager.Instance) GameManager.Instance.AddKill();
            Destroy(gameObject);
        };
    }

    public static Transform Nearest(Vector3 from, float maxDist)
    {
        Transform best = null; float bd = maxDist * maxDist;
        foreach (var e in All)
        {
            float d = (e.transform.position - from).sqrMagnitude;
            if (d < bd) { bd = d; best = e.transform; }
        }
        return best;
    }

    void FixedUpdate()
    {
        var p = PlayerTank.Instance;
        if (!p || p.Health.IsDead) { rb.linearVelocity = Vector3.zero; return; }
        Vector3 to = p.transform.position - transform.position; to.y = 0;
        if (to.sqrMagnitude < 0.01f) return;
        float dist = to.magnitude;

        // route around buildings via the flow field; fall back to driving straight at the player
        Vector3 steer = to;
        if (NavGrid.Instance != null && dist > 4f && NavGrid.Instance.TryGetDirection(transform.position, out var nav)) steer = nav;

        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(steer), turnSpeed * Time.fixedDeltaTime));
        // slow down while turning hard so tanks don't skid into corners
        float align = Mathf.Clamp01(Vector3.Dot(transform.forward, steer.normalized) * 0.5f + 0.6f);
        float s = (dist > standoff ? moveSpeed : moveSpeed * 0.35f) * align;
        rb.linearVelocity = transform.forward * s;
    }

    void Update()
    {
        var p = PlayerTank.Instance;
        if (!p || p.Health.IsDead) return;
        Vector3 to = p.transform.position - vis.turret.position; to.y = 0;
        if (to.sqrMagnitude > 0.01f)
            vis.turret.rotation = Quaternion.RotateTowards(vis.turret.rotation, Quaternion.LookRotation(to), 150f * Time.deltaTime);
        cooldown -= Time.deltaTime;
        if (cooldown <= 0 && to.magnitude < sightRange && Vector3.Angle(vis.turret.forward, to) < 8f)
        {
            cooldown = 1f / fireRate;
            Projectile.Fire(vis.muzzle.position, Quaternion.LookRotation(vis.turret.forward), gameObject, false, damage, 28f);
            kb.Kick(0.4f);
        }
    }
}
