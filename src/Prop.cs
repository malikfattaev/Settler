using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>A tree, a rock or another object at its place in the world.</summary>
/// <param name="Root">Middle of the spot where it touches the ground.</param>
public readonly record struct Prop(Point Cell, PropKind Kind, int Variant, Vector2 Root)
{
    public Oval Base => new(Root, Kind.Footprint);

    /// <summary>Point of the object nearest to the viewer.</summary>
    public Vector2 Front => Root + new Vector2(0f, Kind.Footprint.Y);
}
