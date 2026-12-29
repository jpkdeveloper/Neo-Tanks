using System;
using System.Collections.Generic;

public class Upgrade
{
    public string name, desc;
    public int max, taken;
    public Action<PlayerTank> apply;
    public bool Available => taken < max;
}

// The level-up pool. Add new entries here; each is picked 3-at-a-time on level up.
public static class Upgrades
{
    public static List<Upgrade> All;

    public static void Reset()
    {
        All = new List<Upgrade>
        {
            new Upgrade { name = "Armor Plating",   desc = "+30 max HP and repair 30",        max = 8, apply = p => { p.Health.max += 30; p.Health.Heal(30); } },
            new Upgrade { name = "Rapid Loader",    desc = "+15% fire rate",                  max = 8, apply = p => p.fireRate *= 1.15f },
            new Upgrade { name = "Heavy Shells",    desc = "+20% shell damage",               max = 8, apply = p => p.damage *= 1.2f },
            new Upgrade { name = "Twin Cannon",     desc = "+1 shell per volley (fanned)",    max = 3, apply = p => p.salvo++ },
            new Upgrade { name = "Explosive Shells",desc = "Shells burst: area damage (+2.5 m)", max = 4, apply = p => p.splash += 2.5f },
            new Upgrade { name = "Engine Tuning",   desc = "+10% speed, faster turning",      max = 6, apply = p => { p.moveSpeed *= 1.1f; p.reverseSpeed *= 1.1f; p.turnSpeed *= 1.08f; } },
            new Upgrade { name = "Gear Magnet",     desc = "+40% gear pickup range",          max = 5, apply = p => p.magnet *= 1.4f },
            new Upgrade { name = "Repair Crew",     desc = "Regenerate +1.5 HP / s",          max = 5, apply = p => p.regen += 1.5f },
            new Upgrade { name = "Gunnery Optics",  desc = "+15% range, +25% turret speed",   max = 4, apply = p => { p.range *= 1.15f; p.turretTurnSpeed *= 1.25f; } },
            new Upgrade { name = "Salvage Expert",  desc = "+20% gears from kills",           max = 4, apply = p => p.gearMult *= 1.2f },
        };
    }

    public static List<Upgrade> Roll(int count)
    {
        var pool = All.FindAll(u => u.Available);
        var picks = new List<Upgrade>();
        while (picks.Count < count && pool.Count > 0)
        {
            int i = UnityEngine.Random.Range(0, pool.Count);
            picks.Add(pool[i]); pool.RemoveAt(i);
        }
        return picks;
    }
}
