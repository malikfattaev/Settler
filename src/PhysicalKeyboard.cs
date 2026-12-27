using System;
using System.Runtime.InteropServices;

namespace Settler;

/// <summary>
/// Reads keys by their place on the keyboard, so controls work in every layout.
/// The keyboard of MonoGame goes by letters and misses keys that type non-Latin ones.
/// </summary>
public static class PhysicalKeyboard
{
    private static readonly IntPtr State;
    private static readonly byte[] PreviousState;

    static PhysicalKeyboard()
    {
        State = Sdl.GetKeyboardState(out var keyCount);
        PreviousState = new byte[keyCount];
    }

    public static bool IsKeyDown(Key key)
    {
        return Marshal.ReadByte(State, (int)key) != 0;
    }

    /// <summary>Whether the key went down since the last frame.</summary>
    public static bool IsKeyPressed(Key key)
    {
        return IsKeyDown(key) && PreviousState[(int)key] == 0;
    }

    /// <summary>Remembers the keys that are down now, so holding them is not taken for a new press.</summary>
    public static void EndFrame()
    {
        Marshal.Copy(State, PreviousState, 0, PreviousState.Length);
    }
}
