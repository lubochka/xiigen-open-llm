namespace P11201;

// The ledger of the calls of the native mechanism. Every call of training and every request
// to the trained memory passes through this ledger, so the actual expense
// cannot be understated or lost: it is added up in the same place where it is made.
public sealed class CallLedger
{
    // The list of the recorded calls in the order they were made.
    private readonly List<object> _entries = new();

    // The accepted trainings of the native mechanism.
    public int TrainAccepted { get; private set; }

    // The refusals of training: the native mechanism rejected the set and did not create a memory.
    public int TrainRefused { get; private set; }

    // The presentations of lessons: the sum of the rows of all accepted trainings.
    public int Presentations { get; private set; }

    // The requests to the trained memory.
    public int ExecuteAsyncCalls { get; private set; }

    // The calls of the independent comparison of the ledger of the material.
    public int VerifierCalls { get; private set; }

    // The record of an accepted training.
    public void RecordTrainAccepted(string unitId, int lessonCount, string purpose)
    {
        TrainAccepted++;
        Presentations += lessonCount;
        _entries.Add(new { call = "KnnLogicalUnit.Train", outcome = "принято", unit = unitId, lessons = lessonCount, purpose });
    }

    // The record of a refusal of training together with the refusal code of the native mechanism.
    public void RecordTrainRefused(string unitId, string errorCode, string purpose)
    {
        TrainRefused++;
        _entries.Add(new { call = "KnnLogicalUnit.Train", outcome = "отказ", unit = unitId, error_code = errorCode, lessons = 0, purpose });
    }

    // The record of a request to the trained memory.
    public void RecordExecuteAsync(string unitId, string rowId, string purpose)
    {
        ExecuteAsyncCalls++;
        _entries.Add(new { call = "KnnLogicalUnit.ExecuteAsync", unit = unitId, row = rowId, purpose });
    }

    // The record of a call of the independent comparison: it makes no training and no requests.
    public void RecordVerifier(string ledgerName)
    {
        VerifierCalls++;
        _entries.Add(new { call = "MaterialLedgerVerifier.Verify", ledger = ledgerName, trains = 0, executes = 0 });
    }

    // A snapshot of the ledger for writing to the disk.
    public object Snapshot()
    {
        return new
        {
            train_accepted = TrainAccepted,
            train_refused = TrainRefused,
            presentations = Presentations,
            execute_async = ExecuteAsyncCalls,
            verifier_calls = VerifierCalls,
            entries = _entries
        };
    }
}
