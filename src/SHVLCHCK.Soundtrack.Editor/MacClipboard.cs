// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hexa.NET.ImGui;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>
/// Lets text boxes copy and paste with other programs on a Mac, where Dear ImGui otherwise keeps a clipboard of
/// its own. It uses the SDL library that comes with MonoGame.
/// </summary>
internal static unsafe partial class MacClipboard
{
    private const string Sdl = "libSDL2-2.0.0.dylib";
    private static byte* _text;

    /// <summary>Connects ImGui to the system clipboard. Does nothing on other systems.</summary>
    public static void Attach()
    {
        if (!OperatingSystem.IsMacOS()) return;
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

    [LibraryImport(Sdl, EntryPoint = "SDL_GetClipboardText")]
    private static partial byte* GetText();

    [LibraryImport(Sdl, EntryPoint = "SDL_SetClipboardText")]
    private static partial int SetText(byte* text);

    [LibraryImport(Sdl, EntryPoint = "SDL_free")]
    private static partial void Free(void* memory);
}
