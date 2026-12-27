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

    private const int Padding = 14;
    private const int TitleTop = 10;
    private const int TabsTop = 26;
    private const int TabHeight = 17;
    private const int TabGap = 3;
    private const int ListTop = 48;
    private const int RowHeight = 24;
    private const int VisibleRows = 8;
    private const int NameLeft = 32;
    private const int ScrollbarWidth = 5;

    private const float MissingOpacity = 0.45f;

    // In seconds.
    private const float NoticeDuration = 2f;

    private static readonly (Filter Filter, string Name)[] Tabs =
    [
        (Filter.All, Labels.AllRecipes),
        (Filter.Available, Labels.AvailableRecipes),
        (Filter.Missing, Labels.MissingRecipes)
    ];

    private readonly Rectangle _area;
    private readonly Backpack _backpack;
    private readonly Rectangle _list;
    private readonly Rectangle _scrollbar;

    private readonly Glow _tabGlow = new(Tabs.Length);
    private readonly Glow _tabActivity = new(Tabs.Length);
    private readonly Glow _rowGlow = new(VisibleRows);

    private Filter _filter = Filter.All;
    private Recipe[] _recipes = [];
    private int _firstRow;
    private bool _isScrolling;
    private float _noticeTimeLeft;

    public CraftingPanel(Rectangle area, Backpack backpack)
    {
        _area = area;
        _backpack = backpack;
        _tabActivity.Update(1f, 0);
        _list = new Rectangle(area.X + Padding, area.Y + ListTop, area.Width - Padding * 2, RowHeight * VisibleRows);
        _scrollbar = new Rectangle(_list.Right + 2, _list.Y, ScrollbarWidth, _list.Height);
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
        UpdateHighlight(elapsed, pointer.Position);
    }

    public void Draw(Painter painter)
    {
        painter.DrawPanel(_area);

        var hasNotice = _noticeTimeLeft > 0f;
        painter.DrawCentredText(hasNotice ? Labels.NoRoom : Labels.Crafting, new Point(_area.Center.X, _area.Top + TitleTop), hasNotice ? Palette.Bad : Palette.Ink);

        foreach (var (index, (_, name, area)) in GetTabs().Index())
        {
            painter.DrawButton(area, _tabGlow[index], _tabActivity[index]);
            painter.DrawCentredText(name, new Point(area.Center.X, area.Top + 2), Palette.Ink);
        }

        foreach (var (index, (recipe, area)) in GetRows().Index())
            DrawRow(painter, recipe, area, _rowGlow[index]);

        if (_recipes.Length == 0)
            painter.DrawCentredText(Labels.NoRecipes, new Point(_list.Center.X, _list.Center.Y - painter.LineHeight), Palette.Muted);

        DrawScrollbar(painter);
    }

    /// <summary>For an ingredient under the pointer tells how many there are and how many it takes.</summary>
    public string GetHintAt(Point pointer)
    {
        foreach (var (recipe, area) in GetRows())
        {
            foreach (var (ingredient, position) in GetIngredients(recipe, area))
            {
                if (new Rectangle(position.X, area.Y, SlotGrid.SlotSize, area.Height).Contains(pointer))
                    return $"{ingredient.Item.Name} {_backpack.Count(ingredient.Item)}/{ingredient.Count}";
            }
        }

        return null;
    }

    /// <summary>What the recipe under the pointer makes. Its ingredients have hints of their own.</summary>
    public Item GetItemAt(Point pointer)
    {
        return GetHintAt(pointer) is null
            ? GetRows().FirstOrDefault(row => row.Area.Contains(pointer)).Recipe?.Result.Item
            : null;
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

    private void UpdateHighlight(float elapsed, Point pointer)
    {
        _tabGlow.Update(elapsed, FindIndex(GetTabs(), tab => tab.Area.Contains(pointer)));
        _tabActivity.Update(elapsed, FindIndex(GetTabs(), tab => tab.Filter == _filter));
        _rowGlow.Update(elapsed, FindIndex(GetRows(), row => row.Area.Contains(pointer)));
    }

    private static int? FindIndex<T>(IEnumerable<T> elements, Func<T, bool> isMatch)
    {
        foreach (var (index, element) in elements.Index())
        {
            if (isMatch(element))
                return index;
        }

        return null;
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
            new Rectangle(_list.X, _list.Y + index * RowHeight, _list.Width, RowHeight)));
    }

    /// <summary>Cells of the ingredients, lined up along the right edge of the row.</summary>
    private static IEnumerable<(ItemStack Ingredient, Point Position)> GetIngredients(Recipe recipe, Rectangle row)
    {
        var left = row.Right - recipe.Ingredients.Length * SlotGrid.SlotSize;

        return recipe.Ingredients.Select((ingredient, index) => (
            ingredient,
            new Point(left + index * SlotGrid.SlotSize, row.Center.Y - SlotGrid.SlotSize / 2)));
    }

    private void DrawRow(Painter painter, Recipe recipe, Rectangle area, float glow)
    {
        var isAvailable = recipe.HasIngredients(_backpack);

        if (isAvailable)
            painter.DrawFill(area, Palette.RowHovered * glow);

        painter.DrawStack(recipe.Result, new Point(area.X, area.Center.Y - SlotGrid.SlotSize / 2), Palette.Light, isAvailable ? 1f : MissingOpacity);
        painter.DrawText(recipe.Result.Item.Name, new Point(area.X + NameLeft, area.Center.Y - painter.LineHeight / 2), isAvailable ? Palette.Ink : Palette.Muted);

        foreach (var (ingredient, position) in GetIngredients(recipe, area))
        {
            var isEnough = _backpack.Count(ingredient.Item) >= ingredient.Count;

            painter.DrawStack(ingredient, position, isEnough ? Palette.Light : Palette.BadLight, isEnough ? 1f : MissingOpacity);
        }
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

        painter.DrawFill(_scrollbar, Palette.RowHovered);
        painter.DrawFill(thumb, _isScrolling ? Palette.Ink : Palette.Muted);
    }
}
