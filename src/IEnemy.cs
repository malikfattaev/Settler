using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Somebody the hero can fight.</summary>
public interface IEnemy
{
    /// <summary>Space the enemy takes on the ground.</summary>
    Oval Base { get; }

    Silhouette Silhouette { get; }

    /// <param name="damage">Health it takes away.</param>
    /// <param name="push">Speed the enemy is thrown back with, in pixels per second.</param>
    void TakeBlow(int damage, Vector2 push);
}
