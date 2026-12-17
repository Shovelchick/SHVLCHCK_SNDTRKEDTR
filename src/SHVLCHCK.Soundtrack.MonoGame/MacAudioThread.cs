// SHVLCHCK Soundtrack Engine
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Runtime.InteropServices;

namespace SHVLCHCK.Soundtrack.MonoGame;

/// <summary>
/// Gives the calling thread the macOS time-constraint policy, which audio threads use to be woken on time.
/// .NET's <see cref="ThreadPriority"/> is not enough for this.
/// </summary>
internal static partial class MacAudioThread
{
    private const int TimeConstraintPolicy = 2;

    /// <summary>Asks for the policy. A refusal is ignored: audio still plays, with less protection.</summary>
    /// <param name="period">How often the thread has a block of audio to make.</param>
    public static void MakeRealTime(TimeSpan period)
    {
        if (mach_timebase_info(out var timebase) != 0) return;

        // The policy is given in the machine's own clock ticks.
        uint Ticks(double nanoseconds) => (uint)(nanoseconds * timebase.Denominator / timebase.Numerator);
        var policy = new Policy
        {
            Period = Ticks(period.TotalNanoseconds),
            Computation = Ticks(period.TotalNanoseconds * 0.3),
            Constraint = Ticks(period.TotalNanoseconds),
            Preemptible = 1,
        };
        _ = thread_policy_set(pthread_mach_thread_np(pthread_self()), TimeConstraintPolicy, ref policy, 4);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Timebase
    {
        public uint Numerator, Denominator;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Policy
    {
        public uint Period, Computation, Constraint;
        public int Preemptible;
    }

    [LibraryImport("libSystem.dylib")] private static partial int mach_timebase_info(out Timebase info);
    [LibraryImport("libSystem.dylib")] private static partial nint pthread_self();
    [LibraryImport("libSystem.dylib")] private static partial uint pthread_mach_thread_np(nint thread);
    [LibraryImport("libSystem.dylib")] private static partial int thread_policy_set(uint thread, int flavor, ref Policy policy, uint count);
}
