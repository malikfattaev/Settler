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

    // SDL keeps this array up to date for as long as the game runs.
    private static readonly IntPtr State;

    static PhysicalKeyboard()
    {
        NativeLibrary.SetDllImportResolver(typeof(PhysicalKeyboard).Assembly, (name, assembly, searchPath) =>
            name == Sdl ? NativeLibrary.Load(GetSdlFileName(), assembly, searchPath) : IntPtr.Zero);

        State = SDL_GetKeyboardState(out _);
    }

    public static bool IsKeyDown(Key key)
    {
        return Marshal.ReadByte(State, (int)key) != 0;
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
