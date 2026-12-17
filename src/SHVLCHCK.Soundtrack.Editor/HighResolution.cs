// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
using Xna = Microsoft.Xna.Framework;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>
/// Draws at the display's own resolution on a Retina Mac. MonoGame creates its window without high-DPI support,
/// so macOS would otherwise draw one pixel per point and stretch the result, which blurs text.
/// </summary>
internal static partial class HighResolution
{
    private const string Runtime = "/usr/lib/libobjc.dylib";

    /// <summary>Makes the back buffer match the window's real pixels. Call it at the start of every draw.</summary>
    /// <param name="device">The device that draws the window.</param>
    /// <param name="window">The window's size in points.</param>
    /// <returns>Pixels per point: 1 on other systems and on displays that are not Retina.</returns>
    public static float Prepare(GraphicsDevice device, Xna.Rectangle window)
    {
        if (!OperatingSystem.IsMacOS()) return 1;
        var context = Send(GetClass("NSOpenGLContext"), Selector("currentContext"));
        var view = Send(context, Selector("view"));
        if (view == 0) return 1;

        if (SendBool(view, Selector("wantsBestResolutionOpenGLSurface")) == 0)
            SendSet(view, Selector("setWantsBestResolutionOpenGLSurface:"), 1);
        var density = (float)SendDouble(Send(view, Selector("window")), Selector("backingScaleFactor"));
        if (density <= 0) return 1;

        var width = (int)MathF.Round(window.Width * density);
        var height = (int)MathF.Round(window.Height * density);
        var size = device.PresentationParameters;
        if (size.BackBufferWidth != width || size.BackBufferHeight != height)
        {
            // Resizing the window, or moving it to another display, changes the surface behind the context.
            Send(context, Selector("update"));
            size.BackBufferWidth = width;
            size.BackBufferHeight = height;
        }
        device.Viewport = new Viewport(0, 0, width, height);
        return density;
    }

    [LibraryImport(Runtime, EntryPoint = "objc_getClass", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetClass(string name);

    [LibraryImport(Runtime, EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint Selector(string name);

    [LibraryImport(Runtime, EntryPoint = "objc_msgSend")]
    private static partial nint Send(nint receiver, nint selector);

    [LibraryImport(Runtime, EntryPoint = "objc_msgSend")]
    private static partial byte SendBool(nint receiver, nint selector);

    [LibraryImport(Runtime, EntryPoint = "objc_msgSend")]
    private static partial double SendDouble(nint receiver, nint selector);

    [LibraryImport(Runtime, EntryPoint = "objc_msgSend")]
    private static partial void SendSet(nint receiver, nint selector, byte value);
}
