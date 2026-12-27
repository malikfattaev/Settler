namespace Settler;

/// <summary>What the player can turn on and off.</summary>
public class GameSettings
{
    public bool IsTileHighlightOn { get; set; } = true;

    /// <summary>Whether the cursor is shown everywhere and not only in the backpack.</summary>
    public bool IsCursorOn { get; set; } = true;
}
