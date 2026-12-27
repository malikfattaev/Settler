using System;
using System.Linq;

namespace Settler;

/// <summary>Time of the day. It goes around in a circle.</summary>
public class DayCycle
{
    private const float HoursInDay = 24f;

    // A minute of the game takes a second.
    private const float HoursPerSecond = 1f / 60f;

    // The hero wakes up in the morning.
    private const float StartHour = 7f;

    // Before the first one it is still the night of the day before.
    private static readonly (float Hour, DayPhase Phase)[] Starts =
    [
        (5f, DayPhase.Sunrise),
        (8f, DayPhase.Day),
        (18f, DayPhase.Sunset),
        (20f, DayPhase.Evening),
        (23f, DayPhase.Night)
    ];

    /// <summary>Hours since midnight, with a fraction.</summary>
    public float Hour { get; private set; } = StartHour;

    public DayPhase Phase => Starts.LastOrDefault(start => start.Hour <= Hour, Starts[^1]).Phase;

    public TimeSpan Time => TimeSpan.FromHours(Hour);

    public void Update(float elapsed)
    {
        Hour = (Hour + elapsed * HoursPerSecond) % HoursInDay;
    }
}
