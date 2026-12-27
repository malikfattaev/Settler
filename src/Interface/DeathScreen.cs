using System;
using Microsoft.Xna.Framework;

namespace Settler.Interface;

/// <summary>Darkness over everything while the hero is dead.</summary>
public class DeathScreen(Revival revival)
{
    /// <summary>How much larger the words are than the rest of the interface.</summary>
    public const int TextScale = 3;

    // The words show up in the dark and are gone before the world is seen again.
    private const float TextDarkness = 0.75f;

    public void DrawDarkness(Painter painter, Point screenSize)
    {
        painter.DrawFill(new Rectangle(Point.Zero, screenSize), Palette.Night * revival.Darkness);
    }

    public void DrawText(Painter painter, Point screenSize)
    {
        var opacity = MathF.Max(0f, (revival.Darkness - TextDarkness) / (1f - TextDarkness));
        var middle = screenSize / new Point(TextScale * 2);

        painter.DrawCentredText(Labels.Death, middle - new Point(0, painter.LineHeight / 2), Palette.Light * opacity);
    }
}
