using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler;

/// <summary>Blows of weapons. They sweep in an arc and hit every enemy in it, but not through fences.</summary>
public class Combat(Obstacles obstacles)
{
    public List<IEnemy> Enemies { get; } = [];

    /// <summary>Whether the given point of the world is on an enemy.</summary>
    public bool IsEnemyAt(Vector2 point)
    {
        return Enemies.Any(enemy => enemy.Silhouette.Area.Contains(point));
    }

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
            Aiming.GetGap(enemy.Base, from) <= weapon.Reach
            && Aiming.IsWithin(enemy.Base.Center - from, way, weapon.Arc)
            && !obstacles.Separate(from, enemy.Base.Center));
    }
}
