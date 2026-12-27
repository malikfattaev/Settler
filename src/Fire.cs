using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Flames of a burning thing and the light they give.</summary>
/// <param name="Sheet">Name of the sprite sheet with the flames, played in a loop.</param>
/// <param name="FrameWidth">In pixels.</param>
/// <param name="Bottom">Where the middle of the lowest row of the flames is, measured from the middle of the thing.</param>
/// <param name="LightReach">How far the light goes.</param>
/// <param name="LightColor">In the middle of the light at night.</param>
/// <param name="SparksPerSecond">How often sparks fly up.</param>
public record Fire(string Sheet, int FrameWidth, Vector2 Bottom, float LightReach, Vector3 LightColor, float SparksPerSecond);
