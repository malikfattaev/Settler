namespace Settler;

/// <summary>Something the hero does with the hands.</summary>
/// <param name="Sheet">Name of its sprite sheet.</param>
/// <param name="FrameDuration">In seconds.</param>
/// <param name="EffectFrame">Frame at which the tool hits, or the thing is picked or eaten.</param>
/// <param name="ReadyFrame">Frame at which the next motion can start. The rest only plays if nothing follows.</param>
/// <param name="CanWalkAway">Whether walking stops the motion before its effect.</param>
public record Motion(string Sheet, float FrameDuration, int EffectFrame, int ReadyFrame, bool CanWalkAway = false)
{
    public static readonly Motion Chop = new("Chop", 1f / 24f, 10, 16);
    public static readonly Motion Smash = new("Smash", 1f / 24f, 7, 12);
    public static readonly Motion Mine = new("Mine", 1f / 24f, 10, 16);
    public static readonly Motion Till = new("Till", 1f / 24f, 8, 16);
    public static readonly Motion EatCan = new("EatCan", 1f / 14f, 18, 22, CanWalkAway: true);
    public static readonly Motion EatBerries = new("EatBerries", 1f / 14f, 18, 22, CanWalkAway: true);
    public static readonly Motion Gather = new("Gather", 1f / 18f, 3, 8);

    public static readonly Motion[] All = [Chop, Smash, Mine, Till, EatCan, EatBerries, Gather];
}
