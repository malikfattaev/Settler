namespace Settler;

/// <summary>How small bits fly. Distances are in pixels, times in seconds.</summary>
/// <param name="Shape">First of the turns of the bit in the texture.</param>
/// <param name="Speed">Fastest start in any direction along the ground.</param>
/// <param name="Lift">Fastest start upwards.</param>
/// <param name="FallSpeed">The air does not let the bits fall faster than this.</param>
/// <param name="Flutter">How fast the bits swing from side to side on the way down.</param>
/// <param name="Lifetime">Longest life of a bit.</param>
public record ParticleStyle(int Shape, float Speed, float Lift, float Gravity, float FallSpeed, float Flutter, float Lifetime)
{
    public static readonly ParticleStyle Chip = new(0, 60f, 110f, 380f, 400f, 0f, 0.8f);
    public static readonly ParticleStyle Spark = new(6, 7f, 46f, 9f, 0f, 16f, 1.5f);
    public static readonly ParticleStyle Smoke = new(9, 9f, 46f, 14f, 0f, 12f, 1.7f);
    public static readonly ParticleStyle Leaf = new(3, 26f, 24f, 90f, 30f, 14f, 2.6f);
}
