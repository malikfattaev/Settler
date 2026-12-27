namespace Settler;

/// <summary>What the player can turn on and off.</summary>
public class GameSettings
{
    public bool IsTileHighlightOn { get; set; } = true;

    /// <summary>Whether the cursor is shown over the world and not only over the interface.</summary>
    public bool IsWorldCursorOn { get; set; } = true;
}
