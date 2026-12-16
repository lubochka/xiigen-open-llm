// The entry observer of the broadcast multiplication for experiment FROZEN-BROADCAST-MAP-01.
//
// This file is the same in both arms and decides nothing in the computation. It counts
// how many times the broadcast multiplication was called at all and how many times both sides
// were frozen, as well as the total length of the result over such calls. From these two
// numbers the calculated size of the removed array of the backward map is derived;
// it does not replace the measured allocated bytes. The count goes once per call and not
// per element: nothing is added inside the hot loop.

namespace TensorCore.Core;

public static class FrozenBroadcastDiagnostics
{
    // How many times the broadcast multiplication was called in this process.
    private static long _calls;

    // How many times neither side required a gradient.
    private static long _frozenCalls;

    // The sum of the result lengths over the calls with both sides frozen.
    private static long _frozenElements;

    // One call of the operation: the counters grow atomically and allocate nothing on the heap.
    public static void CountBroadcast(int elements, bool leftRequiresGrad, bool rightRequiresGrad)
    {
        Interlocked.Increment(ref _calls);
        if (leftRequiresGrad || rightRequiresGrad)
            return;

        Interlocked.Increment(ref _frozenCalls);
        Interlocked.Add(ref _frozenElements, elements);
    }

    // The current reading of the counters for the arm's report.
    public static (long Calls, long FrozenCalls, long FrozenElements) Read()
        => (Interlocked.Read(ref _calls),
            Interlocked.Read(ref _frozenCalls),
            Interlocked.Read(ref _frozenElements));
}
