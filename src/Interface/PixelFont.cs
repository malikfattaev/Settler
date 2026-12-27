using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler.Interface;

/// <summary>Font made of a texture with one letter per cell.</summary>
public class PixelFont
{
    // Letters in the order of the texture.
    private const string Letters = " !'()+,-./0123456789:?ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzЁАБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдежзийклмнопрстуфхцчшщъыьэюяё";

    private const int LetterSpacing = 1;
    private const int SpaceWidth = 3;

    private readonly Texture2D _texture;
    private readonly Point _cellSize;
    private readonly int[] _widths;

    public PixelFont(Texture2D texture)
    {
        _texture = texture;
        _cellSize = new Point(texture.Width / Letters.Length, texture.Height);
        _widths = MeasureLetters();
    }

    public int LineHeight => _cellSize.Y;

    public int Measure(string text)
    {
        return Math.Max(0, text.Sum(letter => _widths[GetIndex(letter)] + LetterSpacing) - LetterSpacing);
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color)
    {
        foreach (var letter in text)
        {
            var index = GetIndex(letter);
            var source = new Rectangle(new Point(index, 0) * _cellSize, _cellSize);

            spriteBatch.Draw(_texture, position, source, color);
            position.X += _widths[index] + LetterSpacing;
        }
    }

    private static int GetIndex(char letter)
    {
        var index = Letters.IndexOf(letter);

        return index >= 0 ? index : Letters.IndexOf('?');
    }

    private int[] MeasureLetters()
    {
        var pixels = new Color[_texture.Width * _texture.Height];
        _texture.GetData(pixels);

        var widths = new int[Letters.Length];

        for (var i = 0; i < pixels.Length; i++)
        {
            var x = i % _texture.Width;

            if (pixels[i].A > 0)
                widths[x / _cellSize.X] = Math.Max(widths[x / _cellSize.X], x % _cellSize.X + 1);
        }

        widths[Letters.IndexOf(' ')] = SpaceWidth;

        return widths;
    }
}
