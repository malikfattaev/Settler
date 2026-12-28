using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>How somebody sits on a thing.</summary>
/// <param name="Depth">Line on the ground that decides what is in front of the one who sits.</param>
public record SittingPlace(Vector2 Feet, Direction Direction, float Depth);
