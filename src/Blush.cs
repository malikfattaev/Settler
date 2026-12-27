using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Turns somebody red for a moment after a blow.</summary>
public class Blush
{
    private const float Duration = 0.3f;

    private static readonly Color Color = new(255, 146, 136);

    private float _timeLeft;

    /// <summary>Colour to draw the body with.</summary>
    public Color Tint => Color.Lerp(Color.White, Color, _timeLeft / Duration);

    public void Start()
    {
        _timeLeft = Duration;
    }

    public void Update(float elapsed)
    {
        _timeLeft = MathF.Max(0f, _timeLeft - elapsed);
    }
}
