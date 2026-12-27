using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Tiles that the item in the hands is aimed at.</summary>
/// <param name="IsPossible">Whether the item can be used there.</param>
public readonly record struct TileTarget(Rectangle Area, bool IsPossible);
