// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TensorCore.Core;

using System.Diagnostics;

// A snapshot of the meter of the right gradient's section: how many times the section was called,
// how many ticks it took and how many multiply-adds it performed.
public sealed record GradBSnapshot(long Calls, long ElapsedTicks, long MultiplyAddCount, long StopwatchFrequency);

// The common measuring wrapper of both arms of the experiment. It is the same in A and B and is
// not a factor itself: it only counts the calls of the section, its time and the amount of work.
public static class GradBExperimentTelemetry
{
    private static long _calls;
    private static long _elapsedTicks;
    private static long _multiplyAddCount;

    // A reset before each training step.
    public static void Reset()
    {
        Interlocked.Exchange(ref _calls, 0);
        Interlocked.Exchange(ref _elapsedTicks, 0);
        Interlocked.Exchange(ref _multiplyAddCount, 0);
    }

    // The beginning of the section's interval.
    public static long Begin() => Stopwatch.GetTimestamp();

    // The end of the interval: add one call, the ticks spent and the amount of work.
    public static void End(long startTimestamp, long multiplyAdds)
    {
        Interlocked.Add(ref _elapsedTicks, Stopwatch.GetTimestamp() - startTimestamp);
        Interlocked.Increment(ref _calls);
        Interlocked.Add(ref _multiplyAddCount, multiplyAdds);
    }

    // Reading the accumulated values after a training step.
    public static GradBSnapshot Snapshot()
        => new(
            Interlocked.Read(ref _calls),
            Interlocked.Read(ref _elapsedTicks),
            Interlocked.Read(ref _multiplyAddCount),
            Stopwatch.Frequency);
}
