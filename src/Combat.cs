using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler;

/// <summary>Blows of weapons. They sweep in an arc and hit every enemy in it.</summary>
public class Combat
{
    public List<IEnemy> Enemies { get; } = [];

    /// <summary>Whether a blow in the given way would hit anybody.</summary>
    public bool HasTarget(Weapon weapon, Vector2 from, Vector2 way)
    {
        return FindTargets(weapon, from, way).Any();
    }

    /// <param name="from">Where the one who hits stands.</param>
    /// <param name="way">Middle of the arc.</param>
    public void Strike(Weapon weapon, Vector2 from, Vector2 way)
    {
        // The list is copied because the enemies who die leave it.
        foreach (var enemy in FindTargets(weapon, from, way).ToArray())
        {
            var side = enemy.Base.Center - from;

            enemy.TakeBlow(weapon.Damage, Vector2.Normalize(side == Vector2.Zero ? way : side) * weapon.Push);
        }
    }

    private IEnumerable<IEnemy> FindTargets(Weapon weapon, Vector2 from, Vector2 way)
    {
        return Enemies.Where(enemy =>
            Aiming.GetGap(enemy.Base, from) <= weapon.Reach && Aiming.IsWithin(enemy.Base.Center - from, way, weapon.Arc));
    }
}
