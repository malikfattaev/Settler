using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Everything about the item under the pointer: what it is, what it can do and what it is good for.</summary>
public class ItemCard
{
    private const int Width = 156;
    private const int Padding = 8;
    private const int SectionGap = 5;

    private const int HeaderHeight = SlotGrid.SlotSize;
    private const int NameLeft = SlotGrid.SlotSize + 6;

    private const int FactHeight = 13;
    private const int FactTextLeft = Painter.StatIconSize + 4;
    private const int BarWidth = 44;
    private const int ValueWidth = 22;

    private const int ProductStep = Painter.IconSize + 1;

    // How far from the pointer the card is, so the cursor does not cover it.
    private static readonly Point PointerGap = new(12, 6);

    // In opacity per second.
    private const float FadeSpeed = 12f;

    private Item _item;
    private float _opacity;

    /// <param name="item">What the card should tell about, or nothing.</param>
    public void Update(float elapsed, Item item)
    {
        // The last item stays until the card fades out.
        _item = item ?? _item;
        _opacity = Math.Clamp(_opacity + (item is null ? -FadeSpeed : FadeSpeed) * elapsed, 0f, 1f);
    }

    public void Draw(Painter painter, Point pointer, Rectangle screen)
    {
        if (_opacity == 0f)
            return;

        var facts = ItemFact.GetAll(_item).ToArray();
        var products = RecipeBook.Recipes.Where(recipe => recipe.Uses(_item)).Select(recipe => recipe.Result.Item).ToArray();
        var description = painter.Wrap(_item.Description, Width - Padding * 2);

        var height = Padding * 2 + HeaderHeight + SectionGap + description.Length * painter.LineHeight;

        if (facts.Length > 0)
            height += facts.Length * FactHeight + SectionGap;

        if (products.Length > 0)
            height += GetProductRowCount(painter, products.Length) * Painter.IconSize + SectionGap;

        var area = PlaceAt(pointer, new Point(Width, height), screen);
        var left = area.X + Padding;
        var top = area.Y + Padding;

        painter.Opacity = _opacity;
        painter.DrawPlaque(area);

        DrawHeader(painter, new Point(left, top), products.Length > 0);
        top += HeaderHeight + SectionGap;

        if (facts.Length > 0)
        {
            foreach (var fact in facts)
            {
                DrawFact(painter, fact, new Rectangle(left, top, Width - Padding * 2, FactHeight));
                top += FactHeight;
            }

            top += SectionGap;
        }

        if (products.Length > 0)
        {
            DrawProducts(painter, products, new Point(left, top));
            top += GetProductRowCount(painter, products.Length) * Painter.IconSize + SectionGap;
        }

        foreach (var line in description)
        {
            painter.DrawText(line, new Point(left, top), Palette.Muted);
            top += painter.LineHeight;
        }

        painter.Opacity = 1f;
    }

    /// <summary>Below and to the right of the pointer, or on the other side of it if there is no room.</summary>
    private static Rectangle PlaceAt(Point pointer, Point size, Rectangle screen)
    {
        var corner = pointer + PointerGap;

        if (corner.X + size.X > screen.Right)
            corner.X = pointer.X - PointerGap.X - size.X;

        corner.Y = Math.Min(corner.Y, screen.Bottom - size.Y);

        return new Rectangle(corner, size);
    }

    private void DrawHeader(Painter painter, Point corner, bool isMaterial)
    {
        painter.DrawSlot(corner, 0f);
        painter.DrawItem(_item, corner + new Point((SlotGrid.SlotSize - Painter.IconSize) / 2));

        var kind = Labels.GetKind(_item, isMaterial);
        var lineCount = kind is null ? 1 : 2;
        var textTop = corner.Y + (HeaderHeight - painter.LineHeight * lineCount) / 2;

        painter.DrawText(_item.Name, new Point(corner.X + NameLeft, textTop), Palette.Ink);

        if (kind is not null)
            painter.DrawText(kind, new Point(corner.X + NameLeft, textTop + painter.LineHeight), Palette.Muted);
    }

    private static void DrawFact(Painter painter, ItemFact fact, Rectangle row)
    {
        var textTop = row.Y + (FactHeight - painter.LineHeight) / 2;

        painter.DrawStatIcon(fact.Icon, row.Location + new Point(0, (FactHeight - Painter.StatIconSize) / 2));
        painter.DrawText(fact.Text, new Point(row.X + FactTextLeft, textTop), Palette.Ink);

        if (fact.Share is { } share)
            painter.DrawBar(new Point(row.Right - ValueWidth - BarWidth, row.Y + (FactHeight - Painter.BarHeight) / 2), BarWidth, MathF.Min(1f, share), fact.Color);

        if (fact.Value is not null)
            painter.DrawText(fact.Value, new Point(row.Right - painter.Measure(fact.Value), textTop), Palette.Ink);
    }

    private static void DrawProducts(Painter painter, Item[] products, Point corner)
    {
        painter.DrawText(Labels.Makes, corner + new Point(0, (Painter.IconSize - painter.LineHeight) / 2), Palette.Ink);

        var columnCount = GetProductColumnCount(painter);

        for (var i = 0; i < products.Length; i++)
            painter.DrawItem(products[i], corner + new Point(GetProductsLeft(painter) + i % columnCount * ProductStep, i / columnCount * Painter.IconSize));
    }

    private static int GetProductsLeft(Painter painter)
    {
        return painter.Measure(Labels.Makes) + SectionGap;
    }

    private static int GetProductColumnCount(Painter painter)
    {
        return (Width - Padding * 2 - GetProductsLeft(painter)) / ProductStep;
    }

    private static int GetProductRowCount(Painter painter, int count)
    {
        return (count + GetProductColumnCount(painter) - 1) / GetProductColumnCount(painter);
    }
}
