namespace Settler;

/// <summary>Something the hero lives on, such as health.</summary>
public class Vital(int max)
{
    public int Max { get; } = max;

    public int Value { get; set; } = max;

    public float Share => (float)Value / Max;
}
