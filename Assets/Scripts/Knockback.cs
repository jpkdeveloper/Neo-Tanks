using UnityEngine;

// Shared by player and enemy tanks: horizontal knockback (from firing or being hit) plus a visual barrel kick.
public class Knockback : MonoBehaviour
{
    public float decay = 6f;            // how fast the shove dies off (1/s)
    public Transform turret;            // optional: kicks back along its barrel
    public Vector3 Velocity;

    float kick; Vector3 turretBase;

    void Start() { if (turret) turretBase = turret.localPosition; }

    public void Push(Vector3 v) { v.y = 0; Velocity += v; }
    public void Kick(float amount) { kick = Mathf.Max(kick, amount); }

    // called from the tank's FixedUpdate; returns the current knockback velocity
    public Vector3 Step(float dt)
    {
        Velocity *= Mathf.Exp(-decay * dt);
        if (Velocity.sqrMagnitude < 0.0004f) Velocity = Vector3.zero;
        return Velocity;
    }

    void LateUpdate()
    {
        if (!turret) return;
        kick = Mathf.MoveTowards(kick, 0f, 2.2f * Time.deltaTime);
        turret.localPosition = turretBase + transform.InverseTransformDirection(-turret.forward) * kick;
    }
}
