using UnityEngine;

// Entry point for explosion effects. Implementation lives in Fx (particle-texture sprites).
public static class Boom
{
    public static void Spawn(Vector3 pos, float size) => Fx.Explosion(pos, size);
}
