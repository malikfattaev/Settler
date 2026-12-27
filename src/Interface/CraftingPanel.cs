using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>List of recipes with a filter. A click on a recipe crafts it.</summary>
public class CraftingPanel
{
    public const int Width = 236;

    private const int Padding = 12;
    private const int TitleTop = 9;
    private const int TabsTop = 23;
    private const int TabHeight = 17;
    private const int TabGap = 3;
    private const int ListTop = 46;
    private const int RowHeight = 34;
    private const int VisibleRows = 6;
    private const int ScrollbarWidth = 6;
    private const int CraftButtonSize = 24;
    private const int IngredientWidth = 45;

    private const float MissingOpacity = 0.55f;

    // In seconds.
    private const float NoticeDuration = 2f;

    private static readonly (Filter Filter, string Name)[] Tabs =
    [
        (Filter.All, "Все"),
        (Filter.Available, "Хватает"),
        (Filter.Missing, "Не хватает")
    ];

    private readonly Rectangle _area;
    private readonly Backpack _backpack;
    private readonly Rectangle _list;
    private readonly Rectangle _scrollbar;

    private Filter _filter = Filter.All;
    private Recipe[] _recipes = [];
    private int _firstRow;
    private bool _isScrolling;
    private float _noticeTimeLeft;

    public CraftingPanel(Rectangle area, Backpack backpack)
    {
        _area = area;
        _backpack = backpack;
        _list = new Rectangle(area.X + Padding, area.Y + ListTop, area.Width - Padding * 2 - ScrollbarWidth - 3, RowHeight * VisibleRows);
        _scrollbar = new Rectangle(area.Right - Padding - ScrollbarWidth, _list.Y, ScrollbarWidth, _list.Height - 2);
        UpdateRecipes();
    }

    private enum Filter
    {
        All,
        Available,
        Missing
    }

    private int MaxFirstRow => Math.Max(0, _recipes.Length - VisibleRows);

    public void Update(float elapsed, Pointer pointer)
    {
        _noticeTimeLeft = MathF.Max(0f, _noticeTimeLeft - elapsed);

        if (pointer.IsLeftPressed)
            Click(pointer.Position);

        UpdateRecipes();
        Scroll(pointer);
    }

    public void Draw(Painter painter, Point pointer)
    {
        painter.DrawPanel(_area);

        var hasNotice = _noticeTimeLeft > 0f;
        painter.DrawCentredText(hasNotice ? "Нет места в рюкзаке" : "Крафт", new Point(_area.Center.X, _area.Top + TitleTop), hasNotice ? Palette.Bad : Palette.Ink);

        foreach (var (filter, name, area) in GetTabs())
        {
            var isHovered = area.Contains(pointer);
            var look = filter == _filter ? ButtonLook.Active : isHovered ? ButtonLook.Hovered : ButtonLook.Normal;

            painter.DrawButton(area, look);
            painter.DrawCentredText(name, new Point(area.Center.X, area.Top + 2), Palette.Ink);
        }

        foreach (var (recipe, area) in GetRows())
            DrawRow(painter, recipe, area, area.Contains(pointer));

        if (_recipes.Length == 0)
            painter.DrawCentredText("Здесь пока пусто", new Point(_list.Center.X, _list.Center.Y - painter.LineHeight), Palette.Muted);

        DrawScrollbar(painter);
    }

    private void Click(Point pointer)
    {
        foreach (var (filter, _, area) in GetTabs())
        {
            if (!area.Contains(pointer))
                continue;

            _filter = filter;
            _firstRow = 0;
        }

        foreach (var (recipe, area) in GetRows())
        {
            if (area.Contains(pointer) && recipe.HasIngredients(_backpack) && !_backpack.TryCraft(recipe))
                _noticeTimeLeft = NoticeDuration;
        }
    }

    private void UpdateRecipes()
    {
        _recipes = RecipeBook.Recipes.Where(recipe => _filter switch
        {
            Filter.Available => recipe.HasIngredients(_backpack),
            Filter.Missing => !recipe.HasIngredients(_backpack),
            _ => true
        }).ToArray();
    }

    private void Scroll(Pointer pointer)
    {
        if (pointer.IsLeftPressed && _scrollbar.Contains(pointer.Position))
            _isScrolling = true;
        else if (!pointer.IsLeftDown)
            _isScrolling = false;

        if (_isScrolling)
        {
            var share = (float)(pointer.Position.Y - _scrollbar.Top) / _scrollbar.Height;
            _firstRow = (int)(share * _recipes.Length) - VisibleRows / 2;
        }
        else if (_area.Contains(pointer.Position))
        {
            _firstRow += pointer.WheelSteps;
        }

        _firstRow = Math.Clamp(_firstRow, 0, MaxFirstRow);
    }

    private IEnumerable<(Filter Filter, string Name, Rectangle Area)> GetTabs()
    {
        var width = (_area.Width - Padding * 2 - TabGap * (Tabs.Length - 1)) / Tabs.Length;

        return Tabs.Select((tab, index) => (
            tab.Filter,
            tab.Name,
            new Rectangle(_area.X + Padding + index * (width + TabGap), _area.Y + TabsTop, width, TabHeight)));
    }

    private IEnumerable<(Recipe Recipe, Rectangle Area)> GetRows()
    {
        return _recipes.Skip(_firstRow).Take(VisibleRows).Select((recipe, index) => (
            recipe,
            new Rectangle(_list.X, _list.Y + index * RowHeight, _list.Width, RowHeight - 2)));
    }

    private void DrawRow(Painter painter, Recipe recipe, Rectangle area, bool isHovered)
    {
        var isAvailable = recipe.HasIngredients(_backpack);
        var opacity = isAvailable ? 1f : MissingOpacity;
        var slot = area.Location + new Point(3, (area.Height - SlotGrid.SlotSize) / 2);
        var left = slot.X + SlotGrid.SlotSize + 5;
        var button = new Rectangle(area.Right - CraftButtonSize - 3, area.Y + (area.Height - CraftButtonSize) / 2, CraftButtonSize, CraftButtonSize);

        painter.DrawFill(area, isHovered ? Palette.RowHovered : Palette.Row);
        painter.DrawSlot(slot, isHovered && isAvailable);
        painter.DrawStack(recipe.Result, slot, opacity);
        painter.DrawText(recipe.Result.Item.Name, new Point(left, area.Y), isAvailable ? Palette.Ink : Palette.Muted);

        for (var i = 0; i < recipe.Ingredients.Length; i++)
            DrawIngredient(painter, recipe.Ingredients[i], new Point(left - 2 + i * IngredientWidth, area.Y + 11), opacity);

        painter.DrawButton(button, !isAvailable ? ButtonLook.Disabled : isHovered ? ButtonLook.ActiveHovered : ButtonLook.Active);
        painter.DrawIcon(Icon.Hammer, button.Location + new Point((CraftButtonSize - Painter.IconSize) / 2), opacity);
    }

    private void DrawIngredient(Painter painter, ItemStack ingredient, Point position, float opacity)
    {
        var count = _backpack.Count(ingredient.Item);
        var color = count >= ingredient.Count ? Palette.Good : Palette.Bad;

        painter.DrawItem(ingredient.Item, position, opacity);
        painter.DrawText($"{count}/{ingredient.Count}", position + new Point(Painter.IconSize + 1, 6), color);
    }

    private void DrawScrollbar(Painter painter)
    {
        if (MaxFirstRow == 0)
            return;

        var thumb = _scrollbar with
        {
            Y = _scrollbar.Y + _scrollbar.Height * _firstRow / _recipes.Length,
            Height = _scrollbar.Height * VisibleRows / _recipes.Length
        };

        painter.DrawFill(_scrollbar, Palette.Row);
        painter.DrawFill(thumb, _isScrolling ? Palette.Ink : Palette.Muted);
    }
}
