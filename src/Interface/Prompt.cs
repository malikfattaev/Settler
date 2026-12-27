using System;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Name of the thing the hero can pick, with the key for it. Floats over the hero.</summary>
public class Prompt
{
    private const float FadeSpeed = 10f;
    private const int Padding = 7;
    private const int Gap = 3;

    private string _text;
    private float _opacity;

    /// <summary>Where the prompt is drawn from, in pixels of the interface.</summary>
    public Vector2 Anchor { get; private set; }

    /// <param name="item">What can be picked, or nothing.</param>
    /// <param name="anchor">Point the prompt floats over, in pixels of the interface.</param>
    public void Update(float elapsed, Item item, Vector2 anchor)
    {
        var text = item is null ? null : $"{item.Name} ({Key.F})";
        var isShown = text is not null && (text == _text || _opacity == 0f);
        var change = FadeSpeed * elapsed;

        _opacity = Math.Clamp(_opacity + (isShown ? change : -change), 0f, 1f);

        Anchor = anchor;

        // The last text stays until it fades out.
        if (isShown)
            _text = text;
    }

    public void Draw(Painter painter)
    {
        if (_opacity == 0f)
            return;

        var size = new Point(painter.Measure(_text) + Padding * 2, painter.LineHeight + 9);

        painter.Opacity = _opacity;
        painter.DrawPlaque(new Rectangle(new Point(-size.X / 2, -size.Y - Gap), size));
        painter.DrawText(_text, new Point(-size.X / 2 + Padding, -size.Y - Gap + 4), Palette.Ink);
        painter.Opacity = 1f;
    }
}
