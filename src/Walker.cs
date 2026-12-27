using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Somebody who moves plants on the way.</summary>
/// <param name="Speed">In pixels per second.</param>
public readonly record struct Walker(Vector2 Feet, float Speed);
