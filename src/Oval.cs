using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Geometry of the oval spaces that things take on the ground.</summary>
public static class Oval
{
    /// <param name="radii">Half size of the oval.</param>
    public static bool Overlaps(Vector2 center, Vector2 radii, Rectangle area)
    {
        var nearest = Vector2.Clamp(center, area.Location.ToVector2(), (area.Location + area.Size).ToVector2());

        return ((nearest - center) / radii).LengthSquared() < 1f;
    }
}
