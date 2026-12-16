// The host of experiment one hundred and ten. The single ledger of calls of the matrix operation.
//
// WHY. Two requirements of the card meet here.
// The first (the block "real computations instead of the panel size"): the cost
// is counted at the matrix operation actually called, including the repetition for
// writing the report and the negative controls; the number of unique matrices, pairs or
// policies is NOT the number of calls; one extra call with the same input
// increases the ledger.
// The second (the addressed repair plan, the item about counting the calls): count the real
// calls in a SINGLE wrapper with categories that belongs to the host; each
// consumer calls the wrapper and does not add the expected number in advance.
//
// Therefore not a single section of the experiment calls the product kernel directly: all
// the calls go through Invoke below, and the counter physically cannot lag behind
// reality.

using ExperimentsV2;

namespace P11001;

// The signature of the product kernel that multiplies a matrix by a vector.
// Both compared implementations have exactly this signature, so the arms
// differ only by the reference to the method passed here.
internal delegate float[] MatrixVectorOp(float[] matrix, float[] vector, int rows, int cols);

// The single ledger: who called the kernel, with what, with which input and how many times.
internal sealed class MatrixOpLedger
{
    // The operations planned before the first call: the pre-registrar of the expenditure.
    private readonly Dictionary<string, int> _planned = new();
    // The actual calls by the category of the expenditure.
    private readonly Dictionary<string, int> _byCategory = new();
    // The actual calls by the name of the product method called.
    private readonly Dictionary<string, int> _byOperation = new();
    // The set of different inputs: it is needed to show the difference between
    // the number of unique inputs and the number of physical calls.
    private readonly HashSet<string> _uniqueInputs = new();
    // The accumulated clock ticks inside the kernel itself, by the category of the expenditure.
    private readonly Dictionary<string, long> _ticksByCategory = new();
    // The flag that the first actual call has already taken place.
    private bool _started;

    // How many clock ticks the kernel spent in the given category of the expenditure.
    public long TicksOf(string category) => _ticksByCategory.GetValueOrDefault(category);

    // The total of physical kernel calls over the whole run.
    public int TotalCalls { get; private set; }
    // How many different inputs were presented to the kernel.
    public int UniqueInputs => _uniqueInputs.Count;

    // Register the expenditure plan BEFORE the first kernel call.
    public void Plan(string category, int count)
    {
        // A plan after the start of the work is forbidden: otherwise it would be fitted to the fact.
        if (_started) throw new InvalidOperationException("План расхода регистрируется до первого вызова ядра.");
        // The planned number for a category is added up if the category is repeated.
        _planned[category] = _planned.GetValueOrDefault(category) + count;
    }

    // Call the product kernel and record this call in the ledger.
    // The order of the lines is the same for any category and any implementation, so
    // the overhead of the ledger itself is the same for arms A and B.
    public float[] Invoke(string category, string operationName, string inputId,
                          MatrixVectorOp operation, float[] matrix, float[] vector, int rows, int cols)
    {
        // The first call closes the possibility of changing the plan.
        _started = true;
        // The common counter of physical calls.
        TotalCalls++;
        // The counter by the category of the expenditure.
        _byCategory[category] = _byCategory.GetValueOrDefault(category) + 1;
        // The counter by the name of the product method actually called.
        _byOperation[operationName] = _byOperation.GetValueOrDefault(operationName) + 1;
        // The mark of a different input: a repeated same input does not increase the set.
        _uniqueInputs.Add(inputId);
        // The time count is taken right next to the kernel call.
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        // And only now is the product kernel itself called.
        var result = operation(matrix, vector, rows, cols);
        // The time inside the kernel is accumulated by the category of the expenditure.
        _ticksByCategory[category] = _ticksByCategory.GetValueOrDefault(category)
                                     + (System.Diagnostics.Stopwatch.GetTimestamp() - started);
        return result;
    }

    // The snapshot of the ledger for the record into the evidence.
    public object Report(string note) => new
    {
        // What exactly this ledger counts.
        meaning = "физические вызовы продуктового ядра умножения матрицы на вектор",
        // The planned expenditure, registered before the first call.
        planned_by_category = new SortedDictionary<string, int>(_planned),
        planned_total = _planned.Values.Sum(),
        // The actual expenditure.
        actual_total = TotalCalls,
        actual_by_category = new SortedDictionary<string, int>(_byCategory),
        actual_by_operation = new SortedDictionary<string, int>(_byOperation),
        // The accumulated time inside the kernel by category, in clock ticks.
        kernel_ticks_by_category = new SortedDictionary<string, long>(_ticksByCategory),
        // The different inputs separately from the number of calls: these are different quantities.
        unique_inputs = UniqueInputs,
        unique_inputs_is_not_call_count = true,
        // The explanation of a deviation of the plan from the fact, if there is one.
        note
    };

    // The names of the product methods that this experiment compares.
    public const string PlainName = "ExperimentsV2.SimdMatMul.MatVecPlain";
    public const string SimdName = "ExperimentsV2.SimdMatMul.MatVec";

    // The reference to the ordinary multiplication without the SIMD instruction set, arm A.
    public static readonly MatrixVectorOp Plain = SimdMatMul.MatVecPlain;
    // The reference to the multiplication with the SIMD instruction set, arm B.
    public static readonly MatrixVectorOp Simd = SimdMatMul.MatVec;
}
