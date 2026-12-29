using UnityEngine;

// Materials for the particle sprites (built by AgentScripts/ImportFx.cs, stored in Resources/FxLibrary).
[CreateAssetMenu(menuName = "Neo Tanks/Fx Library")]
public class FxLibrary : ScriptableObject
{
    public Material[] explosions;   // additive, black-background fireballs
    public Material[] fire;         // additive fireballs with alpha
    public Material[] smoke;        // alpha-blended smoke puffs / clouds
    public Material[] flashes;      // additive muzzle flashes (point up)
    public Material[] sparks;       // additive spark bursts
    public Material[] debris;       // alpha-blended shards
    public Material gear;           // gold gear pickup
    public Material ball;           // red-hot iron cannonball
    public Material hudBar;         // always-on-top flat colour (health bars)
    public Material trail;          // untextured additive material for shell heads and trails
}
