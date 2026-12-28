using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>One of the pictures a placed thing is made of.</summary>
/// <param name="Position">Point of the world under the origin.</param>
/// <param name="Origin">Point of the picture that is placed there.</param>
/// <param name="Front">Line on the ground where the part stands. The lower on the screen, the closer to the viewer.</param>
public readonly record struct StructurePart(Texture2D Texture, Rectangle Source, Vector2 Position, Vector2 Origin, float Front, float Opacity = 1f)
{
    public bool Contains(Vector2 point)
    {
        return new Rectangle((Position - Origin).ToPoint(), Source.Size).Contains(point);
    }
}
