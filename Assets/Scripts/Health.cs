using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float max = 100f;
    public float current;
    public event Action<Health> Died;
    public event Action<float> Damaged;          // amount of damage taken
    public bool IsDead { get; private set; }
    public float LastHurtTime { get; private set; } = -999f;

    void Awake() { current = max; }

    public void Heal(float amt) { current = Mathf.Min(max, current + amt); }

    public void Damage(float amt)
    {
        if (IsDead || amt <= 0f) return;
        current -= amt;
        LastHurtTime = Time.time;
        Damaged?.Invoke(amt);
        if (current <= 0f)
        {
            IsDead = true;
            Died?.Invoke(this);
        }
    }
}
