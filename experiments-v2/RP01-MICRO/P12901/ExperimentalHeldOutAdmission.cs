// ExperimentalHeldOutAdmission is the wrapper of the admission of a training batch and THE ONLY
// factor of the experiment of queue row 129 (the requirement HELDOUT-ADMISSION-ATOMICITY-01).
//
// The human meaning. The translator accepts a batch of lessons together with a held-out
// row by which it then measures its accuracy. The live screen of readability
// checks only the training rows and deliberately lets the held-out one through
// (27.TranslationDomain/TranslationMachine.cs:717-718). Therefore an unusable
// held-out row is detected already AFTER a new lesson is processed in
// a private copy of the state.
//
// Arm A is the admission without a check of the held-out row: the wrapper at once calls the standard
// product method TranslationMachine.TrainStructuredBatchAsync.
// Arm B is the same admission plus a check of the syntax of InputJson and ChosenOutputJson
// of the held-out row BEFORE the native call. If the check succeeds, B calls exactly the same
// native method.
//
// What is NOT copied into this stand: the trainer of the unit, the table of answers, the product
// screen. Exactly one pure thing is copied, the way to say whether a text is readable
// as a JSON document (the sample: TranslationMachine.DescribeUnreadableJson,
// address 954-975). The product code is not edited by this file by a single byte.

using System.Diagnostics;
using System.Text.Json;
using TranslationDomain;

namespace P12901Experiment;

// The outcome of one admission attempt: what the screen of the wrapper did, what the native path did.
// The fields are named: there are no tuples in the evidence (lesson 4 of past runs).
internal sealed record AdmissionOutcome(
    // The name of the arm: A is without a check of the held-out row, B with the check.
    string Arm,
    // Whether the check of the held-out row is switched on in this attempt.
    bool HeldOutPreflightEnabled,
    // Whether the screen of the wrapper refused before the native call.
    bool GateRejected,
    // The refusal code of the screen of the wrapper.
    string? GateErrorCode,
    // The human reason of the refusal of the screen of the wrapper.
    string? GateErrorMessage,
    // The identification of the row on which the screen of the wrapper refused.
    string? GateOffendingRowId,
    // Whether the native product method of training a batch was called.
    bool NativeCalled,
    // Whether the native path threw an exception instead of returning a value.
    bool NativeThrew,
    // The kind of the thrown exception.
    string? NativeExceptionType,
    // The text of the thrown exception.
    string? NativeExceptionMessage,
    // The full trace of the exception: the first line hid the native owner of the error.
    string? NativeExceptionOrigin,
    // Whether the returned native result is successful.
    bool NativeResultSuccess,
    // The refusal code of the native result.
    string? NativeResultErrorCode,
    // The human reason of the refusal of the native result.
    string? NativeResultErrorMessage,
    // The number of trained rows by the native result.
    int? NativeRowsTrained,
    // The accuracy before the batch by the native result.
    double? NativeAccuracyBefore,
    // The accuracy after the batch by the native result.
    double? NativeAccuracyAfter,
    // The expense of the native batch as the product itself reports it.
    long? NativeCpuMs,
    // The full time of the admission: the screen of the wrapper plus the native path. For arm B
    // the new parse of the held-out row enters here deliberately: one must not measure in B only
    // the old product field of the expense, it does not see the early parse.
    double AdmissionElapsedMs);

internal static class ExperimentalHeldOutAdmission
{
    // The refusal code of the screen of the wrapper. It is assigned by the card verbatim.
    internal const string HeldOutRowUnreadableErrorCode = "HELDOUT_ROW_UNREADABLE";

    // The code of an error of preparing the input. The scope of the wrapper is deliberately one: the recipient
    // of the translation EN→RU. Any other recipient in the set is an error of preparing
    // the experiment and not a reason to invent a rule for an unknown recipient.
    internal const string UnexpectedUnitErrorCode = "FIXTURE_UNEXPECTED_UNIT";

    // Admit performs one admission attempt of a batch by the named arm.
    //
    // enableHeldOutPreflight = false is arm A: the wrapper does not look at the held-out
    // row and at once passes the batch to the product.
    // enableHeldOutPreflight = true is arm B: the wrapper reads the held-out rows
    // of its recipient and refuses before the native call if the text is unusable.
    internal static AdmissionOutcome Admit(
        TranslationMachine machine,
        TranslationLearningBatch batch,
        string arm,
        bool enableHeldOutPreflight,
        string expectedUnitId)
    {
        // The time of the admission is counted from the very beginning: the early parse of arm B must
        // get into the measured price, otherwise the use of the arm would be overstated.
        var elapsed = Stopwatch.StartNew();

        // The check of the scope of the set goes identically in BOTH arms and is not
        // a factor: it catches an error of preparing the experiment and not a property of the product.
        foreach (var row in batch.Examples)
        {
            // A foreign recipient in the input set is a stop with the exact reason.
            if (!string.Equals(row.UnitId, expectedUnitId, StringComparison.Ordinal))
            {
                elapsed.Stop();
                return Rejected(
                    arm,
                    enableHeldOutPreflight,
                    UnexpectedUnitErrorCode,
                    $"Строка набора '{row.ExampleId}' назначена получателю '{row.UnitId}', " +
                    $"а область обёртки — только '{expectedUnitId}'. Это ошибка подготовки входа.",
                    row.ExampleId,
                    elapsed.Elapsed.TotalMilliseconds);
            }
        }

        // The early screen of the held-out row is THE ONLY thing by which arm B differs
        // from arm A. In arm A this block is not executed at all.
        if (enableHeldOutPreflight)
        {
            // Only the held-out rows are gone over: the training rows are checked
            // by the product itself with its screen, and it must not be duplicated here.
            foreach (var row in batch.Examples.Where(row => row.HeldOut))
            {
                // The input text of the held-out row: the measurement reads it first.
                var inputFailure = DescribeUnreadableJson(row.InputJson);
                // An unusable input means that there is nothing to measure by this row.
                if (inputFailure is not null)
                {
                    elapsed.Stop();
                    return Rejected(
                        arm,
                        enableHeldOutPreflight,
                        HeldOutRowUnreadableErrorCode,
                        $"Отложенная строка '{row.ExampleId}' имеет нечитаемый InputJson: {inputFailure}",
                        row.ExampleId,
                        elapsed.Elapsed.TotalMilliseconds);
                }

                // The text of the right answer of the held-out row: with it the measurement
                // compares the actual answer of the unit.
                var chosenFailure = DescribeUnreadableJson(row.ChosenOutputJson);
                // An unusable right answer means the same: there is nothing to measure with.
                if (chosenFailure is not null)
                {
                    elapsed.Stop();
                    return Rejected(
                        arm,
                        enableHeldOutPreflight,
                        HeldOutRowUnreadableErrorCode,
                        $"Отложенная строка '{row.ExampleId}' имеет нечитаемый ChosenOutputJson: {chosenFailure}",
                        row.ExampleId,
                        elapsed.Elapsed.TotalMilliseconds);
                }
            }
        }

        // The native product path. It is one and the same in both arms: there is no replacement
        // of the trainer or of the table of answers here.
        try
        {
            // The standard method of training a batch. An exception is caught here and
            // not swallowed: a partially applied batch must not be declared a success.
            var native = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            elapsed.Stop();

            // A refusal by a value: the product returned a result with a code.
            if (!native.IsSuccess)
                return new AdmissionOutcome(
                    Arm: arm,
                    HeldOutPreflightEnabled: enableHeldOutPreflight,
                    GateRejected: false,
                    GateErrorCode: null,
                    GateErrorMessage: null,
                    GateOffendingRowId: null,
                    NativeCalled: true,
                    NativeThrew: false,
                    NativeExceptionType: null,
                    NativeExceptionMessage: null,
                    NativeExceptionOrigin: null,
                    NativeResultSuccess: false,
                    NativeResultErrorCode: native.ErrorCode,
                    NativeResultErrorMessage: native.ErrorMessage,
                    NativeRowsTrained: null,
                    NativeAccuracyBefore: null,
                    NativeAccuracyAfter: null,
                    NativeCpuMs: null,
                    AdmissionElapsedMs: elapsed.Elapsed.TotalMilliseconds);

            // An accepted batch: the numbers are taken from the product itself and not composed additionally.
            var value = native.Value!;
            return new AdmissionOutcome(
                Arm: arm,
                HeldOutPreflightEnabled: enableHeldOutPreflight,
                GateRejected: false,
                GateErrorCode: null,
                GateErrorMessage: null,
                GateOffendingRowId: null,
                NativeCalled: true,
                NativeThrew: false,
                NativeExceptionType: null,
                NativeExceptionMessage: null,
                NativeExceptionOrigin: null,
                NativeResultSuccess: true,
                NativeResultErrorCode: null,
                NativeResultErrorMessage: null,
                NativeRowsTrained: value.RowsTrained,
                NativeAccuracyBefore: value.AccuracyBefore,
                NativeAccuracyAfter: value.AccuracyAfter,
                NativeCpuMs: value.CpuMs,
                AdmissionElapsedMs: elapsed.Elapsed.TotalMilliseconds);
        }
        catch (Exception failure)
        {
            // A thrown exception is AN OBSERVATION of the experiment and not a breakage of the stand:
            // the kind, the text and the place are kept completely, there is no tailoring to an expectation.
            elapsed.Stop();
            // The first line of the call trace: it shows in which product
            // method the exception arose.
            var origin = failure.ToString();

            return new AdmissionOutcome(
                Arm: arm,
                HeldOutPreflightEnabled: enableHeldOutPreflight,
                GateRejected: false,
                GateErrorCode: null,
                GateErrorMessage: null,
                GateOffendingRowId: null,
                NativeCalled: true,
                NativeThrew: true,
                NativeExceptionType: failure.GetType().FullName,
                NativeExceptionMessage: failure.Message,
                NativeExceptionOrigin: origin,
                NativeResultSuccess: false,
                NativeResultErrorCode: null,
                NativeResultErrorMessage: null,
                NativeRowsTrained: null,
                NativeAccuracyBefore: null,
                NativeAccuracyAfter: null,
                NativeCpuMs: null,
                AdmissionElapsedMs: elapsed.Elapsed.TotalMilliseconds);
        }
    }

    // Rejected assembles the outcome of a refusal of the screen of the wrapper: the native path was not called.
    private static AdmissionOutcome Rejected(
        string arm,
        bool preflightEnabled,
        string errorCode,
        string errorMessage,
        string offendingRowId,
        double elapsedMs)
        => new(
            Arm: arm,
            HeldOutPreflightEnabled: preflightEnabled,
            GateRejected: true,
            GateErrorCode: errorCode,
            GateErrorMessage: errorMessage,
            GateOffendingRowId: offendingRowId,
            // There was no native call: a refusal of the wrapper is not counted as a native batch.
            NativeCalled: false,
            NativeThrew: false,
            NativeExceptionType: null,
            NativeExceptionMessage: null,
            NativeExceptionOrigin: null,
            NativeResultSuccess: false,
            NativeResultErrorCode: null,
            NativeResultErrorMessage: null,
            NativeRowsTrained: null,
            NativeAccuracyBefore: null,
            NativeAccuracyAfter: null,
            NativeCpuMs: null,
            AdmissionElapsedMs: elapsedMs);

    // DescribeUnreadableJson gives the human reason when a text cannot
    // be read as a JSON document and null when the syntax is right. ONLY the syntax
    // is checked: this check does not promise the conformity of the text to the type and the meaning
    // of the structure. This is a pure copy of the sample from the product (the address
    // 27.TranslationDomain/TranslationMachine.cs:954-975) and not a copy of the trainer.
    internal static string? DescribeUnreadableJson(string json)
    {
        // An empty or a blank text is not a JSON document.
        if (string.IsNullOrWhiteSpace(json))
            return "value is empty";

        try
        {
            // A parse without building an object: only the syntax is checked.
            using var document = JsonDocument.Parse(json);
            // The document was parsed: there is no reason for a refusal.
            return null;
        }
        catch (JsonException ex)
        {
            // The message of the parser is kept as the reason of the refusal of this row.
            return ex.Message;
        }
    }
}
