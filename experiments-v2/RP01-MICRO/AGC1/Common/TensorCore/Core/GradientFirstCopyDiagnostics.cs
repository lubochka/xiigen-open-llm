// The counter of the gradient's first arrivals for experiment GRAD-ACCUM-COPY-01.
//
// This file is the same in both arms and decides nothing in the computation: it only
// counts how many times the accumulation of the gradient first created a carrier and what
// the total length of these arrays was. By these two numbers the computed
// size of the copy being removed is found; it does not stand in for the measured allocated bytes.

namespace TensorCore.Core;

public static class GradientFirstCopyDiagnostics
{
    // How many times the branch of the first gradient was reached.
    private static long _firstGradientCalls;

    // The sum of the lengths of the gradient arrays on these calls.
    private static long _firstGradientElements;

    // One call of the branch: the counters grow atomically and allocate nothing on the heap.
    public static void CountFirstGradient(int elements)
    {
        Interlocked.Increment(ref _firstGradientCalls);
        Interlocked.Add(ref _firstGradientElements, elements);
    }

    // The current reading of the counters for the arm's report.
    public static (long Calls, long Elements) Read()
        => (Interlocked.Read(ref _firstGradientCalls), Interlocked.Read(ref _firstGradientElements));
}
