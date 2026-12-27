using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>A source of light in the world.</summary>
/// <param name="Reach">How far from the source the light fades to nothing.</param>
/// <param name="Color">Added to the light of the sky in the middle, where one doubles the brightness of the picture.</param>
public readonly record struct Light(Vector2 Position, float Reach, Vector3 Color);
