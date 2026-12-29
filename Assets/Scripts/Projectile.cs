using UnityEngine;

// A red-hot iron cannonball with a fiery meteor tail.
public class Projectile : MonoBehaviour
{
    public float speed = 40f, damage = 25f, life = 2f;
    public GameObject owner;
    public bool fromPlayer;
    public float splash;                 // explosive-shell radius (0 = none)
    TrailRenderer fireTrail;
    float flameTimer; int tick; float scale = 1f;

    static readonly Collider[] overlap = new Collider[8];

    void Update()
    {
        // 1) anything the ball is ALREADY inside (a SphereCast ignores overlapping colliders, so a tank touching the
        //    barrel, or one that drove into the ball's path between frames, would otherwise be passed straight through)
        int n = Physics.OverlapSphereNonAlloc(transform.position, 0.3f, overlap, ~ArenaBounds.WallMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = overlap[i];
            if (!c || c.transform.root.gameObject == owner) continue;
            Impact(c, c.ClosestPoint(transform.position));
            return;
        }

        // 2) sweep the path for this frame
        float step = speed * Time.deltaTime;
        if (Physics.SphereCast(transform.position, 0.3f, transform.forward, out var hit, step, ~ArenaBounds.WallMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.root.gameObject != owner)
            {
                Impact(hit.collider, hit.point);
                return;
            }
        }
        transform.position += transform.forward * step;
        transform.Rotate(0, 0, 720f * Time.deltaTime, Space.Self);   // spin the ball
        life -= Time.deltaTime;
        if (life <= 0) Finish();

        flameTimer -= Time.deltaTime;
        if (flameTimer <= 0f) { flameTimer = 0.03f; Fx.ShellFlame(transform.position, transform.forward, scale, fromPlayer, tick++); }
    }

    void Impact(Collider col, Vector3 point)
    {
        float dmg = damage;
        var h = col.GetComponentInParent<Health>();
        bool hitTank = h != null && (h.CompareTag("Player") == !fromPlayer);
        if (hitTank)
        {
            h.Damage(dmg);
            if (h.CompareTag("Player")) CameraFollow.Shake(0.22f);
        }
        var d = col.GetComponentInParent<Destructible>();
        if (d != null) d.Damage(dmg, point);

        if (splash > 0f && fromPlayer)
        {
            foreach (var c in Physics.OverlapSphere(point, splash, ~ArenaBounds.WallMask, QueryTriggerInteraction.Ignore))
            {
                var eh = c.GetComponentInParent<Health>();
                if (eh && eh != h && !eh.CompareTag("Player") && !eh.IsDead) { eh.Damage(dmg * 0.6f); }
                var ed = c.GetComponentInParent<Destructible>();
                if (ed && ed != d) ed.Damage(dmg * 0.6f, c.ClosestPoint(point));
            }
        }
        Boom.Spawn(point, (fromPlayer ? 1.6f : 1.2f) + splash * 0.35f);
        Finish();
    }

    // detach the fire trail so the streak lingers and fades where the ball hit
    void Finish()
    {
        if (fireTrail) { fireTrail.transform.SetParent(null); fireTrail.emitting = false; fireTrail.autodestruct = true; }
        Destroy(gameObject);
    }

    public static Projectile Fire(Vector3 pos, Quaternion rot, GameObject owner, bool fromPlayer, float dmg, float spd = 40f)
    {
        Fx.Muzzle(pos, rot * Vector3.forward, fromPlayer ? 4f : 2.6f);
        var go = new GameObject(fromPlayer ? "Cannonball" : "EnemyCannonball");
        go.transform.SetPositionAndRotation(pos, rot);
        var p = go.AddComponent<Projectile>();
        p.owner = owner; p.fromPlayer = fromPlayer; p.damage = dmg; p.speed = spd;
        p.scale = fromPlayer ? 1f : 0.7f;

        // the iron ball (dark, glossy, glowing red-hot from the inside)
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.transform.SetParent(go.transform, false);
        ball.transform.localScale = Vector3.one * (fromPlayer ? 0.95f : 0.65f);
        var br = ball.GetComponent<Renderer>();
        br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var bm = Fx.BallMaterial;
        if (bm) br.sharedMaterial = bm; else br.material.color = new Color(0.15f, 0.15f, 0.16f);

        // continuous meteor tail: white-yellow core -> orange -> deep red -> smoky, tapering to nothing
        var tm = Fx.TrailMaterial;
        var tg = new GameObject("fireTrail");
        tg.transform.SetParent(go.transform, false);
        var t = tg.AddComponent<TrailRenderer>();
        t.sharedMaterial = tm;
        t.time = fromPlayer ? 0.5f : 0.34f;
        t.widthMultiplier = (fromPlayer ? 1.25f : 0.85f);
        t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.85f), new Keyframe(0.15f, 1f), new Keyframe(0.6f, 0.5f), new Keyframe(1f, 0f));
        t.minVertexDistance = 0.1f; t.numCapVertices = 6; t.numCornerVertices = 4; t.alignment = LineAlignment.View;
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.receiveShadows = false;
        var g = new Gradient();
        Color hot = fromPlayer ? new Color(1f, 0.95f, 0.65f) : new Color(1f, 0.75f, 0.5f);
        g.SetKeys(new[] { new GradientColorKey(hot, 0f), new GradientColorKey(new Color(1f, 0.5f, 0.08f), 0.25f), new GradientColorKey(new Color(0.7f, 0.12f, 0.02f), 0.6f), new GradientColorKey(new Color(0.15f, 0.1f, 0.1f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0.5f, 0.65f), new GradientAlphaKey(0f, 1f) });
        t.colorGradient = g;
        p.fireTrail = t;
        return p;
    }
}
