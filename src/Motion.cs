namespace Settler;

/// <summary>Something done with the hands.</summary>
/// <param name="Sheet">Name of its sprite sheet.</param>
/// <param name="FrameDuration">In seconds.</param>
/// <param name="EffectFrame">Frame at which the tool hits, or the thing is picked or eaten.</param>
/// <param name="ReadyFrame">Frame at which the next motion can start. The rest only plays if nothing follows.</param>
/// <param name="CanWalkAway">Whether walking stops the motion before its effect.</param>
/// <param name="HasLayers">Whether there are sheets of the body without legs, for doing it on the move.</param>
public record Motion(string Sheet, float FrameDuration, int EffectFrame, int ReadyFrame, bool CanWalkAway = false, bool HasLayers = false)
{
    /// <summary>How many times per second it can be repeated.</summary>
    public float Rate => 1f / (ReadyFrame * FrameDuration);

    public static readonly Motion Chop = new("Chop", 1f / 32f, 10, 16, HasLayers: true);
    public static readonly Motion Smash = new("Smash", 1f / 30f, 7, 12, HasLayers: true);
    public static readonly Motion Mine = new("Mine", 1f / 32f, 10, 16);
    public static readonly Motion Till = new("Till", 1f / 36f, 8, 16);
    public static readonly Motion Mow = new("Mow", 1f / 34f, 9, 18);
    public static readonly Motion EatCan = new("EatCan", 1f / 14f, 18, 22, CanWalkAway: true);
    public static readonly Motion EatBerries = new("EatBerries", 1f / 14f, 18, 22, CanWalkAway: true);
    public static readonly Motion Gather = new("Gather", 1f / 18f, 3, 8);

    public static readonly Motion Build = new("Gather", 1f / 30f, 3, 7);
    public static readonly Motion Bite = new("Bite", 1f / 20f, 8, 15);

    public static readonly Motion[] OfHero = [Chop, Smash, Mine, Till, Mow, EatCan, EatBerries, Gather, Build];
    public static readonly Motion[] OfZombie = [Bite];
}
