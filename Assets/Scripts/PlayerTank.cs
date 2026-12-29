using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(Health), typeof(TankVisual))]
public class PlayerTank : MonoBehaviour
{
    public float moveSpeed = 9f, reverseSpeed = 5f, turnSpeed = 110f, accel = 14f;
    public float turretTurnSpeed = 220f, fireRate = 2.5f, damage = 25f, range = 40f;

    // upgrade-driven stats (see Upgrades.cs)
    [HideInInspector] public int salvo = 1;
    [HideInInspector] public float splash = 0f, regen = 0f, magnet = 12f, gearMult = 1f;

    Rigidbody rb; TankVisual vis; Knockback kb; float speed, cooldown;
    public static PlayerTank Instance;
    public Health Health { get; private set; }

    void Awake()
    {
        Instance = this;
        foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ArenaBounds.PlayerLayer;
        rb = GetComponent<Rigidbody>(); vis = GetComponent<TankVisual>(); Health = GetComponent<Health>();
        kb = gameObject.AddComponent<Knockback>(); kb.turret = vis.turret;
        var hb = gameObject.AddComponent<HealthBar>(); hb.fill = new Color(0.45f, 0.85f, 0.3f);
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;
    }

    void FixedUpdate()
    {
        if (Health.IsDead) { rb.linearVelocity = Vector3.zero; return; }
        var keys = Keyboard.current;
        float fwd = 0, turn = 0;
        if (keys != null)
        {
            fwd = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
            turn = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
        }
        float target = fwd > 0 ? moveSpeed : fwd < 0 ? -reverseSpeed : 0;
        speed = Mathf.MoveTowards(speed, target, accel * Time.fixedDeltaTime);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0, turn * turnSpeed * Time.fixedDeltaTime, 0));
        rb.linearVelocity = transform.forward * speed;
    }

    void Update()
    {
        if (Health.IsDead) return;
        if (regen > 0f) Health.Heal(regen * Time.deltaTime);
        var target = EnemyTank.Nearest(transform.position, range);
        Vector3 aimDir = target ? (target.position - vis.turret.position) : transform.forward;
        aimDir.y = 0;
        if (aimDir.sqrMagnitude > 0.01f)
        {
            var want = Quaternion.LookRotation(aimDir);
            vis.turret.rotation = Quaternion.RotateTowards(vis.turret.rotation, want, turretTurnSpeed * Time.deltaTime);
        }
        cooldown -= Time.deltaTime;
        if (target && cooldown <= 0 && Vector3.Angle(vis.turret.forward, aimDir) < 6f)
        {
            cooldown = 1f / fireRate;
            // volley: `salvo` shells fanned across a small arc
            for (int i = 0; i < salvo; i++)
            {
                float off = i - (salvo - 1) * 0.5f;
                var rot = Quaternion.LookRotation(vis.turret.forward) * Quaternion.Euler(0, off * 7f, 0);
                var pos = vis.muzzle.position + vis.turret.right * off * 0.7f;
                var shell = Projectile.Fire(pos, rot, gameObject, true, damage);
                shell.splash = splash;
            }
            kb.Kick(0.55f);                               // barrel slides back (visual only)
            CameraFollow.Shake(0.12f);
        }
    }
}
