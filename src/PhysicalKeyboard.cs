using System;
using System.Runtime.InteropServices;

namespace Settler;

/// <summary>
/// Reads keys by their place on the keyboard, so controls work in every layout.
/// The keyboard of MonoGame goes by letters and misses keys that type non-Latin ones.
/// </summary>
public static class PhysicalKeyboard
{
    private const string Sdl = "SDL2";

    private static readonly byte[] PreviousState;

    // SDL keeps this array up to date for as long as the game runs.
    private static readonly IntPtr State;

    static PhysicalKeyboard()
    {
        NativeLibrary.SetDllImportResolver(typeof(PhysicalKeyboard).Assembly, (name, assembly, searchPath) =>
            name == Sdl ? NativeLibrary.Load(GetSdlFileName(), assembly, searchPath) : IntPtr.Zero);

        State = SDL_GetKeyboardState(out var keyCount);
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

    private static string GetSdlFileName()
    {
        if (OperatingSystem.IsWindows())
            return "SDL2.dll";

        return OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
    }

    [DllImport(Sdl)]
    private static extern IntPtr SDL_GetKeyboardState(out int keyCount);
}
