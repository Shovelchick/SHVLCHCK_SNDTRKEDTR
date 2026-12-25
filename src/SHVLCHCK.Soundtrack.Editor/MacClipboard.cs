// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using SHVLCHCK.Soundtrack.Editor.Ui;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>
/// Lets text boxes copy and paste with other programs, where the interface otherwise keeps a clipboard of its own.
/// It uses the SDL library that comes with MonoGame, on every system. (The name is from when it was only for Macs.)
/// </summary>
internal static unsafe partial class MacClipboard
{
    private const string Sdl = "SDL2";

    // The SDL library has a different file name on each system.
    private static nint Find(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Sdl) return 0;
        var file = OperatingSystem.IsWindows() ? "SDL2.dll"
            : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib" : "libSDL2-2.0.so.0";
        return NativeLibrary.TryLoad(file, assembly, path, out var handle) ? handle : 0;
    }

    /// <summary>Connects the interface to the system clipboard.</summary>
    public static void Attach()
    {
        NativeLibrary.SetDllImportResolver(typeof(MacClipboard).Assembly, Find);
        var io = Gui.GetIO();
        io.GetClipboardText = Read;
        io.SetClipboardText = Write;
    }

    // Without the SDL library the text is kept inside the program, which still lets one box copy to another.
    private static string Read()
    {
        try
        {
            var text = GetText();
            if (text is null) return Gui.GetIO().Clipboard;
            var result = Marshal.PtrToStringUTF8((nint)text) ?? "";
            Free(text);
            return result;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return Gui.GetIO().Clipboard;
        }
    }

    private static void Write(string text)
    {
        try
        {
            var bytes = Encoding.UTF8.GetBytes(text + "\0");
            fixed (byte* pointer = bytes) SetText(pointer);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            // The text stays in the program's own clipboard.
        }
    }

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
