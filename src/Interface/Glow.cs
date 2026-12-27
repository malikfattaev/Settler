using System;

namespace Settler.Interface;

/// <summary>Highlight that flows from one element of a group to another instead of jumping.</summary>
public class Glow(int count)
{
    // Share of the full strength gained or lost per second.
    private const float Speed = 9f;

    private readonly float[] _strengths = new float[count];

    /// <summary>Strength of the highlight of an element, from 0 to 1.</summary>
    public float this[int index] => _strengths[index];

    /// <param name="target">Element to highlight, if any.</param>
    public void Update(float elapsed, int? target)
    {
        for (var i = 0; i < _strengths.Length; i++)
        {
            var change = i == target ? Speed * elapsed : -Speed * elapsed;
            _strengths[i] = Math.Clamp(_strengths[i] + change, 0f, 1f);
        }
    }
}
