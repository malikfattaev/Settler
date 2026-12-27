using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Place that somebody takes in the picture.</summary>
/// <param name="Depth">Objects rooted above this line are behind, the rest are in front.</param>
public readonly record struct Silhouette(Rectangle Area, float Depth)
{
    /// <summary>How far towards the viewer a lying body reaches from the point where its feet were. The grass under it does not cover it.</summary>
    public const float LyingReach = 11f;
}
