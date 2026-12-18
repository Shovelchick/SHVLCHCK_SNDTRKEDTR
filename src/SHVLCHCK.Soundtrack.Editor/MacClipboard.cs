// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hexa.NET.ImGui;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>
/// Lets text boxes copy and paste with other programs, where Dear ImGui otherwise keeps a clipboard of its own.
/// It uses the SDL library that comes with MonoGame, on every system. (The name is from when it was only for Macs.)
/// </summary>
internal static unsafe partial class MacClipboard
{
    private const string Sdl = "SDL2";
    private static byte* _text;

    // The SDL library has a different file name on each system.
    private static nint Find(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Sdl) return 0;
        var file = OperatingSystem.IsWindows() ? "SDL2.dll"
            : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(file, assembly, path, out var handle) ? handle : 0;
    }

    /// <summary>Connects ImGui to the system clipboard.</summary>
    public static void Attach()
    {
        NativeLibrary.SetDllImportResolver(typeof(MacClipboard).Assembly, Find);
        var platform = ImGui.GetPlatformIO();
        platform.PlatformGetClipboardTextFn = (delegate* unmanaged[Cdecl]<void*, byte*>)&Get;
        platform.PlatformSetClipboardTextFn = (delegate* unmanaged[Cdecl]<void*, byte*, void>)&Set;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static byte* Get(void* context)
    {
        // ImGui reads the text after this returns, so it is kept until the next paste.
        if (_text is not null) Free(_text);
        _text = GetText();
        return _text;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Set(void* context, byte* text) => SetText(text);

    /// <summary>Stops the window being resized smaller than the given size. Does nothing if SDL cannot be reached.</summary>
    public static void SetMinimumSize(nint window, int width, int height)
    {
        try
        {
            SetMinimum(window, width, height);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            // The window can then be made small. The editor still works.
        }
    }

    [LibraryImport(Sdl, EntryPoint = "SDL_SetWindowMinimumSize")]
    private static partial void SetMinimum(nint window, int width, int height);

    [LibraryImport(Sdl, EntryPoint = "SDL_GetClipboardText")]
    private static partial byte* GetText();

    [LibraryImport(Sdl, EntryPoint = "SDL_SetClipboardText")]
    private static partial int SetText(byte* text);

    [LibraryImport(Sdl, EntryPoint = "SDL_free")]
    private static partial void Free(void* memory);
}
