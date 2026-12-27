using System;
using System.Runtime.InteropServices;

namespace Settler;

/// <summary>Functions of the SDL library that comes with MonoGame, for input that MonoGame reports wrongly.</summary>
internal static class Sdl
{
    private const string Library = "SDL2";

    static Sdl()
    {
        NativeLibrary.SetDllImportResolver(typeof(Sdl).Assembly, (name, assembly, searchPath) =>
            name == Library ? NativeLibrary.Load(GetFileName(), assembly, searchPath) : IntPtr.Zero);
    }

    [Flags]
    public enum MouseButtons : uint
    {
        Left = 1 << 0,
        Right = 1 << 2
    }

    /// <summary>Array with a byte for every key, not zero while the key is down. SDL updates it for as long as the game runs.</summary>
    [DllImport(Library, EntryPoint = "SDL_GetKeyboardState")]
    public static extern IntPtr GetKeyboardState(out int keyCount);

    /// <summary>Position of the mouse inside the window and the buttons that are down.</summary>
    [DllImport(Library, EntryPoint = "SDL_GetMouseState")]
    public static extern MouseButtons GetMouseState(out int x, out int y);

    private static string GetFileName()
    {
        if (OperatingSystem.IsWindows())
            return "SDL2.dll";

        return OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
    }
}
