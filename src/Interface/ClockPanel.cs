using Microsoft.Xna.Framework;

namespace Settler.Interface;

/// <summary>Time of the day in the corner of the screen, next to a small window with what is in the sky now.</summary>
public class ClockPanel
{
    private const int Padding = 7;
    private const int TextGap = 7;
    private const int TextMargin = 4;

    // Every sign takes the same place, so the time does not shift when it changes.
    private const int SignWidth = 5;
    private const int SignCount = 5;

    // Frame of the slot around the sky.
    private const int WindowFrame = 2;

    private const string Format = @"hh\:mm";

    // Colours of the sky behind the icons, in the order of the phases.
    private static readonly Color[] SkyColors =
    [
        new(255, 226, 190),
        new(170, 220, 240),
        new(250, 190, 158),
        new(136, 142, 204),
        new(84, 94, 156)
    ];

    private readonly DayCycle _dayCycle;
    private readonly Rectangle _area;
    private readonly Point _window;

    // How much of the picture each phase takes while one gives way to another.
    private readonly Glow _phases = new(SkyColors.Length);

    /// <param name="corner">Top left corner of the panel.</param>
    public ClockPanel(Point corner, DayCycle dayCycle)
    {
        var textWidth = SignCount * SignWidth;

        _dayCycle = dayCycle;
        _area = new Rectangle(corner, new Point(SlotGrid.SlotSize + TextGap + textWidth + TextMargin, SlotGrid.SlotSize) + new Point(Padding * 2));
        _window = corner + new Point(Padding);
    }

    public bool Contains(Point point)
    {
        return _area.Contains(point);
    }

    public void Update(float elapsed)
    {
        _phases.Update(elapsed, (int)_dayCycle.Phase);
    }

    public void Draw(Painter painter)
    {
        painter.DrawPanel(_area);
        painter.DrawSlot(_window, 0f);

        var sky = new Rectangle(_window, new Point(SlotGrid.SlotSize));
        var iconPosition = _window + new Point((SlotGrid.SlotSize - Painter.IconSize) / 2);

        sky.Inflate(-WindowFrame, -WindowFrame);

        for (var phase = 0; phase < SkyColors.Length; phase++)
        {
            painter.DrawFill(sky, SkyColors[phase] * _phases[phase]);
            painter.DrawIcon(Icon.Sunrise + phase, iconPosition, _phases[phase]);
        }

        var time = _dayCycle.Time.ToString(Format);
        var middle = new Point(_window.X + SlotGrid.SlotSize + TextGap + SignWidth / 2, _area.Center.Y - painter.LineHeight / 2);

        for (var i = 0; i < time.Length; i++)
            painter.DrawCentredText(time[i].ToString(), middle + new Point(i * SignWidth, 0), Palette.Ink);
    }
}
