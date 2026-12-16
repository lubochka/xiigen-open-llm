namespace P11301;

// The ledger of the calls of the trained mechanism. Every training, every request to
// the trained memory, every cold observation and every service operation
// passes through this ledger, so the actual expense cannot be understated
// or lost: it is added up in the same place where it is made.
public sealed class CallLedger
{
    // The list of the recorded calls in the order they were made.
    private readonly List<object> _entries = new();

    // The accepted trainings: the mechanism accepted a set of lessons and created a memory.
    public int TrainAccepted { get; private set; }

    // The refusals of training: the mechanism rejected the set and did not create a memory.
    public int TrainRefused { get; private set; }

    // The presentations of lessons: the sum of the rows of all accepted trainings.
    public int Presentations { get; private set; }

    // The requests to the trained memory by the ordinary consumer of the unit.
    public int ExecuteAsyncCalls { get; private set; }

    // The cold observations before training: there is no trained unit.
    // They make not a single call of training and not a single request.
    public int ColdObservations { get; private set; }

    // The calls of the independent comparison of a receipt of the channels: they do not train and do not query.
    public int VerifierCalls { get; private set; }

    // Purely arithmetic checks by the numeric derivation of the card: neither
    // training, nor a word-piece vocabulary, nor a neighbour index.
    public int ArithmeticChecks { get; private set; }

    // The calls of the already trained word-piece vocabulary for the sake of recomputing
    // a receipt of the channels. This is neither training nor a request to the unit, but this is
    // a real call of a trained state, so it is counted separately.
    public int ReducerTokenizerEncodeCalls { get; private set; }

    // The record of an accepted training.
    public void RecordTrainAccepted(string unitId, int lessonCount, string purpose)
    {
        TrainAccepted++;
        Presentations += lessonCount;
        _entries.Add(new { call = "Train", outcome = "принято", unit = unitId, lessons = lessonCount, purpose });
    }

    // The record of a refusal of training together with the refusal code of the mechanism.
    public void RecordTrainRefused(string unitId, string errorCode, string purpose)
    {
        TrainRefused++;
        _entries.Add(new { call = "Train", outcome = "отказ", unit = unitId, error_code = errorCode, lessons = 0, purpose });
    }

    // The record of a request to the trained memory.
    public void RecordExecuteAsync(string unitId, string rowId, string purpose)
    {
        ExecuteAsyncCalls++;
        _entries.Add(new { call = "ExecuteAsync", unit = unitId, row = rowId, purpose });
    }

    // The record of a cold observation: there is no trained unit yet.
    public void RecordColdObservation(string rowId, string purpose)
    {
        ColdObservations++;
        _entries.Add(new { call = "НЕТ ВЫЗОВА", observation = "обученной единицы не существует", row = rowId, purpose });
    }

    // The record of a call of the independent comparison of a receipt of the channels.
    public void RecordVerifier(string receiptName)
    {
        VerifierCalls++;
        _entries.Add(new { call = "ChannelReceiptVerifier.Verify", receipt = receiptName, trains = 0, executes = 0 });
    }

    // The record of a purely arithmetic check.
    public void RecordArithmetic(string checkName)
    {
        ArithmeticChecks++;
        _entries.Add(new { call = "арифметика без обучения", check = checkName, trains = 0, executes = 0 });
    }

    // The record of a call of the trained word-piece vocabulary for a recomputation.
    public void RecordReducerEncode(string rowId)
    {
        ReducerTokenizerEncodeCalls++;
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
            cold_observations = ColdObservations,
            verifier_calls = VerifierCalls,
            arithmetic_checks = ArithmeticChecks,
            reducer_tokenizer_encode_calls = ReducerTokenizerEncodeCalls,
            entries = _entries
        };
    }
}
