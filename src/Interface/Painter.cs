using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Draws the building blocks of the interface.</summary>
public class Painter
{
    public const int IconSize = 20;
    public const int StatIconSize = 11;
    public const int BarHeight = 10;

    private readonly PixelFont _font;
    private readonly NineSlice _panel;
    private readonly NineSlice _plaque;
    private readonly NineSlice _button;
    private readonly NineSlice _bar;
    private readonly Texture2D _barFilling;
    private readonly Texture2D _slot;
    private readonly Texture2D _selection;
    private readonly Texture2D _icons;
    private readonly Texture2D _items;
    private readonly Texture2D _stats;
    private readonly Texture2D _pixel;

    public Painter(ContentManager content, SpriteBatch spriteBatch)
    {
        SpriteBatch = spriteBatch;

        _font = new PixelFont(content.Load<Texture2D>("Interface/Font"));
        _panel = new NineSlice(content.Load<Texture2D>("Interface/Panel"), 24, 8);
        _plaque = new NineSlice(content.Load<Texture2D>("Interface/Plaque"), 20, 6);
        _button = new NineSlice(content.Load<Texture2D>("Interface/Button"), 20, 5);
        _barFilling = content.Load<Texture2D>("Interface/Bar");
        _bar = new NineSlice(_barFilling, 12, 2);
        _slot = content.Load<Texture2D>("Interface/Slot");
        _selection = content.Load<Texture2D>("Interface/Selection");
        _icons = content.Load<Texture2D>("Interface/Icons");
        _items = content.Load<Texture2D>("Interface/Items");
        _stats = content.Load<Texture2D>("Interface/Stats");
        _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    public SpriteBatch SpriteBatch { get; }

    /// <summary>Screen pixels in a pixel of the interface.</summary>
    public int Scale { get; set; } = 1;

    /// <summary>Applied to everything drawn, from 0 to 1.</summary>
    public float Opacity { get; set; } = 1f;

    public int LineHeight => _font.LineHeight;

    /// <summary>Moves a position to the nearest screen pixel. Between pixels a moving picture would shimmer.</summary>
    public Vector2 Snap(Vector2 position)
    {
        return Vector2.Round(position * Scale) / Scale;
    }

    public int Measure(string text)
    {
        return _font.Measure(text);
    }

    /// <summary>Splits the text into lines not wider than the given width.</summary>
    public string[] Wrap(string text, int width)
    {
        var lines = new List<string> { "" };

        foreach (var word in text.Split(' '))
        {
            var line = lines[^1] == "" ? word : $"{lines[^1]} {word}";

            if (Measure(line) <= width)
                lines[^1] = line;
            else
                lines.Add(word);
        }

        return [.. lines];
    }

    public void DrawFill(Rectangle area, Color color)
    {
        SpriteBatch.Draw(_pixel, area, color * Opacity);
    }

    public void DrawPanel(Rectangle area)
    {
        _panel.Draw(SpriteBatch, area, Color.White * Opacity);
    }

    public void DrawPlaque(Rectangle area)
    {
        _plaque.Draw(SpriteBatch, area, Color.White * Opacity);
    }

    /// <param name="glow">How much the button is lit by the pointer, from 0 to 1.</param>
    /// <param name="activity">How far the button has turned into an active one, from 0 to 1.</param>
    public void DrawButton(Rectangle area, float glow, float activity)
    {
        _button.Draw(SpriteBatch, area, Color.White * Opacity, (int)ButtonLook.Normal);
        _button.Draw(SpriteBatch, area, Color.White * (Opacity * glow), (int)ButtonLook.Hovered);
        _button.Draw(SpriteBatch, area, Color.White * (Opacity * activity), (int)ButtonLook.Active);
    }

    public void DrawBar(Point position, int width, float share, Color color)
    {
        _bar.Draw(SpriteBatch, new Rectangle(position, new Point(width, BarHeight)), Color.White * Opacity);

        // The filling is the second column of the texture, a pixel narrower than the frame on every side.
        var filled = new Rectangle(position.X + 1, position.Y, (int)((width - 2) * share), BarHeight);
        var source = new Rectangle(_barFilling.Width / 2 + 1, 0, 1, BarHeight);

        SpriteBatch.Draw(_barFilling, filled, source, color * Opacity);
    }

    /// <param name="glow">How much the slot is lit by the pointer, from 0 to 1.</param>
    public void DrawSlot(Point position, float glow)
    {
        var size = new Point(_slot.Height);

        SpriteBatch.Draw(_slot, position.ToVector2(), new Rectangle(Point.Zero, size), Color.White * Opacity);
        SpriteBatch.Draw(_slot, position.ToVector2(), new Rectangle(new Point(size.X, 0), size), Color.White * (Opacity * glow));
    }

    /// <summary>Highlights the slot at the given position.</summary>
    public void DrawSelection(Vector2 slotPosition, float opacity = 1f)
    {
        var overhang = (_selection.Height - _slot.Height) / 2;

        SpriteBatch.Draw(_selection, Snap(slotPosition - new Vector2(overhang)), Color.White * (Opacity * opacity));
    }

    public void DrawIcon(Icon icon, Point position, float opacity = 1f)
    {
        DrawColumn(_icons, (int)icon, position, IconSize, opacity);
    }

    public void DrawItem(Item item, Point position, float opacity = 1f)
    {
        DrawColumn(_items, item.SpriteIndex, position, IconSize, opacity);
    }

    public void DrawStatIcon(StatIcon icon, Point position)
    {
        DrawColumn(_stats, (int)icon, position, StatIconSize, 1f);
    }

    /// <summary>Draws the stack over a slot, with its count in the corner.</summary>
    public void DrawStack(ItemStack stack, Point slotPosition)
    {
        DrawStack(stack, slotPosition, Palette.Light);
    }

    public void DrawStack(ItemStack stack, Point slotPosition, Color countColor, float opacity = 1f)
    {
        var margin = (_slot.Height - IconSize) / 2;

        DrawItem(stack.Item, slotPosition + new Point(margin), opacity);

        if (stack.Count == 1)
            return;

        var count = stack.Count.ToString();
        var corner = slotPosition + new Point(_slot.Height - 1 - Measure(count), _slot.Height - LineHeight + 1);

        DrawOutlinedText(count, corner, countColor);
    }

    public void DrawText(string text, Point position, Color color)
    {
        _font.Draw(SpriteBatch, text, position.ToVector2(), color * Opacity);
    }

    public void DrawCentredText(string text, Point topCentre, Color color)
    {
        DrawText(text, topCentre - new Point(Measure(text) / 2, 0), color);
    }

    /// <summary>Light text that stays readable over any picture.</summary>
    public void DrawOutlinedText(string text, Point position, Color color, float opacity = 1f)
    {
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
                DrawText(text, position + new Point(x, y), Palette.Ink * opacity);
        }

        DrawText(text, position, color * opacity);
    }

    private void DrawColumn(Texture2D texture, int column, Point position, int width, float opacity)
    {
        var size = new Point(width);

        SpriteBatch.Draw(texture, position.ToVector2(), new Rectangle(new Point(column, 0) * size, size), Color.White * (opacity * Opacity));
    }
}
