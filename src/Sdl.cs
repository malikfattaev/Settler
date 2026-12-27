using System;
using System.Runtime.InteropServices;

namespace Settler;

/// <summary>Functions of the SDL library that comes with MonoGame, for input that MonoGame reports wrongly.</summary>
internal static class Sdl
{
    private const string Library = "SDL2";

    private const uint MouseButtonDown = 0x401;

    // Place of the button in the data of the event.
    private const int ButtonOffset = 16;

    // Kept here because SDL calls it for as long as the game runs.
    private static readonly EventWatch ClickWatch = RememberClick;

    private static MouseButtons _clicks;

    static Sdl()
    {
        NativeLibrary.SetDllImportResolver(typeof(Sdl).Assembly, (name, assembly, searchPath) =>
            name == Library ? NativeLibrary.Load(GetFileName(), assembly, searchPath) : IntPtr.Zero);

        AddEventWatch(ClickWatch, IntPtr.Zero);
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EventWatch(IntPtr data, IntPtr sdlEvent);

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

    /// <summary>Buttons that went down since the last call. A tap on a touchpad is over sooner than a frame, so the state alone misses it.</summary>
    public static MouseButtons TakeClicks()
    {
        var clicks = _clicks;

        _clicks = default;

        return clicks;
    }

    [DllImport(Library, EntryPoint = "SDL_AddEventWatch")]
    private static extern void AddEventWatch(EventWatch watch, IntPtr data);

    private static int RememberClick(IntPtr data, IntPtr sdlEvent)
    {
        // SDL counts buttons from one.
        if ((uint)Marshal.ReadInt32(sdlEvent) == MouseButtonDown)
            _clicks |= (MouseButtons)(1u << Marshal.ReadByte(sdlEvent, ButtonOffset) - 1);

        return 0;
    }

    private static string GetFileName()
    {
        if (OperatingSystem.IsWindows())
            return "SDL2.dll";

        return OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
    }
}
