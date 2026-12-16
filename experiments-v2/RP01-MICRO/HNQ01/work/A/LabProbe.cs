// Experiment HNSW-QUERY-NORM-REUSE-01 (HNQ01): the measuring probe of the shell.
// The class lives in the global namespace, so VectorSearch sees it
// without a reference to another project. The counters grow only inside a measured Add.

using System.Diagnostics;

// One record about one call of Add: how long it took and how much it cost.
public sealed class LabAddRecord
{
    public int Ordinal { get; init; }
    public long ElapsedTicks { get; init; }
    public double ElapsedMs { get; init; }
    public long AllocatedBytes { get; init; }
    public long CosineCalls { get; init; }
    public long QueryMethodCalls { get; init; }
    public long QueryMethodLengthSum { get; init; }
}

public static class LabProbe
{
    // True only while the measured interval of Add is running.
    public static bool Active;

    // How many times Add was called for the current panel.
    public static int AddCalls;

    // How many times the cosine was called inside the measured Add calls.
    public static long CosineCalls;

    // How many times the graph search method was started inside the measured Add calls.
    public static long QueryMethodCalls;

    // The total length of the queries of these methods is the basis of the derived norm work.
    public static long QueryMethodLengthSum;

    // The records for each Add; they are added after the measurement is stopped.
    private static readonly List<LabAddRecord> Collected = new();

    public static IReadOnlyList<LabAddRecord> Records => Collected;

    // A full reset before each training.
    public static void Reset()
    {
        Active = false;
        AddCalls = 0;
        CosineCalls = 0;
        QueryMethodCalls = 0;
        QueryMethodLengthSum = 0;
        Collected.Clear();
    }

    // The cosine counter: it does not grow outside a measured Add.
    public static void CosineCall()
    {
        if (Active) CosineCalls++;
    }

    // The counter of entries into the search method: it does not grow outside a measured Add.
    public static void QueryMethod(int length)
    {
        if (Active)
        {
            QueryMethodCalls++;
            QueryMethodLengthSum += length;
        }
    }

    // Opens the measured interval of Add. It is a struct, so that there are no allocations in the hot loop.
    public static AddScope MeasureAdd()
    {
        AddCalls++;
        var scope = new AddScope(
            AddCalls,
            Stopwatch.GetTimestamp(),
            GC.GetAllocatedBytesForCurrentThread(),
            CosineCalls,
            QueryMethodCalls,
            QueryMethodLengthSum);
        Active = true;
        return scope;
    }

    // Closes the interval: first it takes the readings, then it clears the flag, and only after that it writes the record.
    internal static void Close(
        int ordinal,
        long startTicks,
        long startAllocated,
        long startCosine,
        long startQueryMethods,
        long startLengthSum)
    {
        long endTicks = Stopwatch.GetTimestamp();
        long endAllocated = GC.GetAllocatedBytesForCurrentThread();
        long endCosine = CosineCalls;
        long endQueryMethods = QueryMethodCalls;
        long endLengthSum = QueryMethodLengthSum;
        Active = false;

        Collected.Add(new LabAddRecord
        {
            Ordinal = ordinal,
            ElapsedTicks = endTicks - startTicks,
            ElapsedMs = Stopwatch.GetElapsedTime(startTicks, endTicks).TotalMilliseconds,
            AllocatedBytes = endAllocated - startAllocated,
            CosineCalls = endCosine - startCosine,
            QueryMethodCalls = endQueryMethods - startQueryMethods,
            QueryMethodLengthSum = endLengthSum - startLengthSum
        });
    }

    public readonly struct AddScope : IDisposable
    {
        private readonly int _ordinal;
        private readonly long _startTicks;
        private readonly long _startAllocated;
        private readonly long _startCosine;
        private readonly long _startQueryMethods;
        private readonly long _startLengthSum;

        internal AddScope(
            int ordinal,
            long startTicks,
            long startAllocated,
            long startCosine,
            long startQueryMethods,
            long startLengthSum)
        {
            _ordinal = ordinal;
            _startTicks = startTicks;
            _startAllocated = startAllocated;
            _startCosine = startCosine;
            _startQueryMethods = startQueryMethods;
            _startLengthSum = startLengthSum;
        }

        public void Dispose() => Close(
            _ordinal, _startTicks, _startAllocated, _startCosine, _startQueryMethods, _startLengthSum);
    }
}
