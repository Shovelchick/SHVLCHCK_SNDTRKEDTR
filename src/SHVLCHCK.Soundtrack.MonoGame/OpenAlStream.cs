// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Reflection;
using System.Runtime.InteropServices;

namespace SHVLCHCK.Soundtrack.MonoGame;

/// <summary>A streaming source on its own OpenAL context, fed entirely from the thread that created it.</summary>
internal sealed unsafe partial class OpenAlStream : IDisposable
{
    private const int Stereo16 = 0x1103, SourceState = 0x1010, Playing = 0x1012, Processed = 0x1016;
    private readonly uint _source;
    private readonly Queue<uint> _free = new();
    private readonly uint[] _buffers;

    private readonly nint _device, _context;
    private bool _started;

    // MonoGame ships OpenAL Soft, under a different file name on each desktop platform.
    static OpenAlStream() => NativeLibrary.SetDllImportResolver(typeof(OpenAlStream).Assembly, Resolve);

    private static nint Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (name != "openal") return 0;
        foreach (var candidate in (string[])["openal", "libopenal.so.1", "libopenal.1.dylib", "soft_oal"])
            if (NativeLibrary.TryLoad(candidate, assembly, path, out var handle)) return handle;
        return 0;
    }

    public OpenAlStream(int depth)
    {
        // MonoGame reserves every source on its own context, so open a second one for this thread only.
        _device = alcOpenDevice(null);
        if (_device == 0) throw new InvalidOperationException("No audio device could be opened.");
        _buffers = new uint[depth];
        try
        {
            _context = alcCreateContext(_device, null);
            if (_context == 0) throw new InvalidOperationException("No audio context could be made.");
            SetThreadContext(_context);
            uint source;
            alGenSources(1, &source);
            _source = source;
            fixed (uint* b = _buffers) alGenBuffers(depth, b);
            foreach (var b in _buffers) _free.Enqueue(b);
            Check();
        }
        catch
        {
            // Nothing else will close what was opened, so close it here.
            Release();
            throw;
        }
    }

    /// <summary>False once the device has been unplugged or taken away, as far as the driver can say.</summary>
    public bool Connected
    {
        get
        {
            // ALC_CONNECTED, from ALC_EXT_disconnect. Where it is missing the value stays at 1.
            var connected = 1;
            alcGetIntegerv(_device, 0x313, 1, &connected);
            alcGetError(_device);
            return connected != 0;
        }
    }

    // Closes the context and device. Used by Dispose and when the constructor fails part way.
    private void Release()
    {
        try { SetThreadContext(0); } catch (NotSupportedException) { }
        if (_context != 0) alcDestroyContext(_context);
        alcCloseDevice(_device);
    }

    public bool HasRoom
    {
        get
        {
            int done;
            alGetSourcei(_source, Processed, &done);
            while (done-- > 0)
            {
                uint buffer;
                alSourceUnqueueBuffers(_source, 1, &buffer);
                _free.Enqueue(buffer);
            }
            return _free.Count > 0;
        }
    }

    /// <summary>Queues a block, and restarts the source if it had stopped.</summary>
    /// <returns>True if it had run out of audio since it first started, which is heard as a gap.</returns>
    public bool Submit(byte[] pcm, int sampleRate)
    {
        var buffer = _free.Dequeue();
        fixed (byte* p = pcm) alBufferData(buffer, Stereo16, p, pcm.Length, sampleRate);
        alSourceQueueBuffers(_source, 1, &buffer);
        int state;
        alGetSourcei(_source, SourceState, &state);
        var ranDry = state != Playing && _started;
        if (state != Playing) alSourcePlay(_source);
        _started = true;
        Check();
        return ranDry;
    }

    public void Dispose()
    {
        alSourceStop(_source);
        var source = _source;
        alDeleteSources(1, &source);
        fixed (uint* b = _buffers) alDeleteBuffers(_buffers.Length, b);
        Release();
    }

    private static void SetThreadContext(nint context)
    {
        var set = (delegate* unmanaged[Cdecl]<nint, byte>)alcGetProcAddress(0, "alcSetThreadContext");
        if (set == null || set(context) == 0) throw new NotSupportedException("ALC_EXT_thread_local_context is not available.");
    }

    private static void Check()
    {
        var error = alGetError();
        if (error != 0) throw new InvalidOperationException($"OpenAL error 0x{error:X}");
    }

    [LibraryImport("openal")] private static partial void alGenSources(int n, uint* sources);
    [LibraryImport("openal")] private static partial void alDeleteSources(int n, uint* sources);
    [LibraryImport("openal")] private static partial void alGenBuffers(int n, uint* buffers);
    [LibraryImport("openal")] private static partial void alDeleteBuffers(int n, uint* buffers);
    [LibraryImport("openal")] private static partial void alBufferData(uint buffer, int format, byte* data, int size, int frequency);
    [LibraryImport("openal")] private static partial void alSourceQueueBuffers(uint source, int n, uint* buffers);
    [LibraryImport("openal")] private static partial void alSourceUnqueueBuffers(uint source, int n, uint* buffers);
    [LibraryImport("openal")] private static partial void alGetSourcei(uint source, int param, int* value);
    [LibraryImport("openal")] private static partial void alSourcePlay(uint source);
    [LibraryImport("openal")] private static partial void alSourceStop(uint source);
    [LibraryImport("openal")] private static partial int alGetError();
    [LibraryImport("openal")] private static partial int alcGetError(nint device);
    [LibraryImport("openal")] private static partial void alcGetIntegerv(nint device, int param, int size, int* values);
    [LibraryImport("openal")] private static partial nint alcOpenDevice(byte* name);
    [LibraryImport("openal")] private static partial byte alcCloseDevice(nint device);
    [LibraryImport("openal")] private static partial nint alcCreateContext(nint device, int* attributes);
    [LibraryImport("openal")] private static partial void alcDestroyContext(nint context);
    [LibraryImport("openal", StringMarshalling = StringMarshalling.Utf8)] private static partial nint alcGetProcAddress(nint device, string name);
}
